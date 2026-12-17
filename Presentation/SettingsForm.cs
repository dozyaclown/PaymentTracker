using PaymentTracker.Application.Autostart;
using PaymentTracker.Infrastructure.Autostart;
using PaymentTracker.Infrastructure.Repositories;

namespace PaymentTracker.Presentation;

public sealed class SettingsForm : Form
{
    private readonly NumericUpDown _days = new() { Minimum = 1, Maximum = 30, Width = 90 };
    private readonly DateTimePicker _time = new() { Format = DateTimePickerFormat.Time, ShowUpDown = true, Width = 120 };
    private readonly CheckBox _autostart = new() { Text = "Запускать проверку автоматически (Планировщик Windows)", AutoSize = true };
    private readonly IAutostartManager _autostartManager = new WindowsTaskSchedulerManager();

    public SettingsForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "Настройки";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 240);
        MinimumSize = new Size(460, 200);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(12)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        table.Controls.Add(new Label { Text = "Предупреждать за (дней):", AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 0, 0) });
        table.Controls.Add(_days);
        table.Controls.Add(new Label { Text = "Время проверки:", AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 0, 0) });
        table.Controls.Add(_time);
        table.Controls.Add(_autostart);
        table.SetColumnSpan(_autostart, 2);

        var ok = new Button { Text = "Сохранить", AutoSize = true, MinimumSize = new Size(110, 36), Padding = new Padding(10, 4, 10, 4) };
        ok.Click += async (_, _) => await SaveAsync();
        var cancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(110, 36), Padding = new Padding(10, 4, 10, 4) };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(12)
        };
        buttons.Controls.Add(cancel); buttons.Controls.Add(ok);
        AcceptButton = ok; CancelButton = cancel;

        Controls.Add(table);
        Controls.Add(buttons);

        Load += async (_, _) => await LoadAsync();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var wa = Screen.FromControl(this).WorkingArea;
        if (Width > wa.Width - 40 || Height > wa.Height - 40)
            Size = new Size(Math.Min(Width, wa.Width - 40), Math.Min(Height, wa.Height - 40));
    }

    private async Task LoadAsync()
    {
        using var uow = new UnitOfWork();
        var s = await uow.Settings.GetAsync();
        _days.Value = s.DaysBeforeNotify;
        _time.Value = DateTime.Today.Add(s.NotifyTime.ToTimeSpan());
        _autostart.Checked = _autostartManager.IsEnabled();
    }

    private async Task SaveAsync()
    {
        try
        {
            using var uow = new UnitOfWork();
            var s = await uow.Settings.GetAsync();
            s.DaysBeforeNotify = (int)_days.Value;
            s.NotifyTime = TimeOnly.FromDateTime(_time.Value);
            uow.Settings.Update(s);
            await uow.SaveChangesAsync();

            if (_autostart.Checked) _autostartManager.Enable(s.NotifyTime);
            else _autostartManager.Disable();

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка сохранения настроек", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}