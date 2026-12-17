using PaymentTracker.Domain;
using PaymentTracker.Domain.Payments;
using PaymentTracker.Domain.ValueObjects;

namespace PaymentTracker.Application;

public static class SelfTest
{
    public static IReadOnlyList<string> Run()
    {
        var r = new List<string>();
        void Check(string name, bool ok) => r.Add($"{(ok ? "PASS" : "FAIL")} — {name}");
        var today = new DateTime(2026, 12, 17);

        var sub = new Subscription("Подписка", new Money(649), PaymentPeriod.Monthly(),
            new DateTime(2026, 10, 17), PaymentCategory.Entertainment);
        Check("Расчёт даты продления (ежемесячная)", sub.GetNextPaymentDate(today) == today);
        Check("БР-1: платёж сегодня попадает в горизонт 3 дня", sub.IsDueSoon(today, 3));

        var trial = new TrialSubscription("Пробный", new Money(399), PaymentPeriod.Monthly(),
            today.AddDays(-5), today.AddDays(2), PaymentCategory.Entertainment);
        Check("БР-1: пробный через 2 дня попадает в горизонт 3", trial.IsDueSoon(today, 3));
        Check("БР-4: пробный период имеет высокий приоритет", trial.GetPriority() == PaymentPriority.High);

        sub.Deactivate();
        Check("БР-3: неактивный платёж не уведомляется", !sub.IsDueSoon(today, 3));

        var inst = new InstallmentPayment("Рассрочка", new Money(1000), PaymentPeriod.Monthly(),
            today, 2, PaymentCategory.Other);
        inst.MarkPaid(); inst.MarkPaid();
        Check("БР-5: рассрочка деактивируется после последнего платежа", !inst.IsActive);

        Check("Период: сдвиг на месяц с 31.01 даёт 28.02",
            PaymentPeriod.Monthly().AddTo(new DateTime(2026, 1, 31)) == new DateTime(2026, 2, 28));

        bool thrown = false;
        try { _ = new Money(-1); } catch (ArgumentException) { thrown = true; }
        Check("Валидация: отрицательная сумма отклоняется", thrown);

        thrown = false;
        try { _ = new Money(100, "RUB").Add(new Money(1, "USD")); } catch (InvalidOperationException) { thrown = true; }
        Check("Валидация: сложение разных валют отклоняется", thrown);

        thrown = false;
        try { _ = new TrialSubscription("T", new Money(1), PaymentPeriod.Monthly(), today, today.AddDays(-1), PaymentCategory.Other); }
        catch (ArgumentException) { thrown = true; }
        Check("Валидация: конец пробного раньше начала отклоняется", thrown);

        thrown = false;
        try { _ = new Subscription("", new Money(1), PaymentPeriod.Monthly(), today, PaymentCategory.Other); }
        catch (ArgumentException) { thrown = true; }
        Check("Валидация: пустое название отклоняется", thrown);

        return r;
    }
}