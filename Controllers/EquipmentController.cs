using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Models.Enums;
using TodoAPI.Services;
using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class EquipmentController : ControllerBase
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<EquipmentController> _logger;
        private readonly PagingService _pagingService;

        public EquipmentController(TodoDbContext context, ILogger<EquipmentController> logger, PagingService pagingService)
        {
            _context = context;
            _logger = logger;
            _pagingService = pagingService;
        }

        // GET: api/Equipment
        [HttpGet]
        public async Task<IActionResult> GetEquipment(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = "createdAt",
            [FromQuery] string? sortDirection = "desc",
            [FromQuery] EquipmentStatus? status = null,
            [FromQuery] EquipmentType? type = null,
            [FromQuery] string? searchTerm = null,
            [FromQuery] int? assignedToUserId = null,
            [FromQuery] string? department = null)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                _logger.LogInformation($"설비 목록 조회 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}, 페이지: {page}, 크기: {pageSize}");

                IQueryable<Equipment> query = _context.Equipment
                    .Include(e => e.AssignedToUser)
                    .Include(e => e.CreatedByUser);

                // 필터링
                if (status.HasValue)
                {
                    query = query.Where(e => e.Status == status.Value);
                }
                if (type.HasValue)
                {
                    query = query.Where(e => e.Type == type.Value);
                }
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query = query.Where(e => e.EquipmentCode.Contains(searchTerm) ||
                                            e.EquipmentName.Contains(searchTerm) ||
                                            (e.Description != null && e.Description.Contains(searchTerm)));
                }
                if (assignedToUserId.HasValue)
                {
                    query = query.Where(e => e.AssignedToUserId == assignedToUserId.Value);
                }
                if (!string.IsNullOrEmpty(department))
                {
                    query = query.Where(e => e.Department == department);
                }

                var pagingRequest = new PagingRequest
                {
                    Page = page,
                    PageSize = pageSize,
                    SortBy = sortBy,
                    SortDirection = sortDirection
                };

                var pagedResult = await _pagingService.GetPagedDataAsync(query, pagingRequest);

                var equipment = pagedResult.Data.Select(e => new EquipmentDto
                {
                    Id = e.Id,
                    EquipmentCode = e.EquipmentCode,
                    EquipmentName = e.EquipmentName,
                    Description = e.Description,
                    Type = e.Type,
                    TypeName = e.Type.ToString(),
                    Status = e.Status,
                    StatusName = e.Status.ToString(),
                    Manufacturer = e.Manufacturer,
                    Model = e.Model,
                    SerialNumber = e.SerialNumber,
                    InstallationDate = e.InstallationDate,
                    LastMaintenanceDate = e.LastMaintenanceDate,
                    NextMaintenanceDate = e.NextMaintenanceDate,
                    ExpectedLifetimeHours = e.ExpectedLifetimeHours,
                    CurrentOperatingHours = e.CurrentOperatingHours,
                    Location = e.Location,
                    Department = e.Department,
                    CreatedAt = e.CreatedAt,
                    UpdatedAt = e.UpdatedAt,
                    AssignedToUserId = e.AssignedToUserId,
                    AssignedToUserName = e.AssignedToUser?.Username,
                    CreatedByUserId = e.CreatedByUserId,
                    CreatedByUserName = e.CreatedByUser?.Username,
                    IsOperational = e.Status == EquipmentStatus.Operational,
                    IsMaintenanceDue = e.NextMaintenanceDate.HasValue && e.NextMaintenanceDate <= DateTime.Now.AddDays(7),
                    UtilizationRate = e.ExpectedLifetimeHours.HasValue && e.ExpectedLifetimeHours > 0 ? 
                        (double)e.CurrentOperatingHours / e.ExpectedLifetimeHours.Value * 100 : 0
                }).ToList();

                return Ok(new PagedResult<EquipmentDto>
                {
                    Items = equipment,
                    TotalCount = pagedResult.TotalCount,
                    Page = pagedResult.Page,
                    PageSize = pagedResult.PageSize,
                    TotalPages = pagedResult.TotalPages
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "설비 목록 조회 중 오류가 발생했습니다.");
                return StatusCode(500, "설비 목록 조회 중 오류가 발생했습니다.");
            }
        }

        // GET: api/Equipment/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetEquipmentById(int id)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                _logger.LogInformation($"설비 ID {id} 조회 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");

                var equipment = await _context.Equipment
                    .Include(e => e.AssignedToUser)
                    .Include(e => e.CreatedByUser)
                    .Include(e => e.MaintenanceRecords.OrderByDescending(m => m.CreatedAt))
                        .ThenInclude(m => m.AssignedToUser)
                    .Include(e => e.Failures.OrderByDescending(f => f.FailureDate))
                        .ThenInclude(f => f.AssignedToUser)
                    .Include(e => e.Attachments.OrderByDescending(a => a.UploadedAt))
                        .ThenInclude(a => a.User)
                    .FirstOrDefaultAsync(e => e.Id == id);

                if (equipment == null)
                {
                    return NotFound("설비를 찾을 수 없습니다.");
                }

                var equipmentDto = new EquipmentDto
                {
                    Id = equipment.Id,
                    EquipmentCode = equipment.EquipmentCode,
                    EquipmentName = equipment.EquipmentName,
                    Description = equipment.Description,
                    Type = equipment.Type,
                    TypeName = equipment.Type.ToString(),
                    Status = equipment.Status,
                    StatusName = equipment.Status.ToString(),
                    Manufacturer = equipment.Manufacturer,
                    Model = equipment.Model,
                    SerialNumber = equipment.SerialNumber,
                    InstallationDate = equipment.InstallationDate,
                    LastMaintenanceDate = equipment.LastMaintenanceDate,
                    NextMaintenanceDate = equipment.NextMaintenanceDate,
                    ExpectedLifetimeHours = equipment.ExpectedLifetimeHours,
                    CurrentOperatingHours = equipment.CurrentOperatingHours,
                    Location = equipment.Location,
                    Department = equipment.Department,
                    CreatedAt = equipment.CreatedAt,
                    UpdatedAt = equipment.UpdatedAt,
                    AssignedToUserId = equipment.AssignedToUserId,
                    AssignedToUserName = equipment.AssignedToUser?.Username,
                    CreatedByUserId = equipment.CreatedByUserId,
                    CreatedByUserName = equipment.CreatedByUser?.Username,
                    IsOperational = equipment.Status == EquipmentStatus.Operational,
                    IsMaintenanceDue = equipment.NextMaintenanceDate.HasValue && equipment.NextMaintenanceDate <= DateTime.Now.AddDays(7),
                    UtilizationRate = equipment.ExpectedLifetimeHours.HasValue && equipment.ExpectedLifetimeHours > 0 ? 
                        (double)equipment.CurrentOperatingHours / equipment.ExpectedLifetimeHours.Value * 100 : 0,
                    MaintenanceRecords = equipment.MaintenanceRecords.Select(m => new MaintenanceRecordDto
                    {
                        Id = m.Id,
                        Title = m.Title,
                        Description = m.Description,
                        Type = m.Type,
                        TypeName = m.Type.ToString(),
                        Status = m.Status,
                        StatusName = m.Status.ToString(),
                        ScheduledDate = m.ScheduledDate,
                        StartedDate = m.StartedDate,
                        CompletedDate = m.CompletedDate,
                        EstimatedDurationMinutes = m.EstimatedDurationMinutes,
                        ActualDurationMinutes = m.ActualDurationMinutes,
                        PartsUsed = m.PartsUsed,
                        Cost = m.Cost,
                        WorkPerformed = m.WorkPerformed,
                        Notes = m.Notes,
                        CreatedAt = m.CreatedAt,
                        AssignedToUserId = m.AssignedToUserId,
                        AssignedToUserName = m.AssignedToUser?.Username,
                        CreatedByUserId = m.CreatedByUserId,
                        CreatedByUserName = m.CreatedByUser?.Username,
                        IsCompleted = m.Status == MaintenanceStatus.Completed,
                        IsInProgress = m.Status == MaintenanceStatus.InProgress,
                        IsOverdue = m.ScheduledDate.HasValue && m.ScheduledDate < DateTime.Now && m.Status != MaintenanceStatus.Completed
                    }).ToList(),
                    Failures = equipment.Failures.Select(f => new EquipmentFailureDto
                    {
                        Id = f.Id,
                        Title = f.Title,
                        Description = f.Description,
                        Type = f.Type,
                        TypeName = f.Type.ToString(),
                        Severity = f.Severity,
                        SeverityName = f.Severity.ToString(),
                        FailureDate = f.FailureDate,
                        ResolvedDate = f.ResolvedDate,
                        RootCause = f.RootCause,
                        Resolution = f.Resolution,
                        PreventiveAction = f.PreventiveAction,
                        RepairCost = f.RepairCost,
                        DowntimeMinutes = f.DowntimeMinutes,
                        Notes = f.Notes,
                        CreatedAt = f.CreatedAt,
                        AssignedToUserId = f.AssignedToUserId,
                        AssignedToUserName = f.AssignedToUser?.Username,
                        ReportedByUserId = f.ReportedByUserId,
                        ReportedByUserName = f.ReportedByUser?.Username,
                        IsResolved = f.ResolvedDate.HasValue,
                        DaysSinceFailure = (DateTime.Now - f.FailureDate).Days
                    }).ToList(),
                    Attachments = equipment.Attachments.Select(a => new EquipmentAttachmentDto
                    {
                        Id = a.Id,
                        FileName = a.FileName,
                        FileSize = a.FileSize,
                        ContentType = a.ContentType,
                        Description = a.Description,
                        UploadedAt = a.UploadedAt,
                        UploadedByUserId = a.UploadedBy,
                        UploadedByUserName = a.User?.Username
                    }).ToList()
                };

                return Ok(equipmentDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"설비 ID {id} 조회 중 오류가 발생했습니다.");
                return StatusCode(500, "설비 조회 중 오류가 발생했습니다.");
            }
        }

        // POST: api/Equipment
        [HttpPost]
        public async Task<IActionResult> CreateEquipment([FromBody] CreateEquipmentRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                // 설비 코드 중복 확인
                var existingEquipment = await _context.Equipment
                    .FirstOrDefaultAsync(e => e.EquipmentCode == request.EquipmentCode);
                
                if (existingEquipment != null)
                {
                    return BadRequest("이미 존재하는 설비 코드입니다.");
                }

                var equipment = new Equipment
                {
                    EquipmentCode = request.EquipmentCode,
                    EquipmentName = request.EquipmentName,
                    Description = request.Description,
                    Type = request.Type,
                    Status = request.Status,
                    Manufacturer = request.Manufacturer,
                    Model = request.Model,
                    SerialNumber = request.SerialNumber,
                    InstallationDate = request.InstallationDate,
                    NextMaintenanceDate = request.NextMaintenanceDate,
                    ExpectedLifetimeHours = request.ExpectedLifetimeHours,
                    Location = request.Location,
                    Department = request.Department,
                    AssignedToUserId = request.AssignedToUserId,
                    CreatedByUserId = currentUserId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CurrentOperatingHours = 0
                };

                _context.Equipment.Add(equipment);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"설비 생성 완료: ID {equipment.Id}, 코드: {equipment.EquipmentCode}, 생성자: {currentUserId}");

                return CreatedAtAction(nameof(GetEquipmentById), new { id = equipment.Id }, equipment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "설비 생성 중 오류가 발생했습니다.");
                return StatusCode(500, "설비 생성 중 오류가 발생했습니다.");
            }
        }

        // PUT: api/Equipment/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEquipment(int id, [FromBody] UpdateEquipmentRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var equipment = await _context.Equipment.FindAsync(id);

                if (equipment == null)
                {
                    return NotFound("설비를 찾을 수 없습니다.");
                }

                // 설비 코드 중복 확인 (자신 제외)
                var existingEquipment = await _context.Equipment
                    .FirstOrDefaultAsync(e => e.EquipmentCode == request.EquipmentCode && e.Id != id);
                
                if (existingEquipment != null)
                {
                    return BadRequest("이미 존재하는 설비 코드입니다.");
                }

                equipment.EquipmentCode = request.EquipmentCode;
                equipment.EquipmentName = request.EquipmentName;
                equipment.Description = request.Description;
                equipment.Type = request.Type;
                equipment.Status = request.Status;
                equipment.Manufacturer = request.Manufacturer;
                equipment.Model = request.Model;
                equipment.SerialNumber = request.SerialNumber;
                equipment.InstallationDate = request.InstallationDate;
                equipment.NextMaintenanceDate = request.NextMaintenanceDate;
                equipment.ExpectedLifetimeHours = request.ExpectedLifetimeHours;
                equipment.Location = request.Location;
                equipment.Department = request.Department;
                equipment.AssignedToUserId = request.AssignedToUserId;
                equipment.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"설비 수정 완료: ID {equipment.Id}, 코드: {equipment.EquipmentCode}, 사용자: {currentUserId}");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"설비 ID {id} 수정 중 오류가 발생했습니다.");
                return StatusCode(500, "설비 수정 중 오류가 발생했습니다.");
            }
        }

        // PUT: api/Equipment/{id}/status
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateEquipmentStatus(int id, [FromBody] UpdateEquipmentStatusRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var equipment = await _context.Equipment.FindAsync(id);

                if (equipment == null)
                {
                    return NotFound("설비를 찾을 수 없습니다.");
                }

                equipment.Status = request.Status;
                equipment.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"설비 상태 변경 완료: ID {equipment.Id}, 새 상태: {request.Status}, 사용자: {currentUserId}");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"설비 ID {id} 상태 변경 중 오류가 발생했습니다.");
                return StatusCode(500, "설비 상태 변경 중 오류가 발생했습니다.");
            }
        }

        // PUT: api/Equipment/{id}/operating-hours
        [HttpPut("{id}/operating-hours")]
        public async Task<IActionResult> UpdateOperatingHours(int id, [FromBody] UpdateOperatingHoursRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var equipment = await _context.Equipment.FindAsync(id);

                if (equipment == null)
                {
                    return NotFound("설비를 찾을 수 없습니다.");
                }

                equipment.CurrentOperatingHours = request.CurrentOperatingHours;
                equipment.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"설비 가동시간 업데이트 완료: ID {equipment.Id}, 가동시간: {request.CurrentOperatingHours}, 사용자: {currentUserId}");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"설비 ID {id} 가동시간 업데이트 중 오류가 발생했습니다.");
                return StatusCode(500, "설비 가동시간 업데이트 중 오류가 발생했습니다.");
            }
        }

        // DELETE: api/Equipment/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEquipment(int id)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");

                var equipment = await _context.Equipment.FindAsync(id);

                if (equipment == null)
                {
                    return NotFound("설비를 찾을 수 없습니다.");
                }

                // 권한 체크 (생성자 또는 관리자)
                if (equipment.CreatedByUserId != currentUserId && !isAdmin)
                {
                    return Forbid("설비를 삭제할 권한이 없습니다.");
                }

                _context.Equipment.Remove(equipment);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"설비 삭제 완료: ID {equipment.Id}, 코드: {equipment.EquipmentCode}, 사용자: {currentUserId}");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"설비 ID {id} 삭제 중 오류가 발생했습니다.");
                return StatusCode(500, "설비 삭제 중 오류가 발생했습니다.");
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

    // DTOs
    public class EquipmentDto
    {
        public int Id { get; set; }
        public string EquipmentCode { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public EquipmentType Type { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public EquipmentStatus Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string? Manufacturer { get; set; }
        public string? Model { get; set; }
        public string? SerialNumber { get; set; }
        public DateTime? InstallationDate { get; set; }
        public DateTime? LastMaintenanceDate { get; set; }
        public DateTime? NextMaintenanceDate { get; set; }
        public int? ExpectedLifetimeHours { get; set; }
        public int CurrentOperatingHours { get; set; }
        public string? Location { get; set; }
        public string? Department { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int? AssignedToUserId { get; set; }
        public string? AssignedToUserName { get; set; }
        public int CreatedByUserId { get; set; }
        public string? CreatedByUserName { get; set; }
        public bool IsOperational { get; set; }
        public bool IsMaintenanceDue { get; set; }
        public double UtilizationRate { get; set; }
        public List<MaintenanceRecordDto>? MaintenanceRecords { get; set; }
        public List<EquipmentFailureDto>? Failures { get; set; }
        public List<EquipmentAttachmentDto>? Attachments { get; set; }
    }

    public class MaintenanceRecordDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public MaintenanceType Type { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public MaintenanceStatus Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime? ScheduledDate { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public int? EstimatedDurationMinutes { get; set; }
        public int? ActualDurationMinutes { get; set; }
        public string? PartsUsed { get; set; }
        public decimal? Cost { get; set; }
        public string? WorkPerformed { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? AssignedToUserId { get; set; }
        public string? AssignedToUserName { get; set; }
        public int CreatedByUserId { get; set; }
        public string? CreatedByUserName { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsInProgress { get; set; }
        public bool IsOverdue { get; set; }
    }

    public class EquipmentFailureDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public FailureType Type { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public FailureSeverity Severity { get; set; }
        public string SeverityName { get; set; } = string.Empty;
        public DateTime FailureDate { get; set; }
        public DateTime? ResolvedDate { get; set; }
        public string? RootCause { get; set; }
        public string? Resolution { get; set; }
        public string? PreventiveAction { get; set; }
        public decimal? RepairCost { get; set; }
        public int? DowntimeMinutes { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? AssignedToUserId { get; set; }
        public string? AssignedToUserName { get; set; }
        public int ReportedByUserId { get; set; }
        public string? ReportedByUserName { get; set; }
        public bool IsResolved { get; set; }
        public int DaysSinceFailure { get; set; }
    }

    public class EquipmentAttachmentDto
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime UploadedAt { get; set; }
        public int UploadedByUserId { get; set; }
        public string? UploadedByUserName { get; set; }
    }

    public class CreateEquipmentRequest
    {
        [Required(ErrorMessage = "설비 코드는 필수입니다.")]
        [StringLength(50, ErrorMessage = "설비 코드는 50자를 초과할 수 없습니다.")]
        public string EquipmentCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "설비명은 필수입니다.")]
        [StringLength(200, ErrorMessage = "설비명은 200자를 초과할 수 없습니다.")]
        public string EquipmentName { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "설명은 500자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "설비 타입은 필수입니다.")]
        public EquipmentType Type { get; set; }

        [Required(ErrorMessage = "설비 상태는 필수입니다.")]
        public EquipmentStatus Status { get; set; }

        [StringLength(100, ErrorMessage = "제조사는 100자를 초과할 수 없습니다.")]
        public string? Manufacturer { get; set; }

        [StringLength(100, ErrorMessage = "모델명은 100자를 초과할 수 없습니다.")]
        public string? Model { get; set; }

        [StringLength(50, ErrorMessage = "시리얼 번호는 50자를 초과할 수 없습니다.")]
        public string? SerialNumber { get; set; }

        public DateTime? InstallationDate { get; set; }
        public DateTime? NextMaintenanceDate { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "예상 수명(시간)은 0 이상이어야 합니다.")]
        public int? ExpectedLifetimeHours { get; set; }

        [StringLength(200, ErrorMessage = "위치는 200자를 초과할 수 없습니다.")]
        public string? Location { get; set; }

        [StringLength(100, ErrorMessage = "담당 부서는 100자를 초과할 수 없습니다.")]
        public string? Department { get; set; }

        public int? AssignedToUserId { get; set; }
    }

    public class UpdateEquipmentRequest
    {
        [Required(ErrorMessage = "설비 코드는 필수입니다.")]
        [StringLength(50, ErrorMessage = "설비 코드는 50자를 초과할 수 없습니다.")]
        public string EquipmentCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "설비명은 필수입니다.")]
        [StringLength(200, ErrorMessage = "설비명은 200자를 초과할 수 없습니다.")]
        public string EquipmentName { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "설명은 500자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "설비 타입은 필수입니다.")]
        public EquipmentType Type { get; set; }

        [Required(ErrorMessage = "설비 상태는 필수입니다.")]
        public EquipmentStatus Status { get; set; }

        [StringLength(100, ErrorMessage = "제조사는 100자를 초과할 수 없습니다.")]
        public string? Manufacturer { get; set; }

        [StringLength(100, ErrorMessage = "모델명은 100자를 초과할 수 없습니다.")]
        public string? Model { get; set; }

        [StringLength(50, ErrorMessage = "시리얼 번호는 50자를 초과할 수 없습니다.")]
        public string? SerialNumber { get; set; }

        public DateTime? InstallationDate { get; set; }
        public DateTime? NextMaintenanceDate { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "예상 수명(시간)은 0 이상이어야 합니다.")]
        public int? ExpectedLifetimeHours { get; set; }

        [StringLength(200, ErrorMessage = "위치는 200자를 초과할 수 없습니다.")]
        public string? Location { get; set; }

        [StringLength(100, ErrorMessage = "담당 부서는 100자를 초과할 수 없습니다.")]
        public string? Department { get; set; }

        public int? AssignedToUserId { get; set; }
    }

    public class UpdateEquipmentStatusRequest
    {
        [Required(ErrorMessage = "상태는 필수입니다.")]
        public EquipmentStatus Status { get; set; }
    }

    public class UpdateOperatingHoursRequest
    {
        [Required(ErrorMessage = "현재 가동시간은 필수입니다.")]
        [Range(0, int.MaxValue, ErrorMessage = "가동시간은 0 이상이어야 합니다.")]
        public int CurrentOperatingHours { get; set; }
    }
}
