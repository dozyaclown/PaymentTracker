namespace PaymentTracker.Infrastructure.Repositories;

public sealed class UnitOfWork : IUnitOfWork, IDisposable
{
    private readonly AppDbContext _ctx = new();
    private IPaymentRepository? _payments;
    private ISettingsRepository? _settings;
    private INotificationRepository? _notifications;

    public IPaymentRepository Payments => _payments ??= new PaymentRepository(_ctx);
    public ISettingsRepository Settings => _settings ??= new SettingsRepository(_ctx);
    public INotificationRepository Notifications => _notifications ??= new NotificationRepository(_ctx);

    public Task<int> SaveChangesAsync() => _ctx.SaveChangesAsync();
    public void Dispose() => _ctx.Dispose();
}