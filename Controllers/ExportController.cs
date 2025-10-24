using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TodoAPI.Services;

namespace TodoAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ExportController : ControllerBase
    {
        private readonly ExcelExportService _excelExportService;
        private readonly ILogger<ExportController> _logger;

        public ExportController(ExcelExportService excelExportService, ILogger<ExportController> logger)
        {
            _excelExportService = excelExportService;
            _logger = logger;
        }

        // GET: api/Export/todos
        [HttpGet("todos")]
        public async Task<IActionResult> ExportTodos()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                _logger.LogInformation($"Todo Excel 내보내기 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");

                var excelData = await _excelExportService.ExportTodosToExcelAsync(currentUserId, isAdmin);
                var fileName = $"Todo_목록_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Todo Excel 내보내기 중 오류 발생");
                return StatusCode(500, "Excel 내보내기 중 오류가 발생했습니다.");
            }
        }

        // GET: api/Export/workorders
        [HttpGet("workorders")]
        public async Task<IActionResult> ExportWorkOrders()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                _logger.LogInformation($"작업지시서 Excel 내보내기 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");

                var excelData = await _excelExportService.ExportWorkOrdersToExcelAsync(currentUserId, isAdmin);
                var fileName = $"작업지시서_목록_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "작업지시서 Excel 내보내기 중 오류 발생");
                return StatusCode(500, "Excel 내보내기 중 오류가 발생했습니다.");
            }
        }

        // GET: api/Export/equipment
        [HttpGet("equipment")]
        public async Task<IActionResult> ExportEquipment()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                _logger.LogInformation($"설비 Excel 내보내기 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");

                var excelData = await _excelExportService.ExportEquipmentToExcelAsync(currentUserId, isAdmin);
                var fileName = $"설비_목록_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "설비 Excel 내보내기 중 오류 발생");
                return StatusCode(500, "Excel 내보내기 중 오류가 발생했습니다.");
            }
        }

        // GET: api/Export/all
        [HttpGet("all")]
        public async Task<IActionResult> ExportAllData()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                _logger.LogInformation($"전체 데이터 Excel 내보내기 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");

                var excelData = await _excelExportService.ExportAllDataToExcelAsync(currentUserId, isAdmin);
                var fileName = $"MES_전체데이터_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "전체 데이터 Excel 내보내기 중 오류 발생");
                return StatusCode(500, "Excel 내보내기 중 오류가 발생했습니다.");
            }
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            throw new UnauthorizedAccessException("사용자 ID를 찾을 수 없습니다.");
        }
    }
}
