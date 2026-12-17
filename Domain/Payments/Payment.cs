using PaymentTracker.Domain.ValueObjects;

namespace PaymentTracker.Domain.Payments;

public abstract class Payment
{
    public int Id { get; internal set; }   // internal: доступен только внутри сборки (Presentation)
    public string Name { get; private set; } = string.Empty;
    public Money Amount { get; private set; } = null!;
    public PaymentPeriod Period { get; private set; } = null!;
    public DateTime StartDate { get; private set; }
    public PaymentCategory Category { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Comment { get; set; }

    protected Payment() { } // требуется EF Core, не удалять

    protected Payment(string name, Money amount, PaymentPeriod period,
                      DateTime startDate, PaymentCategory category)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Название платежа не задано.", nameof(name));

        Name = name;
        Amount = amount;
        Period = period;
        StartDate = startDate.Date;
        Category = category;
    }

    // Полиморфизм: каждый наследник считает дату и текст по-своему
    public abstract DateTime GetNextPaymentDate(DateTime from);
    public abstract string BuildWarningMessage(DateTime today);

    public int DaysUntilPayment(DateTime today) =>
        (GetNextPaymentDate(today).Date - today.Date).Days;

    // Главное бизнес-правило: пора ли предупреждать.
    public bool IsDueSoon(DateTime today, int daysBefore)
    {
        if (!IsActive) return false;
        int days = DaysUntilPayment(today);
        return days >= 0 && days <= daysBefore;
    }

    public virtual PaymentPriority GetPriority() => Category switch
    {
        PaymentCategory.Essential => PaymentPriority.High,
        PaymentCategory.Work or PaymentCategory.Health => PaymentPriority.Medium,
        _ => PaymentPriority.Low
    };

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}