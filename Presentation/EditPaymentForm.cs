using PaymentTracker.Domain;
using PaymentTracker.Domain.Payments;
using PaymentTracker.Domain.ValueObjects;

namespace PaymentTracker.Presentation;

public sealed class EditPaymentForm : Form
{
    private readonly TextBox _name = new() { Width = 280 };
    private readonly ComboBox _kind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly NumericUpDown _amount = new() { Minimum = 0, Maximum = 1000000, DecimalPlaces = 2, Width = 130 };
    private readonly ComboBox _currency = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    private readonly NumericUpDown _interval = new() { Minimum = 1, Maximum = 365, Value = 1, Width = 90 };
    private readonly ComboBox _unit = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly DateTimePicker _start = new() { Format = DateTimePickerFormat.Short, Width = 140 };
    private readonly ComboBox _category = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
    private readonly DateTimePicker _trialEnd = new() { Format = DateTimePickerFormat.Short, Width = 140 };
    private readonly NumericUpDown _total = new() { Minimum = 1, Maximum = 120, Value = 3, Width = 90 };

    public Payment? Result { get; private set; }

    public EditPaymentForm(Payment? existing)
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = existing == null ? "Новый платёж" : "Изменение платежа";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 640);
        MinimumSize = new Size(420, 400);

        _kind.Items.AddRange(new object[] { "Подписка", "Пробный период", "Рассрочка" });
        _currency.Items.AddRange(new object[] { "RUB", "USD", "EUR" });
        _unit.Items.AddRange(new object[] { "День", "Неделя", "Месяц", "Год" });
        _category.Items.AddRange(new object[] { "Развлечения", "Работа", "Обязательные", "Здоровье", "Образование", "Прочее" });
        _kind.SelectedIndex = 0; _currency.SelectedIndex = 0;
        _unit.SelectedIndex = 2; _category.SelectedIndex = 0;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(12)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        void Row(string label, Control c)
        {
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 0, 0) });
            table.Controls.Add(c);
        }
        Row("Название:", _name);
        Row("Тип:", _kind);
        Row("Сумма:", _amount);
        Row("Валюта:", _currency);
        Row("Интервал:", _interval);
        Row("Единица:", _unit);
        Row("Начало:", _start);
        Row("Категория:", _category);
        Row("Конец пробного:", _trialEnd);
        Row("Платежей всего:", _total);

        var ok = new Button { Text = "Сохранить", AutoSize = true, MinimumSize = new Size(110, 36), Padding = new Padding(10, 4, 10, 4) };
        ok.Click += (_, _) => Save();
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

        _kind.SelectedIndexChanged += (_, _) => Toggle();
        Toggle();
        if (existing != null) Prefill(existing);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var wa = Screen.FromControl(this).WorkingArea;
        if (Width > wa.Width - 40 || Height > wa.Height - 40)
            Size = new Size(Math.Min(Width, wa.Width - 40), Math.Min(Height, wa.Height - 40));
    }

    private void Toggle()
    {
        _trialEnd.Enabled = _kind.SelectedIndex == 1;
        _total.Enabled = _kind.SelectedIndex == 2;
    }

    private void Prefill(Payment p)
    {
        _name.Text = p.Name;
        _amount.Value = p.Amount.Amount;
        _currency.SelectedItem = p.Amount.Currency;
        if (_currency.SelectedIndex < 0) _currency.SelectedIndex = 0;
        _interval.Value = p.Period.Interval;
        _unit.SelectedIndex = (int)p.Period.Unit;
        _start.Value = p.StartDate;
        _category.SelectedIndex = (int)p.Category;
        switch (p)
        {
            case TrialSubscription t: _kind.SelectedIndex = 1; _trialEnd.Value = t.TrialEndDate; break;
            case InstallmentPayment i: _kind.SelectedIndex = 2; _total.Value = i.TotalPayments; break;
            default: _kind.SelectedIndex = 0; break;
        }
    }

    private void Save()
    {
        try
        {
            Result = Build();
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private Payment Build()
    {
        var name = _name.Text.Trim();
        if (name.Length == 0) throw new ArgumentException("Название не задано.");
        var amount = new Money(_amount.Value, _currency.Text);
        var period = new PaymentPeriod((int)_interval.Value, (PeriodUnit)_unit.SelectedIndex);
        var cat = (PaymentCategory)_category.SelectedIndex;
        var start = _start.Value.Date;

        return _kind.SelectedIndex switch
        {
            0 => new Subscription(name, amount, period, start, cat),
            1 => new TrialSubscription(name, amount, period, start, _trialEnd.Value.Date, cat),
            2 => new InstallmentPayment(name, amount, period, start, (int)_total.Value, cat),
            _ => throw new InvalidOperationException("Неизвестный тип платежа.")
        };
    }
}