using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.IO;

namespace TodoAPI.Services
{
    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile file, int todoId, int userId);
        Task<bool> DeleteFileAsync(string filePath);
        Task<(byte[] fileBytes, string contentType, string fileName)> GetFileAsync(string filePath);
        bool IsValidFile(IFormFile file);
        string GetFileExtension(string fileName);
        string GetContentType(string fileName);
    }

    public class FileService : IFileService
    {
        private readonly ILogger<FileService> _logger;
        private readonly string _uploadPath;
        private readonly long _maxFileSize = 10 * 1024 * 1024; // 10MB
        private readonly string[] _allowedExtensions = { ".pdf", ".doc", ".docx", ".txt", ".jpg", ".jpeg", ".png", ".gif", ".zip", ".rar" };

        public FileService(ILogger<FileService> logger)
        {
            _logger = logger;
            _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
            
            // 업로드 폴더가 없으면 생성
            if (!Directory.Exists(_uploadPath))
            {
                Directory.CreateDirectory(_uploadPath);
            }
        }

        public async Task<string> SaveFileAsync(IFormFile file, int todoId, int userId)
        {
            if (!IsValidFile(file))
            {
                throw new ArgumentException("유효하지 않은 파일입니다.");
            }

            var fileName = $"{Guid.NewGuid()}_{file.FileName}";
            var filePath = Path.Combine(_uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _logger.LogInformation($"파일 저장 완료: {fileName}, Todo ID: {todoId}, 사용자 ID: {userId}");
            return fileName;
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            try
            {
                var fullPath = Path.Combine(_uploadPath, filePath);
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                    _logger.LogInformation($"파일 삭제 완료: {filePath}");
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"파일 삭제 실패: {filePath}");
                return false;
            }
        }

        public async Task<(byte[] fileBytes, string contentType, string fileName)> GetFileAsync(string filePath)
        {
            var fullPath = Path.Combine(_uploadPath, filePath);
            
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"파일을 찾을 수 없습니다: {filePath}");
            }

            var fileBytes = await File.ReadAllBytesAsync(fullPath);
            var contentType = GetContentType(filePath);
            var fileName = Path.GetFileName(filePath);

            return (fileBytes, contentType, fileName);
        }

        public bool IsValidFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            if (file.Length > _maxFileSize)
                return false;

            var extension = GetFileExtension(file.FileName);
            var isValidExtension = _allowedExtensions.Contains(extension.ToLower());
            
            // ZIP 파일의 경우 다양한 MIME 타입 허용
            if (extension.ToLower() == ".zip")
            {
                var allowedZipTypes = new[] { "application/zip", "application/x-zip-compressed" };
                return isValidExtension && allowedZipTypes.Contains(file.ContentType.ToLower());
            }
            
            // RAR 파일의 경우 다양한 MIME 타입 허용
            if (extension.ToLower() == ".rar")
            {
                var allowedRarTypes = new[] { "application/x-rar-compressed", "application/vnd.rar" };
                return isValidExtension && allowedRarTypes.Contains(file.ContentType.ToLower());
            }

            return isValidExtension;
        }

        public string GetFileExtension(string fileName)
        {
            return Path.GetExtension(fileName);
        }

        public string GetContentType(string fileName)
        {
            var extension = GetFileExtension(fileName).ToLower();
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".txt" => "text/plain",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".zip" => "application/zip",
                ".rar" => "application/x-rar-compressed",
                _ => "application/octet-stream"
            };
        }
    }
}
