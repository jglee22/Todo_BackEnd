using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Models.Enums;
using System.Security.Claims;

namespace TodoAPI.Services
{
    public class ExcelExportService
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<ExcelExportService> _logger;

        public ExcelExportService(TodoDbContext context, ILogger<ExcelExportService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<byte[]> ExportTodosToExcelAsync(int userId, bool isAdmin)
        {
            try
            {
                var query = _context.Todos
                    .Include(t => t.User)
                    .Include(t => t.SubTasks)
                    .Include(t => t.Attachments)
                    .AsQueryable();

                if (!isAdmin)
                {
                    query = query.Where(t => t.UserId == userId);
                }

                var todos = await query.ToListAsync();

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Todo 목록");

                // 헤더 설정
                var headers = new[]
                {
                    "ID", "제목", "설명", "상태", "우선순위", "카테고리", "시작일", "마감일",
                    "완료여부", "생성일", "수정일", "생성자", "서브태스크 수", "첨부파일 수", "태그"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                    worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                    worksheet.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
                }

                // 데이터 입력
                for (int i = 0; i < todos.Count; i++)
                {
                    var todo = todos[i];
                    var row = i + 2;

                    worksheet.Cell(row, 1).Value = todo.Id;
                    worksheet.Cell(row, 2).Value = todo.Title;
                    worksheet.Cell(row, 3).Value = todo.Description ?? "";
                    worksheet.Cell(row, 4).Value = GetStatusDisplayName(todo.Status);
                    worksheet.Cell(row, 5).Value = GetPriorityDisplayName(todo.Priority);
                    worksheet.Cell(row, 6).Value = GetCategoryDisplayName(todo.Category);
                    worksheet.Cell(row, 7).Value = todo.StartDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 8).Value = todo.DueDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 9).Value = todo.IsCompleted ? "완료" : "미완료";
                    worksheet.Cell(row, 10).Value = todo.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                    worksheet.Cell(row, 11).Value = todo.UpdatedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
                    worksheet.Cell(row, 12).Value = todo.User?.Username ?? "";
                    worksheet.Cell(row, 13).Value = todo.SubTasks?.Count ?? 0;
                    worksheet.Cell(row, 14).Value = todo.Attachments?.Count ?? 0;
                    worksheet.Cell(row, 15).Value = todo.Tags ?? "";
                }

                // 열 너비 자동 조정
                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Todo Excel 내보내기 중 오류 발생");
                throw;
            }
        }

        public async Task<byte[]> ExportWorkOrdersToExcelAsync(int userId, bool isAdmin)
        {
            try
            {
                var query = _context.WorkOrders
                    .Include(w => w.AssignedToUser)
                    .Include(w => w.CreatedByUser)
                    .Include(w => w.Steps)
                    .Include(w => w.QualityChecks)
                    .Include(w => w.Attachments)
                    .AsQueryable();

                if (!isAdmin)
                {
                    query = query.Where(w => w.AssignedToUserId == userId || w.CreatedByUserId == userId);
                }

                var workOrders = await query.ToListAsync();

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("작업지시서 목록");

                // 헤더 설정
                var headers = new[]
                {
                    "ID", "주문번호", "제품명", "설명", "상태", "우선순위", "시작일", "마감일",
                    "완료일", "계획수량", "완료수량", "불량수량", "담당자", "생성자", "생성일", "수정일",
                    "작업단계 수", "품질검사 수", "첨부파일 수"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                    worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                    worksheet.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightGreen;
                }

                // 데이터 입력
                for (int i = 0; i < workOrders.Count; i++)
                {
                    var workOrder = workOrders[i];
                    var row = i + 2;

                    worksheet.Cell(row, 1).Value = workOrder.Id;
                    worksheet.Cell(row, 2).Value = workOrder.OrderNumber;
                    worksheet.Cell(row, 3).Value = workOrder.ProductName;
                    worksheet.Cell(row, 4).Value = workOrder.Description ?? "";
                    worksheet.Cell(row, 5).Value = GetWorkOrderStatusDisplayName(workOrder.Status);
                    worksheet.Cell(row, 6).Value = GetWorkOrderPriorityDisplayName(workOrder.Priority);
                    worksheet.Cell(row, 7).Value = workOrder.StartDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 8).Value = workOrder.DueDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 9).Value = workOrder.CompletedDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 10).Value = workOrder.PlannedQuantity;
                    worksheet.Cell(row, 11).Value = workOrder.CompletedQuantity;
                    worksheet.Cell(row, 12).Value = workOrder.DefectiveQuantity;
                    worksheet.Cell(row, 13).Value = workOrder.AssignedToUser?.Username ?? "";
                    worksheet.Cell(row, 14).Value = workOrder.CreatedByUser?.Username ?? "";
                    worksheet.Cell(row, 15).Value = workOrder.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                    worksheet.Cell(row, 16).Value = workOrder.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
                    worksheet.Cell(row, 17).Value = workOrder.Steps?.Count ?? 0;
                    worksheet.Cell(row, 18).Value = workOrder.QualityChecks?.Count ?? 0;
                    worksheet.Cell(row, 19).Value = workOrder.Attachments?.Count ?? 0;
                }

                // 열 너비 자동 조정
                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "작업지시서 Excel 내보내기 중 오류 발생");
                throw;
            }
        }

        public async Task<byte[]> ExportEquipmentToExcelAsync(int userId, bool isAdmin)
        {
            try
            {
                var query = _context.Equipment
                    .Include(e => e.AssignedToUser)
                    .Include(e => e.CreatedByUser)
                    .Include(e => e.MaintenanceRecords)
                    .Include(e => e.Failures)
                    .Include(e => e.Attachments)
                    .AsQueryable();

                if (!isAdmin)
                {
                    query = query.Where(e => e.AssignedToUserId == userId || e.CreatedByUserId == userId);
                }

                var equipment = await query.ToListAsync();

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("설비 목록");

                // 헤더 설정
                var headers = new[]
                {
                    "ID", "설비코드", "설비명", "설명", "유형", "상태", "제조사", "모델",
                    "일련번호", "설치일", "마지막정비일", "다음정비일", "예상수명시간", "현재가동시간",
                    "위치", "부서", "담당자", "생성자", "생성일", "수정일", "정비기록 수", "고장기록 수", "첨부파일 수"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cell(1, i + 1).Value = headers[i];
                    worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                    worksheet.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightYellow;
                }

                // 데이터 입력
                for (int i = 0; i < equipment.Count; i++)
                {
                    var equip = equipment[i];
                    var row = i + 2;

                    worksheet.Cell(row, 1).Value = equip.Id;
                    worksheet.Cell(row, 2).Value = equip.EquipmentCode;
                    worksheet.Cell(row, 3).Value = equip.EquipmentName;
                    worksheet.Cell(row, 4).Value = equip.Description ?? "";
                    worksheet.Cell(row, 5).Value = GetEquipmentTypeDisplayName(equip.Type);
                    worksheet.Cell(row, 6).Value = GetEquipmentStatusDisplayName(equip.Status);
                    worksheet.Cell(row, 7).Value = equip.Manufacturer ?? "";
                    worksheet.Cell(row, 8).Value = equip.Model ?? "";
                    worksheet.Cell(row, 9).Value = equip.SerialNumber ?? "";
                    worksheet.Cell(row, 10).Value = equip.InstallationDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 11).Value = equip.LastMaintenanceDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 12).Value = equip.NextMaintenanceDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(row, 13).Value = equip.ExpectedLifetimeHours ?? 0;
                    worksheet.Cell(row, 14).Value = equip.CurrentOperatingHours;
                    worksheet.Cell(row, 15).Value = equip.Location ?? "";
                    worksheet.Cell(row, 16).Value = equip.Department ?? "";
                    worksheet.Cell(row, 17).Value = equip.AssignedToUser?.Username ?? "";
                    worksheet.Cell(row, 18).Value = equip.CreatedByUser?.Username ?? "";
                    worksheet.Cell(row, 19).Value = equip.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                    worksheet.Cell(row, 20).Value = equip.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
                    worksheet.Cell(row, 21).Value = equip.MaintenanceRecords?.Count ?? 0;
                    worksheet.Cell(row, 22).Value = equip.Failures?.Count ?? 0;
                    worksheet.Cell(row, 23).Value = equip.Attachments?.Count ?? 0;
                }

                // 열 너비 자동 조정
                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "설비 Excel 내보내기 중 오류 발생");
                throw;
            }
        }

        public async Task<byte[]> ExportAllDataToExcelAsync(int userId, bool isAdmin)
        {
            try
            {
                using var workbook = new XLWorkbook();

                // Todo 시트 추가
                var todoQuery = _context.Todos
                    .Include(t => t.User)
                    .Include(t => t.SubTasks)
                    .Include(t => t.Attachments)
                    .AsQueryable();

                if (!isAdmin)
                {
                    todoQuery = todoQuery.Where(t => t.UserId == userId);
                }

                var todos = await todoQuery.ToListAsync();
                var todoWorksheet = workbook.Worksheets.Add("Todo 목록");
                AddTodoDataToWorksheet(todoWorksheet, todos);

                // WorkOrder 시트 추가
                var workOrderQuery = _context.WorkOrders
                    .Include(w => w.AssignedToUser)
                    .Include(w => w.CreatedByUser)
                    .Include(w => w.Steps)
                    .Include(w => w.QualityChecks)
                    .Include(w => w.Attachments)
                    .AsQueryable();

                if (!isAdmin)
                {
                    workOrderQuery = workOrderQuery.Where(w => w.AssignedToUserId == userId || w.CreatedByUserId == userId);
                }

                var workOrders = await workOrderQuery.ToListAsync();
                var workOrderWorksheet = workbook.Worksheets.Add("작업지시서 목록");
                AddWorkOrderDataToWorksheet(workOrderWorksheet, workOrders);

                // Equipment 시트 추가
                var equipmentQuery = _context.Equipment
                    .Include(e => e.AssignedToUser)
                    .Include(e => e.CreatedByUser)
                    .Include(e => e.MaintenanceRecords)
                    .Include(e => e.Failures)
                    .Include(e => e.Attachments)
                    .AsQueryable();

                if (!isAdmin)
                {
                    equipmentQuery = equipmentQuery.Where(e => e.AssignedToUserId == userId || e.CreatedByUserId == userId);
                }

                var equipment = await equipmentQuery.ToListAsync();
                var equipmentWorksheet = workbook.Worksheets.Add("설비 목록");
                AddEquipmentDataToWorksheet(equipmentWorksheet, equipment);

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "전체 데이터 Excel 내보내기 중 오류 발생");
                throw;
            }
        }

        private static string GetStatusDisplayName(TodoStatus status)
        {
            return status switch
            {
                TodoStatus.NotStarted => "시작전",
                TodoStatus.InProgress => "진행중",
                TodoStatus.Completed => "완료",
                TodoStatus.OnHold => "보류",
                _ => status.ToString()
            };
        }

        private static string GetPriorityDisplayName(Priority priority)
        {
            return priority switch
            {
                Priority.Low => "낮음",
                Priority.Medium => "보통",
                Priority.High => "높음",
                _ => priority.ToString()
            };
        }

        private static string GetCategoryDisplayName(Category category)
        {
            return category switch
            {
                Category.Work => "업무",
                Category.Personal => "개인",
                Category.Shopping => "쇼핑",
                Category.Health => "건강",
                Category.Education => "교육",
                Category.Other => "기타",
                _ => category.ToString()
            };
        }

        private static string GetWorkOrderStatusDisplayName(WorkOrderStatus status)
        {
            return status switch
            {
                WorkOrderStatus.Pending => "대기",
                WorkOrderStatus.InProgress => "진행중",
                WorkOrderStatus.OnHold => "보류",
                WorkOrderStatus.Completed => "완료",
                WorkOrderStatus.Cancelled => "취소",
                _ => status.ToString()
            };
        }

        private static string GetWorkOrderPriorityDisplayName(WorkOrderPriority priority)
        {
            return priority switch
            {
                WorkOrderPriority.Low => "낮음",
                WorkOrderPriority.Medium => "보통",
                WorkOrderPriority.High => "높음",
                WorkOrderPriority.Critical => "긴급",
                _ => priority.ToString()
            };
        }

        private static string GetEquipmentTypeDisplayName(EquipmentType type)
        {
            return type switch
            {
                EquipmentType.Machine => "기계",
                EquipmentType.Tool => "공구",
                EquipmentType.Vehicle => "차량",
                EquipmentType.Computer => "컴퓨터",
                EquipmentType.Instrument => "계측기",
                EquipmentType.Other => "기타",
                _ => type.ToString()
            };
        }

        private static string GetEquipmentStatusDisplayName(EquipmentStatus status)
        {
            return status switch
            {
                EquipmentStatus.Operational => "가동중",
                EquipmentStatus.Idle => "대기중",
                EquipmentStatus.Maintenance => "정비중",
                EquipmentStatus.Breakdown => "고장",
                EquipmentStatus.Retired => "폐기",
                _ => status.ToString()
            };
        }

        private static void AddTodoDataToWorksheet(IXLWorksheet worksheet, List<Todo> todos)
        {
            // 헤더 설정
            var headers = new[]
            {
                "ID", "제목", "설명", "상태", "우선순위", "카테고리", "시작일", "마감일",
                "완료여부", "생성일", "수정일", "생성자", "서브태스크 수", "첨부파일 수", "태그"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                worksheet.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
            }

            // 데이터 입력
            for (int i = 0; i < todos.Count; i++)
            {
                var todo = todos[i];
                var row = i + 2;

                worksheet.Cell(row, 1).Value = todo.Id;
                worksheet.Cell(row, 2).Value = todo.Title;
                worksheet.Cell(row, 3).Value = todo.Description ?? "";
                worksheet.Cell(row, 4).Value = GetStatusDisplayName(todo.Status);
                worksheet.Cell(row, 5).Value = GetPriorityDisplayName(todo.Priority);
                worksheet.Cell(row, 6).Value = GetCategoryDisplayName(todo.Category);
                worksheet.Cell(row, 7).Value = todo.StartDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 8).Value = todo.DueDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 9).Value = todo.IsCompleted ? "완료" : "미완료";
                worksheet.Cell(row, 10).Value = todo.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 11).Value = todo.UpdatedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
                worksheet.Cell(row, 12).Value = todo.User?.Username ?? "";
                worksheet.Cell(row, 13).Value = todo.SubTasks?.Count ?? 0;
                worksheet.Cell(row, 14).Value = todo.Attachments?.Count ?? 0;
                worksheet.Cell(row, 15).Value = todo.Tags ?? "";
            }

            worksheet.Columns().AdjustToContents();
        }

        private static void AddWorkOrderDataToWorksheet(IXLWorksheet worksheet, List<WorkOrder> workOrders)
        {
            // 헤더 설정
            var headers = new[]
            {
                "ID", "주문번호", "제품명", "설명", "상태", "우선순위", "시작일", "마감일",
                "완료일", "계획수량", "완료수량", "불량수량", "담당자", "생성자", "생성일", "수정일",
                "작업단계 수", "품질검사 수", "첨부파일 수"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                worksheet.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightGreen;
            }

            // 데이터 입력
            for (int i = 0; i < workOrders.Count; i++)
            {
                var workOrder = workOrders[i];
                var row = i + 2;

                worksheet.Cell(row, 1).Value = workOrder.Id;
                worksheet.Cell(row, 2).Value = workOrder.OrderNumber;
                worksheet.Cell(row, 3).Value = workOrder.ProductName;
                worksheet.Cell(row, 4).Value = workOrder.Description ?? "";
                worksheet.Cell(row, 5).Value = GetWorkOrderStatusDisplayName(workOrder.Status);
                worksheet.Cell(row, 6).Value = GetWorkOrderPriorityDisplayName(workOrder.Priority);
                worksheet.Cell(row, 7).Value = workOrder.StartDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 8).Value = workOrder.DueDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 9).Value = workOrder.CompletedDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 10).Value = workOrder.PlannedQuantity;
                worksheet.Cell(row, 11).Value = workOrder.CompletedQuantity;
                worksheet.Cell(row, 12).Value = workOrder.DefectiveQuantity;
                worksheet.Cell(row, 13).Value = workOrder.AssignedToUser?.Username ?? "";
                worksheet.Cell(row, 14).Value = workOrder.CreatedByUser?.Username ?? "";
                worksheet.Cell(row, 15).Value = workOrder.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 16).Value = workOrder.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 17).Value = workOrder.Steps?.Count ?? 0;
                worksheet.Cell(row, 18).Value = workOrder.QualityChecks?.Count ?? 0;
                worksheet.Cell(row, 19).Value = workOrder.Attachments?.Count ?? 0;
            }

            worksheet.Columns().AdjustToContents();
        }

        private static void AddEquipmentDataToWorksheet(IXLWorksheet worksheet, List<Equipment> equipment)
        {
            // 헤더 설정
            var headers = new[]
            {
                "ID", "설비코드", "설비명", "설명", "유형", "상태", "제조사", "모델",
                "일련번호", "설치일", "마지막정비일", "다음정비일", "예상수명시간", "현재가동시간",
                "위치", "부서", "담당자", "생성자", "생성일", "수정일", "정비기록 수", "고장기록 수", "첨부파일 수"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                worksheet.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightYellow;
            }

            // 데이터 입력
            for (int i = 0; i < equipment.Count; i++)
            {
                var equip = equipment[i];
                var row = i + 2;

                worksheet.Cell(row, 1).Value = equip.Id;
                worksheet.Cell(row, 2).Value = equip.EquipmentCode;
                worksheet.Cell(row, 3).Value = equip.EquipmentName;
                worksheet.Cell(row, 4).Value = equip.Description ?? "";
                worksheet.Cell(row, 5).Value = GetEquipmentTypeDisplayName(equip.Type);
                worksheet.Cell(row, 6).Value = GetEquipmentStatusDisplayName(equip.Status);
                worksheet.Cell(row, 7).Value = equip.Manufacturer ?? "";
                worksheet.Cell(row, 8).Value = equip.Model ?? "";
                worksheet.Cell(row, 9).Value = equip.SerialNumber ?? "";
                worksheet.Cell(row, 10).Value = equip.InstallationDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 11).Value = equip.LastMaintenanceDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 12).Value = equip.NextMaintenanceDate?.ToString("yyyy-MM-dd") ?? "";
                worksheet.Cell(row, 13).Value = equip.ExpectedLifetimeHours ?? 0;
                worksheet.Cell(row, 14).Value = equip.CurrentOperatingHours;
                worksheet.Cell(row, 15).Value = equip.Location ?? "";
                worksheet.Cell(row, 16).Value = equip.Department ?? "";
                worksheet.Cell(row, 17).Value = equip.AssignedToUser?.Username ?? "";
                worksheet.Cell(row, 18).Value = equip.CreatedByUser?.Username ?? "";
                worksheet.Cell(row, 19).Value = equip.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 20).Value = equip.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 21).Value = equip.MaintenanceRecords?.Count ?? 0;
                worksheet.Cell(row, 22).Value = equip.Failures?.Count ?? 0;
                worksheet.Cell(row, 23).Value = equip.Attachments?.Count ?? 0;
            }

            worksheet.Columns().AdjustToContents();
        }
    }
}