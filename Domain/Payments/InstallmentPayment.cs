using PaymentTracker.Domain.ValueObjects;

namespace PaymentTracker.Domain.Payments;

public sealed class InstallmentPayment : Payment
{
    public int TotalPayments { get; private set; }
    public int PaidCount { get; private set; }

    private InstallmentPayment() { } // требуется EF Core

    public InstallmentPayment(string name, Money amount, PaymentPeriod period,
                              DateTime startDate, int totalPayments, PaymentCategory category)
        : base(name, amount, period, startDate, category)
    {
        if (totalPayments <= 0)
            throw new ArgumentException("Число платежей должно быть положительным.");
        TotalPayments = totalPayments;
    }

    public override DateTime GetNextPaymentDate(DateTime from)
    {
        DateTime next = StartDate;
        for (int i = 1; i < TotalPayments && next < from.Date; i++)
            next = Period.AddTo(next);
        return next;
    }

    public override string BuildWarningMessage(DateTime today) =>
        $"Через {DaysUntilPayment(today)} дн. платёж по рассрочке «{Name}» " +
        $"({PaidCount + 1} из {TotalPayments}) на сумму {Amount}.";

    // Отметить очередной платёж; после последнего рассрочка закрывается.
    public void MarkPaid()
    {
        PaidCount++;
        if (PaidCount >= TotalPayments) Deactivate();
    }
}