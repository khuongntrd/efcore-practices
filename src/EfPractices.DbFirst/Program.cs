using EfPractices.DbFirst.Scaffolded;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

// Practices 26-29 (database-first).
//   dotnet run --project src/EfPractices.DbFirst -- init-db   -> (re)create legacy-shop.db from db/legacy-shop.sql
//   dotnet run --project src/EfPractices.DbFirst              -> query the database through the SCAFFOLDED context

var config = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json").Build();
var connectionString = config.GetConnectionString("LegacyShop")!;

if (args.FirstOrDefault() == "init-db" || !File.Exists(new SqliteConnectionStringBuilder(connectionString).DataSource))
{
    var dbFile = new SqliteConnectionStringBuilder(connectionString).DataSource;
    if (File.Exists(dbFile)) File.Delete(dbFile);
    await using var connection = new SqliteConnection(connectionString);
    await connection.OpenAsync();
    await using var cmd = connection.CreateCommand();
    cmd.CommandText = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "legacy-shop.sql"));
    await cmd.ExecuteNonQueryAsync();
    Console.WriteLine($"Created {Path.GetFullPath(dbFile)} from legacy-shop.sql");
    if (args.FirstOrDefault() == "init-db") return;
}

var options = new DbContextOptionsBuilder<LegacyShopContext>()
    .UseSqlite(connectionString)
    .Options;

await using var db = new LegacyShopContext(options);

Console.WriteLine("Customers and their orders (navigations generated from FOREIGN KEYs):");
var customers = await db.Customers
    .Include(c => c.Orders).ThenInclude(o => o.OrderItems).ThenInclude(i => i.Product)
    .AsNoTracking().ToListAsync();
foreach (var c in customers)
{
    Console.WriteLine($"  {c.FullName} <{c.Email}>");
    foreach (var o in c.Orders)
        Console.WriteLine($"    order #{o.OrderId} [{o.Status}] " +
            string.Join(", ", o.OrderItems.Select(i => $"{i.Quantity} x {i.Product.Name}")));
}

Console.WriteLine("\nKeyless entity scaffolded from the VIEW v_customer_totals:");
foreach (var t in await db.VCustomerTotals.ToListAsync())
    Console.WriteLine($"  {t.FullName}: {t.OrderCount} orders, {t.TotalSpent} spent");

Console.WriteLine("\nPartial class customization: 'Active' filter + IsDiscontinued helper");
await db.Products.Where(p => p.Sku == "ST-001").ExecuteUpdateAsync(s => s.SetProperty(p => p.Discontinued, 1));
Console.WriteLine($"  visible products: {await db.Products.CountAsync()}, all products: {await db.Products.IgnoreQueryFilters().CountAsync()}");
await db.Products.IgnoreQueryFilters().Where(p => p.Sku == "ST-001").ExecuteUpdateAsync(s => s.SetProperty(p => p.Discontinued, 0));
