using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Models.Enums;

namespace TodoAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class EquipmentDashboardController : ControllerBase
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<EquipmentDashboardController> _logger;

        public EquipmentDashboardController(TodoDbContext context, ILogger<EquipmentDashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/EquipmentDashboard/stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetEquipmentStats()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var totalEquipment = await _context.Equipment.CountAsync();
                var operationalEquipment = await _context.Equipment.CountAsync(e => e.Status == EquipmentStatus.Operational);
                var maintenanceEquipment = await _context.Equipment.CountAsync(e => e.Status == EquipmentStatus.Maintenance);
                var breakdownEquipment = await _context.Equipment.CountAsync(e => e.Status == EquipmentStatus.Breakdown);
                var idleEquipment = await _context.Equipment.CountAsync(e => e.Status == EquipmentStatus.Idle);

                // 정비 예정인 설비 (7일 이내)
                var maintenanceDueEquipment = await _context.Equipment
                    .CountAsync(e => e.NextMaintenanceDate.HasValue && 
                                    e.NextMaintenanceDate <= DateTime.Now.AddDays(7) && 
                                    e.Status != EquipmentStatus.Maintenance);

                // 최근 고장 (30일 이내)
                var recentFailures = await _context.EquipmentFailures
                    .CountAsync(f => f.FailureDate >= DateTime.Today.AddDays(-30));

                // 총 가동시간과 예상 수명
                var totalOperatingHours = await _context.Equipment.SumAsync(e => e.CurrentOperatingHours);
                var totalExpectedLifetime = await _context.Equipment
                    .Where(e => e.ExpectedLifetimeHours.HasValue)
                    .SumAsync(e => e.ExpectedLifetimeHours.Value);

                // 평균 가동률
                var averageUtilizationRate = totalExpectedLifetime > 0 ? 
                    (double)totalOperatingHours / totalExpectedLifetime * 100 : 0;

                _logger.LogInformation($"설비 대시보드 통계 조회 - 사용자: {currentUserId}, 관리자: {isAdmin}");

                return Ok(new
                {
                    summary = new
                    {
                        totalEquipment,
                        operationalEquipment,
                        maintenanceEquipment,
                        breakdownEquipment,
                        idleEquipment,
                        maintenanceDueEquipment,
                        recentFailures,
                        operationalRate = totalEquipment > 0 ? (double)operationalEquipment / totalEquipment * 100 : 0
                    },
                    utilization = new
                    {
                        totalOperatingHours,
                        totalExpectedLifetime,
                        averageUtilizationRate
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "설비 대시보드 통계 조회 실패");
                return StatusCode(500, "설비 대시보드 통계 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/EquipmentDashboard/status-distribution
        [HttpGet("status-distribution")]
        public async Task<IActionResult> GetStatusDistribution()
        {
            try
            {
                var statusDistribution = await _context.Equipment
                    .GroupBy(e => e.Status)
                    .Select(g => new
                    {
                        status = g.Key,
                        count = g.Count()
                    })
                    .ToListAsync();

                // 클라이언트 측에서 displayName 추가
                var result = statusDistribution.Select(s => new
                {
                    status = s.status,
                    count = s.count,
                    displayName = GetStatusDisplayName(s.status)
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "설비 상태별 분포 조회 실패");
                return StatusCode(500, "설비 상태별 분포 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/EquipmentDashboard/type-distribution
        [HttpGet("type-distribution")]
        public async Task<IActionResult> GetTypeDistribution()
        {
            try
            {
                var typeDistribution = await _context.Equipment
                    .GroupBy(e => e.Type)
                    .Select(g => new
                    {
                        type = g.Key,
                        count = g.Count()
                    })
                    .OrderBy(t => t.type)
                    .ToListAsync();

                // 클라이언트 측에서 displayName 추가
                var result = typeDistribution.Select(t => new
                {
                    type = t.type,
                    count = t.count,
                    displayName = GetTypeDisplayName(t.type)
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "설비 타입별 분포 조회 실패");
                return StatusCode(500, "설비 타입별 분포 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/EquipmentDashboard/maintenance-due
        [HttpGet("maintenance-due")]
        public async Task<IActionResult> GetMaintenanceDueEquipment([FromQuery] int limit = 10)
        {
            try
            {
                var maintenanceDueEquipment = await _context.Equipment
                    .Include(e => e.AssignedToUser)
                    .Where(e => e.NextMaintenanceDate.HasValue && 
                               e.NextMaintenanceDate <= DateTime.Now.AddDays(7) && 
                               e.Status != EquipmentStatus.Maintenance)
                    .OrderBy(e => e.NextMaintenanceDate)
                    .Take(limit)
                    .Select(e => new
                    {
                        e.Id,
                        e.EquipmentCode,
                        e.EquipmentName,
                        e.Status,
                        e.NextMaintenanceDate,
                        AssignedToUser = new { e.AssignedToUser.Id, e.AssignedToUser.Username },
                        DaysUntilMaintenance = e.NextMaintenanceDate.HasValue ? 
                            (e.NextMaintenanceDate.Value - DateTime.Now).Days : 0
                    })
                    .ToListAsync();

                return Ok(maintenanceDueEquipment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "정비 예정 설비 조회 실패");
                return StatusCode(500, "정비 예정 설비 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/EquipmentDashboard/recent-failures
        [HttpGet("recent-failures")]
        public async Task<IActionResult> GetRecentFailures([FromQuery] int limit = 10)
        {
            try
            {
                var recentFailures = await _context.EquipmentFailures
                    .Include(f => f.Equipment)
                    .Include(f => f.AssignedToUser)
                    .Include(f => f.ReportedByUser)
                    .OrderByDescending(f => f.FailureDate)
                    .Take(limit)
                    .Select(f => new
                    {
                        f.Id,
                        f.Title,
                        f.Type,
                        f.Severity,
                        f.FailureDate,
                        f.ResolvedDate,
                        f.DowntimeMinutes,
                        Equipment = new { f.Equipment.Id, f.Equipment.EquipmentCode, f.Equipment.EquipmentName },
                        AssignedToUser = new { f.AssignedToUser.Id, f.AssignedToUser.Username },
                        ReportedByUser = new { f.ReportedByUser.Id, f.ReportedByUser.Username },
                        IsResolved = f.ResolvedDate.HasValue,
                        DaysSinceFailure = (DateTime.Now - f.FailureDate).Days
                    })
                    .ToListAsync();

                return Ok(recentFailures);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "최근 고장 조회 실패");
                return StatusCode(500, "최근 고장 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/EquipmentDashboard/maintenance-trend
        [HttpGet("maintenance-trend")]
        public async Task<IActionResult> GetMaintenanceTrend([FromQuery] int days = 30)
        {
            try
            {
                var startDate = DateTime.Today.AddDays(-days);
                var maintenanceTrend = await _context.MaintenanceRecords
                    .Where(m => m.CreatedAt >= startDate)
                    .GroupBy(m => m.CreatedAt.Date)
                    .Select(g => new
                    {
                        date = g.Key,
                        scheduledCount = g.Count(m => m.Status == MaintenanceStatus.Scheduled),
                        completedCount = g.Count(m => m.Status == MaintenanceStatus.Completed),
                        inProgressCount = g.Count(m => m.Status == MaintenanceStatus.InProgress),
                        overdueCount = g.Count(m => m.Status == MaintenanceStatus.Overdue)
                    })
                    .OrderBy(m => m.date)
                    .ToListAsync();

                return Ok(maintenanceTrend);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "정비 트렌드 조회 실패");
                return StatusCode(500, "정비 트렌드 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/EquipmentDashboard/utilization-by-department
        [HttpGet("utilization-by-department")]
        public async Task<IActionResult> GetUtilizationByDepartment()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                if (!isAdmin)
                {
                    return StatusCode(403, "부서별 가동률 조회 권한이 없습니다.");
                }

                var utilizationByDepartment = await _context.Equipment
                    .Where(e => !string.IsNullOrEmpty(e.Department))
                    .GroupBy(e => e.Department)
                    .Select(g => new
                    {
                        department = g.Key,
                        totalEquipment = g.Count(),
                        operationalEquipment = g.Count(e => e.Status == EquipmentStatus.Operational),
                        totalOperatingHours = g.Sum(e => e.CurrentOperatingHours),
                        totalExpectedLifetime = g.Where(e => e.ExpectedLifetimeHours.HasValue)
                                                  .Sum(e => e.ExpectedLifetimeHours.Value),
                        averageUtilizationRate = g.Where(e => e.ExpectedLifetimeHours.HasValue && e.ExpectedLifetimeHours > 0)
                                                  .Average(e => (double)e.CurrentOperatingHours / e.ExpectedLifetimeHours.Value * 100)
                    })
                    .OrderByDescending(u => u.averageUtilizationRate)
                    .ToListAsync();

                return Ok(utilizationByDepartment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "부서별 가동률 조회 실패");
                return StatusCode(500, "부서별 가동률 조회 중 오류가 발생했습니다.");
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

        private string GetStatusDisplayName(EquipmentStatus status)
        {
            return status switch
            {
                EquipmentStatus.Operational => "가동중",
                EquipmentStatus.Idle => "대기중",
                EquipmentStatus.Maintenance => "정비중",
                EquipmentStatus.Breakdown => "고장",
                EquipmentStatus.Retired => "폐기",
                _ => "알 수 없음"
            };
        }

        private string GetTypeDisplayName(EquipmentType type)
        {
            return type switch
            {
                EquipmentType.Machine => "기계",
                EquipmentType.Tool => "공구",
                EquipmentType.Vehicle => "차량",
                EquipmentType.Computer => "컴퓨터",
                EquipmentType.Instrument => "계측기",
                EquipmentType.Other => "기타",
                _ => "알 수 없음"
            };
        }
    }
}
