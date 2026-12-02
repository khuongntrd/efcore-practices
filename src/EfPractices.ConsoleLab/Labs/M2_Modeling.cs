namespace EfPractices.ConsoleLab.Labs;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EfPractices.ConsoleLab.Infrastructure;
using EfPractices.Data.Conventions;
using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

// ───────────────────────── Practice 06 ─────────────────────────
[Lab(6, "Conventions: what EF infers without any configuration")]
public class Lab06 : ILab
{
    public Task RunAsync(LabRuntime rt)
    {
        using var db = rt.CreateContext();

        foreach (var type in new[] { typeof(Book), typeof(OrderLine) })
        {
            var et = db.Model.FindEntityType(type)!;
            Out.Step($"{type.Name} -> table \"{et.GetTableName()}\"");
            Out.Line($"Primary key: {string.Join(",", et.FindPrimaryKey()!.Properties.Select(p => p.Name))}");
            foreach (var p in et.GetProperties())
                Out.Line($"{p.Name,-16} column={p.GetColumnName(),-16} type={p.GetColumnType(),-10} nullable={p.IsNullable,-5} maxLength={p.GetMaxLength()}");
            foreach (var fk in et.GetForeignKeys())
                Out.Line($"FK {string.Join(",", fk.Properties.Select(p => p.Name))} -> {fk.PrincipalEntityType.ClrType.Name} (OnDelete={fk.DeleteBehavior})");
        }

        Out.Note("Books comes from DbSet<Book> Books. OrderLine has no DbSet, so the table is named after the class.");
        Out.Note("Nullable reference types drive NULL/NOT NULL: string => required, string? => optional.");
        Out.Note("Full model dump: db.Model.ToDebugString(). Try printing it.");
        return Task.CompletedTask;
    }
}

