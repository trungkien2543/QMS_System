using QMS_System.Exceptions;

namespace QMS_System.Helpers
{
    public record AttachmentData(string FileName, string ContentType, byte[] Data);

    public static class AttachmentHelper
    {
        public const int MaxFiles = 5;
        public const int MaxFileBytes = 5 * 1024 * 1024;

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

        // Kiểm tra định dạng (theo đuôi) và dung lượng, dùng cả khi chỉ có metadata
        public static string GetContentType(string? fileName, long length)
        {
            var name = Path.GetFileName(fileName ?? string.Empty);

            if (!AllowedTypes.TryGetValue(Path.GetExtension(name), out var contentType))
                throw new BadRequestException(
                    $"Tệp {name} không được hỗ trợ (chỉ nhận ảnh JPEG/JPG, PNG, WEBP, PDF, Word, Excel)");

            if (length <= 0)
                throw new BadRequestException($"Tệp {name} không hợp lệ hoặc bị lỗi");

            if (length > MaxFileBytes)
                throw new BadRequestException($"Tệp {name} tối đa 5 MB");

            return contentType;
        }

        public static async Task<List<AttachmentData>> ReadAsync(List<IFormFile>? files)
        {
            var result = new List<AttachmentData>();
            if (files is null) return result;

            if (files.Count > MaxFiles)
                throw new BadRequestException($"Tối đa {MaxFiles} tệp đính kèm");

            foreach (var file in files)
            {
                var name = Path.GetFileName(file.FileName);
                var contentType = GetContentType(name, file.Length);
                byte[] data;

                if (contentType.StartsWith("image/"))
                {
                    data = await ImageHelper.ReadImageAsync(file, $"Ảnh {name}", requireSquare: false);
                }
                else
                {
                    using var stream = new MemoryStream((int)file.Length);
                    await file.CopyToAsync(stream);
                    data = stream.ToArray();

                    if (!MatchesSignature(Path.GetExtension(name), data))
                        throw new BadRequestException($"Tệp {name} không hợp lệ hoặc bị lỗi");
                }

                if (name.Length > 255)
                    name = name[^255..];

                result.Add(new AttachmentData(name, contentType, data));
            }

            return result;
        }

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
