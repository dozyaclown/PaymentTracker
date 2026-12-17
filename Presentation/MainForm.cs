using PaymentTracker.Domain;
using PaymentTracker.Domain.Payments;
using PaymentTracker.Infrastructure.Repositories;

namespace PaymentTracker.Presentation;

public sealed class MainForm : Form
{
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        RowHeadersVisible = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };

    private readonly Label _summary = new()
    {
        Dock = DockStyle.Bottom,
        Height = 34,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 8, 0)
    };

    private readonly FlowLayoutPanel _buttons = new()
    {
        Dock = DockStyle.Bottom,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = true,
        Padding = new Padding(8)
    };

    public MainForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "PaymentTracker — регулярные платежи";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 620);
        MinimumSize = new Size(760, 480);

        _grid.Columns.Add("Id", "Id"); _grid.Columns["Id"]!.Visible = false;
        _grid.Columns.Add("Name", "Название");
        _grid.Columns.Add("Kind", "Тип");
        _grid.Columns.Add("Amount", "Сумма");
        _grid.Columns.Add("Next", "След. платёж");
        _grid.Columns.Add("Days", "Осталось дней");
        _grid.Columns.Add("Cat", "Категория");
        _grid.Columns.Add("Active", "Активен");
        _grid.Columns["Name"]!.FillWeight = 220;
        _grid.Columns["Kind"]!.FillWeight = 130;
        _grid.Columns["Amount"]!.FillWeight = 110;
        _grid.Columns["Next"]!.FillWeight = 110;
        _grid.Columns["Days"]!.FillWeight = 90;
        _grid.Columns["Cat"]!.FillWeight = 130;
        _grid.Columns["Active"]!.FillWeight = 70;

        _buttons.Controls.Add(MakeButton("Добавить", async (_, _) => await AddAsync()));
        _buttons.Controls.Add(MakeButton("Изменить", async (_, _) => await EditAsync()));
        _buttons.Controls.Add(MakeButton("Удалить", async (_, _) => await DeleteAsync()));
        _buttons.Controls.Add(MakeButton("Обновить", async (_, _) => await LoadRowsAsync()));
        _buttons.Controls.Add(MakeButton("Настройки", (_, _) => OpenSettings()));
        _buttons.Controls.Add(MakeButton("Статистика", (_, _) => OpenStats()));

        Controls.Add(_grid);
        Controls.Add(_summary);
        Controls.Add(_buttons);

        Load += async (_, _) => await LoadRowsAsync();
    }

    // Окно никогда не больше рабочей области экрана (с учётом масштаба DPI)
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var wa = Screen.FromControl(this).WorkingArea;
        if (Width > wa.Width - 40 || Height > wa.Height - 40)
            Size = new Size(Math.Min(Width, wa.Width - 40), Math.Min(Height, wa.Height - 40));
    }

    private static Button MakeButton(string text, EventHandler onClick)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(110, 34),
            Padding = new Padding(10, 4, 10, 4)
        };
        b.Click += onClick;
        return b;
    }

    private async Task LoadRowsAsync()
    {
        using var uow = new UnitOfWork();
        var payments = await uow.Payments.GetAllAsync();
        var today = DateTime.Today;

        _grid.Rows.Clear();
        foreach (var p in payments.OrderBy(p => p.GetNextPaymentDate(today)))
            _grid.Rows.Add(p.Id, p.Name, KindName(p), p.Amount.ToString(),
                p.GetNextPaymentDate(today).ToString("dd.MM.yyyy"),
                p.DaysUntilPayment(today), CategoryName(p.Category),
                p.IsActive ? "да" : "нет");

        var active = payments.Where(p => p.IsActive).ToList();
        var nearest = active.OrderBy(p => p.GetNextPaymentDate(today)).FirstOrDefault();
        _summary.Text = nearest == null
            ? "Активных платежей нет."
            : $"Активных: {active.Count}. Ближайший: «{nearest.Name}» — {nearest.GetNextPaymentDate(today):dd.MM.yyyy} (через {nearest.DaysUntilPayment(today)} дн.)";
    }

    private static string KindName(Payment p) => p switch
    {
        TrialSubscription => "Пробный период",
        InstallmentPayment => "Рассрочка",
        _ => "Подписка"
    };

    private static string CategoryName(PaymentCategory c) => c switch
    {
        PaymentCategory.Entertainment => "Развлечения",
        PaymentCategory.Work => "Работа",
        PaymentCategory.Essential => "Обязательные",
        PaymentCategory.Health => "Здоровье",
        PaymentCategory.Education => "Образование",
        _ => "Прочее"
    };

    private int? SelectedId() => _grid.CurrentRow?.Cells["Id"].Value is int id ? id : null;

    private async Task AddAsync()
    {
        using var dlg = new EditPaymentForm(null);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var uow = new UnitOfWork();
        await uow.Payments.AddAsync(dlg.Result!);
        await uow.SaveChangesAsync();
        await LoadRowsAsync();
    }

    private async Task EditAsync()
    {
        var id = SelectedId();
        if (id == null) { MessageBox.Show("Выберите запись в таблице."); return; }
        using var uow = new UnitOfWork();
        var existing = await uow.Payments.GetByIdAsync(id.Value);
        if (existing == null) return;

        using var dlg = new EditPaymentForm(existing);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        dlg.Result!.Id = id.Value;
        uow.Payments.Update(dlg.Result);
        await uow.SaveChangesAsync();
        await LoadRowsAsync();
    }

    private async Task DeleteAsync()
    {
        var id = SelectedId();
        if (id == null) { MessageBox.Show("Выберите запись в таблице."); return; }
        if (MessageBox.Show("Удалить выбранный платёж?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        using var uow = new UnitOfWork();
        var existing = await uow.Payments.GetByIdAsync(id.Value);
        if (existing == null) return;
        uow.Payments.Remove(existing);
        await uow.SaveChangesAsync();
        await LoadRowsAsync();
    }

    private void OpenSettings()
    {
        using var dlg = new SettingsForm();
        dlg.ShowDialog(this);
    }

    private void OpenStats()
    {
        using var dlg = new StatisticsForm();
        dlg.ShowDialog(this);
    }
}