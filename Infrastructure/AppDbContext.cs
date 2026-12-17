using Microsoft.EntityFrameworkCore;
using PaymentTracker.Domain;
using PaymentTracker.Domain.Payments;
using System.Reflection.Emit;

namespace PaymentTracker.Infrastructure;

public class AppDbContext : DbContext
{
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<UserSettings> Settings => Set<UserSettings>();
    public DbSet<NotificationRecord> NotificationRecords => Set<NotificationRecord>();

    private readonly string _dbPath;

    public AppDbContext() : this(GetDefaultPath()) { }

    public AppDbContext(string dbPath)
    {
        _dbPath = dbPath;
        Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
    }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
        _dbPath = GetDefaultPath();
    }

    // БД лежит в профиле пользователя, а не в bin — переживает пересборку проекта
    private static string GetDefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PaymentTracker", "payments.db");

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
            options.UseSqlite($"Data Source={_dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Иерархия платежей: одна таблица + дискриминатор (TPH)
        mb.Entity<Payment>(b =>
        {
            b.ToTable("Payments");
            b.HasKey(p => p.Id);
            b.Property(p => p.Name).IsRequired().HasMaxLength(100);
            b.Property(p => p.Category).HasConversion<string>().HasMaxLength(20);
            b.Property(p => p.Comment).HasMaxLength(500);

            b.HasDiscriminator<string>("PaymentType")
                .HasValue<Subscription>("Subscription")
                .HasValue<TrialSubscription>("Trial")
                .HasValue<InstallmentPayment>("Installment");

            // Value Objects как составные части строки (owned types)
            b.OwnsOne(p => p.Amount, m =>
            {
                m.Property(x => x.Amount).HasColumnName("Amount"); // SQLite хранит decimal как TEXT
                m.Property(x => x.Currency).HasColumnName("Currency").HasMaxLength(3);
            });
            b.OwnsOne(p => p.Period, pr =>
            {
                pr.Property(x => x.Interval).HasColumnName("PeriodInterval");
                pr.Property(x => x.Unit).HasColumnName("PeriodUnit")
                    .HasConversion<string>().HasMaxLength(10);
            });
        });

        // Настройки: единственная запись
        mb.Entity<UserSettings>(b =>
        {
            b.ToTable("UserSettings");
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.HasData(new UserSettings { Id = 1 });
        });

        // Журнал уведомлений: связь 1:M с платежами
        mb.Entity<NotificationRecord>(b =>
        {
            b.ToTable("NotificationRecords");
            b.HasKey(n => n.Id);
            b.Property(n => n.Message).IsRequired().HasMaxLength(500);
            b.HasOne(n => n.Payment).WithMany()
                .HasForeignKey(n => n.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(n => new { n.PaymentId, n.SentAt });
        });
    }
}