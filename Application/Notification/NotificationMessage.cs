using PaymentTracker.Domain;

namespace PaymentTracker.Application.Notifications;

// Сообщение уведомления, независимое от канала доставки.
public sealed record NotificationMessage(string Title, string Body, PaymentPriority Priority);