using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.FeedbackTemplate;
using QMS_System.ViewModels;
using AutoMapper.QueryableExtensions;
using QMS_System.Helpers;

namespace QMS_System.Services
{
    public class FeedbackTemplateSvc : IFeedbackTemplateSvc
    {
        private const int MaxQuestions = 5;
        private const int MinOptions = 2;
        private const int MaxStarsLimit = 5;
        private const int MaxTextLengthLimit = 4000;

        private readonly MyDBContext _context;
        private readonly IMapper _mapper;

        public FeedbackTemplateSvc(MyDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<PagedResponse<FeedbackTemplateResponse>> GetListAsync(
            string unitCode, PagingRequest paging, FeedbackTemplateFilter filter)
        {
            var query = _context.FeedbackTemplates
                .AsNoTracking()
                .Where(x => x.UnitCode == unitCode);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();
                query = query.Where(x =>
                    x.Code.ToLower().Contains(keyword)
                    || x.Name.ToLower().Contains(keyword)
                    || x.Questions.Any(q => q.Content.ToLower().Contains(keyword)));
            }

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Code)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<FeedbackTemplateResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<FeedbackTemplateResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<FeedbackTemplateResponse> GetByCodeAsync(string unitCode, string code)
        {
            var result = await _context.FeedbackTemplates
                .AsNoTracking()
                .Where(x => x.UnitCode == unitCode && x.Code == code)
                .ProjectTo<FeedbackTemplateResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();

            return result ?? throw new NotFoundException("Không tìm thấy mẫu đánh giá");
        }

        public async Task<FeedbackTemplateResponse> CreateAsync(string unitCode, FeedbackTemplateCreateRequest request)
        {
            var code = request.Code.Trim();

            if (await _context.FeedbackTemplates.AnyAsync(x => x.Code == code))
                throw new ConflictException("Mã mẫu đánh giá đã tồn tại");

            var template = new FeedbackTemplate
            {
                Code = code,
                UnitCode = unitCode,
                Name = request.Name.Trim(),
                Questions = BuildQuestions(request.Questions)
            };

            _context.FeedbackTemplates.Add(template);
            await _context.SaveChangesSafeAsync();

            return await GetByCodeAsync(unitCode, code);
        }

        public async Task<FeedbackTemplateResponse> UpdateAsync(
            string unitCode, string code, FeedbackTemplateUpdateRequest request)
        {
            var template = await _context.FeedbackTemplates
                .Include(x => x.Questions)
                .FirstOrDefaultAsync(x => x.UnitCode == unitCode && x.Code == code)
                ?? throw new NotFoundException("Không tìm thấy mẫu đánh giá");

            var newQuestions = BuildQuestions(request.Questions);

            // Thay toàn bộ câu hỏi theo danh sách gửi lên (thứ tự trong danh sách = số thứ tự mới)
            template.Questions.Clear();
            foreach (var question in newQuestions)
                template.Questions.Add(question);

            template.Name = request.Name.Trim();
            template.UpdatedAt = DateTimeOffset.UtcNow;

            await _context.SaveChangesSafeAsync();

            return await GetByCodeAsync(unitCode, code);
        }

        public async Task DeleteAsync(string unitCode, string code)
        {
            var template = await _context.FeedbackTemplates
                .FirstOrDefaultAsync(x => x.UnitCode == unitCode && x.Code == code)
                ?? throw new NotFoundException("Không tìm thấy mẫu đánh giá");

            if (await _context.FeedbackSettings.AnyAsync(x => x.TemplateCode == code))
                throw new ConflictException("Mẫu đang được chọn ở thiết lập hiển thị, hãy chọn mẫu khác trước khi xóa");

            _context.FeedbackTemplates.Remove(template);
            await _context.SaveChangesSafeAsync();
        }

        private static List<FeedbackQuestion> BuildQuestions(List<FeedbackQuestionRequest> requests)
        {
            if (requests.Count == 0)
                throw new BadRequestException("Mẫu đánh giá phải có ít nhất 1 câu hỏi");

            if (requests.Count > MaxQuestions)
                throw new BadRequestException($"Mẫu đánh giá tối đa {MaxQuestions} câu hỏi");

            var result = new List<FeedbackQuestion>();

            for (var i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                var no = i + 1;

                var content = request.Content?.Trim();
                if (string.IsNullOrEmpty(content))
                    throw new BadRequestException($"Câu {no}: nội dung câu hỏi không được để trống");

                var question = new FeedbackQuestion
                {
                    Order = no,
                    Type = request.Type,
                    Content = content,
                    IsRequired = request.IsRequired
                };

                switch (request.Type)
                {
                    case FeedbackQuestionType.MultipleChoice:
                        var options = (request.Options ?? new List<string>())
                            .Select(x => x?.Trim() ?? string.Empty)
                            .ToList();

                        if (options.Count < MinOptions)
                            throw new BadRequestException($"Câu {no}: trắc nghiệm cần tối thiểu {MinOptions} lựa chọn");

                        if (options.Any(string.IsNullOrEmpty))
                            throw new BadRequestException($"Câu {no}: nội dung lựa chọn không được để trống");

                        if (options.Any(x => x.Length > 500))
                            throw new BadRequestException($"Câu {no}: nội dung lựa chọn tối đa 500 ký tự");

                        if (options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count)
                            throw new BadRequestException($"Câu {no}: các lựa chọn không được trùng nhau");

                        question.Options = options
                            .Select((text, idx) => new FeedbackQuestionOption { Order = idx + 1, Content = text })
                            .ToList();
                        break;

                    case FeedbackQuestionType.TextInput:
                        if (request.MaxLength is null or < 1 or > MaxTextLengthLimit)
                            throw new BadRequestException($"Câu {no}: giới hạn ký tự từ 1 đến {MaxTextLengthLimit}");

                        question.MaxLength = request.MaxLength;
                        break;

                    case FeedbackQuestionType.StarRating:
                        if (request.MaxStars is null or < 1 or > MaxStarsLimit)
                            throw new BadRequestException($"Câu {no}: số sao từ 1 đến {MaxStarsLimit}");

                        question.MaxStars = request.MaxStars;
                        break;

                    default:
                        throw new BadRequestException($"Câu {no}: loại câu hỏi không hợp lệ");
                }

                result.Add(question);
            }

            return result;
        }
    }
}
