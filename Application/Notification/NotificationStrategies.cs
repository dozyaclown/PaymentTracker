using Microsoft.Toolkit.Uwp.Notifications;
using PaymentTracker.Domain.Payments;

namespace PaymentTracker.Application.Notifications;

// Нативное всплывающее уведомление Windows.
public sealed class ToastNotificationStrategy : INotificationStrategy
{
    public string ChannelName => "Toast";

    public void Send(NotificationMessage message) =>
        new ToastContentBuilder()
            .AddText(message.Title)
            .AddText(message.Body)
            .Show();
}

// Канал для отладки и случаев, когда тосты недоступны.
public sealed class MessageBoxNotificationStrategy : INotificationStrategy
{
    public string ChannelName => "MessageBox";

    public void Send(NotificationMessage message) =>
        MessageBox.Show(message.Body, message.Title);
}

public static class NotificationStrategyFactory
{
    public static INotificationStrategy Create(string channel) => channel switch
    {
        "Toast" => new ToastNotificationStrategy(),
        "MessageBox" => new MessageBoxNotificationStrategy(),
        _ => throw new ArgumentException($"Неизвестный канал: {channel}")
    };

    public static IReadOnlyList<INotificationStrategy> CreateDefault() =>
        new[] { Create("Toast") };
}