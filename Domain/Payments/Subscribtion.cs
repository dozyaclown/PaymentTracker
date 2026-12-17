using PaymentTracker.Domain.ValueObjects;

namespace PaymentTracker.Domain.Payments;

public class Subscription : Payment
{
    protected Subscription() { } // требуется EF Core

    public Subscription(string name, Money amount, PaymentPeriod period,
                        DateTime startDate, PaymentCategory category)
        : base(name, amount, period, startDate, category) { }

    public override DateTime GetNextPaymentDate(DateTime from)
    {
        DateTime next = StartDate;
        while (next < from.Date)
            next = Period.AddTo(next);
        return next;
    }

    public override string BuildWarningMessage(DateTime today)
    {
        int days = DaysUntilPayment(today);
        return days == 0
            ? $"Сегодня списание «{Name}» на сумму {Amount}."
            : $"Через {days} дн. продление «{Name}» на сумму {Amount}.";
    }
}