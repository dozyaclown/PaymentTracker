using PaymentTracker.Application.Notifications;
using PaymentTracker.Domain;
using PaymentTracker.Infrastructure.Repositories;

namespace PaymentTracker.Application;

public sealed class NotificationManager
{
    private readonly IUnitOfWork _uow;
    private readonly IReadOnlyList<INotificationStrategy> _strategies;

    public NotificationManager(IUnitOfWork uow, IEnumerable<INotificationStrategy> strategies)
    {
        _uow = uow;
        _strategies = strategies.ToList();
    }

    // Проверка платежей и рассылка уведомлений. Возвращает число отправленных.
    public async Task<int> CheckAndNotifyAsync(DateTime today)
    {
        var settings = await _uow.Settings.GetAsync();          // БР-1: горизонт предупреждения
        var payments = await _uow.Payments.GetActiveAsync();    // БР-3: только активные
        int sent = 0;

        foreach (var payment in payments)
        {
            if (!payment.IsDueSoon(today, settings.DaysBeforeNotify)) continue;
            if (await _uow.Notifications.WasNotifiedTodayAsync(payment.Id, today)) continue; // БР-2

            var message = new NotificationMessage(
                payment.Name, payment.BuildWarningMessage(today), payment.GetPriority());

            foreach (var strategy in _strategies)
                strategy.Send(message);

            await _uow.Notifications.AddAsync(
                new NotificationRecord(payment.Id, DateTime.Now, message.Body));
            sent++;
        }

        await _uow.SaveChangesAsync();
        return sent;
    }
}