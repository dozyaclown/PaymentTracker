using PaymentTracker.Application;
using PaymentTracker.Application.Notifications;
using PaymentTracker.Infrastructure;
using PaymentTracker.Infrastructure.Repositories;
using PaymentTracker.Infrastructure.Autostart;
using PaymentTracker.Presentation;

namespace PaymentTracker;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        DbInitializer.Initialize();

        if (args.Contains("--self-test"))
        {
            var lines = SelfTest.Run();
            File.AppendAllText(LogPath(), string.Join("\n", lines) + "\n");
            MessageBox.Show(string.Join("\n", lines), "Самотестирование доменных правил");
            return;
        }

        if (args.Contains("--register-autostart"))
        {
            using var uow = new UnitOfWork();
            var settings = uow.Settings.GetAsync().GetAwaiter().GetResult();
            new WindowsTaskSchedulerManager().Enable(settings.NotifyTime);
            return;
        }

        if (args.Contains("--unregister-autostart"))
        {
            new WindowsTaskSchedulerManager().Disable();
            return;
        }

        if (args.Contains("--silent-check"))
        {
            RunSilentCheck();
            return;
        }

        System.Windows.Forms.Application.Run(new MainForm( ));
    }

    private static void RunSilentCheck()
    {
        using var uow = new UnitOfWork();
        var manager = new NotificationManager(uow, NotificationStrategyFactory.CreateDefault());
        int sent = manager.CheckAndNotifyAsync(DateTime.Today).GetAwaiter().GetResult();

        File.AppendAllText(LogPath(),
            $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} отправлено уведомлений: {sent}\n");
    }

    private static string LogPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PaymentTracker", "check.log");
}