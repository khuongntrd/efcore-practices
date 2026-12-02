using System;
using System.Collections.Generic;

namespace EfPractices.DbFirst.Scaffolded.Entities;

public partial class VCustomerTotal
{
    public int? CustomerId { get; set; }

    public string? FullName { get; set; }

    public int? OrderCount { get; set; }

    public double? TotalSpent { get; set; }
}
