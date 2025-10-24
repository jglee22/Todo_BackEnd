using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Models.Enums;

namespace TodoAPI.Services
{
    public class SeedDataService
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<SeedDataService> _logger;

        public SeedDataService(TodoDbContext context, ILogger<SeedDataService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task SeedDataAsync()
        {
            try
            {
                // 기존 데이터가 있는지 확인
                if (await _context.Users.AnyAsync())
                {
                    _logger.LogInformation("이미 데이터가 존재합니다. 시드 데이터 생성을 건너뜁니다.");
                    return;
                }

                _logger.LogInformation("샘플 데이터 생성을 시작합니다...");

                // 1. 사용자 데이터 생성
                await SeedUsersAsync();

                // 2. Todo 데이터 생성
                await SeedTodosAsync();

                // 3. WorkOrder 데이터 생성
                await SeedWorkOrdersAsync();

                // 4. Equipment 데이터 생성
                await SeedEquipmentAsync();

                // 5. MaintenanceRecord 데이터 생성
                await SeedMaintenanceRecordsAsync();

                // 6. EquipmentFailure 데이터 생성
                await SeedEquipmentFailuresAsync();

                _logger.LogInformation("샘플 데이터 생성이 완료되었습니다.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "샘플 데이터 생성 중 오류가 발생했습니다.");
                throw;
            }
        }

        private async Task SeedUsersAsync()
        {
            // 이미 사용자가 있는지 확인
            if (await _context.Users.AnyAsync())
            {
                _logger.LogInformation("사용자 데이터가 이미 존재합니다. 건너뜁니다.");
                return;
            }

            var users = new List<User>
            {
                new User
                {
                    Username = "admin",
                    Email = "admin@company.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                    FirstName = "관리자",
                    LastName = "시스템",
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-30),
                    LastLoginAt = DateTime.Now.AddDays(-1)
                },
                new User
                {
                    Username = "kim.manager",
                    Email = "kim.manager@company.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
                    FirstName = "김",
                    LastName = "매니저",
                    Role = UserRole.User,
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-25),
                    LastLoginAt = DateTime.Now.AddHours(-2)
                },
                new User
                {
                    Username = "lee.operator",
                    Email = "lee.operator@company.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
                    FirstName = "이",
                    LastName = "오퍼레이터",
                    Role = UserRole.User,
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-20),
                    LastLoginAt = DateTime.Now.AddHours(-5)
                },
                new User
                {
                    Username = "park.engineer",
                    Email = "park.engineer@company.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
                    FirstName = "박",
                    LastName = "엔지니어",
                    Role = UserRole.User,
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-15),
                    LastLoginAt = DateTime.Now.AddHours(-1)
                },
                new User
                {
                    Username = "choi.technician",
                    Email = "choi.technician@company.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
                    FirstName = "최",
                    LastName = "기술자",
                    Role = UserRole.User,
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-10),
                    LastLoginAt = DateTime.Now.AddMinutes(-30)
                }
            };

            _context.Users.AddRange(users);
            await _context.SaveChangesAsync();
            _logger.LogInformation($"{users.Count}명의 사용자 데이터가 생성되었습니다.");
        }

        private async Task SeedTodosAsync()
        {
            var users = await _context.Users.ToListAsync();
            var admin = users.First(u => u.Role == UserRole.Admin);
            var kim = users.First(u => u.Username == "kim.manager");
            var lee = users.First(u => u.Username == "lee.operator");
            var park = users.First(u => u.Username == "park.engineer");
            var choi = users.First(u => u.Username == "choi.technician");

            var todos = new List<Todo>
            {
                // 완료된 Todo들
                new Todo
                {
                    Title = "제품 설계 검토 완료",
                    Description = "신제품 설계안 검토 및 승인",
                    Status = TodoStatus.NotStarted,
                    Priority = Priority.High,
                    Category = Category.Work,
                    IsCompleted = true,
                    StartDate = DateTime.Now.AddDays(-15),
                    DueDate = DateTime.Now.AddDays(-10),
                    UserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-20),
                    UpdatedAt = DateTime.Now.AddDays(-10)
                },
                new Todo
                {
                    Title = "생산 라인 점검",
                    Description = "A라인 정기 점검 및 보수",
                    Status = TodoStatus.NotStarted,
                    Priority = Priority.Medium,
                    Category = Category.Work,
                    IsCompleted = true,
                    StartDate = DateTime.Now.AddDays(-12),
                    DueDate = DateTime.Now.AddDays(-8),
                    UserId = lee.Id,
                    CreatedAt = DateTime.Now.AddDays(-15),
                    UpdatedAt = DateTime.Now.AddDays(-8)
                },
                new Todo
                {
                    Title = "품질 검사 기준 수립",
                    Description = "신제품 품질 검사 기준 및 절차 수립",
                    Status = TodoStatus.NotStarted,
                    Priority = Priority.High,
                    Category = Category.Work,
                    IsCompleted = true,
                    StartDate = DateTime.Now.AddDays(-10),
                    DueDate = DateTime.Now.AddDays(-5),
                    UserId = park.Id,
                    CreatedAt = DateTime.Now.AddDays(-12),
                    UpdatedAt = DateTime.Now.AddDays(-5)
                },

                // 진행중인 Todo들
                new Todo
                {
                    Title = "신제품 프로토타입 제작",
                    Description = "설계안 기반 프로토타입 제작 및 테스트",
                    Status = TodoStatus.InProgress,
                    Priority = Priority.High,
                    Category = Category.Work,
                    IsCompleted = false,
                    StartDate = DateTime.Now.AddDays(-5),
                    DueDate = DateTime.Now.AddDays(5),
                    UserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-8),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                },
                new Todo
                {
                    Title = "설비 정비 스케줄 수립",
                    Description = "다음 분기 설비 정비 계획 수립",
                    Status = TodoStatus.InProgress,
                    Priority = Priority.Medium,
                    Category = Category.Work,
                    IsCompleted = false,
                    StartDate = DateTime.Now.AddDays(-3),
                    DueDate = DateTime.Now.AddDays(7),
                    UserId = lee.Id,
                    CreatedAt = DateTime.Now.AddDays(-5),
                    UpdatedAt = DateTime.Now.AddHours(-2)
                },

                // 대기중인 Todo들
                new Todo
                {
                    Title = "안전 교육 실시",
                    Description = "신입 직원 안전 교육 프로그램 진행",
                    Status = TodoStatus.NotStarted,
                    Priority = Priority.Medium,
                    Category = Category.Education,
                    IsCompleted = false,
                    StartDate = DateTime.Now.AddDays(3),
                    DueDate = DateTime.Now.AddDays(10),
                    UserId = park.Id,
                    CreatedAt = DateTime.Now.AddDays(-2),
                    UpdatedAt = DateTime.Now.AddDays(-2)
                },
                new Todo
                {
                    Title = "재고 관리 시스템 업데이트",
                    Description = "기존 재고 관리 시스템 기능 개선",
                    Status = TodoStatus.NotStarted,
                    Priority = Priority.Low,
                    Category = Category.Work,
                    IsCompleted = false,
                    StartDate = DateTime.Now.AddDays(5),
                    DueDate = DateTime.Now.AddDays(15),
                    UserId = choi.Id,
                    CreatedAt = DateTime.Now.AddDays(-1),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                },

                // 지연된 Todo들
                new Todo
                {
                    Title = "공급업체 계약 갱신",
                    Description = "주요 공급업체와의 계약 갱신 협의",
                    Status = TodoStatus.InProgress,
                    Priority = Priority.High,
                    Category = Category.Work,
                    IsCompleted = false,
                    StartDate = DateTime.Now.AddDays(-20),
                    DueDate = DateTime.Now.AddDays(-5), // 지연됨
                    UserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-25),
                    UpdatedAt = DateTime.Now.AddDays(-3)
                },
                new Todo
                {
                    Title = "환경 인증 심사 준비",
                    Description = "ISO 14001 환경 인증 심사 준비",
                    Status = TodoStatus.OnHold,
                    Priority = Priority.Medium,
                    Category = Category.Work,
                    IsCompleted = false,
                    StartDate = DateTime.Now.AddDays(-15),
                    DueDate = DateTime.Now.AddDays(-2), // 지연됨
                    UserId = park.Id,
                    CreatedAt = DateTime.Now.AddDays(-18),
                    UpdatedAt = DateTime.Now.AddDays(-5)
                }
            };

            _context.Todos.AddRange(todos);
            await _context.SaveChangesAsync();
            _logger.LogInformation($"{todos.Count}개의 Todo 데이터가 생성되었습니다.");
        }

        private async Task SeedWorkOrdersAsync()
        {
            var users = await _context.Users.ToListAsync();
            var kim = users.First(u => u.Username == "kim.manager");
            var lee = users.First(u => u.Username == "lee.operator");
            var park = users.First(u => u.Username == "park.engineer");
            var choi = users.First(u => u.Username == "choi.technician");

            var workOrders = new List<WorkOrder>
            {
                // 완료된 작업지시서
                new WorkOrder
                {
                    OrderNumber = "WO-2024-001",
                    ProductName = "스마트폰 케이스",
                    Description = "고급 소재 스마트폰 케이스 제작",
                    Status = WorkOrderStatus.Completed,
                    Priority = WorkOrderPriority.High,
                    PlannedQuantity = 1000,
                    CompletedQuantity = 1000,
                    DefectiveQuantity = 15,
                    StartDate = DateTime.Now.AddDays(-20),
                    DueDate = DateTime.Now.AddDays(-10),
                    CompletedDate = DateTime.Now.AddDays(-10),
                    AssignedToUserId = kim.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-25),
                    UpdatedAt = DateTime.Now.AddDays(-10)
                },
                new WorkOrder
                {
                    OrderNumber = "WO-2024-002",
                    ProductName = "무선 이어폰",
                    Description = "노이즈 캔슬링 무선 이어폰 제작",
                    Status = WorkOrderStatus.Completed,
                    Priority = WorkOrderPriority.Medium,
                    PlannedQuantity = 500,
                    CompletedQuantity = 500,
                    DefectiveQuantity = 8,
                    StartDate = DateTime.Now.AddDays(-15),
                    DueDate = DateTime.Now.AddDays(-5),
                    CompletedDate = DateTime.Now.AddDays(-5),
                    AssignedToUserId = lee.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-18),
                    UpdatedAt = DateTime.Now.AddDays(-5)
                },

                // 진행중인 작업지시서
                new WorkOrder
                {
                    OrderNumber = "WO-2024-003",
                    ProductName = "스마트 워치",
                    Description = "건강 모니터링 기능 스마트 워치 제작",
                    Status = WorkOrderStatus.InProgress,
                    Priority = WorkOrderPriority.High,
                    PlannedQuantity = 800,
                    CompletedQuantity = 320,
                    DefectiveQuantity = 5,
                    StartDate = DateTime.Now.AddDays(-10),
                    DueDate = DateTime.Now.AddDays(5),
                    AssignedToUserId = park.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-12),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                },
                new WorkOrder
                {
                    OrderNumber = "WO-2024-004",
                    ProductName = "태블릿 PC",
                    Description = "교육용 태블릿 PC 제작",
                    Status = WorkOrderStatus.InProgress,
                    Priority = WorkOrderPriority.Medium,
                    PlannedQuantity = 300,
                    CompletedQuantity = 120,
                    DefectiveQuantity = 2,
                    StartDate = DateTime.Now.AddDays(-8),
                    DueDate = DateTime.Now.AddDays(7),
                    AssignedToUserId = choi.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-10),
                    UpdatedAt = DateTime.Now.AddHours(-3)
                },

                // 대기중인 작업지시서
                new WorkOrder
                {
                    OrderNumber = "WO-2024-005",
                    ProductName = "게이밍 마우스",
                    Description = "고성능 게이밍 마우스 제작",
                    Status = WorkOrderStatus.Pending,
                    Priority = WorkOrderPriority.Medium,
                    PlannedQuantity = 600,
                    CompletedQuantity = 0,
                    DefectiveQuantity = 0,
                    StartDate = DateTime.Now.AddDays(2),
                    DueDate = DateTime.Now.AddDays(12),
                    AssignedToUserId = lee.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-3),
                    UpdatedAt = DateTime.Now.AddDays(-3)
                },

                // 지연된 작업지시서
                new WorkOrder
                {
                    OrderNumber = "WO-2024-006",
                    ProductName = "블루투스 스피커",
                    Description = "휴대용 블루투스 스피커 제작",
                    Status = WorkOrderStatus.InProgress,
                    Priority = WorkOrderPriority.High,
                    PlannedQuantity = 400,
                    CompletedQuantity = 150,
                    DefectiveQuantity = 8,
                    StartDate = DateTime.Now.AddDays(-25),
                    DueDate = DateTime.Now.AddDays(-5), // 지연됨
                    AssignedToUserId = park.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-28),
                    UpdatedAt = DateTime.Now.AddDays(-2)
                }
            };

            _context.WorkOrders.AddRange(workOrders);
            await _context.SaveChangesAsync();
            _logger.LogInformation($"{workOrders.Count}개의 작업지시서 데이터가 생성되었습니다.");
        }

        private async Task SeedEquipmentAsync()
        {
            var users = await _context.Users.ToListAsync();
            var kim = users.First(u => u.Username == "kim.manager");
            var lee = users.First(u => u.Username == "lee.operator");
            var park = users.First(u => u.Username == "park.engineer");
            var choi = users.First(u => u.Username == "choi.technician");

            var equipment = new List<Equipment>
            {
                // 가동중인 설비
                new Equipment
                {
                    EquipmentCode = "EQ-001",
                    EquipmentName = "CNC 밀링 머신",
                    Description = "고정밀 CNC 밀링 머신",
                    Type = EquipmentType.Machine,
                    Status = EquipmentStatus.Operational,
                    Manufacturer = "삼성정밀",
                    Model = "SPM-5000",
                    SerialNumber = "SPM5000-001",
                    InstallationDate = DateTime.Now.AddYears(-2),
                    LastMaintenanceDate = DateTime.Now.AddDays(-30),
                    NextMaintenanceDate = DateTime.Now.AddDays(15),
                    ExpectedLifetimeHours = 20000,
                    CurrentOperatingHours = 8500,
                    Location = "1층 생산라인 A",
                    Department = "생산부",
                    AssignedToUserId = kim.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddYears(-2),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                },
                new Equipment
                {
                    EquipmentCode = "EQ-002",
                    EquipmentName = "자동 조립기",
                    Description = "스마트폰 케이스 자동 조립기",
                    Type = EquipmentType.Machine,
                    Status = EquipmentStatus.Operational,
                    Manufacturer = "현대중공업",
                    Model = "HAA-3000",
                    SerialNumber = "HAA3000-002",
                    InstallationDate = DateTime.Now.AddYears(-1),
                    LastMaintenanceDate = DateTime.Now.AddDays(-20),
                    NextMaintenanceDate = DateTime.Now.AddDays(25),
                    ExpectedLifetimeHours = 15000,
                    CurrentOperatingHours = 4200,
                    Location = "2층 조립라인 B",
                    Department = "조립부",
                    AssignedToUserId = lee.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddYears(-1),
                    UpdatedAt = DateTime.Now.AddHours(-2)
                },

                // 정비중인 설비
                new Equipment
                {
                    EquipmentCode = "EQ-003",
                    EquipmentName = "품질 검사기",
                    Description = "자동 품질 검사 장비",
                    Type = EquipmentType.Instrument,
                    Status = EquipmentStatus.Maintenance,
                    Manufacturer = "키엔스",
                    Model = "KQ-2000",
                    SerialNumber = "KQ2000-003",
                    InstallationDate = DateTime.Now.AddMonths(-18),
                    LastMaintenanceDate = DateTime.Now.AddDays(-5),
                    NextMaintenanceDate = DateTime.Now.AddDays(10),
                    ExpectedLifetimeHours = 12000,
                    CurrentOperatingHours = 6800,
                    Location = "1층 품질검사실",
                    Department = "품질부",
                    AssignedToUserId = park.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddMonths(-18),
                    UpdatedAt = DateTime.Now.AddDays(-5)
                },

                // 대기중인 설비
                new Equipment
                {
                    EquipmentCode = "EQ-004",
                    EquipmentName = "포장기",
                    Description = "자동 포장 장비",
                    Type = EquipmentType.Machine,
                    Status = EquipmentStatus.Idle,
                    Manufacturer = "LG정밀",
                    Model = "LGP-1000",
                    SerialNumber = "LGP1000-004",
                    InstallationDate = DateTime.Now.AddMonths(-12),
                    LastMaintenanceDate = DateTime.Now.AddDays(-45),
                    NextMaintenanceDate = DateTime.Now.AddDays(20),
                    ExpectedLifetimeHours = 18000,
                    CurrentOperatingHours = 3200,
                    Location = "2층 포장라인 C",
                    Department = "포장부",
                    AssignedToUserId = choi.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddMonths(-12),
                    UpdatedAt = DateTime.Now.AddDays(-3)
                },

                // 고장난 설비
                new Equipment
                {
                    EquipmentCode = "EQ-005",
                    EquipmentName = "용접기",
                    Description = "자동 용접 장비",
                    Type = EquipmentType.Machine,
                    Status = EquipmentStatus.Breakdown,
                    Manufacturer = "대우중공업",
                    Model = "DWW-500",
                    SerialNumber = "DWW500-005",
                    InstallationDate = DateTime.Now.AddYears(-3),
                    LastMaintenanceDate = DateTime.Now.AddDays(-60),
                    NextMaintenanceDate = DateTime.Now.AddDays(5),
                    ExpectedLifetimeHours = 25000,
                    CurrentOperatingHours = 18500,
                    Location = "1층 용접실",
                    Department = "생산부",
                    AssignedToUserId = lee.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddYears(-3),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                },

                // 폐기된 설비
                new Equipment
                {
                    EquipmentCode = "EQ-006",
                    EquipmentName = "구형 프레스기",
                    Description = "노후된 프레스 장비",
                    Type = EquipmentType.Machine,
                    Status = EquipmentStatus.Retired,
                    Manufacturer = "현대정밀",
                    Model = "HPP-200",
                    SerialNumber = "HPP200-006",
                    InstallationDate = DateTime.Now.AddYears(-8),
                    LastMaintenanceDate = DateTime.Now.AddDays(-180),
                    NextMaintenanceDate = null,
                    ExpectedLifetimeHours = 30000,
                    CurrentOperatingHours = 28500,
                    Location = "창고",
                    Department = "생산부",
                    AssignedToUserId = null,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddYears(-8),
                    UpdatedAt = DateTime.Now.AddDays(-30)
                }
            };

            _context.Equipment.AddRange(equipment);
            await _context.SaveChangesAsync();
            _logger.LogInformation($"{equipment.Count}개의 설비 데이터가 생성되었습니다.");
        }

        private async Task SeedMaintenanceRecordsAsync()
        {
            var users = await _context.Users.ToListAsync();
            var equipment = await _context.Equipment.ToListAsync();
            var kim = users.First(u => u.Username == "kim.manager");
            var lee = users.First(u => u.Username == "lee.operator");
            var park = users.First(u => u.Username == "park.engineer");

            var cncMachine = equipment.First(e => e.EquipmentCode == "EQ-001");
            var assemblyMachine = equipment.First(e => e.EquipmentCode == "EQ-002");
            var qualityInspector = equipment.First(e => e.EquipmentCode == "EQ-003");

            var maintenanceRecords = new List<MaintenanceRecord>
            {
                // 완료된 정비 기록
                new MaintenanceRecord
                {
                    EquipmentId = cncMachine.Id,
                    Title = "CNC 밀링 머신 정기 점검",
                    Description = "월간 정기 점검 및 청소",
                    Type = MaintenanceType.Preventive,
                    Status = MaintenanceStatus.Completed,
                    ScheduledDate = DateTime.Now.AddDays(-30),
                    StartedDate = DateTime.Now.AddDays(-30),
                    CompletedDate = DateTime.Now.AddDays(-30),
                    EstimatedDurationMinutes = 120,
                    ActualDurationMinutes = 110,
                    PartsUsed = "청소용품, 윤활유",
                    Cost = 50000m,
                    WorkPerformed = "기계 청소, 윤활유 교체, 정밀도 점검",
                    Notes = "정상 작동 확인",
                    AssignedToUserId = lee.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-30)
                },
                new MaintenanceRecord
                {
                    EquipmentId = assemblyMachine.Id,
                    Title = "자동 조립기 부품 교체",
                    Description = "마모된 부품 교체 및 조정",
                    Type = MaintenanceType.Corrective,
                    Status = MaintenanceStatus.Completed,
                    ScheduledDate = DateTime.Now.AddDays(-20),
                    StartedDate = DateTime.Now.AddDays(-20),
                    CompletedDate = DateTime.Now.AddDays(-20),
                    EstimatedDurationMinutes = 180,
                    ActualDurationMinutes = 165,
                    PartsUsed = "조립 암, 센서, 벨트",
                    Cost = 150000m,
                    WorkPerformed = "마모된 부품 교체, 센서 교정, 벨트 조정",
                    Notes = "정밀도 향상 확인",
                    AssignedToUserId = park.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-20)
                },

                // 진행중인 정비 기록
                new MaintenanceRecord
                {
                    EquipmentId = qualityInspector.Id,
                    Title = "품질 검사기 캘리브레이션",
                    Description = "분기별 정밀도 캘리브레이션",
                    Type = MaintenanceType.Preventive,
                    Status = MaintenanceStatus.InProgress,
                    ScheduledDate = DateTime.Now.AddDays(-5),
                    StartedDate = DateTime.Now.AddDays(-5),
                    CompletedDate = null,
                    EstimatedDurationMinutes = 240,
                    ActualDurationMinutes = null,
                    PartsUsed = "캘리브레이션 킷",
                    Cost = 80000m,
                    WorkPerformed = "센서 캘리브레이션 진행중",
                    Notes = "정밀도 측정 중",
                    AssignedToUserId = park.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-5)
                },

                // 예정된 정비 기록
                new MaintenanceRecord
                {
                    EquipmentId = cncMachine.Id,
                    Title = "CNC 밀링 머신 다음 정기 점검",
                    Description = "다음 월간 정기 점검",
                    Type = MaintenanceType.Preventive,
                    Status = MaintenanceStatus.Scheduled,
                    ScheduledDate = DateTime.Now.AddDays(15),
                    StartedDate = null,
                    CompletedDate = null,
                    EstimatedDurationMinutes = 120,
                    ActualDurationMinutes = null,
                    PartsUsed = "청소용품, 윤활유",
                    Cost = 50000m,
                    WorkPerformed = null,
                    Notes = "정기 점검 예정",
                    AssignedToUserId = lee.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-10)
                },

                // 지연된 정비 기록
                new MaintenanceRecord
                {
                    EquipmentId = assemblyMachine.Id,
                    Title = "자동 조립기 긴급 수리",
                    Description = "센서 오류로 인한 긴급 수리",
                    Type = MaintenanceType.Emergency,
                    Status = MaintenanceStatus.Overdue,
                    ScheduledDate = DateTime.Now.AddDays(-10),
                    StartedDate = null,
                    CompletedDate = null,
                    EstimatedDurationMinutes = 90,
                    ActualDurationMinutes = null,
                    PartsUsed = "센서 모듈",
                    Cost = 200000m,
                    WorkPerformed = null,
                    Notes = "부품 수급 지연으로 연기",
                    AssignedToUserId = park.Id,
                    CreatedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-10)
                }
            };

            _context.MaintenanceRecords.AddRange(maintenanceRecords);
            await _context.SaveChangesAsync();
            _logger.LogInformation($"{maintenanceRecords.Count}개의 정비 기록 데이터가 생성되었습니다.");
        }

        private async Task SeedEquipmentFailuresAsync()
        {
            var users = await _context.Users.ToListAsync();
            var equipment = await _context.Equipment.ToListAsync();
            var kim = users.First(u => u.Username == "kim.manager");
            var lee = users.First(u => u.Username == "lee.operator");
            var park = users.First(u => u.Username == "park.engineer");
            var choi = users.First(u => u.Username == "choi.technician");

            var weldingMachine = equipment.First(e => e.EquipmentCode == "EQ-005");
            var cncMachine = equipment.First(e => e.EquipmentCode == "EQ-001");
            var assemblyMachine = equipment.First(e => e.EquipmentCode == "EQ-002");

            var failures = new List<EquipmentFailure>
            {
                // 해결된 고장 기록
                new EquipmentFailure
                {
                    EquipmentId = cncMachine.Id,
                    Title = "CNC 밀링 머신 스핀들 오류",
                    Description = "스핀들 회전 속도 불안정 현상 발생",
                    Type = FailureType.Mechanical,
                    Severity = FailureSeverity.Medium,
                    FailureDate = DateTime.Now.AddDays(-45),
                    ResolvedDate = DateTime.Now.AddDays(-40),
                    RootCause = "스핀들 베어링 마모",
                    Resolution = "베어링 교체 및 정렬 조정",
                    PreventiveAction = "정기적인 베어링 점검 강화",
                    RepairCost = 300000m,
                    DowntimeMinutes = 480, // 8시간
                    Notes = "정상 작동 확인",
                    AssignedToUserId = lee.Id,
                    ReportedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-45)
                },
                new EquipmentFailure
                {
                    EquipmentId = assemblyMachine.Id,
                    Title = "자동 조립기 센서 오류",
                    Description = "부품 인식 센서 오작동",
                    Type = FailureType.Electrical,
                    Severity = FailureSeverity.Low,
                    FailureDate = DateTime.Now.AddDays(-25),
                    ResolvedDate = DateTime.Now.AddDays(-23),
                    RootCause = "센서 먼지 축적",
                    Resolution = "센서 청소 및 교정",
                    PreventiveAction = "주기적인 센서 청소",
                    RepairCost = 50000m,
                    DowntimeMinutes = 120, // 2시간
                    Notes = "센서 민감도 조정 완료",
                    AssignedToUserId = park.Id,
                    ReportedByUserId = lee.Id,
                    CreatedAt = DateTime.Now.AddDays(-25)
                },

                // 미해결 고장 기록
                new EquipmentFailure
                {
                    EquipmentId = weldingMachine.Id,
                    Title = "용접기 전원 공급 장치 고장",
                    Description = "용접 전원 공급 장치 과열 및 차단",
                    Type = FailureType.Electrical,
                    Severity = FailureSeverity.High,
                    FailureDate = DateTime.Now.AddDays(-3),
                    ResolvedDate = null,
                    RootCause = "전원 공급 장치 과부하",
                    Resolution = null,
                    PreventiveAction = "부품 수급 대기 중",
                    RepairCost = null,
                    DowntimeMinutes = 1440, // 24시간
                    Notes = "부품 수급 지연으로 수리 연기",
                    AssignedToUserId = choi.Id,
                    ReportedByUserId = lee.Id,
                    CreatedAt = DateTime.Now.AddDays(-3)
                },

                // 최근 발생한 고장 기록
                new EquipmentFailure
                {
                    EquipmentId = cncMachine.Id,
                    Title = "CNC 밀링 머신 쿨링 시스템 오류",
                    Description = "냉각수 순환 시스템 작동 불량",
                    Type = FailureType.Hydraulic,
                    Severity = FailureSeverity.Medium,
                    FailureDate = DateTime.Now.AddDays(-1),
                    ResolvedDate = null,
                    RootCause = "냉각수 펌프 마모",
                    Resolution = null,
                    PreventiveAction = "펌프 교체 예정",
                    RepairCost = null,
                    DowntimeMinutes = 360, // 6시간
                    Notes = "긴급 수리 진행 중",
                    AssignedToUserId = lee.Id,
                    ReportedByUserId = kim.Id,
                    CreatedAt = DateTime.Now.AddDays(-1)
                }
            };

            _context.EquipmentFailures.AddRange(failures);
            await _context.SaveChangesAsync();
            _logger.LogInformation($"{failures.Count}개의 고장 기록 데이터가 생성되었습니다.");
        }
    }
}
