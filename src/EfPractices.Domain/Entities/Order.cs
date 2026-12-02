namespace EfPractices.Domain.Entities;

using EfPractices.Domain.Common;

/// <summary>Practice 12: strongly-typed id. Prevents mixing up an OrderId with a BookId.</summary>
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public enum OrderStatus { Pending, Paid, Shipped, Cancelled }

public class Order : IAuditable
{
    public OrderId Id { get; set; } = OrderId.New();
    public required string CustomerEmail { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public List<OrderLine> Lines { get; set; } = [];
    public decimal Total => Lines.Sum(l => l.UnitPrice * l.Quantity); // not mapped: no setter

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

public class OrderLine
{
    public int Id { get; set; }
    public OrderId OrderId { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
