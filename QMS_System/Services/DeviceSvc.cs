using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Device;
using System.Linq;
using System.Net;

namespace QMS_System.Services
{
    public class DeviceSvc : IDeviceSvc
    {
        // Quá ngần này giây không có heartbeat thì coi là Offline
        private const int OfflineAfterSeconds = 60;

        private readonly MyDBContext _context;
        private readonly IMapper _mapper;

        public DeviceSvc(MyDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<PagedResponse<DeviceResponse>> GetListAsync(string unitCode, DeviceFilterRequest request)
        {
            var cutoff = GetCutoff();

            var query = _context.Devices
                .AsNoTracking()
                .Where(x => x.UnitCode == unitCode);

            if (!string.IsNullOrWhiteSpace(request.Keyword))
            {
                var keyword = request.Keyword.Trim().ToLower();

                query = query.Where(x =>
                    x.Code.ToLower().Contains(keyword)
                    || x.Name.ToLower().Contains(keyword)
                    || (x.IpAddress != null && x.IpAddress.ToLower().Contains(keyword))
                    || x.Services.Any(s => s.Code.ToLower().Contains(keyword) || s.Name.ToLower().Contains(keyword))
                    || x.Counters.Any(c => c.Code.ToLower().Contains(keyword) || c.Name.ToLower().Contains(keyword)));
            }

            if (request.Status.HasValue)
                query = query.Where(x => x.Status == request.Status.Value);

            if (request.ConnectionStatus.HasValue)
            {
                query = request.ConnectionStatus == DeviceConnectionStatus.Online
                    ? query.Where(x => x.LastHeartbeatAt != null && x.LastHeartbeatAt >= cutoff)
                    : query.Where(x => x.LastHeartbeatAt == null || x.LastHeartbeatAt < cutoff);
            }

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Code)
                .Skip(request.Skip)
                .Take(request.PageSize)
                .ProjectTo<DeviceResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            items.ForEach(x => SetConnectionStatus(x, cutoff));

            return new PagedResponse<DeviceResponse>
            {
                Items = items,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<DeviceResponse> GetByCodeAsync(string unitCode, string code)
        {
            var device = await _context.Devices
                .AsNoTracking()
                .Where(x => x.Code == code && x.UnitCode == unitCode)
                .ProjectTo<DeviceResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy thiết bị");

            SetConnectionStatus(device, GetCutoff());
            return device;
        }

        public async Task<DeviceResponse> CreateAsync(string unitCode, CreateDeviceRequest request)
        {
            var code = request.Code.Trim();

            if (await _context.Devices.AnyAsync(x => x.Code == code))
                throw new ConflictException("Mã thiết bị đã tồn tại");

            var ip = NormalizeIp(request.IpAddress);
            var showQueue = ResolveShowQueue(request.Type, request.ShowQueue);

            ValidateAssignmentByType(request.Type, request.ServiceCodes, request.CounterCodes);

            var (services, counters) = await ResolveRelationsAsync(
                unitCode, request.ServiceCodes, request.CounterCodes);

            var device = new Device
            {
                Code = code,
                UnitCode = unitCode,
                Name = request.Name.Trim(),
                Type = request.Type,
                Status = request.Status,
                IpAddress = ip,
                Volume = request.Volume,
                ShowQueue = showQueue,
                CreatedAt = DateTimeOffset.UtcNow,
                Services = services,
                Counters = counters
            };

            _context.Devices.Add(device);
            await _context.SaveChangesSafeAsync();

            var response = _mapper.Map<DeviceResponse>(device);
            SetConnectionStatus(response, GetCutoff());
            return response;
        }
        public async Task<DeviceResponse> UpdateAsync(string unitCode, string code, UpdateDeviceRequest request)
        {
            var device = await _context.Devices
                .Include(x => x.Services)
                .Include(x => x.Counters)
                .FirstOrDefaultAsync(x => x.Code == code && x.UnitCode == unitCode)
                ?? throw new NotFoundException("Không tìm thấy thiết bị");

            // Giá trị sau khi cập nhật: trường nào không gửi thì lấy giá trị hiện tại
            var type = request.Type ?? device.Type;

            if (request.Name != null && string.IsNullOrWhiteSpace(request.Name))
                throw new BadRequestException("Tên thiết bị không được để trống");

            // ShowQueue: màn hình không gửi thì giữ nguyên (mặc định true nếu trước đó null)
            var showQueue = ResolveShowQueueOnUpdate(type, request.ShowQueue, device.ShowQueue);

            // Chỉ kiểm tra & gán lại quầy/dịch vụ khi có thay đổi liên quan
            var relationsChanged = request.Type.HasValue && request.Type != device.Type
                || request.ServiceCodes != null
                || request.CounterCodes != null;

            if (relationsChanged)
            {
                var serviceCodes = request.ServiceCodes ?? device.Services.Select(x => x.Code).ToList();
                var counterCodes = request.CounterCodes ?? device.Counters.Select(x => x.Code).ToList();

                ValidateAssignmentByType(type, serviceCodes, counterCodes);

                var (services, counters) = await ResolveRelationsAsync(unitCode, serviceCodes, counterCodes);

                device.Services.Clear();
                foreach (var s in services) device.Services.Add(s);

                device.Counters.Clear();
                foreach (var c in counters) device.Counters.Add(c);
            }

            var statusChanged = request.Status.HasValue && request.Status != device.Status;

            // Map
            if (request.Name != null) device.Name = request.Name.Trim();
            if (request.IpAddress != null) device.IpAddress = NormalizeIp(request.IpAddress);
            if (request.Volume.HasValue) device.Volume = request.Volume.Value;
            if (request.Status.HasValue) device.Status = request.Status.Value;

            device.Type = type;
            device.ShowQueue = showQueue;

            // Đổi trạng thái thì buộc thiết bị đang đăng nhập phải đăng xuất
            if (statusChanged)
                LogoutDevice(device);

            await _context.SaveChangesSafeAsync();

            var response = _mapper.Map<DeviceResponse>(device);
            SetConnectionStatus(response, GetCutoff());
            return response;
        }

        public async Task DeleteAsync(string unitCode, string code)
        {
            var device = await _context.Devices
                .FirstOrDefaultAsync(x => x.Code == code && x.UnitCode == unitCode)
                ?? throw new NotFoundException("Không tìm thấy thiết bị");

            // Các dòng trong bảng DeviceCounter, DeviceService được xóa theo thiết bị
            _context.Devices.Remove(device);
            await _context.SaveChangesSafeAsync();


        }

        public async Task<int> UpdateVolumeAsync(string unitCode, UpdateDeviceVolumeRequest request)
        {
            var codes = Distinct(request.Codes);

            if (codes.Count == 0)
                throw new BadRequestException("Phải chọn ít nhất 1 thiết bị");

            var devices = await _context.Devices
                .Where(x => x.UnitCode == unitCode && codes.Contains(x.Code))
                .ToListAsync();

            var missing = codes.Except(devices.Select(x => x.Code)).ToList();
            if (missing.Count > 0)
                throw new NotFoundException($"Không tìm thấy thiết bị: {string.Join(", ", missing)}");

            foreach (var device in devices)
                device.Volume = request.Volume;

            await _context.SaveChangesSafeAsync();

            return devices.Count;
        }


        // ---------- private ----------

        private static void LogoutDevice(Device device)
        {
            device.LastHeartbeatAt = null;
        }

        // Lấy ra thời gian giới hạn được cho là còn kết nối
        private static DateTimeOffset GetCutoff() =>
            DateTimeOffset.UtcNow.AddSeconds(-OfflineAfterSeconds);

        // Set trạng thái kết nối dựa trên thời gian lần cuối thiết bị kết nối với server
        private static void SetConnectionStatus(DeviceResponse item, DateTimeOffset cutoff)
        {
            item.ConnectionStatus = item.LastHeartbeatAt != null && item.LastHeartbeatAt >= cutoff
                ? DeviceConnectionStatus.Online
                : DeviceConnectionStatus.Offline;
        }

        // Lọc các mã trùng trong danh sách code ng dùng gửi
        private static List<string> Distinct(List<string> codes) =>
            codes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();

        // Kiểm tra định dạng IP
        private static string? NormalizeIp(string? ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return null;

            if (!IPAddress.TryParse(ip.Trim(), out var parsed))
                throw new BadRequestException("Địa chỉ IP không hợp lệ");

            return parsed.ToString();
        }

        // Hàm kiểm tra logic nghiệp vụ cho công tắc hiển thị hàng đợi
        private static bool? ResolveShowQueue(DeviceType type, bool? showQueue)
        {
            var isScreen = type == DeviceType.CenterScreen || type == DeviceType.CounterScreen;

            if (isScreen) return showQueue ?? true;

            if (showQueue.HasValue)
                throw new BadRequestException("Chỉ màn hình trung tâm và màn hình quầy mới có tùy chọn hiển thị hàng đợi");

            return null;
        }

        // Hàm kiểm tra logic nghiệp vụ theo từng loại thiết bị
        private static void ValidateAssignmentByType(
            DeviceType type, List<string> serviceCodes, List<string> counterCodes)
        {
            var serviceCount = Distinct(serviceCodes).Count;
            var counterCount = Distinct(counterCodes).Count;

            switch (type)
            {
                case DeviceType.CenterScreen:
                    if (serviceCount > 0)
                        throw new BadRequestException("Màn hình trung tâm không được gán dịch vụ");
                    if (counterCount < 1)
                        throw new BadRequestException("Màn hình trung tâm phải gán ít nhất 1 quầy");
                    break;

                case DeviceType.CounterScreen:
                    if (serviceCount > 0)
                        throw new BadRequestException("Màn hình quầy không được gán dịch vụ");
                    if (counterCount != 1)
                        throw new BadRequestException("Màn hình quầy chỉ được gán đúng 1 quầy");
                    break;

                case DeviceType.Kiosk:
                case DeviceType.FeedbackDevice:
                    if (counterCount > 0)
                        throw new BadRequestException("Loại thiết bị này không được gán quầy");
                    if (serviceCount < 1)
                        throw new BadRequestException("Loại thiết bị này phải gán ít nhất 1 dịch vụ");
                    break;

                default:
                    throw new BadRequestException("Loại thiết bị không hợp lệ");
            }
        }

        // Hàm kiểm tra danh sách quầy và dịch vụ mà ng dùng gửi có tồn tại và đúng unit không
        private async Task<(List<Service> Services, List<Counter> Counters)> ResolveRelationsAsync(
            string unitCode, List<string> serviceCodes, List<string> counterCodes)
        {
            var sCodes = Distinct(serviceCodes);
            var cCodes = Distinct(counterCodes);

            var services = await _context.Services.Where(x => sCodes.Contains(x.Code)).ToListAsync();
            var counters = await _context.Counters.Where(x => cCodes.Contains(x.Code)).ToListAsync();

            var missingServices = sCodes.Except(services.Select(x => x.Code)).ToList();
            if (missingServices.Count > 0)
                throw new NotFoundException($"Không tìm thấy dịch vụ: {string.Join(", ", missingServices)}");

            var missingCounters = cCodes.Except(counters.Select(x => x.Code)).ToList();
            if (missingCounters.Count > 0)
                throw new NotFoundException($"Không tìm thấy quầy: {string.Join(", ", missingCounters)}");

            if (services.Any(x => x.UnitCode != unitCode) || counters.Any(x => x.UnitCode != unitCode))
                throw new BadRequestException("Dịch vụ/quầy phải thuộc cùng đơn vị với thiết bị");

            return (services, counters);
        }

        // Kiểm tra việc hiển thị hàng đợi có đúng khi cập nhật không
        private static bool? ResolveShowQueueOnUpdate(DeviceType type, bool? requested, bool? current)
        {
            var isScreen = type == DeviceType.CenterScreen || type == DeviceType.CounterScreen;

            // Có gửi giá trị: kiểm tra như lúc tạo (không phải màn hình mà gửi thì báo lỗi)
            if (requested.HasValue)
                return ResolveShowQueue(type, requested);

            // Không gửi và không phải màn hình: không có tùy chọn này
            if (!isScreen)
                return null;

            // Không gửi và là màn hình: giữ giá trị cũ, chưa có thì mặc định bật
            return current ?? true;
        }
    }
}