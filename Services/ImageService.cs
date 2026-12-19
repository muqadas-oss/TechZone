using Microsoft.AspNetCore.Hosting;

namespace TechZone.Services
{
    public class ImageService
    {
        private readonly IWebHostEnvironment _environment;

        private const long MaxFileSize = 5 * 1024 * 1024;

        public ImageService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<string> SaveImageAsync(
            IFormFile image,
            string folder)
        {
            if (image == null || image.Length == 0)
                throw new ArgumentException("Please select an image.");

            if (image.Length > MaxFileSize)
                throw new ArgumentException("Image size must not exceed 5 MB.");

            if (folder != "products" && folder != "categories")
                throw new ArgumentException("Invalid image folder.");

            var extension = Path.GetExtension(image.FileName).ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png" &&
                extension != ".webp")
            {
                throw new ArgumentException(
                    "Only JPG, PNG and WEBP images are allowed.");
            }

            var header = new byte[12];

            await using (var stream = image.OpenReadStream())
            {
                int bytesRead = await stream.ReadAsync(header.AsMemory());

                if (!IsValidImage(header, bytesRead, extension))
                    throw new ArgumentException("Invalid image file.");
            }

            var fileName = $"{Guid.NewGuid():N}{extension}";

            var uploadFolder = Path.Combine(
                _environment.WebRootPath,
                "images",
                folder);

            Directory.CreateDirectory(uploadFolder);

            var filePath = Path.Combine(uploadFolder, fileName);

            await using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(fileStream);
            }

            return $"/images/{folder}/{fileName}";
        }

        private static bool IsValidImage(
            byte[] header,
            int length,
            string extension)
        {
            if (extension == ".jpg" || extension == ".jpeg")
            {
                return length >= 3 &&
                       header[0] == 0xFF &&
                       header[1] == 0xD8 &&
                       header[2] == 0xFF;
            }

            if (extension == ".png")
            {
                return length >= 8 &&
                       header[0] == 0x89 &&
                       header[1] == 0x50 &&
                       header[2] == 0x4E &&
                       header[3] == 0x47 &&
                       header[4] == 0x0D &&
                       header[5] == 0x0A &&
                       header[6] == 0x1A &&
                       header[7] == 0x0A;
            }

            if (extension == ".webp")
            {
                return length >= 12 &&
                       header[0] == 'R' &&
                       header[1] == 'I' &&
                       header[2] == 'F' &&
                       header[3] == 'F' &&
                       header[8] == 'W' &&
                       header[9] == 'E' &&
                       header[10] == 'B' &&
                       header[11] == 'P';
            }

            return false;
        }

        public void DeleteImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                return;

            var normalizedPath = imageUrl.Replace('\\', '/');

            if (!normalizedPath.StartsWith(
                "/images/products/", StringComparison.OrdinalIgnoreCase) &&
                !normalizedPath.StartsWith(
                "/images/categories/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var relativePath = normalizedPath.TrimStart('/')
                .Replace('/', Path.DirectorySeparatorChar);

            var fullPath = Path.Combine(
                _environment.WebRootPath,
                relativePath);

            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
    }
}