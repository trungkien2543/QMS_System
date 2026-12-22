using AutoMapper.QueryableExtensions;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Auth;
using SendEmail.Helpers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Customer;
using System.Linq;

namespace QMS_System.Services
{
    public class CustomerSvc : ICustomerSvc
    {
        private const int ExpireMinutes = 5;          // thời gian hiệu lực của mã
        private const int CooldownSeconds = 60;       // khoảng cách giữa 2 lần gửi
        private const int MaxSendPerDay = 5;          // số lần gửi trong 24 giờ
        private const int MaxFailedAttempts = 5;      // số lần nhập sai cho mỗi mã
        private const string InvalidCode = "Mã OTP không đúng hoặc đã hết hạn";

        // Khóa để các request đồng thời không vượt giới hạn gửi / nhập sai
        private static readonly object Sync = new();

        private readonly MyDBContext _context;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly IConfiguration _configuration;
        private readonly ILogger<CustomerSvc> _logger;
        private readonly JwtSettings _jwtSettings;
        private readonly PasswordHasher<Customer> _passwordHasher = new();

        public CustomerSvc(
            MyDBContext context,
            IMapper mapper,
            IMemoryCache cache,
            IConfiguration configuration,
            ILogger<CustomerSvc> logger,
            IOptions<JwtSettings> jwtOptions)
        {
            _context = context;
            _mapper = mapper;
            _cache = cache;
            _configuration = configuration;
            _logger = logger;
            _jwtSettings = jwtOptions.Value;
        }

        public async Task<PagedResponse<CustomerResponse>> GetListAsync(
            PagingRequest paging, CustomerFilterRequest filter)
        {
            var query = _context.Customers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();

                query = query.Where(x =>
                    x.Name.ToLower().Contains(keyword)
                    || (x.CCCD != null && x.CCCD.Contains(keyword)));
            }

            if (!string.IsNullOrWhiteSpace(filter.UnitCode))
            {
                var unitCode = filter.UnitCode.Trim();
                query = query.Where(x => x.UnitCode == unitCode);
            }

            if (filter.Status.HasValue)
                query = query.Where(x => x.Status == filter.Status.Value);

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<CustomerResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<CustomerResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<CustomerDetailResponse> GetDetailAsync(int id)
        {
            var customer = await _context.Customers
                .AsNoTracking()
                .Where(x => x.Id == id)
                .ProjectTo<CustomerResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy khách hàng");

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Where(x => x.CustomerId == id)
                .Include(x => x.Service)
                .Include(x => x.Ticket!).ThenInclude(t => t.Service)
                .Include(x => x.Ticket!).ThenInclude(t => t.TicketHandlings)
                    .ThenInclude(h => h.Counter)
                .Include(x => x.Ticket!).ThenInclude(t => t.TicketHandlings)
                    .ThenInclude(h => h.CounterSession!).ThenInclude(s => s.Account)
                .AsSplitQuery()
                .ToListAsync();

            var timeline = new List<CustomerTimelineResponse>();

            if (customer.SignUpAt.HasValue)
                timeline.Add(CreateEvent("SignUp", customer.SignUpAt.Value, "Đăng ký tài khoản"));

            foreach (var booking in bookings)
                AddBookingEvents(timeline, booking);

            // OrderBy giữ nguyên thứ tự thêm vào nếu trùng thời gian
            return new CustomerDetailResponse
            {
                Customer = customer,
                Timeline = timeline.OrderBy(x => x.Time).ToList()
            };
        }

