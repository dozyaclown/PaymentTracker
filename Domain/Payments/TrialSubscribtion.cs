using PaymentTracker.Domain.ValueObjects;

namespace PaymentTracker.Domain.Payments;

public sealed class TrialSubscription : Payment
{
    public DateTime TrialEndDate { get; private set; }

    private TrialSubscription() { } // требуется EF Core

    public TrialSubscription(string name, Money amountAfterTrial, PaymentPeriod periodAfterTrial,
                             DateTime startDate, DateTime trialEndDate, PaymentCategory category)
        : base(name, amountAfterTrial, periodAfterTrial, startDate, category)
    {
        if (trialEndDate.Date < startDate.Date)
            throw new ArgumentException("Конец пробного периода раньше его начала.");
        TrialEndDate = trialEndDate.Date;
    }

    public override DateTime GetNextPaymentDate(DateTime from) => TrialEndDate;

    public override string BuildWarningMessage(DateTime today) =>
        $"Внимание! Через {DaysUntilPayment(today)} дн. заканчивается пробный период «{Name}» — " +
        $"будет списано {Amount}. Отмените подписку, если она не нужна.";

    // Пробный период всегда критичен — деньги спишут внезапно.
    public override PaymentPriority GetPriority() => PaymentPriority.High;

    // После окончания пробного периода подписка становится обычной.
    public Subscription ToSubscription() =>
        new(Name, Amount, Period, TrialEndDate, Category);
}