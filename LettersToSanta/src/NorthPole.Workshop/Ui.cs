namespace NorthPole.Workshop;

/// <summary>Console dressing. Nothing in here matters to EF.</summary>
public static class Ui
{
    public static void Act(int number, string title)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(new string('=', 78));
        Console.WriteLine($"  ACT {number}: {title}");
        Console.WriteLine(new string('=', 78));
        Console.ResetColor();
    }

    public static void Scene(string text)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"* {text}");
        Console.ResetColor();
    }

    public static void Say(string text) => Console.WriteLine($"  {text}");

    public static void Row(string text) => Console.WriteLine($"    {text}");
}
