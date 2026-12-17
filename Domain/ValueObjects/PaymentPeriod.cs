namespace PaymentTracker.Domain.ValueObjects;

public sealed class PaymentPeriod
{
    public int Interval { get; private set; }
    public PeriodUnit Unit { get; private set; }

    private PaymentPeriod() { } // требуется EF Core, не удалять

    public PaymentPeriod(int interval, PeriodUnit unit)
    {
        if (interval <= 0)
            throw new ArgumentException("Интервал должен быть положительным.", nameof(interval));
        Interval = interval;
        Unit = unit;
    }

    // Сдвигает дату на один период вперёд.
    public DateTime AddTo(DateTime date) => Unit switch
    {
        PeriodUnit.Day => date.AddDays(Interval),
        PeriodUnit.Week => date.AddDays(7 * Interval),
        PeriodUnit.Month => date.AddMonths(Interval),
        PeriodUnit.Year => date.AddYears(Interval),
        _ => throw new ArgumentOutOfRangeException(nameof(Unit))
    };

    public static PaymentPeriod Monthly() => new(1, PeriodUnit.Month);
    public static PaymentPeriod Yearly() => new(1, PeriodUnit.Year);

    public override string ToString() => $"каждые {Interval} " + Unit switch
    {
        PeriodUnit.Day => "дн.",
        PeriodUnit.Week => "нед.",
        PeriodUnit.Month => "мес.",
        _ => "г."
    };
}