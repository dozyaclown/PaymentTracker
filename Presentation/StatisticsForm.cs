using PaymentTracker.Domain;
using PaymentTracker.Domain.Payments;
using PaymentTracker.Infrastructure.Repositories;

namespace PaymentTracker.Presentation;

public sealed record PieSlice(string Label, double Value, Color Color);

public sealed class PiePanel : Panel
{
    public IReadOnlyList<PieSlice> Slices { get; set; } = Array.Empty<PieSlice>();

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var total = Slices.Sum(s => s.Value);
        if (total <= 0) { e.Graphics.DrawString("Нет данных", Font, Brushes.Gray, 10, 10); return; }

        var size = Math.Max(60, Math.Min(Width - 230, Height - 40));
        var rect = new Rectangle(20, 20, size, size);
        double start = -90;
        foreach (var s in Slices)
        {
            var sweep = s.Value / total * 360;
            using var brush = new SolidBrush(s.Color);
            e.Graphics.FillPie(brush, rect, (float)start, (float)sweep);
            start += sweep;
        }

        var y = 20;
        foreach (var s in Slices)
        {
            using var brush = new SolidBrush(s.Color);
            e.Graphics.FillRectangle(brush, rect.Right + 20, y, 14, 14);
            e.Graphics.DrawString($"{s.Label} — {s.Value:N2}", Font, Brushes.Black, rect.Right + 40, y);
            y += 22;
        }
    }
}

public sealed class StatisticsForm : Form
{
    private readonly PiePanel _pie = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly Label _total = new() { Dock = DockStyle.Bottom, Height = 32, TextAlign = ContentAlignment.MiddleLeft };

    public StatisticsForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "Статистика расходов";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(950, 560);

        _grid.Columns.Add("Cat", "Категория");
        _grid.Columns.Add("Count", "Платежей");
        _grid.Columns.Add("Monthly", "В месяц, RUB");

        var split = new SplitContainer { Dock = DockStyle.Fill };
        split.Panel1.Controls.Add(_pie);
        split.Panel2.Controls.Add(_grid);
        Controls.Add(split);
        Controls.Add(_total);
        split.SplitterDistance = 480;

        Load += async (_, _) => await LoadAsync();
    }

    // Окно вписывается в рабочую область экрана при любом масштабе DPI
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
        var payments = (await uow.Payments.GetAllAsync()).Where(p => p.IsActive).ToList();
        var groups = payments.GroupBy(p => p.Category)
            .Select(g => new { Category = g.Key, Count = g.Count(), Monthly = g.Sum(MonthlyCost) })
            .OrderByDescending(x => x.Monthly).ToList();

        var palette = new[] { Color.SteelBlue, Color.IndianRed, Color.SeaGreen, Color.Goldenrod, Color.MediumPurple, Color.Gray };
        var slices = new List<PieSlice>();
        _grid.Rows.Clear();
        var i = 0;
        foreach (var g in groups)
        {
            _grid.Rows.Add(CategoryName(g.Category), g.Count, g.Monthly.ToString("N2"));
            slices.Add(new PieSlice(CategoryName(g.Category), (double)g.Monthly, palette[i++ % palette.Length]));
        }
        _pie.Slices = slices;
        _pie.Invalidate();
        _total.Text = $"В месяц (приведённо): {groups.Sum(g => g.Monthly):N2} RUB; в год: {groups.Sum(g => g.Monthly) * 12:N2} RUB";
    }

    private static decimal MonthlyCost(Payment p) => p.Period.Unit switch
    {
        PeriodUnit.Day => p.Amount.Amount * 30m / p.Period.Interval,
        PeriodUnit.Week => p.Amount.Amount * 4.345m / p.Period.Interval,
        PeriodUnit.Month => p.Amount.Amount / p.Period.Interval,
        _ => p.Amount.Amount / (12m * p.Period.Interval)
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
}