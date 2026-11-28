using QMS_System.Exceptions;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp;

namespace QMS_System.Helpers
{
    public static class ImageHelper
    {
        private const int MaxBytes = 30 * 1024 * 1024;

        // Yêu cầu ảnh: JPEG/JPG, PNG, WEBP; tỷ lệ 1:1; tối đa 30 MB
        public static async Task<byte[]> ReadImageAsync(
            IFormFile file, string name = "Ảnh", bool requireSquare = true)
        {
            if (file.Length == 0)
                throw new BadRequestException($"{name} không hợp lệ hoặc bị lỗi");

            if (file.Length > MaxBytes)
                throw new BadRequestException($"{name} tối đa 30 MB");

            using var stream = new MemoryStream((int)file.Length);
            await file.CopyToAsync(stream);

            var bytes = stream.ToArray();
            ValidateImage(bytes, name, requireSquare);
            return bytes;
        }

        public static void ValidateImage(byte[] image, string name = "Ảnh", bool requireSquare = true)
        {
            if (image.Length > MaxBytes)
                throw new BadRequestException($"{name} tối đa 30 MB");

            try
            {
                // Đọc header theo nội dung thực của file,
                // không tin vào đuôi file / content-type
                var info = Image.Identify(image);

                if (info is null
                    || info.Metadata.DecodedImageFormat is not (
                        JpegFormat or PngFormat or WebpFormat))
                {
                    throw new BadRequestException(
                        $"{name} chỉ hỗ trợ định dạng JPEG/JPG, PNG, WEBP");
                }

                if (requireSquare && info.Width != info.Height)
                    throw new BadRequestException($"{name} phải có tỷ lệ 1:1");
            }
            catch (Exception ex) when (
                ex is UnknownImageFormatException
                or InvalidImageContentException)
            {
                throw new BadRequestException($"{name} không hợp lệ hoặc bị lỗi");
            }
        }
    }
}
