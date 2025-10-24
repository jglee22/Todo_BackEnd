using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Models.Enums;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class WorkOrderController : ControllerBase
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<WorkOrderController> _logger;

        public WorkOrderController(TodoDbContext context, ILogger<WorkOrderController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/WorkOrder
        [HttpGet]
        public async Task<IActionResult> GetWorkOrders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? status = null,
            [FromQuery] string? priority = null,
            [FromQuery] string? sortBy = "createdAt",
            [FromQuery] string? sortOrder = "desc")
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

                // 상태 필터
                if (!string.IsNullOrEmpty(status) && Enum.TryParse<WorkOrderStatus>(status, true, out var statusEnum))
                {
                    query = query.Where(w => w.Status == statusEnum);
                }

                // 우선순위 필터
                if (!string.IsNullOrEmpty(priority) && Enum.TryParse<WorkOrderPriority>(priority, true, out var priorityEnum))
                {
                    query = query.Where(w => w.Priority == priorityEnum);
                }

                // 정렬
                query = sortBy.ToLower() switch
                {
                    "duedate" => sortOrder.ToLower() == "asc" ? query.OrderBy(w => w.DueDate) : query.OrderByDescending(w => w.DueDate),
                    "priority" => sortOrder.ToLower() == "asc" ? query.OrderBy(w => w.Priority) : query.OrderByDescending(w => w.Priority),
                    "status" => sortOrder.ToLower() == "asc" ? query.OrderBy(w => w.Status) : query.OrderByDescending(w => w.Status),
                    "productname" => sortOrder.ToLower() == "asc" ? query.OrderBy(w => w.ProductName) : query.OrderByDescending(w => w.ProductName),
                    _ => sortOrder.ToLower() == "asc" ? query.OrderBy(w => w.CreatedAt) : query.OrderByDescending(w => w.CreatedAt)
                };

                var totalCount = await query.CountAsync();
                var workOrders = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(w => new
                    {
                        w.Id,
                        w.OrderNumber,
                        w.ProductName,
                        w.Description,
                        w.Status,
                        w.Priority,
                        w.PlannedQuantity,
                        w.CompletedQuantity,
                        w.DefectiveQuantity,
                        w.StartDate,
                        w.DueDate,
                        w.CompletedDate,
                        w.CreatedAt,
                        w.UpdatedAt,
                        w.ProgressPercentage,
                        w.RemainingQuantity,
                        w.IsCompleted,
                        w.IsOverdue,
                        AssignedToUser = new { w.AssignedToUser.Id, w.AssignedToUser.Username, w.AssignedToUser.FirstName, w.AssignedToUser.LastName },
                        CreatedByUser = new { w.CreatedByUser.Id, w.CreatedByUser.Username, w.CreatedByUser.FirstName, w.CreatedByUser.LastName }
                    })
                    .ToListAsync();

                _logger.LogInformation($"작업 지시서 목록 조회 - 사용자: {currentUserId}, 관리자: {isAdmin}, 페이지: {page}, 크기: {pageSize}");

                return Ok(new
                {
                    workOrders,
                    totalCount,
                    page,
                    pageSize,
                    totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "작업 지시서 목록 조회 실패");
                return StatusCode(500, "작업 지시서 목록 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/WorkOrder/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetWorkOrder(int id)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var workOrder = await _context.WorkOrders
                    .Include(w => w.AssignedToUser)
                    .Include(w => w.CreatedByUser)
                    .Include(w => w.Steps.OrderBy(s => s.Sequence))
                    .Include(w => w.QualityChecks.OrderByDescending(q => q.CheckedAt))
                    .Include(w => w.Attachments.OrderByDescending(a => a.UploadedAt))
                    .FirstOrDefaultAsync(w => w.Id == id);

                if (workOrder == null)
                {
                    return NotFound("작업 지시서를 찾을 수 없습니다.");
                }

                // 권한 체크
                if (!isAdmin && workOrder.AssignedToUserId != currentUserId && workOrder.CreatedByUserId != currentUserId)
                {
                    return Forbid("작업 지시서를 조회할 권한이 없습니다.");
                }

                _logger.LogInformation($"작업 지시서 조회 - ID: {id}, 사용자: {currentUserId}, 관리자: {isAdmin}");

                return Ok(new
                {
                    workOrder.Id,
                    workOrder.OrderNumber,
                    workOrder.ProductName,
                    workOrder.Description,
                    workOrder.Status,
                    workOrder.Priority,
                    workOrder.PlannedQuantity,
                    workOrder.CompletedQuantity,
                    workOrder.DefectiveQuantity,
                    workOrder.StartDate,
                    workOrder.DueDate,
                    workOrder.CompletedDate,
                    workOrder.CreatedAt,
                    workOrder.UpdatedAt,
                    workOrder.ProgressPercentage,
                    workOrder.RemainingQuantity,
                    workOrder.IsCompleted,
                    workOrder.IsOverdue,
                    AssignedToUser = new { workOrder.AssignedToUser.Id, workOrder.AssignedToUser.Username, workOrder.AssignedToUser.FirstName, workOrder.AssignedToUser.LastName },
                    CreatedByUser = new { workOrder.CreatedByUser.Id, workOrder.CreatedByUser.Username, workOrder.CreatedByUser.FirstName, workOrder.CreatedByUser.LastName },
                    Steps = workOrder.Steps.Select(s => new
                    {
                        s.Id,
                        s.StepName,
                        s.Description,
                        s.Sequence,
                        s.EstimatedMinutes,
                        s.ActualMinutes,
                        s.Status,
                        s.StartedAt,
                        s.CompletedAt,
                        s.CreatedAt,
                        s.IsCompleted,
                        s.IsInProgress,
                        s.Duration,
                        AssignedToUser = new { s.AssignedToUser.Id, s.AssignedToUser.Username, s.AssignedToUser.FirstName, s.AssignedToUser.LastName }
                    }),
                    QualityChecks = workOrder.QualityChecks.Select(q => new
                    {
                        q.Id,
                        q.CheckItem,
                        q.Standard,
                        q.Type,
                        q.Result,
                        q.MeasuredValue,
                        q.Notes,
                        q.CheckedAt,
                        q.IsPassed,
                        q.IsFailed,
                        q.IsPending,
                        CheckedByUser = new { q.CheckedByUser.Id, q.CheckedByUser.Username, q.CheckedByUser.FirstName, q.CheckedByUser.LastName }
                    }),
                    Attachments = workOrder.Attachments.Select(a => new
                    {
                        a.Id,
                        a.FileName,
                        a.FileSize,
                        a.ContentType,
                        a.UploadedAt,
                        UploadedBy = new { a.User.Id, a.User.Username, a.User.FirstName, a.User.LastName }
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"작업 지시서 조회 실패: ID {id}");
                return StatusCode(500, "작업 지시서 조회 중 오류가 발생했습니다.");
            }
        }

        // POST: api/WorkOrder
        [HttpPost]
        public async Task<IActionResult> CreateWorkOrder([FromBody] CreateWorkOrderRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // 작업 지시서 번호 중복 체크
                if (await _context.WorkOrders.AnyAsync(w => w.OrderNumber == request.OrderNumber))
                {
                    return BadRequest("이미 존재하는 작업 지시서 번호입니다.");
                }

                // 담당자 존재 확인
                var assignedUser = await _context.Users.FindAsync(request.AssignedToUserId);
                if (assignedUser == null)
                {
                    return BadRequest("담당자를 찾을 수 없습니다.");
                }

                var workOrder = new WorkOrder
                {
                    OrderNumber = request.OrderNumber,
                    ProductName = request.ProductName,
                    Description = request.Description,
                    Status = WorkOrderStatus.Pending,
                    Priority = request.Priority,
                    PlannedQuantity = request.PlannedQuantity,
                    CompletedQuantity = 0,
                    DefectiveQuantity = 0,
                    StartDate = request.StartDate,
                    DueDate = request.DueDate,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    AssignedToUserId = request.AssignedToUserId,
                    CreatedByUserId = currentUserId
                };

                _context.WorkOrders.Add(workOrder);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"작업 지시서 생성 완료: {workOrder.OrderNumber}, ID: {workOrder.Id}, 생성자: {currentUserId}");

                return CreatedAtAction(nameof(GetWorkOrder), new { id = workOrder.Id }, new
                {
                    workOrder.Id,
                    workOrder.OrderNumber,
                    workOrder.ProductName,
                    workOrder.Status,
                    workOrder.Priority,
                    workOrder.PlannedQuantity,
                    workOrder.CreatedAt,
                    message = "작업 지시서가 성공적으로 생성되었습니다."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "작업 지시서 생성 실패");
                return StatusCode(500, "작업 지시서 생성 중 오류가 발생했습니다.");
            }
        }

        // PUT: api/WorkOrder/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateWorkOrder(int id, [FromBody] UpdateWorkOrderRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var workOrder = await _context.WorkOrders.FindAsync(id);
                if (workOrder == null)
                {
                    return NotFound("작업 지시서를 찾을 수 없습니다.");
                }

                // 권한 체크 (생성자이거나 관리자)
                if (!isAdmin && workOrder.CreatedByUserId != currentUserId)
                {
                    return Forbid("작업 지시서를 수정할 권한이 없습니다.");
                }

                // 작업 지시서 번호 중복 체크 (자신 제외)
                if (request.OrderNumber != workOrder.OrderNumber && 
                    await _context.WorkOrders.AnyAsync(w => w.OrderNumber == request.OrderNumber))
                {
                    return BadRequest("이미 존재하는 작업 지시서 번호입니다.");
                }

                // 담당자 존재 확인
                var assignedUser = await _context.Users.FindAsync(request.AssignedToUserId);
                if (assignedUser == null)
                {
                    return BadRequest("담당자를 찾을 수 없습니다.");
                }

                workOrder.OrderNumber = request.OrderNumber;
                workOrder.ProductName = request.ProductName;
                workOrder.Description = request.Description;
                workOrder.Priority = request.Priority;
                workOrder.PlannedQuantity = request.PlannedQuantity;
                workOrder.StartDate = request.StartDate;
                workOrder.DueDate = request.DueDate;
                workOrder.AssignedToUserId = request.AssignedToUserId;
                workOrder.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"작업 지시서 수정 완료: {workOrder.OrderNumber}, ID: {workOrder.Id}, 수정자: {currentUserId}");

                return Ok(new
                {
                    workOrder.Id,
                    workOrder.OrderNumber,
                    workOrder.ProductName,
                    workOrder.Status,
                    workOrder.Priority,
                    workOrder.PlannedQuantity,
                    workOrder.UpdatedAt,
                    message = "작업 지시서가 성공적으로 수정되었습니다."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"작업 지시서 수정 실패: ID {id}");
                return StatusCode(500, "작업 지시서 수정 중 오류가 발생했습니다.");
            }
        }

        // PUT: api/WorkOrder/{id}/status
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateWorkOrderStatus(int id, [FromBody] UpdateWorkOrderStatusRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var workOrder = await _context.WorkOrders.FindAsync(id);
                if (workOrder == null)
                {
                    return NotFound("작업 지시서를 찾을 수 없습니다.");
                }

                // 권한 체크 (담당자이거나 관리자)
                if (!isAdmin && workOrder.AssignedToUserId != currentUserId)
                {
                    return Forbid("작업 지시서 상태를 변경할 권한이 없습니다.");
                }

                var oldStatus = workOrder.Status;
                workOrder.Status = request.Status;
                workOrder.UpdatedAt = DateTime.Now;

                // 상태별 특별 처리
                switch (request.Status)
                {
                    case WorkOrderStatus.InProgress:
                        if (workOrder.StartDate == null)
                        {
                            workOrder.StartDate = DateTime.Now;
                        }
                        break;
                    case WorkOrderStatus.Completed:
                        workOrder.CompletedDate = DateTime.Now;
                        break;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation($"작업 지시서 상태 변경: {workOrder.OrderNumber}, {oldStatus} -> {request.Status}, 사용자: {currentUserId}");

                return Ok(new
                {
                    workOrder.Id,
                    workOrder.Status,
                    workOrder.StartDate,
                    workOrder.CompletedDate,
                    workOrder.UpdatedAt,
                    message = $"작업 지시서 상태가 {GetStatusDisplayName(request.Status)}로 변경되었습니다."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"작업 지시서 상태 변경 실패: ID {id}");
                return StatusCode(500, "작업 지시서 상태 변경 중 오류가 발생했습니다.");
            }
        }

        // PUT: api/WorkOrder/{id}/quantity
        [HttpPut("{id}/quantity")]
        public async Task<IActionResult> UpdateWorkOrderQuantity(int id, [FromBody] UpdateWorkOrderQuantityRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var workOrder = await _context.WorkOrders.FindAsync(id);
                if (workOrder == null)
                {
                    return NotFound("작업 지시서를 찾을 수 없습니다.");
                }

                // 권한 체크 (담당자이거나 관리자)
                if (!isAdmin && workOrder.AssignedToUserId != currentUserId)
                {
                    return Forbid("작업 지시서 수량을 변경할 권한이 없습니다.");
                }

                workOrder.CompletedQuantity = request.CompletedQuantity;
                workOrder.DefectiveQuantity = request.DefectiveQuantity;
                workOrder.UpdatedAt = DateTime.Now;

                // 완료 수량이 계획 수량에 도달하면 자동 완료
                if (workOrder.CompletedQuantity >= workOrder.PlannedQuantity && workOrder.Status != WorkOrderStatus.Completed)
                {
                    workOrder.Status = WorkOrderStatus.Completed;
                    workOrder.CompletedDate = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation($"작업 지시서 수량 업데이트: {workOrder.OrderNumber}, 완료: {workOrder.CompletedQuantity}, 불량: {workOrder.DefectiveQuantity}, 사용자: {currentUserId}");

                return Ok(new
                {
                    workOrder.Id,
                    workOrder.CompletedQuantity,
                    workOrder.DefectiveQuantity,
                    workOrder.ProgressPercentage,
                    workOrder.Status,
                    workOrder.CompletedDate,
                    workOrder.UpdatedAt,
                    message = "작업 지시서 수량이 성공적으로 업데이트되었습니다."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"작업 지시서 수량 업데이트 실패: ID {id}");
                return StatusCode(500, "작업 지시서 수량 업데이트 중 오류가 발생했습니다.");
            }
        }

        // DELETE: api/WorkOrder/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWorkOrder(int id)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var workOrder = await _context.WorkOrders.FindAsync(id);
                if (workOrder == null)
                {
                    return NotFound("작업 지시서를 찾을 수 없습니다.");
                }

                // 권한 체크 (생성자이거나 관리자)
                if (!isAdmin && workOrder.CreatedByUserId != currentUserId)
                {
                    return Forbid("작업 지시서를 삭제할 권한이 없습니다.");
                }

                _context.WorkOrders.Remove(workOrder);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"작업 지시서 삭제 완료: {workOrder.OrderNumber}, ID: {workOrder.Id}, 삭제자: {currentUserId}");

                return Ok(new { message = "작업 지시서가 성공적으로 삭제되었습니다." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"작업 지시서 삭제 실패: ID {id}");
                return StatusCode(500, "작업 지시서 삭제 중 오류가 발생했습니다.");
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
    }

    // DTO 클래스들
    public class CreateWorkOrderRequest
    {
        [Required(ErrorMessage = "작업 지시서 번호는 필수입니다.")]
        [StringLength(50, ErrorMessage = "작업 지시서 번호는 50자를 초과할 수 없습니다.")]
        public string OrderNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "제품명은 필수입니다.")]
        [StringLength(200, ErrorMessage = "제품명은 200자를 초과할 수 없습니다.")]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "제품 설명은 500자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Medium;

        [Range(1, int.MaxValue, ErrorMessage = "계획 수량은 1 이상이어야 합니다.")]
        public int PlannedQuantity { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? DueDate { get; set; }

        [Required(ErrorMessage = "담당자는 필수입니다.")]
        public int AssignedToUserId { get; set; }
    }

    public class UpdateWorkOrderRequest
    {
        [Required(ErrorMessage = "작업 지시서 번호는 필수입니다.")]
        [StringLength(50, ErrorMessage = "작업 지시서 번호는 50자를 초과할 수 없습니다.")]
        public string OrderNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "제품명은 필수입니다.")]
        [StringLength(200, ErrorMessage = "제품명은 200자를 초과할 수 없습니다.")]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "제품 설명은 500자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Medium;

        [Range(1, int.MaxValue, ErrorMessage = "계획 수량은 1 이상이어야 합니다.")]
        public int PlannedQuantity { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? DueDate { get; set; }

        [Required(ErrorMessage = "담당자는 필수입니다.")]
        public int AssignedToUserId { get; set; }
    }

    public class UpdateWorkOrderStatusRequest
    {
        [Required(ErrorMessage = "상태는 필수입니다.")]
        public WorkOrderStatus Status { get; set; }
    }

    public class UpdateWorkOrderQuantityRequest
    {
        [Range(0, int.MaxValue, ErrorMessage = "완료 수량은 0 이상이어야 합니다.")]
        public int CompletedQuantity { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "불량 수량은 0 이상이어야 합니다.")]
        public int DefectiveQuantity { get; set; }
    }
}