// ───────────────────────── Practice 07 ─────────────────────────
// Same shape twice: once with data annotations, once with Fluent API.
[Table("products_annotated")]
public class AnnotatedProduct
{
    [Key] public int ProductCode { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [Column("unit_price", TypeName = "decimal(10,2)")] public decimal Price { get; set; }
    [NotMapped] public string DisplayName => $"#{ProductCode} {Name}";
}

public class FluentProduct
{
    public int ProductCode { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public string DisplayName => $"#{ProductCode} {Name}";
}

public class AnnotationsVsFluentContext(DbContextOptions<AnnotationsVsFluentContext> o) : DbContext(o)
{
    public DbSet<AnnotatedProduct> Annotated => Set<AnnotatedProduct>();
    public DbSet<FluentProduct> Fluent => Set<FluentProduct>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<FluentProduct>(e =>
        {
            e.ToTable("products_fluent");
            e.HasKey(p => p.ProductCode);
            e.Property(p => p.Name).IsRequired().HasMaxLength(80);
            e.Property(p => p.Price).HasColumnName("unit_price").HasColumnType("decimal(10,2)");
            e.Ignore(p => p.DisplayName);
        });
    }
}

[Lab(7, "Data annotations vs Fluent API")]
public class Lab07 : ILab
{
    public Task RunAsync(LabRuntime rt)
    {
        var options = new DbContextOptionsBuilder<AnnotationsVsFluentContext>().UseSqlite("Data Source=:memory:").Options;
        using var db = new AnnotationsVsFluentContext(options);
        Out.Step("Both produce the same table shape:");
        Out.Sql(db.Database.GenerateCreateScript());
        Out.Note("Precedence: Fluent API > Data annotations > Conventions. Fluent can express everything; annotations cannot (e.g. composite keys before EF 7, check constraints, filters).");
        return Task.CompletedTask;
    }
}

// ───────────────────────── Practice 08 ─────────────────────────
[Lab(8, "IEntityTypeConfiguration + ApplyConfigurationsFromAssembly")]
public class Lab08 : ILab
{
    public Task RunAsync(LabRuntime rt)
    {
        using var db = rt.CreateContext();
        Out.Step("Indexes and check constraints discovered from Configurations/*.cs");
        // The runtime model is trimmed (no check constraints). The design-time model has everything.
        var model = db.GetService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model;
        foreach (var et in model.GetEntityTypes().Where(e => e.GetTableName() is not null).OrderBy(e => e.Name))
        {
            foreach (var ix in et.GetDeclaredIndexes())
                Out.Line($"{et.DisplayName(),-20} INDEX {(ix.IsUnique ? "UNIQUE " : "")}({string.Join(", ", ix.Properties.Select(p => p.Name))})");
            foreach (var ck in et.GetDeclaredCheckConstraints())
                Out.Line($"{et.DisplayName(),-20} CHECK {ck.Sql}");
        }
        Out.Note("IX_Authors_Email / IX_Orders_CustomerEmail come from IndexEmailColumnsConvention (Practice 13), not from a configuration class.");
        return Task.CompletedTask;
    }
}

// ───────────────────────── Practice 09 ─────────────────────────
[Lab(9, "One-to-many relationships & delete behaviors")]
public class Lab09 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);

        Out.Step("Add a child through the parent's collection navigation (FK is set for you)");
        var harari = await db.Authors.Include(a => a.Books).SingleAsync(a => a.Name.StartsWith("Yuval"));
        harari.Books.Add(new Book { Title = "Homo Deus", Isbn = "9780062464316", Price = 16m, Genre = Genre.History });
        await db.SaveChangesAsync();

        Out.Step("Query the 'one' side with an aggregate over the 'many' side");
        var stats = await db.Authors.Select(a => new { a.Name, Books = a.Books.Count, Stock = a.Books.Sum(b => b.Stock) }).ToListAsync();
        Out.Table(stats);

        Out.Step("Delete an author whose books are TRACKED (OnDelete = Restrict): EF refuses before any SQL");
        try { db.Authors.Remove(harari); await db.SaveChangesAsync(); }
        catch (InvalidOperationException ex) { Out.Line($"Blocked by EF: {ex.Message[..90]}..."); }

        Out.Step("Same delete in a fresh context (books NOT loaded): now the database FK refuses");
        await using var fresh = rt.CreateContext(logSql: true);
        fresh.Authors.Remove(await fresh.Authors.SingleAsync(a => a.Id == harari.Id));
        try { await fresh.SaveChangesAsync(); }
        catch (DbUpdateException ex) { Out.Line($"Blocked by database: {ex.InnerException?.Message}"); }
        Out.Note("Cascade = delete children, Restrict/NoAction = refuse, SetNull = keep children with FK NULL (FK must be nullable).");
    }
}

// ───────────────────────── Practice 10 ─────────────────────────
[Lab(10, "One-to-one & many-to-many")]
public class Lab10 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);

        Out.Step("One-to-one: give 'Sapiens' a BookDetail (BookId is PK and FK)");
        var sapiens = await db.Books.Include(b => b.Detail).Include(b => b.Tags).SingleAsync(b => b.Title == "Sapiens");
        sapiens.Detail = new BookDetail { Pages = 443, Summary = "A brief history of humankind." };

        Out.Step("Many-to-many: add a tag (EF inserts into the BookTags join table)");
        var classic = await db.Tags.SingleAsync(t => t.Name == "classic");
        sapiens.Tags.Add(classic);
        await db.SaveChangesAsync();

        Out.Step("Query across the skip navigation");
        var classics = await db.Books.Where(b => b.Tags.Any(t => t.Name == "classic")).Select(b => b.Title).ToListAsync();
        Out.Table(classics);
        Out.Note("Need extra columns on the join (e.g. AddedAt)? Create an explicit join entity and use UsingEntity<BookTag>().");
    }
}

