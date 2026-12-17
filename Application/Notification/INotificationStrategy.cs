using PaymentTracker.Domain.Payments;

namespace PaymentTracker.Application.Notifications;

public interface INotificationStrategy
{
    string ChannelName { get; }
    void Send(NotificationMessage message);
}