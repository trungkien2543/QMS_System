using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace QMS_System.Models
{
    public class MyDBContext : DbContext
    {
        public MyDBContext(DbContextOptions<MyDBContext> options) : base(options) { }

        public DbSet<Unit> Units => Set<Unit>();
        public DbSet<News> News => Set<News>();
        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Device> Devices => Set<Device>();
        public DbSet<Service> Services => Set<Service>();
        public DbSet<Counter> Counters => Set<Counter>();
        public DbSet<CounterSession> CounterSessions => Set<CounterSession>();
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<TicketFeedback> TicketFeedbacks => Set<TicketFeedback>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<TicketHandling> TicketHandlings => Set<TicketHandling>();
        public DbSet<TicketNumberingRule> TicketNumberingRules => Set<TicketNumberingRule>();
        public DbSet<TicketSequence> TicketSequences => Set<TicketSequence>();
        public DbSet<TicketTransfer> TicketTransfers => Set<TicketTransfer>();
        public DbSet<FeedbackTemplate> FeedbackTemplates => Set<FeedbackTemplate>();
        public DbSet<FeedbackQuestion> FeedbackQuestions => Set<FeedbackQuestion>();
        public DbSet<FeedbackQuestionOption> FeedbackQuestionOptions => Set<FeedbackQuestionOption>();
        public DbSet<FeedbackSetting> FeedbackSettings => Set<FeedbackSetting>();
        public DbSet<FeedbackAnswer> FeedbackAnswers => Set<FeedbackAnswer>();
        public DbSet<NewsAttachment> NewsAttachments => Set<NewsAttachment>();
        public DbSet<NotificationRecipient> NotificationRecipients => Set<NotificationRecipient>();
        public DbSet<NotificationAttachment> NotificationAttachments => Set<NotificationAttachment>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Unit>(b =>
            {
                b.HasKey(x => x.Code);

                b.HasIndex(x => x.Email).IsUnique();

                b.HasIndex(x => x.Phone).IsUnique();

                b.Property(x => x.Status).HasConversion<int>();

                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            });

            modelBuilder.Entity<Account>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => x.UserName).IsUnique();
                b.HasIndex(x => x.Email).IsUnique();
                b.HasIndex(x => x.Phone).IsUnique();

                b.Property(x => x.Avatar).HasColumnType("bytea");

                b.HasOne(x => x.Unit)
                 .WithMany(u => u.Accounts)
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.Role)
                 .WithMany(r => r.Accounts)
                 .HasForeignKey(x => x.RoleId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Một tài khoản có thể được phân cho nhiều quầy, một quầy có nhiều tài khoản
                b.HasMany(x => x.Counters)
                 .WithMany(c => c.Accounts)
                 .UsingEntity(j => j.ToTable("AccountCounter"));

                b.Property(x => x.Status).HasConversion<int>();
                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            });

            modelBuilder.Entity<News>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasOne(x => x.Unit)
                 .WithMany(u => u.News)
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.PostedByAccount)
                 .WithMany(a => a.News)
                 .HasForeignKey(x => x.PostedByAccountId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.UpdatedByAccount)
                 .WithMany()
                 .HasForeignKey(x => x.UpdatedByAccountId)
                 .OnDelete(DeleteBehavior.SetNull);

                b.HasIndex(x => new { x.UnitCode, x.Status, x.PublishedAt });

                b.Property(x => x.Status).HasConversion<int>();
                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            });

            modelBuilder.Entity<NewsAttachment>(b =>
            {
                b.HasKey(x => x.Id);

                b.Property(x => x.Data).HasColumnType("bytea");
                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

                b.HasIndex(x => x.NewsId);

                b.HasOne(x => x.News)
                 .WithMany(n => n.Attachments)
                 .HasForeignKey(x => x.NewsId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Role>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => x.Name).IsUnique();

                b.Property(x => x.ListPermission).HasColumnType("varchar(10)[]");
            });

            modelBuilder.Entity<Device>(b =>
            {
                b.HasKey(x => x.Code);

                b.HasIndex(x => x.IpAddress);

                b.HasOne(x => x.Unit)
                 .WithMany(u => u.Devices)
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasMany(x => x.Counters)
                 .WithMany(c => c.Devices)
                 .UsingEntity(j => j.ToTable("DeviceCounter"));

                b.HasMany(x => x.Services)
                 .WithMany(s => s.Devices)
                 .UsingEntity(j => j.ToTable("DeviceService"));

                b.Property(x => x.Type).HasConversion<int>();
                b.Property(x => x.Status).HasConversion<int>();
                b.Property(x => x.Volume).HasDefaultValue(50);
                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

                b.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Device_Type", "\"Type\" IN (0, 1, 2, 3)");
                    t.HasCheckConstraint("CK_Device_Volume", "\"Volume\" BETWEEN 0 AND 100");
                });
            });

            modelBuilder.Entity<Counter>(b =>
            {
                b.HasKey(x => x.Code);

                b.HasOne(x => x.Unit)
                 .WithMany(u => u.Counters)
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasMany(x => x.Services)
                 .WithMany(s => s.Counters)
                 .UsingEntity(j => j.ToTable("CounterService"));

                b.Property(x => x.Status).HasConversion<int>();

                b.Property(x => x.OperatingStatus).HasConversion<int>();

            });

            modelBuilder.Entity<Service>(b =>
            {
                b.HasKey(x => x.Code);

                b.HasOne(x => x.Unit)
                 .WithMany(u => u.Services)
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.Property(x => x.Image).HasColumnType("bytea");
                b.Property(x => x.CounterAssignmentMode).HasConversion<int>();
                b.Property(x => x.Status).HasConversion<int>();
            });

            modelBuilder.Entity<CounterSession>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasOne(x => x.Account)
                 .WithMany(a => a.CounterSessions)
                 .HasForeignKey(x => x.AccountId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.Counter)
                 .WithMany(c => c.Sessions)
                 .HasForeignKey(x => x.CounterCode)
                 .OnDelete(DeleteBehavior.Restrict);

                // Mỗi quầy tối đa 1 session đang mở
                b.HasIndex(x => x.CounterCode)
                 .IsUnique()
                 .HasFilter("\"EndedAt\" IS NULL");

                // Mỗi account tối đa 1 session đang mở
                b.HasIndex(x => x.AccountId)
                 .IsUnique()
                 .HasFilter("\"EndedAt\" IS NULL");

                b.Property(x => x.StartedAt).HasDefaultValueSql("now()");
            });

            modelBuilder.Entity<Ticket>(b =>
            {
                b.HasKey(x => x.Id);

                b.Property(x => x.IsPriority).HasDefaultValue(false);

                // Số thứ tự duy nhất theo dịch vụ trong ngày: xử lý ở code hoặc thêm cột ngày cấp

                b.HasIndex(x => new { x.ServiceCode, x.Status, x.IssuedAt });

                // 1 booking tối đa 1 ticket
                b.HasIndex(x => x.BookingId)
                 .IsUnique()
                 .HasFilter("\"BookingId\" IS NOT NULL");

                b.Property(x => x.Status).HasConversion<int>();
                b.Property(x => x.IssuedAt).HasDefaultValueSql("now()");

                b.HasOne(x => x.Service)
                 .WithMany(s => s.Tickets)
                 .HasForeignKey(x => x.ServiceCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.Booking)
                 .WithOne(bk => bk.Ticket)
                 .HasForeignKey<Ticket>(x => x.BookingId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Booking>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => x.QrCode).IsUnique();
                b.HasIndex(x => new { x.ServiceCode, x.SlotStartAt });

                b.Property(x => x.Status).HasConversion<int>();

                b.HasOne(x => x.Customer)
                 .WithMany(c => c.Bookings)
                 .HasForeignKey(x => x.CustomerId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.Service)
                 .WithMany(s => s.Bookings)
                 .HasForeignKey(x => x.ServiceCode)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TicketHandling>(b =>
            {
                b.ToTable("TicketHandling");

                b.HasKey(x => x.Id);

                b.Property(x => x.Status).HasConversion<int>();

                // Mỗi ticket tối đa 1 handling đang mở
                b.HasIndex(x => x.TicketId)
                 .IsUnique()
                 .HasFilter("\"EndedAt\" IS NULL");

                // Tìm nhanh handling mới nhất của ticket (ORDER BY Id DESC LIMIT 1)
                b.HasIndex(x => new { x.TicketId, x.Id });

                b.HasIndex(x => new { x.CounterCode, x.EndedAt });

                b.HasOne(x => x.Ticket)
                 .WithMany(t => t.TicketHandlings)
                 .HasForeignKey(x => x.TicketId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(x => x.Counter)
                 .WithMany(c => c.TicketHandlings)
                 .HasForeignKey(x => x.CounterCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.CounterSession)
                 .WithMany(s => s.TicketHandlings)
                 .HasForeignKey(x => x.CounterSessionId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.TransferredFromHandling)
                 .WithMany()
                 .HasForeignKey(x => x.TransferredFromHandlingId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Customer>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => x.CCCD).IsUnique();
                b.HasIndex(x => x.Email).IsUnique();

                b.Property(x => x.Status).HasConversion<int>();

                b.HasOne(x => x.Unit)
                 .WithMany(u => u.Customers)
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TicketFeedback>(b =>
            {
                b.HasKey(x => x.Id);

                // Mỗi STT trong một ngày của một đơn vị chỉ có 1 đánh giá, đánh giá lại thì ghi đè
                b.HasIndex(x => new { x.UnitCode, x.TicketNumber, x.ServiceDate }).IsUnique();

                // Danh sách sắp xếp mới nhất trước
                b.HasIndex(x => x.CreatedAt);

                // Mỗi lượt phục vụ tối đa 1 đánh giá (chỉ xét khi có liên kết)
                b.HasIndex(x => x.TicketHandlingId)
                 .IsUnique()
                 .HasFilter("\"TicketHandlingId\" IS NOT NULL");

                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

                b.HasOne(x => x.Unit)
                 .WithMany()
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.Counter)
                 .WithMany()
                 .HasForeignKey(x => x.CounterCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.TicketHandling)
                 .WithOne(h => h.Feedback)
                 .HasForeignKey<TicketFeedback>(x => x.TicketHandlingId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            // MỚI: câu trả lời của khách (bản chụp câu hỏi, không khóa ngoại sang FeedbackQuestion)
            modelBuilder.Entity<FeedbackAnswer>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => new { x.TicketFeedbackId, x.Order });

                b.Property(x => x.QuestionType).HasConversion<int>();

                b.HasOne(x => x.TicketFeedback)
                 .WithMany(f => f.Answers)
                 .HasForeignKey(x => x.TicketFeedbackId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Notification>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => new { x.UnitCode, x.CreatedAt });

                b.Property(x => x.Channel).HasConversion<int>();
                b.Property(x => x.SendMode).HasConversion<int>();
                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

                b.HasOne(x => x.Unit)
                 .WithMany()
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.CreatedByAccount)
                 .WithMany(a => a.CreatedNotifications)
                 .HasForeignKey(x => x.CreatedByAccountId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<NotificationRecipient>(b =>
            {
                b.HasKey(x => x.Id);

                // Không thêm trùng một khách trong một thông báo
                b.HasIndex(x => new { x.NotificationId, x.CustomerId }).IsUnique();

                b.HasIndex(x => new { x.Status, x.NotificationId });
                b.HasIndex(x => new { x.CustomerId, x.ReadAt });

                b.Property(x => x.Status).HasConversion<int>();

                b.HasOne(x => x.Notification)
                 .WithMany(n => n.Recipients)
                 .HasForeignKey(x => x.NotificationId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(x => x.Customer)
                 .WithMany(c => c.NotificationRecipients)
                 .HasForeignKey(x => x.CustomerId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<NotificationAttachment>(b =>
            {
                b.HasKey(x => x.Id);

                b.Property(x => x.Data).HasColumnType("bytea");
                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

                b.HasIndex(x => x.NotificationId);

                b.HasOne(x => x.Notification)
                 .WithMany(n => n.Attachments)
                 .HasForeignKey(x => x.NotificationId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TicketNumberingRule>(b =>
            {
                b.HasKey(x => x.Id);

                b.Property(x => x.Scope).HasConversion<int>();
                b.Property(x => x.CodeSource).HasConversion<int>();
                b.Property(x => x.CodePosition).HasConversion<int>();
                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

                b.HasOne(x => x.Unit)
                 .WithOne(u => u.NumberingRule)
                 .HasForeignKey<TicketNumberingRule>(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.Service)
                 .WithOne(s => s.NumberingRule)
                 .HasForeignKey<TicketNumberingRule>(x => x.ServiceCode)
                 .OnDelete(DeleteBehavior.Restrict);

                // Mỗi đơn vị tối đa 1 quy tắc chung
                b.HasIndex(x => x.UnitCode)
                 .IsUnique()
                 .HasFilter("\"UnitCode\" IS NOT NULL");

                // Mỗi dịch vụ tối đa 1 quy tắc riêng
                b.HasIndex(x => x.ServiceCode)
                 .IsUnique()
                 .HasFilter("\"ServiceCode\" IS NOT NULL");

                b.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_TicketNumberingRule_Scope",
                        "(\"Scope\" = 0 AND \"UnitCode\" IS NOT NULL AND \"ServiceCode\" IS NULL) " +
                        "OR (\"Scope\" = 1 AND \"ServiceCode\" IS NOT NULL AND \"UnitCode\" IS NULL)");

                    t.HasCheckConstraint("CK_TicketNumberingRule_CodeSource",
                        "(\"CodeSource\" = 1 AND \"ManualCode\" IS NOT NULL) OR (\"CodeSource\" = 0 AND \"ManualCode\" IS NULL)");
                });
            });

            modelBuilder.Entity<TicketSequence>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => new { x.RuleId, x.Date }).IsUnique();

                b.HasOne(x => x.Rule)
                 .WithMany(r => r.Sequences)
                 .HasForeignKey(x => x.RuleId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TicketTransfer>(b =>
            {
                b.HasKey(x => x.Id);

                b.Property(x => x.Status).HasConversion<int>();

                // Mỗi ticket tối đa 1 yêu cầu chuyển đang chờ
                b.HasIndex(x => x.TicketId)
                 .IsUnique()
                 .HasFilter("\"Status\" = 0");

                b.HasIndex(x => new { x.ToCounterCode, x.Status });
                b.HasIndex(x => new { x.Status, x.ExpiresAt });

                b.HasOne(x => x.Ticket)
                 .WithMany()
                 .HasForeignKey(x => x.TicketId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(x => x.FromHandling)
                 .WithMany()
                 .HasForeignKey(x => x.FromHandlingId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.FromCounter)
                 .WithMany()
                 .HasForeignKey(x => x.FromCounterCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.ToCounter)
                 .WithMany()
                 .HasForeignKey(x => x.ToCounterCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.RequestedByAccount)
                 .WithMany()
                 .HasForeignKey(x => x.RequestedByAccountId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(x => x.RespondedByAccount)
                 .WithMany()
                 .HasForeignKey(x => x.RespondedByAccountId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // MỚI: mẫu đánh giá
            modelBuilder.Entity<FeedbackTemplate>(b =>
            {
                b.HasKey(x => x.Code);

                b.HasIndex(x => x.UnitCode);

                b.HasOne(x => x.Unit)
                 .WithMany()
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            });

            modelBuilder.Entity<FeedbackQuestion>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasIndex(x => new { x.TemplateCode, x.Order });

                b.Property(x => x.Type).HasConversion<int>();

                b.HasOne(x => x.Template)
                 .WithMany(t => t.Questions)
                 .HasForeignKey(x => x.TemplateCode)
                 .OnDelete(DeleteBehavior.Cascade);

                b.ToTable(t => t.HasCheckConstraint(
                    "CK_FeedbackQuestion_MaxStars",
                    "\"MaxStars\" IS NULL OR \"MaxStars\" BETWEEN 1 AND 5"));
            });

            modelBuilder.Entity<FeedbackQuestionOption>(b =>
            {
                b.HasKey(x => x.Id);

                b.HasOne(x => x.Question)
                 .WithMany(q => q.Options)
                 .HasForeignKey(x => x.QuestionId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // MỚI: mẫu đang chọn ở Thiết lập hiển thị (mỗi đơn vị 1 dòng)
            modelBuilder.Entity<FeedbackSetting>(b =>
            {
                b.HasKey(x => x.UnitCode);

                b.HasOne(x => x.Unit)
                 .WithMany()
                 .HasForeignKey(x => x.UnitCode)
                 .OnDelete(DeleteBehavior.Restrict);

                // Không cho xóa mẫu đang được chọn
                b.HasOne(x => x.Template)
                 .WithMany()
                 .HasForeignKey(x => x.TemplateCode)
                 .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}