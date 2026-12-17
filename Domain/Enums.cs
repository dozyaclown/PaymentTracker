namespace PaymentTracker.Domain;

// Единица измерения периода платежа.
public enum PeriodUnit { Day, Week, Month, Year }

// Категория платежа — влияет на приоритет уведомления.
public enum PaymentCategory { Entertainment, Work, Essential, Health, Education, Other }

// Приоритет уведомления.
public enum PaymentPriority { Low, Medium, High }