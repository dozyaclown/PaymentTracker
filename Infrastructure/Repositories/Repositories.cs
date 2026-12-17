using Microsoft.EntityFrameworkCore;
using PaymentTracker.Domain;
using PaymentTracker.Domain.Payments;

namespace PaymentTracker.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _ctx;
    public PaymentRepository(AppDbContext ctx) => _ctx = ctx;

    // Чтение без отслеживания: иначе Update нового объекта с тем же Id конфликтует
    public async Task<Payment?> GetByIdAsync(int id) =>
        await _ctx.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<Payment>> GetAllAsync() =>
        await _ctx.Payments.AsNoTracking().ToListAsync();

    public async Task AddAsync(Payment entity) => await _ctx.Payments.AddAsync(entity);
    public void Update(Payment entity) => _ctx.Payments.Update(entity);
    public void Remove(Payment entity) => _ctx.Payments.Remove(entity);

    public async Task<IReadOnlyList<Payment>> GetActiveAsync() =>
        await _ctx.Payments.AsNoTracking().Where(p => p.IsActive).ToListAsync();
}

public class SettingsRepository : ISettingsRepository
{
    private readonly AppDbContext _ctx;
    public SettingsRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<UserSettings> GetAsync() => await _ctx.Settings.FirstAsync(s => s.Id == 1);
    public void Update(UserSettings settings) => _ctx.Settings.Update(settings);
}

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _ctx;
    public NotificationRepository(AppDbContext ctx) => _ctx = ctx;

    public async Task<bool> WasNotifiedTodayAsync(int paymentId, DateTime day) =>
        await _ctx.NotificationRecords.AnyAsync(n => n.PaymentId == paymentId
            && n.SentAt >= day.Date && n.SentAt < day.Date.AddDays(1));

    public async Task AddAsync(NotificationRecord record) =>
        await _ctx.NotificationRecords.AddAsync(record);
}