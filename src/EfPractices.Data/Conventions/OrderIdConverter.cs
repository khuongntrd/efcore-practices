namespace EfPractices.Data.Conventions;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

/// <summary>Practice 12: maps the strongly-typed OrderId to a plain Guid column.</summary>
public sealed class OrderIdConverter() : ValueConverter<OrderId, Guid>(id => id.Value, value => new OrderId(value));
