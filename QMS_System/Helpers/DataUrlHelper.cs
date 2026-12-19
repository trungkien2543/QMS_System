namespace QMS_System.Helpers
{
    public static class DataUrlHelper
    {
        // Dùng khi đã biết content-type (tệp đính kèm có lưu ContentType)
        public static string? ToDataUrl(byte[]? data, string contentType)
            => data is null || data.Length == 0
                ? null
                : $"data:{contentType};base64,{Convert.ToBase64String(data)}";

        // Dùng cho ảnh không lưu content-type (avatar, ảnh dịch vụ): nhận diện theo nội dung thật
        public static string? ToImageDataUrl(byte[]? data)
            => data is null || data.Length == 0
                ? null
                : ToDataUrl(data, DetectImageType(data));

        private static string DetectImageType(byte[] data)
        {
            var span = data.AsSpan();

            if (span.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 })) return "image/png";

            if (span.Length >= 12
                && span.StartsWith(new byte[] { 0x52, 0x49, 0x46, 0x46 })
                && span.Slice(8, 4).SequenceEqual(new byte[] { 0x57, 0x45, 0x42, 0x50 }))
                return "image/webp";

            return "image/jpeg";
        }
    }
}
