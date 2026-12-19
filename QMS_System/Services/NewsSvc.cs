using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.News;
using QMS_System.ViewModels;
using AutoMapper.QueryableExtensions;

namespace QMS_System.Services
{
    public class NewsSvc : INewsSvc
    {
        private const int MaxAttachments = 5;
        private const int MaxFileBytes = 5 * 1024 * 1024;
        private const int MaxDeleteBatch = 100;

        private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp",
            [".pdf"] = "application/pdf",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

        private static readonly byte[] PdfSignature = { 0x25, 0x50, 0x44, 0x46 };
        private static readonly byte[] ZipSignature = { 0x50, 0x4B, 0x03, 0x04 };
        private static readonly byte[] OleSignature = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };

        private readonly MyDBContext _db;
        private readonly IMapper _mapper;

        public NewsSvc(MyDBContext db, IMapper mapper)
        {
            _db = db;
            _mapper = mapper;
        }

        public async Task<PagedResponse<NewsListItemResponse>> GetListAsync(
            string unitCode, PagingRequest paging, NewsFilter filter)
        {
            var query = _db.News.AsNoTracking().Where(n => n.UnitCode == unitCode);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();
                query = query.Where(n => n.Title.ToLower().Contains(keyword));
            }

            if (filter.Status.HasValue)
                query = query.Where(n => n.Status == filter.Status.Value);

            if (filter.PostedByAccountId.HasValue)
                query = query.Where(n => n.PostedByAccountId == filter.PostedByAccountId.Value);

            if (filter.From.HasValue)
            {
                var from = filter.From.Value.ToUniversalTime();
                query = query.Where(n => n.CreatedAt >= from);
            }