        private static void AddBookingEvents(List<CustomerTimelineResponse> timeline, Booking booking)
        {
            var slot = booking.SlotStartAt.ToOffset(TimeHelper.Offset);

            var booked = CreateEvent("Booking", booking.CreatedAt, "Đặt lịch hẹn");
            booked.ServiceName = booking.Service.Name;
            booked.Description = $"Hẹn lúc {slot:HH:mm dd/MM/yyyy}";
            timeline.Add(booked);

            var ticket = booking.Ticket;
            if (ticket is null)
                return;

            var issued = CreateEvent("TicketIssued", ticket.IssuedAt, "Bốc số");
            issued.TicketNumber = ticket.Number;
            issued.ServiceName = ticket.Service.Name;
            timeline.Add(issued);

            foreach (var handling in ticket.TicketHandlings.OrderBy(x => x.Id))
            {
                void Add(string type, DateTimeOffset? time, string title, string? description = null)
                {
                    if (time is null)
                        return;

                    var item = CreateEvent(type, time.Value, title);
                    item.Description = description;
                    item.TicketNumber = ticket.Number;
                    item.ServiceName = ticket.Service.Name;
                    item.CounterName = handling.Counter.Name;
                    item.StaffName = handling.CounterSession?.Account.FullName;
                    timeline.Add(item);
                }

                Add("Called", handling.CalledAt, "Gọi số", $"Số lần gọi: {handling.CallCount}");
                Add("Serving", handling.StartedAt, "Bắt đầu xử lý");

                switch (handling.Status)
                {
                    case HandlingStatus.Completed:
                        Add("Completed", handling.EndedAt, "Hoàn thành xử lý");
                        break;
                    case HandlingStatus.Transferred:
                        Add("Transferred", handling.EndedAt, "Chuyển quầy");
                        break;
                    case HandlingStatus.Skipped:
                        Add("Skipped", handling.EndedAt, "Bỏ qua số");
                        break;
                }
            }

            if (ticket.Status == TicketStatus.Cancelled)
            {
                var cancelled = CreateEvent("Cancelled", ticket.CompletedAt ?? ticket.IssuedAt, "Hủy phiếu");
                cancelled.TicketNumber = ticket.Number;
                cancelled.ServiceName = ticket.Service.Name;
                cancelled.Description = ticket.ReasonCancelled;
                timeline.Add(cancelled);
            }
        }

        private static CustomerTimelineResponse CreateEvent(string type, DateTimeOffset time, string title)
            => new()
            {
                Type = type,
                Time = time.ToOffset(TimeHelper.Offset),
                Title = title
            };

        public async Task RegisterAsync(RegisterCustomerRequest request)
        {
            var email = request.Email.Trim().ToLower();
            var cccd = string.IsNullOrWhiteSpace(request.CCCD) ? null : request.CCCD.Trim();
            var unitCode = string.IsNullOrWhiteSpace(request.UnitCode) ? null : request.UnitCode.Trim();

            if (await _context.Customers.AnyAsync(x => x.Email != null && x.Email.ToLower() == email))
                throw new ConflictException("Email đã được đăng ký");

            if (cccd != null && await _context.Customers.AnyAsync(x => x.CCCD == cccd))
                throw new ConflictException("CCCD đã được đăng ký");

            if (unitCode != null && !await _context.Units.AnyAsync(x => x.Code == unitCode))
                throw new NotFoundException("Không tìm thấy đơn vị");

            // Chưa lưu DB, chỉ giữ thông tin đã hash mật khẩu trong cache
            var customer = new Customer
            {
                Name = request.Name.Trim(),
                Email = email,
                CCCD = cccd,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                UnitCode = unitCode
            };
            customer.PasswordHash = _passwordHasher.HashPassword(customer, request.Password);

            string code;
            lock (Sync)
            {
                var pending = _cache.Get<PendingRegistration>(CacheKey(email))
                    ?? new PendingRegistration { WindowStartedAt = DateTimeOffset.UtcNow };

                code = IssueCode(email, pending);
                pending.Customer = customer;   // đăng ký lại thì lấy thông tin mới nhất
            }

            await SendOtpMailAsync(email, code);
        }

        public async Task ResendAsync(ResendOtpRequest request)
        {
            var email = request.Email.Trim().ToLower();

            string code;
            lock (Sync)
            {
                var pending = _cache.Get<PendingRegistration>(CacheKey(email))
                    ?? throw new NotFoundException("Không tìm thấy đăng ký chờ xác thực, vui lòng đăng ký lại");

                code = IssueCode(email, pending);
            }

            await SendOtpMailAsync(email, code);
        }

