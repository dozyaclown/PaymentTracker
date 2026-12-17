namespace PaymentTracker.Domain;

// Пользовательские настройки. В БД всегда одна запись (Id = 1).
public class UserSettings
{
    public int Id { get; set; } = 1;
    public int DaysBeforeNotify { get; set; } = 3;      // за сколько дней предупреждать
    public TimeOnly NotifyTime { get; set; } = new(9, 0); // во сколько проверять/уведомлять
    public bool AutostartEnabled { get; set; }
}