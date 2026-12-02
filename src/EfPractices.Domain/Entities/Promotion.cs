namespace EfPractices.Domain.Entities;

/// <summary>Practice 15: inheritance. Mapped as TPH (one table + discriminator) in AppDbContext.</summary>
public abstract class Promotion
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public abstract decimal Apply(decimal price);
}

public class PercentagePromotion : Promotion
{
    public decimal Percent { get; set; }
    public override decimal Apply(decimal price) => Math.Round(price * (1 - Percent / 100m), 2);
}

public class FixedAmountPromotion : Promotion
{
    public decimal Amount { get; set; }
    public override decimal Apply(decimal price) => Math.Max(0, price - Amount);
}
