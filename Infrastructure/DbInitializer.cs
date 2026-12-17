namespace PaymentTracker.Infrastructure;

public static class DbInitializer
{
    public static void Initialize()
    {
        using var ctx = new AppDbContext();
        ctx.Database.EnsureCreated();
    }
}