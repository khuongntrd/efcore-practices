using System.Reflection;
using EfPractices.ConsoleLab.Infrastructure;
using Microsoft.Extensions.Configuration;

// Usage:
//   dotnet run --project src/EfPractices.ConsoleLab            -> list labs
//   dotnet run --project src/EfPractices.ConsoleLab -- 9       -> run lab 09
//   dotnet run --project src/EfPractices.ConsoleLab -- all     -> run every lab

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()                       // e.g. ConnectionStrings__Bookstore=...
    .Build();

var runtime = new LabRuntime(config.GetConnectionString("Bookstore")!);

var labs = Assembly.GetExecutingAssembly().GetTypes()
    .Select(t => (Type: t, Info: t.GetCustomAttribute<LabAttribute>()))
    .Where(x => x.Info is not null && typeof(ILab).IsAssignableFrom(x.Type))
    .OrderBy(x => x.Info!.Number)
    .ToList();

if (args.Length == 0)
{
    Console.WriteLine("EF Core practice labs. Run one with: dotnet run -- <number>\n");
    foreach (var (_, info) in labs) Console.WriteLine($"  {info!.Number:00}  {info.Title}");
    Console.WriteLine("\nPractices 01, 21, 22, 24-29 and 41-50 live in the CLI, DbFirst and Web projects (see docs/).");
    return 0;
}

var selected = args[0] == "all"
    ? labs
    : labs.Where(l => args.Select(int.Parse).Contains(l.Info!.Number)).ToList();

if (selected.Count == 0)
{
    Console.Error.WriteLine($"No console lab for '{string.Join(' ', args)}'. Run without arguments to list labs.");
    return 1;
}

foreach (var (type, info) in selected)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"\n════════ Practice {info!.Number:00}: {info.Title} ════════");
    Console.ResetColor();
    await runtime.ResetDatabaseAsync();
    var lab = (ILab)Activator.CreateInstance(type)!;
    await lab.RunAsync(runtime);
}
return 0;