// ───────────────────────── Practice 11 ─────────────────────────
[Lab(11, "Complex types (value objects) vs owned types")]
public class Lab11 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);

        Out.Step("Query by a property inside the complex type");
        var uk = await db.Authors.Where(a => a.Address!.Country == "UK").Select(a => new { a.Name, a.Address!.City }).ToListAsync();
        Out.Table(uk);

        Out.Step("Replace the whole value (records are immutable)");
        var martin = await db.Authors.SingleAsync(a => a.Name.Contains("Martin"));
        martin.Address = new Address { Street = "1 Main St", City = "Chicago", Country = "USA" };
        await db.SaveChangesAsync();

        Out.Note("ComplexProperty: no key, columns in the owner table (Address_City), shared/value semantics. EF 8+.");
        Out.Note("OwnsOne/OwnsMany: older 'owned entity' model with a hidden key; still needed for some JSON mapping cases.");
    }
}

// ───────────────────────── Practice 12 ─────────────────────────
[Lab(12, "Value converters: enum as string, strongly-typed ids")]
public class Lab12 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);

        Out.Step("Genre is stored as TEXT. Raw SQL proves it:");
        var raw = await db.Database.SqlQuery<string>($"SELECT \"Genre\" AS \"Value\" FROM \"Books\" LIMIT 3").ToListAsync();
        Out.Table(raw);

        Out.Step("Strongly typed OrderId round-trips through a Guid column");
        var hobbit = await db.Books.SingleAsync(b => b.Title == "The Hobbit");
        var order = new Order { CustomerEmail = "reader@example.com", Lines = [new OrderLine { BookId = hobbit.Id, Quantity = 1, UnitPrice = hobbit.Price }] };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var loaded = await db.Orders.Include(o => o.Lines).SingleAsync(o => o.Id == order.Id);
        Out.Line($"Order {loaded.Id} total={loaded.Total} status={loaded.Status}");
        Out.Note("db.Orders.Find(42) would not compile: an int is not an OrderId. That is the point.");
    }
}

// ───────────────────────── Practice 13 ─────────────────────────
public class Customer { public int Id { get; set; } public string FirstName { get; set; } = ""; public string ContactEmail { get; set; } = ""; public decimal CreditLimit { get; set; } }

public class ConventionsDemoContext(DbContextOptions<ConventionsDemoContext> o) : DbContext(o)
{
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<string>().HaveMaxLength(100);                     // pre-convention configuration
        c.Properties<decimal>().HavePrecision(12, 2);
        c.Conventions.Add(_ => new IndexEmailColumnsConvention());     // custom convention
        c.Conventions.Add(_ => new SnakeCaseNamingConvention());       // custom convention
        // c.Conventions.Remove(typeof(ForeignKeyIndexConvention));    // you can also REMOVE built-in conventions
    }
}

[Lab(13, "Custom conventions: ConfigureConventions + IModelFinalizingConvention")]
public class Lab13 : ILab
{
    public Task RunAsync(LabRuntime rt)
    {
        using var db = new ConventionsDemoContext(new DbContextOptionsBuilder<ConventionsDemoContext>().UseSqlite("Data Source=:memory:").Options);
        Out.Sql(db.Database.GenerateCreateScript());
        Out.Note("No attribute and no fluent call on Customer, yet: snake_case names, max lengths, precision and an email index.");
        return Task.CompletedTask;
    }
}

// ───────────────────────── Practice 14 ─────────────────────────
public class Wallet
{
    private decimal _balance;                         // backing field: EF reads/writes it directly
    public int Id { get; private set; }
    public decimal Balance => _balance;               // read-only to the outside world
    public void Deposit(decimal amount) => _balance += amount > 0 ? amount : throw new ArgumentOutOfRangeException(nameof(amount));
}

public class WalletContext(DbContextOptions<WalletContext> o) : DbContext(o)
{
    public DbSet<Wallet> Wallets => Set<Wallet>();
    protected override void OnModelCreating(ModelBuilder b) =>
        b.Entity<Wallet>().Property(w => w.Balance).HasField("_balance");   // convention finds "_balance" anyway; explicit for clarity
}

