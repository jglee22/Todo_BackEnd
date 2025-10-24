using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Web;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Services;

namespace TodoAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FileController : ControllerBase
    {
        private readonly TodoDbContext _context;
        private readonly IFileService _fileService;
        private readonly ILogger<FileController> _logger;

        public FileController(
            TodoDbContext context,
            IFileService fileService,
            ILogger<FileController> logger)
        {
            _context = context;
            _fileService = fileService;
            _logger = logger;
        }

        [HttpPost("upload/{todoId}")]
        public async Task<IActionResult> UploadFile(int todoId, IFormFile file)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                
                // Todo 존재 확인 및 권한 체크
                var todo = await _context.Todos
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.Id == todoId);

                if (todo == null)
                {
                    return NotFound("Todo를 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("파일을 업로드할 권한이 없습니다.");
                }

                if (file == null || file.Length == 0)
                {
                    return BadRequest("파일이 선택되지 않았습니다.");
                }

                // 파일 저장
                var fileName = await _fileService.SaveFileAsync(file, todoId, currentUserId);

                // 데이터베이스에 첨부파일 정보 저장
                var attachment = new TodoAttachment
                {
                    TodoId = todoId,
                    FileName = file.FileName,
                    FilePath = fileName,
                    ContentType = file.ContentType,
                    FileSize = file.Length,
                    UploadedAt = DateTime.Now,
                    UploadedBy = currentUserId
                };

                _context.TodoAttachments.Add(attachment);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"파일 업로드 완료: {file.FileName}, Todo ID: {todoId}, 사용자 ID: {currentUserId}");

                return Ok(new
                {
                    id = attachment.Id,
                    fileName = attachment.FileName,
                    fileSize = attachment.FileSize,
                    uploadedAt = attachment.UploadedAt,
                    message = "파일이 성공적으로 업로드되었습니다."
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"파일 업로드 실패: Todo ID {todoId}");
                return StatusCode(500, "파일 업로드 중 오류가 발생했습니다.");
            }
        }

        [HttpGet("download/{attachmentId}")]
        public async Task<IActionResult> DownloadFile(int attachmentId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                var attachment = await _context.TodoAttachments
                    .Include(a => a.Todo)
                    .FirstOrDefaultAsync(a => a.Id == attachmentId);

                if (attachment == null)
                {
                    return NotFound("첨부파일을 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (attachment.Todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("파일을 다운로드할 권한이 없습니다.");
                }

                var (fileBytes, contentType, _) = await _fileService.GetFileAsync(attachment.FilePath);

                // RFC 5987 표준을 사용하여 원래 파일명 그대로 다운로드
                Response.Headers["Content-Disposition"] = $"attachment; filename*=UTF-8''{Uri.EscapeDataString(attachment.FileName)}";
                
                return File(fileBytes, contentType);
            }
            catch (FileNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"파일 다운로드 실패: Attachment ID {attachmentId}");
                return StatusCode(500, "파일 다운로드 중 오류가 발생했습니다.");
            }
        }

        [HttpDelete("{attachmentId}")]
        public async Task<IActionResult> DeleteFile(int attachmentId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                var attachment = await _context.TodoAttachments
                    .Include(a => a.Todo)
                    .FirstOrDefaultAsync(a => a.Id == attachmentId);

                if (attachment == null)
                {
                    return NotFound("첨부파일을 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (attachment.Todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("파일을 삭제할 권한이 없습니다.");
                }

                // 파일 시스템에서 파일 삭제
                await _fileService.DeleteFileAsync(attachment.FilePath);

                // 데이터베이스에서 첨부파일 정보 삭제
                _context.TodoAttachments.Remove(attachment);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"파일 삭제 완료: {attachment.FileName}, Attachment ID: {attachmentId}");

                return Ok(new { message = "파일이 성공적으로 삭제되었습니다." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"파일 삭제 실패: Attachment ID {attachmentId}");
                return StatusCode(500, "파일 삭제 중 오류가 발생했습니다.");
            }
        }

        [HttpGet("list/{todoId}")]
        public async Task<IActionResult> GetFileList(int todoId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Todo 존재 확인 및 권한 체크
                var todo = await _context.Todos
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.Id == todoId);

                if (todo == null)
                {
                    return NotFound("Todo를 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("파일 목록을 조회할 권한이 없습니다.");
                }

                var attachments = await _context.TodoAttachments
                    .Include(a => a.User)
                    .Where(a => a.TodoId == todoId)
                    .OrderByDescending(a => a.UploadedAt)
                    .Select(a => new
                    {
                        id = a.Id,
                        fileName = a.FileName,
                        fileSize = a.FileSize,
                        contentType = a.ContentType,
                        uploadedAt = a.UploadedAt,
                        uploadedBy = a.User.Username
                    })
                    .ToListAsync();

                return Ok(attachments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"파일 목록 조회 실패: Todo ID {todoId}");
                return StatusCode(500, "파일 목록 조회 중 오류가 발생했습니다.");
            }
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            throw new UnauthorizedAccessException("사용자 ID를 찾을 수 없습니다.");
        }

    }
}