            if (filter.To.HasValue)
            {
                var to = filter.To.Value.ToUniversalTime();
                query = query.Where(n => n.CreatedAt <= to);
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<NewsListItemResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<NewsListItemResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = total
            };
        }

        public async Task<NewsDetailResponse> GetByIdAsync(string unitCode, int id)
        {
            var result = await _db.News
                .AsNoTracking()
                .Where(n => n.Id == id && n.UnitCode == unitCode)
                .ProjectTo<NewsDetailResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy tin tức");

            await FillDataUrlAsync(result.Id, result.Attachments);
            return result;
        }

        public async Task<NewsDetailResponse> CreateAsync(string unitCode, int accountId, NewsCreateRequest request)
        {
            var expiredAt = ValidateExpiredAt(request.ExpiredAt, null);
            var attachments = await ReadAttachmentsAsync(request.Files);

            if (attachments.Count > MaxAttachments)
                throw new BadRequestException($"Tối đa {MaxAttachments} tệp đính kèm");

            var now = DateTimeOffset.UtcNow;

            var news = new News
            {
                Title = request.Title.Trim(),
                Content = request.Content.Trim(),
                Status = request.Status,
                CreatedAt = now,
                PublishedAt = request.Status == NewsStatus.Published ? now : null,
                ExpiredAt = expiredAt,
                UnitCode = unitCode,
                PostedByAccountId = accountId,
                Attachments = attachments
            };

            _db.News.Add(news);
            await _db.SaveChangesSafeAsync();

            return await GetByIdAsync(unitCode, news.Id);
        }

        public async Task<NewsDetailResponse> UpdateAsync(
            string unitCode, int accountId, int id, NewsUpdateRequest request)
        {
            var news = await _db.News.FirstOrDefaultAsync(n => n.Id == id && n.UnitCode == unitCode)
                ?? throw new NotFoundException("Không tìm thấy tin tức");

            var expiredAt = ValidateExpiredAt(request.ExpiredAt, news.ExpiredAt);

            var existingIds = await _db.NewsAttachments
                .Where(a => a.NewsId == id)
                .Select(a => a.Id)
                .ToListAsync();

            var removeIds = request.RemoveAttachmentIds?.Distinct().ToList() ?? new List<long>();
            if (removeIds.Any(x => !existingIds.Contains(x)))
                throw new BadRequestException("Tệp đính kèm cần xóa không hợp lệ");

            var newAttachments = await ReadAttachmentsAsync(request.Files);

            if (existingIds.Count - removeIds.Count + newAttachments.Count > MaxAttachments)
                throw new BadRequestException($"Tối đa {MaxAttachments} tệp đính kèm");

            // Xóa theo khóa, không cần nạp dữ liệu tệp
            _db.NewsAttachments.RemoveRange(removeIds.Select(x => new NewsAttachment { Id = x }));

            foreach (var attachment in newAttachments)
            {
                attachment.NewsId = news.Id;
                _db.NewsAttachments.Add(attachment);
            }

            var now = DateTimeOffset.UtcNow;

            news.Title = request.Title.Trim();
            news.Content = request.Content.Trim();
            news.Status = request.Status;
            news.ExpiredAt = expiredAt;

            if (request.Status == NewsStatus.Published && news.PublishedAt is null)
                news.PublishedAt = now;

            news.UpdatedAt = now;
            news.UpdatedByAccountId = accountId;

            await _db.SaveChangesSafeAsync();

            return await GetByIdAsync(unitCode, news.Id);
        }

        public async Task DeleteAsync(string unitCode, int id)
        {
            var news = await _db.News.FirstOrDefaultAsync(n => n.Id == id && n.UnitCode == unitCode)
                ?? throw new NotFoundException("Không tìm thấy tin tức");

            _db.News.Remove(news);
            await _db.SaveChangesSafeAsync();
        }

        public async Task<NewsDeleteManyResponse> DeleteManyAsync(string unitCode, NewsDeleteManyRequest request)
        {
            var ids = request.Ids.Distinct().ToList();

            if (ids.Count == 0)
                throw new BadRequestException("Chưa chọn tin tức cần xóa");

            if (ids.Count > MaxDeleteBatch)
                throw new BadRequestException($"Chỉ được xóa tối đa {MaxDeleteBatch} tin tức mỗi lần");

            var items = await _db.News
                .Where(n => n.UnitCode == unitCode && ids.Contains(n.Id))
                .ToListAsync();

            if (items.Count != ids.Count)
                throw new NotFoundException("Có tin tức không tồn tại hoặc không thuộc đơn vị hiện tại");

            _db.News.RemoveRange(items);
            await _db.SaveChangesSafeAsync();

            return new NewsDeleteManyResponse { DeletedCount = items.Count };
        }

        public async Task<PagedResponse<NewsAppResponse>> GetAppListAsync(string unitCode, PagingRequest paging)
        {
            var query = AppVisibleQuery(unitCode);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(n => n.PublishedAt)
                .ThenByDescending(n => n.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<NewsAppResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<NewsAppResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = total
            };
        }

        public async Task<NewsAppDetailResponse> GetAppByIdAsync(string unitCode, int id)
        {
            var result = await AppVisibleQuery(unitCode)
                .Where(n => n.Id == id)
                .ProjectTo<NewsAppDetailResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy tin tức");

            await FillDataUrlAsync(result.Id, result.Attachments);
            return result;
        }

        // Bài đã xuất bản và còn hiệu lực của đơn vị
        private IQueryable<News> AppVisibleQuery(string unitCode)
        {
            if (string.IsNullOrWhiteSpace(unitCode))
                throw new BadRequestException("Thiếu mã đơn vị");

            var now = DateTimeOffset.UtcNow;

            return _db.News.AsNoTracking().Where(n =>
                n.UnitCode == unitCode
                && n.Status == NewsStatus.Published
                && (n.ExpiredAt == null || n.ExpiredAt > now));
        }

        private async Task FillDataUrlAsync(int newsId, List<NewsAttachmentResponse> attachments)
        {
            if (attachments.Count == 0) return;

            var files = await _db.NewsAttachments
                .AsNoTracking()
                .Where(a => a.NewsId == newsId)
                .Select(a => new { a.Id, a.Data })
                .ToDictionaryAsync(a => a.Id, a => a.Data);

            foreach (var attachment in attachments)
            {
                if (files.TryGetValue(attachment.Id, out var data))
                    attachment.DataUrl = DataUrlHelper.ToDataUrl(data, attachment.ContentType)!;
            }
        }

        // Giữ nguyên giá trị cũ thì không bắt phải ở tương lai (bài đã hết hạn vẫn sửa được nội dung)
        private static DateTimeOffset? ValidateExpiredAt(DateTimeOffset? requested, DateTimeOffset? current)
        {
            if (requested is null) return null;

            var utc = requested.Value.ToUniversalTime();

            if (current.HasValue && Math.Abs((utc - current.Value).TotalSeconds) < 1)
                return current;

            if (utc <= DateTimeOffset.UtcNow)
                throw new BadRequestException("Thời điểm hết hiệu lực phải sau thời điểm hiện tại");

            return utc;
        }

        private static async Task<List<NewsAttachment>> ReadAttachmentsAsync(List<IFormFile>? files)
        {
            var result = new List<NewsAttachment>();
            if (files is null) return result;

            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file.FileName);
                var extension = Path.GetExtension(fileName);

                if (!AllowedTypes.TryGetValue(extension, out var contentType))
                    throw new BadRequestException(
                        $"Tệp {fileName} không được hỗ trợ (chỉ nhận ảnh JPEG/JPG, PNG, WEBP, PDF, Word, Excel)");

                if (file.Length == 0)
                    throw new BadRequestException($"Tệp {fileName} không hợp lệ hoặc bị lỗi");

                if (file.Length > MaxFileBytes)
                    throw new BadRequestException($"Tệp {fileName} tối đa 5 MB");

                byte[] data;

                if (contentType.StartsWith("image/"))
                {
                    data = await ImageHelper.ReadImageAsync(file, $"Ảnh {fileName}", requireSquare: false);
                }
                else
                {
                    using var stream = new MemoryStream((int)file.Length);
                    await file.CopyToAsync(stream);
                    data = stream.ToArray();

                    if (!MatchesSignature(extension, data))
                        throw new BadRequestException($"Tệp {fileName} không hợp lệ hoặc bị lỗi");
                }

                if (fileName.Length > 255)
                    fileName = fileName[^255..];

                result.Add(new NewsAttachment
                {
                    FileName = fileName,
                    ContentType = contentType,
                    Size = data.Length,
                    Data = data,
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }

            return result;
        }

        //Kiểm tra theo nội dung thật, không tin vào content-type client gửi
        private static bool MatchesSignature(string extension, byte[] data)
        {
            var span = data.AsSpan();

            return extension.ToLowerInvariant() switch
            {
                ".pdf" => span.StartsWith(PdfSignature),
                ".docx" or ".xlsx" => span.StartsWith(ZipSignature),
                ".doc" or ".xls" => span.StartsWith(OleSignature),
                _ => false
            };
        }
    }
}