[Lab(14, "Shadow properties & backing fields")]
public class Lab14 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using (var db = rt.CreateContext(logSql: true))
        {
            Out.Step("Shadow property 'LastModifiedBy' (not on the Book class) can be queried with EF.Property");
            var hobbit = await db.Books.SingleAsync(b => b.Title == "The Hobbit");
            hobbit.Price += 1;
            await db.SaveChangesAsync();   // interceptor fills LastModifiedBy
            var who = await db.Books.Where(b => EF.Property<string>(b, "LastModifiedBy") != null)
                .Select(b => new { b.Title, By = EF.Property<string>(b, "LastModifiedBy") }).ToListAsync();
            Out.Table(who);
            Out.Line($"Via ChangeTracker: {db.Entry(hobbit).Property("LastModifiedBy").CurrentValue}");
        }

        Out.Step("Backing field: Balance has no setter, EF still materializes it");
        var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();   // keep the in-memory DB alive between contexts
        var options = new DbContextOptionsBuilder<WalletContext>().UseSqlite(connection).Options;
        await using (var w1 = new WalletContext(options))
        {
            await w1.Database.EnsureCreatedAsync();
            var wallet = new Wallet();
            wallet.Deposit(50);
            w1.Add(wallet);
            await w1.SaveChangesAsync();
        }
        await using (var w2 = new WalletContext(options))
            Out.Line($"Balance loaded from DB: {(await w2.Wallets.SingleAsync()).Balance}");
    }
}

// ───────────────────────── Practice 15 ─────────────────────────
public abstract class Vehicle { public int Id { get; set; } public string Brand { get; set; } = ""; }
public class Car : Vehicle { public int Doors { get; set; } }
public class Truck : Vehicle { public double PayloadTons { get; set; } }

public class InheritanceContext(DbContextOptions o, string strategy) : DbContext(o)
{
    public string Strategy { get; } = strategy;

    protected override void OnModelCreating(ModelBuilder b)
    {
        var v = b.Entity<Vehicle>();
        b.Entity<Car>(); b.Entity<Truck>();
        if (Strategy == "TPT") v.UseTptMappingStrategy();
        if (Strategy == "TPC") v.UseTpcMappingStrategy();
    }
}

[Lab(15, "Inheritance: TPH vs TPT vs TPC")]
public class Lab15 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using (var db = rt.CreateContext(logSql: true))
        {
            Out.Step("TPH in the real model: one Promotions table with a 'Kind' discriminator");
            var all = await db.Promotions.ToListAsync();
            Out.Table(all.Select(p => $"{p.GetType().Name} {p.Code}: 100 -> {p.Apply(100m)}"));
            Out.Step("OfType<T>() filters on the discriminator");
            Out.Table(await db.Promotions.OfType<PercentagePromotion>().Select(p => p.Code).ToListAsync());
        }

        foreach (var strategy in new[] { "TPH", "TPT", "TPC" })
        {
            Out.Step($"{strategy} schema for Vehicle/Car/Truck");
            var options = new DbContextOptionsBuilder().UseSqlite("Data Source=:memory:")
                .ReplaceService<Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory, StrategyCacheKeyFactory>().Options;
            await using var db = new InheritanceContext(options, strategy);
            Out.Sql(db.Database.GenerateCreateScript());
        }
        Out.Note("TPH: fastest queries, nullable columns. TPT: normalized, JOINs on every query. TPC: no JOINs for concrete types, UNION for base queries, no IDENTITY across tables.");
    }

    /// <summary>EF caches one model per context TYPE. Include the strategy in the key so each gets its own model.</summary>
    private sealed class StrategyCacheKeyFactory : Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime) =>
            (context.GetType(), (context as InheritanceContext)?.Strategy, designTime);
    }
}