        public async Task VerifyAsync(VerifyOtpRequest request)
        {
            var key = CacheKey(request.Email.Trim().ToLower());

            Customer customer;
            lock (Sync)
            {
                var pending = _cache.Get<PendingRegistration>(key)
                    ?? throw new BadRequestException(InvalidCode);

                if (pending.ExpiresAt <= DateTimeOffset.UtcNow || pending.FailedAttempts >= MaxFailedAttempts)
                    throw new BadRequestException("Mã đã hết hạn hoặc nhập sai quá số lần, vui lòng gửi lại mã");

                if (pending.Code != request.Code)
                {
                    pending.FailedAttempts++;
                    throw new BadRequestException(InvalidCode);
                }

                customer = pending.Customer;
                _cache.Remove(key);   // mã chỉ dùng được 1 lần
            }

            customer.Status = CustomerStatus.Active;
            customer.SignUpAt = DateTimeOffset.UtcNow;
            _context.Customers.Add(customer);

            // Email / CCCD bị người khác đăng ký trong lúc chờ thì unique index sẽ chặn
            await _context.SaveChangesSafeAsync();
        }

        private static string CacheKey(string email) => $"register-otp:{email}";

        // Kiểm tra giới hạn, tạo mã mới (mã cũ mất hiệu lực). Chỉ gọi bên trong lock
        private string IssueCode(string email, PendingRegistration pending)
        {
            var now = DateTimeOffset.UtcNow;

            if (pending.SendCount > 0)
            {
                var wait = CooldownSeconds - (int)(now - pending.LastSentAt).TotalSeconds;
                if (wait > 0)
                    throw new TooManyRequestsException($"Vui lòng thử lại sau {wait} giây");

                if (pending.SendCount >= MaxSendPerDay)
                    throw new TooManyRequestsException("Bạn đã hết lượt gửi mã, vui lòng thử lại sau");
            }

            pending.Code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            pending.ExpiresAt = now.AddMinutes(ExpireMinutes);
            pending.LastSentAt = now;
            pending.SendCount++;
            pending.FailedAttempts = 0;

            // Giữ 24 giờ kể từ lần gửi đầu để đếm số lần gửi
            _cache.Set(CacheKey(email), pending, pending.WindowStartedAt.AddHours(24));

            return pending.Code;
        }

        private Task SendOtpMailAsync(string email, string code)
            => SendMailAsync(
                email,
                "Mã xác thực đăng ký tài khoản",
                $"<p>Mã xác thực của bạn là <b>{code}</b>.</p><p>Mã có hiệu lực trong {ExpireMinutes} phút.</p>");

        private async Task SendMailAsync(string email, string subject, string content)
        {
            var smtp = _configuration.GetSection("EmailConfig");

            // Helper gửi mail chạy đồng bộ và trả chuỗi lỗi thay vì ném exception
            var result = await Task.Run(() => new SendMailHepler().SendEMailWithMailKit(
                new List<string> { email },
                subject,
                smtp["SmtpServer"]!,
                smtp["Sender"]!,
                content,
                smtp["Password"]!,
                header: "",
                footer: "",
                portNum: smtp.GetValue<int>("Port"),
                title: "",
                greeting: ""));

            if (result != "Mails send successfully to all clients")
            {
                _logger.LogError("Gửi mail thất bại: {Error}", result);
                throw new ServiceUnavailableException("Không gửi được email, vui lòng thử lại sau");
            }
        }

        // ================= Đăng nhập, quên mật khẩu =================

