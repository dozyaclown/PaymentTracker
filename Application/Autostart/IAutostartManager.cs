namespace PaymentTracker.Application.Autostart;

// Абстракция автозапуска: UI не знает, как именно он устроен в ОС.
public interface IAutostartManager
{
    bool IsEnabled();
    void Enable(TimeOnly notifyTime);
    void Disable();
}