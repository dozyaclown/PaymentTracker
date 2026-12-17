using Microsoft.Win32.TaskScheduler;
using PaymentTracker.Application.Autostart;

namespace PaymentTracker.Infrastructure.Autostart;

public sealed class WindowsTaskSchedulerManager : IAutostartManager
{
    private const string DailyTaskName = "PaymentTracker_DailyCheck";
    private const string LogonTaskName = "PaymentTracker_OnLogon";

    private static string ExePath => Environment.ProcessPath!;

    public bool IsEnabled()
    {
        using var ts = new TaskService();
        return ts.GetTask(DailyTaskName) != null;
    }

    public void Enable(TimeOnly notifyTime)
    {
        using var ts = new TaskService();

        // 1) Ежедневно в заданное пользователем время
        var daily = ts.NewTask();
        daily.RegistrationInfo.Description = "Ежедневная проверка регулярных платежей PaymentTracker.";
        daily.Triggers.Add(new DailyTrigger
        {
            DaysInterval = 1,
            StartBoundary = DateTime.Today.Add(notifyTime.ToTimeSpan())
        }); daily.Actions.Add(new ExecAction(ExePath, "--silent-check", null));
        Configure(daily);
        ts.RootFolder.RegisterTaskDefinition(DailyTaskName, daily);

        // 2) При входе в Windows — страховка на случай, если ПК был выключен в момент проверки
        var logon = ts.NewTask();
        logon.RegistrationInfo.Description = "Проверка регулярных платежей при входе в Windows.";
        logon.Triggers.Add(new LogonTrigger { Delay = TimeSpan.FromMinutes(1) });
        logon.Actions.Add(new ExecAction(ExePath, "--silent-check", null));
        Configure(logon);
        ts.RootFolder.RegisterTaskDefinition(LogonTaskName, logon);
    }

    public void Disable()
    {
        using var ts = new TaskService();
        ts.RootFolder.DeleteTask(DailyTaskName, false);
        ts.RootFolder.DeleteTask(LogonTaskName, false);
    }

    private static void Configure(TaskDefinition td)
    {
        td.Settings.DisallowStartIfOnBatteries = false;   // работаем и от батареи
        td.Settings.StopIfGoingOnBatteries = false;
        td.Settings.StartWhenAvailable = true;            // догнать пропущенный запуск
        td.Settings.ExecutionTimeLimit = TimeSpan.FromMinutes(5);
        td.Settings.MultipleInstances = TaskInstancesPolicy.IgnoreNew;
    }
}