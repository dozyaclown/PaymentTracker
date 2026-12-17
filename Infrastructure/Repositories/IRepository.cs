using PaymentTracker.Domain;
using PaymentTracker.Domain.Payments;

namespace PaymentTracker.Infrastructure.Repositories;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}

public interface IPaymentRepository : IRepository<Payment>
{
    Task<IReadOnlyList<Payment>> GetActiveAsync();
}

public interface ISettingsRepository
{
    Task<UserSettings> GetAsync();
    void Update(UserSettings settings);
}

public interface INotificationRepository
{
    Task<bool> WasNotifiedTodayAsync(int paymentId, DateTime day);
    Task AddAsync(NotificationRecord record);
}

public interface IUnitOfWork
{
    IPaymentRepository Payments { get; }
    ISettingsRepository Settings { get; }
    INotificationRepository Notifications { get; }
    Task<int> SaveChangesAsync();
}