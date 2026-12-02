namespace EfPractices.ConsoleLab.Infrastructure;

using System.Text.Json;

[AttributeUsage(AttributeTargets.Class)]
public sealed class LabAttribute(int number, string title) : Attribute
{
    public int Number { get; } = number;
    public string Title { get; } = title;
}

public interface ILab
{
    Task RunAsync(LabRuntime rt);
}

/// <summary>Tiny console helpers so every lab prints the same way.</summary>
public static class Out
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static void Step(string text)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n▶ {text}");
        Console.ResetColor();
    }

    public static void Note(string text)
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"  💡 {text}");
        Console.ResetColor();
    }

    public static void Sql(string text)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(text);
        Console.ResetColor();
    }

    public static void Line(object? value) => Console.WriteLine($"  {value}");

    public static void Show<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, Json));

    public static void Table<T>(IEnumerable<T> rows)
    {
        foreach (var row in rows) Console.WriteLine($"  • {row}");
    }
}
