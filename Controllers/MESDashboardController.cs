using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Models.Enums;
using System.Security.Claims;

namespace TodoAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MESDashboardController : ControllerBase
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<MESDashboardController> _logger;

        public MESDashboardController(TodoDbContext context, ILogger<MESDashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MESDashboard/stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetMESStats()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var query = _context.WorkOrders.AsQueryable();
                
                // 권한에 따른 필터링
                if (!isAdmin)
                {
                    query = query.Where(w => w.AssignedToUserId == currentUserId || w.CreatedByUserId == currentUserId);
                }

                var totalWorkOrders = await query.CountAsync();
                var completedWorkOrders = await query.CountAsync(w => w.Status == WorkOrderStatus.Completed);
                var inProgressWorkOrders = await query.CountAsync(w => w.Status == WorkOrderStatus.InProgress);
                var pendingWorkOrders = await query.CountAsync(w => w.Status == WorkOrderStatus.Pending);
                var onHoldWorkOrders = await query.CountAsync(w => w.Status == WorkOrderStatus.OnHold);
                var overdueWorkOrders = await query.CountAsync(w => w.DueDate.HasValue && w.DueDate.Value < DateTime.Now && w.Status != WorkOrderStatus.Completed);

                // 총 계획 수량과 완료 수량
                var totalPlannedQuantity = await query.SumAsync(w => w.PlannedQuantity);
                var totalCompletedQuantity = await query.SumAsync(w => w.CompletedQuantity);
                var totalDefectiveQuantity = await query.SumAsync(w => w.DefectiveQuantity);

                // 생산률 계산
                var productionRate = totalPlannedQuantity > 0 ? (double)totalCompletedQuantity / totalPlannedQuantity * 100 : 0;
                var defectRate = totalCompletedQuantity > 0 ? (double)totalDefectiveQuantity / totalCompletedQuantity * 100 : 0;

                // 오늘 완료된 작업 지시서
                var todayCompleted = await query.CountAsync(w => w.CompletedDate.HasValue && 
                    w.CompletedDate.Value.Date == DateTime.Today);

                // 이번 주 완료된 작업 지시서
                var weekStart = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
                var weekEnd = weekStart.AddDays(7);
                var weekCompleted = await query.CountAsync(w => w.CompletedDate.HasValue && 
                    w.CompletedDate.Value >= weekStart && w.CompletedDate.Value < weekEnd);

                // 이번 달 완료된 작업 지시서
                var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                var monthEnd = monthStart.AddMonths(1);
                var monthCompleted = await query.CountAsync(w => w.CompletedDate.HasValue && 
                    w.CompletedDate.Value >= monthStart && w.CompletedDate.Value < monthEnd);

                _logger.LogInformation($"MES 대시보드 통계 조회 - 사용자: {currentUserId}, 관리자: {isAdmin}");

                return Ok(new
                {
                    summary = new
                    {
                        totalWorkOrders,
                        completedWorkOrders,
                        inProgressWorkOrders,
                        pendingWorkOrders,
                        onHoldWorkOrders,
                        overdueWorkOrders,
                        completionRate = totalWorkOrders > 0 ? (double)completedWorkOrders / totalWorkOrders * 100 : 0
                    },
                    production = new
                    {
                        totalPlannedQuantity,
                        totalCompletedQuantity,
                        totalDefectiveQuantity,
                        productionRate,
                        defectRate,
                        remainingQuantity = totalPlannedQuantity - totalCompletedQuantity
                    },
                    timeline = new
                    {
                        todayCompleted,
                        weekCompleted,
                        monthCompleted
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MES 대시보드 통계 조회 실패");
                return StatusCode(500, "MES 대시보드 통계 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/MESDashboard/status-distribution
        [HttpGet("status-distribution")]
        public async Task<IActionResult> GetStatusDistribution()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var query = _context.WorkOrders.AsQueryable();
                
                // 권한에 따른 필터링
                if (!isAdmin)
                {
                    query = query.Where(w => w.AssignedToUserId == currentUserId || w.CreatedByUserId == currentUserId);
                }

                var statusDistribution = await query
                    .GroupBy(w => w.Status)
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
                _logger.LogError(ex, "상태별 분포 조회 실패");
                return StatusCode(500, "상태별 분포 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/MESDashboard/priority-distribution
        [HttpGet("priority-distribution")]
        public async Task<IActionResult> GetPriorityDistribution()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var query = _context.WorkOrders.AsQueryable();
                
                // 권한에 따른 필터링
                if (!isAdmin)
                {
                    query = query.Where(w => w.AssignedToUserId == currentUserId || w.CreatedByUserId == currentUserId);
                }

                var priorityDistribution = await query
                    .GroupBy(w => w.Priority)
                    .Select(g => new
                    {
                        priority = g.Key,
                        count = g.Count()
                    })
                    .OrderBy(p => p.priority)
                    .ToListAsync();

                // 클라이언트 측에서 displayName 추가
                var result = priorityDistribution.Select(p => new
                {
                    priority = p.priority,
                    count = p.count,
                    displayName = GetPriorityDisplayName(p.priority)
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "우선순위별 분포 조회 실패");
                return StatusCode(500, "우선순위별 분포 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/MESDashboard/recent-workorders
        [HttpGet("recent-workorders")]
        public async Task<IActionResult> GetRecentWorkOrders([FromQuery] int limit = 10)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var query = _context.WorkOrders
                    .Include(w => w.AssignedToUser)
                    .Include(w => w.CreatedByUser)
                    .AsQueryable();
                
                // 권한에 따른 필터링
                if (!isAdmin)
                {
                    query = query.Where(w => w.AssignedToUserId == currentUserId || w.CreatedByUserId == currentUserId);
                }

                var recentWorkOrders = await query
                    .OrderByDescending(w => w.CreatedAt)
                    .Take(limit)
                    .Select(w => new
                    {
                        w.Id,
                        w.OrderNumber,
                        w.ProductName,
                        w.Status,
                        w.Priority,
                        w.ProgressPercentage,
                        w.CreatedAt,
                        AssignedToUser = new { w.AssignedToUser.Id, w.AssignedToUser.Username },
                        CreatedByUser = new { w.CreatedByUser.Id, w.CreatedByUser.Username }
                    })
                    .ToListAsync();

                return Ok(recentWorkOrders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "최근 작업 지시서 조회 실패");
                return StatusCode(500, "최근 작업 지시서 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/MESDashboard/overdue-workorders
        [HttpGet("overdue-workorders")]
        public async Task<IActionResult> GetOverdueWorkOrders([FromQuery] int limit = 10)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var query = _context.WorkOrders
                    .Include(w => w.AssignedToUser)
                    .AsQueryable();
                
                // 권한에 따른 필터링
                if (!isAdmin)
                {
                    query = query.Where(w => w.AssignedToUserId == currentUserId || w.CreatedByUserId == currentUserId);
                }

                var overdueWorkOrders = await query
                    .Where(w => w.DueDate.HasValue && w.DueDate.Value < DateTime.Now && w.Status != WorkOrderStatus.Completed)
                    .OrderBy(w => w.DueDate)
                    .Take(limit)
                    .Select(w => new
                    {
                        w.Id,
                        w.OrderNumber,
                        w.ProductName,
                        w.Status,
                        w.Priority,
                        w.DueDate,
                        w.ProgressPercentage,
                        AssignedToUser = new { w.AssignedToUser.Id, w.AssignedToUser.Username },
                        DaysOverdue = (DateTime.Now - w.DueDate.Value).Days
                    })
                    .ToListAsync();

                return Ok(overdueWorkOrders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "지연 작업 지시서 조회 실패");
                return StatusCode(500, "지연 작업 지시서 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/MESDashboard/user-performance
        [HttpGet("user-performance")]
        public async Task<IActionResult> GetUserPerformance()
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                if (!isAdmin)
                {
                    return StatusCode(403, "사용자 성과 조회 권한이 없습니다.");
                }

                var userPerformance = await _context.Users
                    .Select(u => new
                    {
                        u.Id,
                        u.Username,
                        u.FirstName,
                        u.LastName,
                        totalAssigned = _context.WorkOrders.Count(w => w.AssignedToUserId == u.Id),
                        completed = _context.WorkOrders.Count(w => w.AssignedToUserId == u.Id && w.Status == WorkOrderStatus.Completed),
                        inProgress = _context.WorkOrders.Count(w => w.AssignedToUserId == u.Id && w.Status == WorkOrderStatus.InProgress),
                        overdue = _context.WorkOrders.Count(w => w.AssignedToUserId == u.Id && 
                            w.DueDate.HasValue && w.DueDate.Value < DateTime.Now && w.Status != WorkOrderStatus.Completed),
                        completionRate = _context.WorkOrders.Count(w => w.AssignedToUserId == u.Id) > 0 ? 
                            (double)_context.WorkOrders.Count(w => w.AssignedToUserId == u.Id && w.Status == WorkOrderStatus.Completed) / 
                            _context.WorkOrders.Count(w => w.AssignedToUserId == u.Id) * 100 : 0
                    })
                    .Where(u => u.totalAssigned > 0)
                    .OrderByDescending(u => u.completionRate)
                    .ToListAsync();

                return Ok(userPerformance);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "사용자 성과 조회 실패");
                return StatusCode(500, "사용자 성과 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/MESDashboard/production-trend
        [HttpGet("production-trend")]
        public async Task<IActionResult> GetProductionTrend([FromQuery] int days = 30)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var query = _context.WorkOrders.AsQueryable();
                
                // 권한에 따른 필터링
                if (!isAdmin)
                {
                    query = query.Where(w => w.AssignedToUserId == currentUserId || w.CreatedByUserId == currentUserId);
                }

                var startDate = DateTime.Today.AddDays(-days);
                var productionTrend = await query
                    .Where(w => w.CompletedDate.HasValue && w.CompletedDate.Value >= startDate)
                    .GroupBy(w => w.CompletedDate.Value.Date)
                    .Select(g => new
                    {
                        date = g.Key,
                        completedCount = g.Count(),
                        completedQuantity = g.Sum(w => w.CompletedQuantity),
                        defectiveQuantity = g.Sum(w => w.DefectiveQuantity)
                    })
                    .OrderBy(p => p.date)
                    .ToListAsync();

                return Ok(productionTrend);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "생산 트렌드 조회 실패");
                return StatusCode(500, "생산 트렌드 조회 중 오류가 발생했습니다.");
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

        private string GetStatusDisplayName(WorkOrderStatus status)
        {
            return status switch
            {
                WorkOrderStatus.Pending => "대기",
                WorkOrderStatus.InProgress => "진행중",
                WorkOrderStatus.OnHold => "보류",
                WorkOrderStatus.Completed => "완료",
                WorkOrderStatus.Cancelled => "취소",
                _ => "알 수 없음"
            };
        }

        private string GetPriorityDisplayName(WorkOrderPriority priority)
        {
            return priority switch
            {
                WorkOrderPriority.Low => "낮음",
                WorkOrderPriority.Medium => "보통",
                WorkOrderPriority.High => "높음",
                WorkOrderPriority.Critical => "긴급",
                _ => "알 수 없음"
            };
        }
    }
}
