using Microsoft.EntityFrameworkCore;
using TodoAPI.Models;

namespace TodoAPI.Data;

public class TodoDbContext : DbContext
{
    public TodoDbContext(DbContextOptions<TodoDbContext> options) : base(options)
    {
    }

    public DbSet<Todo> Todos { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<TodoAttachment> TodoAttachments { get; set; }
    public DbSet<SubTask> SubTasks { get; set; }
    
        // MES 관련 엔티티
        public DbSet<WorkOrder> WorkOrders { get; set; }
        public DbSet<WorkOrderStep> WorkOrderSteps { get; set; }
        public DbSet<QualityCheck> QualityChecks { get; set; }
        public DbSet<WorkOrderAttachment> WorkOrderAttachments { get; set; }

        // 설비 관리 관련 엔티티
        public DbSet<Equipment> Equipment { get; set; }
        public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }
        public DbSet<EquipmentFailure> EquipmentFailures { get; set; }
        public DbSet<EquipmentAttachment> EquipmentAttachments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Todo 엔티티 설정
        modelBuilder.Entity<Todo>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(100);
                
            entity.Property(e => e.Description)
                .HasMaxLength(500);
                
            entity.Property(e => e.CreatedAt)
                .IsRequired();
                
            entity.Property(e => e.UpdatedAt);
        });

                // User 엔티티 설정
                var userEntity = modelBuilder.Entity<User>();
                userEntity.HasKey(e => e.Id);
                userEntity.Property(e => e.Username)
                    .IsRequired()
                    .HasMaxLength(50);
                userEntity.Property(e => e.Email)
                    .IsRequired()
                    .HasMaxLength(100);
                userEntity.Property(e => e.PasswordHash)
                    .IsRequired()
                    .HasMaxLength(100);
                userEntity.Property(e => e.FirstName)
                    .HasMaxLength(50);
                userEntity.Property(e => e.LastName)
                    .HasMaxLength(50);
                userEntity.Property(e => e.CreatedAt)
                    .IsRequired();
                userEntity.Property(e => e.LastLoginAt);
                userEntity.Property(e => e.IsActive)
                    .IsRequired();

                // 사용자명과 이메일 유니크 인덱스
                userEntity.HasIndex(e => e.Username).IsUnique();
                userEntity.HasIndex(e => e.Email).IsUnique();

                // Todo와 User 간의 관계 설정
                modelBuilder.Entity<Todo>()
                    .HasOne(t => t.User)
                    .WithMany()
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Todo에 UserId 인덱스 추가 (성능 최적화)
                modelBuilder.Entity<Todo>()
                    .HasIndex(t => t.UserId);

                // Notification 엔티티 설정
                modelBuilder.Entity<Notification>(entity =>
                {
                    entity.HasKey(e => e.Id);
                    
                    entity.Property(e => e.Title)
                        .IsRequired()
                        .HasMaxLength(200);
                        
                    entity.Property(e => e.Message)
                        .HasMaxLength(1000);
                        
                    entity.Property(e => e.CreatedAt)
                        .IsRequired();
                        
                    entity.Property(e => e.ReadAt);
                    
                    // Notification과 User 간의 관계 설정
                    entity.HasOne(n => n.User)
                        .WithMany()
                        .HasForeignKey(n => n.UserId)
                        .OnDelete(DeleteBehavior.Cascade);
                    
                    // Notification과 Todo 간의 관계 설정 (선택적)
                    entity.HasOne(n => n.Todo)
                        .WithMany()
                        .HasForeignKey(n => n.TodoId)
                        .OnDelete(DeleteBehavior.SetNull);
                    
                    // 인덱스 추가 (성능 최적화)
                    entity.HasIndex(n => n.UserId);
                    entity.HasIndex(n => n.Status);
                    entity.HasIndex(n => n.CreatedAt);
                });

        // TodoAttachment 엔티티 설정
        modelBuilder.Entity<TodoAttachment>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.FileName)
                .IsRequired()
                .HasMaxLength(255);
                
            entity.Property(e => e.FilePath)
                .IsRequired()
                .HasMaxLength(500);
                
            entity.Property(e => e.ContentType)
                .IsRequired()
                .HasMaxLength(100);
                
            entity.Property(e => e.FileSize)
                .IsRequired();
                
            entity.Property(e => e.UploadedAt)
                .IsRequired();
                
            entity.Property(e => e.UploadedBy)
                .IsRequired();

            // 관계 설정
            entity.HasOne(a => a.Todo)
                .WithMany(t => t.Attachments)
                .HasForeignKey(a => a.TodoId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);
                
            // 인덱스 추가 (성능 최적화)
            entity.HasIndex(a => a.TodoId);
            entity.HasIndex(a => a.UploadedBy);
            entity.HasIndex(a => a.UploadedAt);
        });

        // SubTask 엔티티 설정
        modelBuilder.Entity<SubTask>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(500);
                
            entity.Property(e => e.CreatedAt)
                .IsRequired();
                
            entity.Property(e => e.CompletedAt);
            entity.Property(e => e.Order).IsRequired();
            entity.Property(e => e.IsCompleted).IsRequired();

            // 관계 설정
            entity.HasOne(s => s.Todo)
                .WithMany(t => t.SubTasks)
                .HasForeignKey(s => s.TodoId)
                .OnDelete(DeleteBehavior.Cascade);
                
            // 인덱스 추가 (성능 최적화)
            entity.HasIndex(s => s.TodoId);
            entity.HasIndex(s => s.CreatedAt);
            entity.HasIndex(s => s.Order);
        });

        // WorkOrder 엔티티 설정
        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.OrderNumber)
                .IsRequired()
                .HasMaxLength(50);
                
            entity.Property(e => e.ProductName)
                .IsRequired()
                .HasMaxLength(200);
                
            entity.Property(e => e.Description)
                .HasMaxLength(500);
                
            entity.Property(e => e.CreatedAt)
                .IsRequired();
                
            entity.Property(e => e.UpdatedAt)
                .IsRequired();
                
            entity.Property(e => e.PlannedQuantity)
                .IsRequired();
                
            entity.Property(e => e.CompletedQuantity)
                .IsRequired();
                
            entity.Property(e => e.DefectiveQuantity)
                .IsRequired();

            // 관계 설정
            entity.HasOne(w => w.AssignedToUser)
                .WithMany()
                .HasForeignKey(w => w.AssignedToUserId)
                .OnDelete(DeleteBehavior.Restrict);
                
            entity.HasOne(w => w.CreatedByUser)
                .WithMany()
                .HasForeignKey(w => w.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
                
            // 인덱스 추가
            entity.HasIndex(w => w.OrderNumber).IsUnique();
            entity.HasIndex(w => w.Status);
            entity.HasIndex(w => w.Priority);
            entity.HasIndex(w => w.AssignedToUserId);
            entity.HasIndex(w => w.CreatedAt);
            entity.HasIndex(w => w.DueDate);
        });

        // WorkOrderStep 엔티티 설정
        modelBuilder.Entity<WorkOrderStep>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.StepName)
                .IsRequired()
                .HasMaxLength(200);
                
            entity.Property(e => e.Description)
                .HasMaxLength(500);
                
            entity.Property(e => e.Sequence)
                .IsRequired();
                
            entity.Property(e => e.EstimatedMinutes)
                .IsRequired();
                
            entity.Property(e => e.ActualMinutes)
                .IsRequired();
                
            entity.Property(e => e.CreatedAt)
                .IsRequired();

            // 관계 설정
            entity.HasOne(s => s.WorkOrder)
                .WithMany(w => w.Steps)
                .HasForeignKey(s => s.WorkOrderId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(s => s.AssignedToUser)
                .WithMany()
                .HasForeignKey(s => s.AssignedToUserId)
                .OnDelete(DeleteBehavior.Restrict);
                
            // 인덱스 추가
            entity.HasIndex(s => s.WorkOrderId);
            entity.HasIndex(s => s.Sequence);
            entity.HasIndex(s => s.Status);
        });

        // QualityCheck 엔티티 설정
        modelBuilder.Entity<QualityCheck>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.CheckItem)
                .IsRequired()
                .HasMaxLength(200);
                
            entity.Property(e => e.Standard)
                .HasMaxLength(500);
                
            entity.Property(e => e.MeasuredValue)
                .HasMaxLength(100);
                
            entity.Property(e => e.Notes)
                .HasMaxLength(1000);
                
            entity.Property(e => e.CheckedAt)
                .IsRequired();

            // 관계 설정
            entity.HasOne(q => q.WorkOrder)
                .WithMany(w => w.QualityChecks)
                .HasForeignKey(q => q.WorkOrderId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(q => q.CheckedByUser)
                .WithMany()
                .HasForeignKey(q => q.CheckedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
                
            // 인덱스 추가
            entity.HasIndex(q => q.WorkOrderId);
            entity.HasIndex(q => q.Type);
            entity.HasIndex(q => q.Result);
            entity.HasIndex(q => q.CheckedAt);
        });

        // WorkOrderAttachment 엔티티 설정
        modelBuilder.Entity<WorkOrderAttachment>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.FileName)
                .IsRequired()
                .HasMaxLength(255);
                
            entity.Property(e => e.FilePath)
                .IsRequired()
                .HasMaxLength(500);
                
            entity.Property(e => e.ContentType)
                .IsRequired()
                .HasMaxLength(100);
                
            entity.Property(e => e.FileSize)
                .IsRequired();
                
            entity.Property(e => e.UploadedAt)
                .IsRequired();

            // 관계 설정
            entity.HasOne(a => a.WorkOrder)
                .WithMany(w => w.Attachments)
                .HasForeignKey(a => a.WorkOrderId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);
                
            // 인덱스 추가
            entity.HasIndex(a => a.WorkOrderId);
            entity.HasIndex(a => a.UploadedBy);
            entity.HasIndex(a => a.UploadedAt);
        });

            // Equipment 엔티티 설정
            modelBuilder.Entity<Equipment>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.EquipmentCode)
                    .IsRequired()
                    .HasMaxLength(50);
                    
                entity.Property(e => e.EquipmentName)
                    .IsRequired()
                    .HasMaxLength(200);
                    
                entity.Property(e => e.Description)
                    .HasMaxLength(500);
                    
                entity.Property(e => e.Manufacturer)
                    .HasMaxLength(100);
                    
                entity.Property(e => e.Model)
                    .HasMaxLength(100);
                    
                entity.Property(e => e.SerialNumber)
                    .HasMaxLength(50);
                    
                entity.Property(e => e.Location)
                    .HasMaxLength(200);
                    
                entity.Property(e => e.Department)
                    .HasMaxLength(100);
                    
                entity.Property(e => e.CreatedAt)
                    .IsRequired();
                    
                entity.Property(e => e.UpdatedAt)
                    .IsRequired();

                // 관계 설정
                entity.HasOne(e => e.AssignedToUser)
                    .WithMany()
                    .HasForeignKey(e => e.AssignedToUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                // 인덱스 추가
                entity.HasIndex(e => e.EquipmentCode).IsUnique();
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.Type);
                entity.HasIndex(e => e.AssignedToUserId);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => e.NextMaintenanceDate);
            });

            // MaintenanceRecord 엔티티 설정
            modelBuilder.Entity<MaintenanceRecord>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.Title)
                    .IsRequired()
                    .HasMaxLength(200);
                    
                entity.Property(e => e.Description)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.PartsUsed)
                    .HasMaxLength(500);
                    
                entity.Property(e => e.WorkPerformed)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.Notes)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                // 관계 설정
                entity.HasOne(m => m.Equipment)
                    .WithMany(e => e.MaintenanceRecords)
                    .HasForeignKey(m => m.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasOne(m => m.AssignedToUser)
                    .WithMany()
                    .HasForeignKey(m => m.AssignedToUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                entity.HasOne(m => m.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(m => m.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                // 인덱스 추가
                entity.HasIndex(m => m.EquipmentId);
                entity.HasIndex(m => m.Type);
                entity.HasIndex(m => m.Status);
                entity.HasIndex(m => m.ScheduledDate);
                entity.HasIndex(m => m.CreatedAt);
            });

            // EquipmentFailure 엔티티 설정
            modelBuilder.Entity<EquipmentFailure>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.Title)
                    .IsRequired()
                    .HasMaxLength(200);
                    
                entity.Property(e => e.Description)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.RootCause)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.Resolution)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.PreventiveAction)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.Notes)
                    .HasMaxLength(1000);
                    
                entity.Property(e => e.FailureDate)
                    .IsRequired();
                    
                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                // 관계 설정
                entity.HasOne(f => f.Equipment)
                    .WithMany(e => e.Failures)
                    .HasForeignKey(f => f.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasOne(f => f.AssignedToUser)
                    .WithMany()
                    .HasForeignKey(f => f.AssignedToUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                entity.HasOne(f => f.ReportedByUser)
                    .WithMany()
                    .HasForeignKey(f => f.ReportedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                // 인덱스 추가
                entity.HasIndex(f => f.EquipmentId);
                entity.HasIndex(f => f.Type);
                entity.HasIndex(f => f.Severity);
                entity.HasIndex(f => f.FailureDate);
                entity.HasIndex(f => f.CreatedAt);
            });

            // EquipmentAttachment 엔티티 설정
            modelBuilder.Entity<EquipmentAttachment>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.FileName)
                    .IsRequired()
                    .HasMaxLength(255);
                    
                entity.Property(e => e.FilePath)
                    .IsRequired()
                    .HasMaxLength(500);
                    
                entity.Property(e => e.ContentType)
                    .IsRequired()
                    .HasMaxLength(100);
                    
                entity.Property(e => e.FileSize)
                    .IsRequired();
                    
                entity.Property(e => e.Description)
                    .HasMaxLength(200);
                    
                entity.Property(e => e.UploadedAt)
                    .IsRequired();

                // 관계 설정
                entity.HasOne(a => a.Equipment)
                    .WithMany(e => e.Attachments)
                    .HasForeignKey(a => a.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UploadedBy)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                // 인덱스 추가
                entity.HasIndex(a => a.EquipmentId);
                entity.HasIndex(a => a.UploadedBy);
                entity.HasIndex(a => a.UploadedAt);
            });

            // 시드 데이터 제거 - Program.cs에서 관리자 계정만 생성
        }
}
