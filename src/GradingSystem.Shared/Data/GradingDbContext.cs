using GradingSystem.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace GradingSystem.Shared.Data;

/// <summary>
/// DbContext dùng chung cho Submission API, Grading Worker và Notification Service.
/// </summary>
public class GradingDbContext(DbContextOptions<GradingDbContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => s.StudentCode).IsUnique();
            entity.Property(s => s.StudentCode).HasMaxLength(32).IsRequired();
            entity.Property(s => s.FullName).HasMaxLength(150).IsRequired();
            entity.Property(s => s.Email).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<Assignment>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.HasIndex(a => a.Code).IsUnique();
            entity.Property(a => a.Code).HasMaxLength(32).IsRequired();
            entity.Property(a => a.Title).HasMaxLength(200).IsRequired();
            entity.Property(a => a.Description).HasMaxLength(2000).IsRequired();
            entity.Property(a => a.ExpectedKeywords).HasMaxLength(500).IsRequired();
        });

        modelBuilder.Entity<Submission>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Content).IsRequired();
            entity.Property(s => s.Language).HasMaxLength(32).IsRequired();
            entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(s => s.Feedback).HasMaxLength(2000);

            entity.HasOne(s => s.Assignment)
                .WithMany(a => a.Submissions)
                .HasForeignKey(s => s.AssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Student)
                .WithMany(st => st.Submissions)
                .HasForeignKey(s => s.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(s => new { s.StudentId, s.SubmittedAt });
        });

        modelBuilder.Entity<NotificationLog>(entity =>
        {
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Message).HasMaxLength(1000).IsRequired();
            entity.Property(n => n.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(n => n.StudentId);
        });

        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        var baseDate = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

        modelBuilder.Entity<Student>().HasData(
            new Student
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                StudentCode = "SV001",
                FullName = "Nguyễn Văn An",
                Email = "an.nv@student.edu.vn"
            },
            new Student
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                StudentCode = "SV002",
                FullName = "Trần Thị Bình",
                Email = "binh.tt@student.edu.vn"
            },
            new Student
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                StudentCode = "SV003",
                FullName = "Lê Hoàng Cường",
                Email = "cuong.lh@student.edu.vn"
            }
        );

        modelBuilder.Entity<Assignment>().HasData(
            new Assignment
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
                Code = "BT01",
                Title = "Tính tổng hai số nguyên bằng C#",
                Description = "Viết hàm static int Sum(int a, int b) trả về tổng của a và b.",
                ExpectedKeywords = "int,Sum,return",
                MinLength = 25,
                MaxScore = 100,
                DueAt = baseDate.AddDays(14)
            },
            new Assignment
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
                Code = "BT02",
                Title = "Kiểm tra số nguyên tố",
                Description = "Viết hàm IsPrime(int n) sử dụng vòng lặp for và điều kiện if để kiểm tra số nguyên tố.",
                ExpectedKeywords = "bool,IsPrime,for,if,return",
                MinLength = 50,
                MaxScore = 100,
                DueAt = baseDate.AddDays(21)
            },
            new Assignment
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
                Code = "BT03",
                Title = "Truy vấn SQL danh sách sinh viên",
                Description = "Viết câu lệnh SQL lấy danh sách sinh viên có điểm >= 80 và sắp xếp giảm dần theo điểm.",
                ExpectedKeywords = "SELECT,FROM,WHERE,ORDER BY",
                MinLength = 35,
                MaxScore = 100,
                DueAt = baseDate.AddDays(30)
            }
        );
    }
}
