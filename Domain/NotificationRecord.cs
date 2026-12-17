using PaymentTracker.Domain.Payments;

namespace PaymentTracker.Domain;

public class NotificationRecord
{
    public int Id { get; private set; }
    public int PaymentId { get; private set; }
    public Payment Payment { get; private set; } = null!;
    public DateTime SentAt { get; private set; }
    public string Message { get; private set; } = string.Empty;

    private NotificationRecord() { } // требуется EF Core

    public NotificationRecord(int paymentId, DateTime sentAt, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Текст уведомления пуст.");
        PaymentId = paymentId;
        SentAt = sentAt;
        Message = message;
    }
}