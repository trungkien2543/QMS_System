using AutoMapper;
using AutoMapper.QueryableExtensions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Feedback;
using QMS_System.ViewModels.TicketFeedback;

namespace QMS_System.Services
{
    public class TicketFeedbackSvc : ITicketFeedbackSvc
    {
        private readonly MyDBContext _context;
        private readonly IMapper _mapper;
        // Giá trị hiển thị khi khách không đánh giá một tiêu chí (chỉnh cho khớp CMS)
        private const string EmptyValue = "-";

        public TicketFeedbackSvc(MyDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // ========================== PUBLIC METHODS ==========================

        public async Task<PagedResponse<TicketFeedbackResponse>> GetListAsync(
            string unitCode, PagingRequest paging, TicketFeedbackFilter filter)
        {
            var query = ApplyFilter(
                _context.TicketFeedbacks
                    .AsNoTracking()
                    .Where(x => x.UnitCode == unitCode),
                filter);

            var totalItems = await query.CountAsync();

            // Mới nhất trước
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<TicketFeedbackResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            foreach (var item in items)
                item.Content = BuildContent(item.Answers);

            return new PagedResponse<TicketFeedbackResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<TicketFeedbackResponse> GetByIdAsync(string unitCode, long id)
        {
            var result = await _context.TicketFeedbacks
                .AsNoTracking()
                .Where(x => x.UnitCode == unitCode && x.Id == id)
                .ProjectTo<TicketFeedbackResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy đánh giá");

            result.Content = BuildContent(result.Answers);
            return result;
        }

        public async Task<TicketFeedbackResponse> CreateAsync(string unitCode, TicketFeedbackCreateRequest request)
        {
            var serviceDate = ResolveServiceDate(request.ServiceDate);

            var info = await FindTicketInfoAsync(unitCode, request.TicketNumber.Trim(), serviceDate)
                ?? throw new NotFoundException("Không tìm thấy STT");

            var counterCode = await ResolveCounterCodeAsync(unitCode, request.CounterCode, info);

            var template = await GetActiveTemplateAsync(unitCode);

            var answers = BuildAnswers(template, request.Answers);

            // Đánh giá lại cùng STT cùng ngày thì ghi đè đánh giá cũ
            var feedback = await _context.TicketFeedbacks
                .Include(x => x.Answers)
                .FirstOrDefaultAsync(x => x.UnitCode == unitCode
                                          && x.TicketNumber == info.Number
                                          && x.ServiceDate == serviceDate);

            if (feedback is null)
            {
                feedback = new TicketFeedback
                {
                    UnitCode = unitCode,
                    TicketNumber = info.Number,
                    ServiceDate = serviceDate
                };
                _context.TicketFeedbacks.Add(feedback);
            }
            else
            {
                feedback.Answers.Clear();
            }

            feedback.CounterCode = counterCode;
            feedback.TicketHandlingId = info.HandlingId;
            feedback.TemplateCode = template.Code;
            feedback.TemplateName = template.Name;
            feedback.CustomerPhone = Normalize(request.CustomerPhone);
            feedback.CustomerName = Normalize(request.CustomerName);
            feedback.OtherComment = Normalize(request.OtherComment);

            // Thời gian đánh giá là lúc hoàn thành đánh giá
            feedback.CreatedAt = DateTimeOffset.UtcNow;

            foreach (var answer in answers)
                feedback.Answers.Add(answer);

            await _context.SaveChangesSafeAsync();

            return await GetByIdAsync(unitCode, feedback.Id);
        }

        public async Task<TicketFeedbackResponse> UpdateAsync(
            string unitCode, long id, TicketFeedbackUpdateRequest request)
        {
            var feedback = await _context.TicketFeedbacks
                .Include(x => x.Answers)
                .FirstOrDefaultAsync(x => x.UnitCode == unitCode && x.Id == id)
                ?? throw new NotFoundException("Không tìm thấy đánh giá");

            var template = await LoadTemplateAsync(unitCode, feedback.TemplateCode)
                ?? throw new ConflictException("Mẫu đánh giá đã bị xóa nên không thể sửa đánh giá");

            var answers = BuildAnswers(template, request.Answers);

            feedback.Answers.Clear();
            foreach (var answer in answers)
                feedback.Answers.Add(answer);

            feedback.TemplateName = template.Name;
            feedback.CustomerPhone = Normalize(request.CustomerPhone);
            feedback.CustomerName = Normalize(request.CustomerName);
            feedback.OtherComment = Normalize(request.OtherComment);

            await _context.SaveChangesSafeAsync();

            return await GetByIdAsync(unitCode, id);
        }

        public async Task DeleteAsync(string unitCode, long id)
        {
            var feedback = await _context.TicketFeedbacks
                .FirstOrDefaultAsync(x => x.UnitCode == unitCode && x.Id == id)
                ?? throw new NotFoundException("Không tìm thấy đánh giá");

            _context.TicketFeedbacks.Remove(feedback);
            await _context.SaveChangesSafeAsync();
        }

        public async Task<TicketFeedbackLookupResponse> LookupAsync(string unitCode, TicketFeedbackLookupRequest request)
        {
            var serviceDate = ResolveServiceDate(request.ServiceDate);

            var info = await FindTicketInfoAsync(unitCode, request.TicketNumber.Trim(), serviceDate)
                ?? throw new NotFoundException("Không tìm thấy STT");

            var hasHandler = info.HandlerName != null;
            string? avatarUrl = null;

            if (hasHandler && info.HandlingId.HasValue)
            {
                var avatar = await _context.TicketHandlings
                    .AsNoTracking()
                    .Where(h => h.Id == info.HandlingId.Value)
                    .Select(h => h.CounterSession!.Account.Avatar)
                    .FirstOrDefaultAsync();

                if (avatar != null)
                    avatarUrl = $"data:image/jpeg;base64,{Convert.ToBase64String(avatar)}";
            }

            return new TicketFeedbackLookupResponse
            {
                TicketNumber = info.Number,
                ServiceDate = serviceDate,
                CounterCode = info.CounterCode,
                CounterName = info.CounterName,
                HasHandler = hasHandler,
                HandlerName = info.HandlerName,
                HandlerAvatarUrl = avatarUrl
            };
        }

        // ============================ EXPORT ================================

        public async Task<byte[]> ExportAsync(string unitCode, TicketFeedbackFilter filter)
        {
            var query = ApplyFilter(
                _context.TicketFeedbacks.AsNoTracking().Where(x => x.UnitCode == unitCode),
                filter);

            // Mới nhất trước
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .ProjectTo<TicketFeedbackResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            // Nội dung tách thành các cột tiêu chí: mỗi câu hỏi (theo nội dung) là một cột, giữ thứ tự câu trong mẫu
            var criteria = items
                .SelectMany(x => x.Answers)
                .GroupBy(a => a.QuestionContent)
                .Select(g => new { Content = g.Key, Order = g.Min(a => a.Order) })
                .OrderBy(x => x.Order)
                .ThenBy(x => x.Content)
                .Select(x => x.Content)
                .ToList();

            var headStart = new[] { "STT", "Ngày sử dụng dịch vụ", "Mã quầy", "Quầy dịch vụ", "Mẫu đánh giá", "Thời gian đánh giá" };
            var headEnd = new[] { "Họ và tên", "Số điện thoại", "Ý kiến khác" };
            var headers = headStart.Concat(criteria).Concat(headEnd).ToList();

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Đánh giá");

            for (var c = 0; c < headers.Count; c++)
                sheet.Cell(1, c + 1).SetValue(headers[c]);

            var headerRange = sheet.Range(1, 1, 1, headers.Count);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            var row = 2;
            foreach (var item in items)
            {
                var col = 1;

                sheet.Cell(row, col++).SetValue(item.TicketNumber);
                sheet.Cell(row, col++).SetValue(item.ServiceDate.ToOffset(TimeHelper.Offset).ToString("dd/MM/yyyy"));
                sheet.Cell(row, col++).SetValue(item.CounterCode);
                sheet.Cell(row, col++).SetValue(item.CounterName);
                sheet.Cell(row, col++).SetValue(item.TemplateName);
                sheet.Cell(row, col++).SetValue(item.CreatedAt.ToOffset(TimeHelper.Offset).ToString("dd/MM/yyyy HH:mm:ss"));

                foreach (var content in criteria)
                {
                    var answer = item.Answers.FirstOrDefault(a => a.QuestionContent == content);
                    sheet.Cell(row, col++).SetValue(answer is null ? EmptyValue : FormatValue(answer));
                }

                sheet.Cell(row, col++).SetValue(item.CustomerName ?? string.Empty);
                sheet.Cell(row, col++).SetValue(item.CustomerPhone ?? string.Empty);
                sheet.Cell(row, col++).SetValue(item.OtherComment ?? string.Empty);

                row++;
            }

            // Các cột tiêu chí căn giữa
            if (criteria.Count > 0 && row > 2)
            {
                var firstCriteriaCol = headStart.Length + 1;
                sheet.Range(2, firstCriteriaCol, row - 1, firstCriteriaCol + criteria.Count - 1)
                    .Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // ============================ HELPERS ===============================

        private static IQueryable<TicketFeedback> ApplyFilter(IQueryable<TicketFeedback> query, TicketFeedbackFilter filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();
                query = query.Where(x =>
                    x.TicketNumber.ToLower().Contains(keyword)
                    || x.CounterCode.ToLower().Contains(keyword)
                    || x.Counter.Name.ToLower().Contains(keyword));
            }

            if (!string.IsNullOrWhiteSpace(filter.CounterCode))
            {
                var counterCode = filter.CounterCode.Trim();
                query = query.Where(x => x.CounterCode == counterCode);
            }

            if (filter.From.HasValue)
            {
                var from = filter.From.Value.ToUtc();
                query = query.Where(x => x.CreatedAt >= from);
            }

            if (filter.To.HasValue)
            {
                var to = filter.To.Value.ToUtc();
                query = query.Where(x => x.CreatedAt <= to);
            }

            return query;
        }

        private sealed class TicketInfo
        {
            public string Number { get; set; } = default!;
            public long? HandlingId { get; set; }
            public string? CounterCode { get; set; }
            public string? CounterName { get; set; }
            public string? HandlerName { get; set; }
        }

        // Ngày sử dụng dịch vụ -> 00:00 giờ Việt Nam đổi sang UTC; không gửi thì lấy hôm nay
        private static DateTimeOffset ResolveServiceDate(DateTimeOffset? value)
        {
            // Nếu không truyền ngày thì lấy 00:00 hôm nay
            if (value == null)
                return TimeHelper.TodayStartUtc();

            // Chuyển ngày được gửi về giờ Việt Nam
            var date = value.Value.ToOffset(TimeHelper.Offset);

            // Lấy 00:00 của ngày được gửi
            var serviceDate = new DateTimeOffset(date.Date, TimeHelper.Offset);

            // Không cho phép ngày tương lai
            if (serviceDate > TimeHelper.TodayStart())
                throw new BadRequestException("Ngày sử dụng dịch vụ không được ở tương lai");

            return serviceDate.ToUtc();
        }

        // Tìm STT được in trong ngày, bất kể trạng thái; kèm lượt phục vụ mới nhất nếu có
        private async Task<TicketInfo?> FindTicketInfoAsync(string unitCode, string number, DateTimeOffset dayStart)
        {
            var dayEnd = dayStart.AddDays(1);
            var key = number.ToUpper();

            var ticket = await _context.Tickets
                .AsNoTracking()
                .Where(t => t.Service.UnitCode == unitCode
                            && t.Number.ToUpper() == key
                            && t.IssuedAt >= dayStart
                            && t.IssuedAt < dayEnd)
                .OrderByDescending(t => t.IssuedAt)
                .Select(t => new { t.Id, t.Number })
                .FirstOrDefaultAsync();

            if (ticket is null)
                return null;

            var handling = await _context.TicketHandlings
                .AsNoTracking()
                .Where(h => h.TicketId == ticket.Id)
                .OrderByDescending(h => h.Id)
                .Select(h => new
                {
                    h.Id,
                    h.CounterCode,
                    CounterName = h.Counter.Name,
                    HandlerName = h.CounterSession != null ? h.CounterSession.Account.FullName : null
                })
                .FirstOrDefaultAsync();

            return new TicketInfo
            {
                Number = ticket.Number,
                HandlingId = handling?.Id,
                CounterCode = handling?.CounterCode,
                CounterName = handling?.CounterName,
                HandlerName = handling?.HandlerName
            };
        }

        // Khách chọn quầy thì dùng quầy đó, không thì lấy quầy xử lý STT
        private async Task<string> ResolveCounterCodeAsync(string unitCode, string? requested, TicketInfo info)
        {
            var code = Normalize(requested);

            if (code is null)
                return info.CounterCode ?? throw new BadRequestException("Vui lòng chọn quầy dịch vụ");

            var counterCode = await _context.Counters
                .AsNoTracking()
                .Where(c => c.UnitCode == unitCode && c.Code == code)
                .Select(c => c.Code)
                .FirstOrDefaultAsync();

            return counterCode ?? throw new NotFoundException("Không tìm thấy quầy dịch vụ");
        }

        private async Task<FeedbackTemplate> GetActiveTemplateAsync(string unitCode)
        {
            var templateCode = await _context.FeedbackSettings
                .AsNoTracking()
                .Where(x => x.UnitCode == unitCode)
                .Select(x => x.TemplateCode)
                .FirstOrDefaultAsync();

            if (templateCode is null)
                throw new BadRequestException("Đơn vị chưa cài đặt mẫu đánh giá");

            return await LoadTemplateAsync(unitCode, templateCode)
                ?? throw new NotFoundException("Không tìm thấy mẫu đánh giá");
        }

        private Task<FeedbackTemplate?> LoadTemplateAsync(string unitCode, string templateCode)
        {
            return _context.FeedbackTemplates
                .AsNoTracking()
                .Include(x => x.Questions)
                    .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(x => x.UnitCode == unitCode && x.Code == templateCode);
        }

        // Kiểm tra câu trả lời theo mẫu và tạo bản chụp câu hỏi + câu trả lời
        private static List<FeedbackAnswer> BuildAnswers(FeedbackTemplate template, List<FeedbackAnswerRequest> requests)
        {
            var questions = template.Questions.OrderBy(q => q.Order).ToList();

            if (requests.GroupBy(x => x.QuestionId).Any(g => g.Count() > 1))
                throw new BadRequestException("Mỗi câu hỏi chỉ được trả lời một lần");

            if (requests.Any(a => questions.All(q => q.Id != a.QuestionId)))
                throw new BadRequestException("Mẫu đánh giá đã thay đổi, vui lòng tải lại");

            var result = new List<FeedbackAnswer>();

            foreach (var question in questions)
            {
                var request = requests.FirstOrDefault(x => x.QuestionId == question.Id);

                var answer = new FeedbackAnswer
                {
                    Order = question.Order,
                    QuestionType = question.Type,
                    QuestionContent = question.Content
                };

                var answered = false;

                switch (question.Type)
                {
                    case FeedbackQuestionType.MultipleChoice:
                        if (request?.SelectedOptionId is { } optionId)
                        {
                            var option = question.Options.FirstOrDefault(o => o.Id == optionId)
                                ?? throw new BadRequestException($"Câu {question.Order}: lựa chọn không hợp lệ");

                            answer.SelectedOption = option.Content;
                            answered = true;
                        }
                        break;

                    case FeedbackQuestionType.TextInput:
                        var text = Normalize(request?.TextValue);
                        if (text is not null)
                        {
                            if (question.MaxLength is { } maxLength && text.Length > maxLength)
                                throw new BadRequestException($"Câu {question.Order}: tối đa {maxLength} ký tự");

                            answer.TextValue = text;
                            answered = true;
                        }
                        break;

                    case FeedbackQuestionType.StarRating:
                        if (request?.StarValue is { } star)
                        {
                            var maxStars = question.MaxStars ?? 5;
                            if (star < 1 || star > maxStars)
                                throw new BadRequestException($"Câu {question.Order}: số sao từ 1 đến {maxStars}");

                            answer.StarValue = (byte)star;
                            answer.MaxStars = (byte)maxStars;
                            answered = true;
                        }
                        break;
                }

                if (!answered)
                {
                    if (question.IsRequired)
                        throw new BadRequestException($"Câu {question.Order}: bắt buộc phải trả lời");

                    continue;
                }

                result.Add(answer);
            }

            if (result.Count == 0)
                throw new BadRequestException("Vui lòng trả lời ít nhất 1 câu hỏi");

            return result;
        }

        // "Thời gian xử lý: Tệ / Thái độ nhân viên: Bình thường / Mức độ hài lòng: 4/5 sao"
        private static string BuildContent(IEnumerable<FeedbackAnswerResponse> answers)
        {
            return string.Join(" / ", answers
                .OrderBy(a => a.Order)
                .Select(a => $"{a.QuestionContent}: {FormatValue(a)}"));
        }

        private static string FormatValue(FeedbackAnswerResponse answer)
        {
            return answer.QuestionType switch
            {
                FeedbackQuestionType.MultipleChoice => answer.SelectedOption ?? string.Empty,
                FeedbackQuestionType.TextInput => answer.TextValue ?? string.Empty,
                FeedbackQuestionType.StarRating => $"{answer.StarValue}/{answer.MaxStars} sao",
                _ => string.Empty
            };
        }

        private static string? Normalize(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

       
    }
}