        public async Task<LoginCustomerResponse> LoginAsync(LoginCustomerRequest request)
        {
            var customer = await FindByEmailAsync(request.Email)
                ?? throw new UnauthorizedException("Email hoặc mật khẩu không đúng");

            var verify = _passwordHasher.VerifyHashedPassword(customer, customer.PasswordHash, request.Password);

            if (verify == PasswordVerificationResult.Failed)
                throw new UnauthorizedException("Email hoặc mật khẩu không đúng");

            if (customer.Status != CustomerStatus.Active)
                throw new ForbiddenException("Tài khoản đã ngừng hoạt động");

            if (verify == PasswordVerificationResult.SuccessRehashNeeded)
            {
                customer.PasswordHash = _passwordHasher.HashPassword(customer, request.Password);
                await _context.SaveChangesSafeAsync();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, customer.Id.ToString()),
                new(ClaimTypes.Name, customer.Email!),
                new("userType", "customer")
            };

            if (!string.IsNullOrWhiteSpace(customer.UnitCode))
                claims.Add(new Claim("unitCode", customer.UnitCode));

            return new LoginCustomerResponse
            {
                AccessToken = JwtHelper.CreateToken(
                    _jwtSettings.Key, _jwtSettings.Issuer, _jwtSettings.Audience, claims,
                    DateTimeOffset.UtcNow.AddMinutes(_jwtSettings.ExpireMinutes))
            };
        }

        // Email không tồn tại vẫn trả thành công để không lộ email nào đã đăng ký
        public async Task ForgotPasswordAsync(ForgotPasswordCustomerRequest request)
        {
            var key = $"forgot-password:{request.Email.Trim().ToLower()}";

            lock (Sync)
            {
                if (_cache.TryGetValue(key, out _))
                    throw new TooManyRequestsException($"Vui lòng thử lại sau {CooldownSeconds} giây");

                _cache.Set(key, true, TimeSpan.FromSeconds(CooldownSeconds));
            }

            var customer = await FindByEmailAsync(request.Email);
            if (customer == null)
                return;

            var token = JwtHelper.CreateResetToken(
                _jwtSettings, ResetAudience, customer.Id, customer.PasswordHash);

            var link = $"{_jwtSettings.CustomerResetPasswordUrl}?token={Uri.EscapeDataString(token)}";

            try
            {
                await SendMailAsync(
                    customer.Email!,
                    "Đặt lại mật khẩu",
                    $"<p>Nhấn <a href=\"{link}\">vào đây</a> để đặt lại mật khẩu.</p>"
                        + $"<p>Link có hiệu lực trong {_jwtSettings.ResetTokenMinutes} phút.</p>");
            }
            catch (ServiceUnavailableException)
            {
                // Đã ghi log trong SendMailAsync, không báo ra ngoài
            }
        }

        public async Task ResetPasswordAsync(ResetPasswordCustomerRequest request)
        {
            const string invalidLink = "Link đổi mật khẩu không hợp lệ hoặc đã hết hạn";

            var principal = JwtHelper.ValidateToken(
                request.Token, _jwtSettings.Key, _jwtSettings.Issuer, ResetAudience);

            if (!int.TryParse(principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
                throw new BadRequestException(invalidLink);

            var customer = await _context.Customers.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new BadRequestException(invalidLink);

            // Đổi mật khẩu rồi thì fingerprint không còn khớp nên link chỉ dùng 1 lần
            if (principal!.FindFirstValue("fp") != JwtHelper.GetFingerprint(customer.PasswordHash))
                throw new BadRequestException(invalidLink);

            customer.PasswordHash = _passwordHasher.HashPassword(customer, request.NewPassword);

            await _context.SaveChangesSafeAsync();
        }

        private string ResetAudience => _jwtSettings.Audience + ".customer.reset";

        private async Task<Customer?> FindByEmailAsync(string rawEmail)
        {
            var email = rawEmail.Trim().ToLower();

            return await _context.Customers
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == email);
        }

        private class PendingRegistration
        {
            public Customer Customer { get; set; } = default!;
            public string Code { get; set; } = default!;
            public DateTimeOffset ExpiresAt { get; set; }
            public DateTimeOffset LastSentAt { get; set; }
            public DateTimeOffset WindowStartedAt { get; set; }
            public int SendCount { get; set; }
            public int FailedAttempts { get; set; }
        }
    }
}