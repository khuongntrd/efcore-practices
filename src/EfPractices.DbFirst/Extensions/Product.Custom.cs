namespace EfPractices.DbFirst.Scaffolded.Entities;

using System.ComponentModel.DataAnnotations.Schema;

/// <summary>Practice 28: add behavior to a generated entity without touching the generated file.</summary>
public partial class Product
{
    [NotMapped]
    public bool IsDiscontinued => Discontinued != 0;   // legacy INTEGER 0/1 column exposed as a bool

    public decimal PriceAsDecimal => (decimal)UnitPrice;  // SQLite NUMERIC was scaffolded as double
}
