using System.Globalization;
using System.Text;

namespace ChoirManagementSystem;

internal sealed class CancelInput : Exception { }
internal sealed class EndInput : Exception { }

internal static class Screen
{
    // The music note used instead of menu numbers.
    public const string Note = "♪";

    public static void Line(string message = "", ConsoleColor color = ConsoleColor.Gray)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    public static void Write(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ResetColor();
    }

    public static void Header(string title)
    {
        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
            // Windows Terminal and the VS Code terminal keep cleared screens in scrollback; erase that too.
            if (Environment.GetEnvironmentVariable("WT_SESSION") is not null ||
                Environment.GetEnvironmentVariable("TERM_PROGRAM") == "vscode")
                Console.Write("\u001b[3J");
        }
        string text = $"{Note}  {title}  {Note}";
        int width = Math.Max(52, text.Length + 4);
        int left = (width - text.Length) / 2;
        Line("╔" + new string('═', width) + "╗", ConsoleColor.Cyan);
        Write("║" + new string(' ', left), ConsoleColor.Cyan);
        Write(text, ConsoleColor.Yellow);
        Line(new string(' ', width - left - text.Length) + "║", ConsoleColor.Cyan);
        Line("╚" + new string('═', width) + "╝", ConsoleColor.Cyan);
    }

    // A small heading used inside a screen, e.g. "── SOPRANO ──".
    public static void Section(string title)
    {
        Line();
        Line($"── {title.ToUpperInvariant()} ──", ConsoleColor.Cyan);
    }

    // Prints a paragraph wrapped at word boundaries so words are never cut in half.
    public static void Paragraph(string text, int indent = 2, ConsoleColor color = ConsoleColor.White)
    {
        int width = Math.Min(ConsoleWidth(), 100) - indent * 2;
        foreach (string line in WrapCell(text, width))
            Line(new string(' ', indent) + line, color);
    }

    // One list entry with a music note in front of it.
    public static void Bullet(string text, ConsoleColor color = ConsoleColor.White) =>
        Line($"  {Note} {text}", color);

    public static int Menu(string title, string[] choices, Action? summary = null,
        bool escape = true, ConsoleColor[]? colors = null, Dictionary<int, string>? headings = null)
    {
        int selected = 0;
        string error = "";
        while (true)
        {
            Header(title);
            summary?.Invoke();
            int labelWidth = choices.Select(c => c.Length).DefaultIfEmpty(0).Max();
            for (int i = 0; i < choices.Length; i++)
            {
                if (headings != null && headings.TryGetValue(i, out string? heading)) Section(heading);
                bool on = !Console.IsInputRedirected && i == selected;
                // Typed input (scripts) still uses numbers, so show them only in that case.
                string bullet = Console.IsInputRedirected ? $"{i + 1,2}." : on ? "▶" : Note;
                if (on) Console.BackgroundColor = ConsoleColor.DarkBlue;
                Line($"  {bullet} {choices[i].PadRight(labelWidth)} ", colors?[i] ?? ConsoleColor.White);
            }
            if (!Console.IsInputRedirected)
                Line("  ↑/↓ move   Enter select" + (escape ? "   Esc back" : ""), ConsoleColor.DarkGray);
            if (error.Length > 0) Line(error, ConsoleColor.Red);

            if (Console.IsInputRedirected)
            {
                string value = Console.ReadLine() ?? throw new EndInput();
                if (escape && value.Equals("back", StringComparison.OrdinalIgnoreCase)) return -1;
                if (int.TryParse(value, out int number) && number >= 1 && number <= choices.Length)
                    return number - 1;
                error = "Choose one of the listed numbers.";
                continue;
            }

            var key = Console.ReadKey(true).Key;
            if (key == ConsoleKey.Enter) return selected;
            if (escape && key == ConsoleKey.Escape) return -1;
            if (key == ConsoleKey.UpArrow) selected = (selected + choices.Length - 1) % choices.Length;
            if (key == ConsoleKey.DownArrow) selected = (selected + 1) % choices.Length;
        }
    }

    public static string? Choose(string title, IEnumerable<string> options)
    {
        var choices = options.Append("Back").ToArray();
        int index = Menu(title, choices);
        return index < 0 || index == choices.Length - 1 ? null : choices[index];
    }

    public static T? Pick<T>(string title, IEnumerable<T> items, Func<T, string> label,
        Func<T, ConsoleColor>? color = null) where T : class
    {
        var list = items.ToList();
        if (list.Count == 0)
        {
            Message("No records to display.", ConsoleColor.Yellow);
            return null;
        }
        var colors = color is null ? null : list.Select(color).Append(ConsoleColor.Gray).ToArray();
        int index = Menu(title, list.Select(label).Append("Back").ToArray(), colors: colors);
        return index < 0 || index == list.Count ? null : list[index];
    }

    // Draws a bordered table. Column widths shrink to fit the console window.
    public static void Table(string[] headers, IReadOnlyList<string[]> rows,
        Func<string[], ConsoleColor>? color = null, int[]? rightAlign = null, bool wrap = false)
    {
        int columns = headers.Length;
        int[] widths = new int[columns];
        for (int c = 0; c < columns; c++)
        {
            int column = c;
            widths[c] = Math.Min(60, Math.Max(headers[c].Length,
                rows.Select(r => r[column].Length).DefaultIfEmpty(0).Max()));
        }
        int available = Console.IsOutputRedirected ? 110 : ConsoleWidth();
        while (widths.Sum() + 3 * columns + 1 > available)
        {
            int widest = Array.IndexOf(widths, widths.Max());
            if (widths[widest] <= 8) break;
            widths[widest]--;
        }

        string Rule(char left, char middle, char right) =>
            left + string.Join(middle, widths.Select(w => new string('─', w + 2))) + right;

        string Row(string[] cells) => "│" + string.Join("│", cells.Select((cell, index) =>
        {
            string text = Clip(cell, widths[index]);
            bool right = rightAlign is not null && rightAlign.Contains(index);
            return " " + (right ? text.PadLeft(widths[index]) : text.PadRight(widths[index])) + " ";
        })) + "│";

        Line(Rule('┌', '┬', '┐'), ConsoleColor.Cyan);
        Line(Row(headers), ConsoleColor.Yellow);
        Line(Rule('├', '┼', '┤'), ConsoleColor.Cyan);
        foreach (var row in rows)
        {
            var ink = color?.Invoke(row) ?? ConsoleColor.White;
            if (!wrap)
            {
                Line(Row(row), ink);
                continue;
            }
            var lines = row.Select((cell, index) => WrapCell(cell, widths[index]).ToArray()).ToArray();
            for (int i = 0; i < lines.Max(cell => cell.Length); i++)
                Line(Row(lines.Select(cell => i < cell.Length ? cell[i] : "").ToArray()), ink);
        }
        Line(Rule('└', '┴', '┘'), ConsoleColor.Cyan);
    }

    private static IEnumerable<string> WrapCell(string text, int width)
    {
        foreach (string paragraph in text.Replace("\r", "").Split('\n'))
        {
            string rest = paragraph;
            while (rest.Length > width)
            {
                int end = rest.LastIndexOf(' ', width);
                if (end <= 0) end = width;
                yield return rest[..end];
                rest = rest[end..].TrimStart();
            }
            yield return rest;
        }
    }

    private static string Clip(string text, int width) =>
        text.Length <= width ? text : text[..Math.Max(0, width - 1)] + "…";

    private static int ConsoleWidth()
    {
        try { return Math.Max(60, Console.WindowWidth - 1); }
        catch (IOException) { return 110; }
    }

    public static string Read(string label, bool optional = false, bool secret = false)
    {
        while (true)
        {
            Console.Write(label + (optional ? " (optional)" : "") + ": ");
            string input = Console.IsInputRedirected
                ? Console.ReadLine() ?? throw new EndInput()
                : ReadKeys(secret);
            if (!secret) input = input.Trim();
            if (input == "/cancel") throw new CancelInput();
            if (input.Length <= (secret ? 128 : 2000) && (optional || !string.IsNullOrWhiteSpace(input)))
                return input;
            Line("Enter a valid, nonempty value within the length limit. Use /cancel to go back.", ConsoleColor.Red);
        }
    }

    private static string ReadKeys(bool secret)
    {
        var input = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return input.ToString();
            }
            if (key.Key == ConsoleKey.Escape)
            {
                Console.WriteLine();
                throw new CancelInput();
            }
            if (key.Key == ConsoleKey.Backspace && input.Length > 0)
            {
                input.Length--;
                Console.Write("\b \b");
            }
            else if (!char.IsControl(key.KeyChar) && input.Length < (secret ? 128 : 2000))
            {
                input.Append(key.KeyChar);
                Console.Write(secret ? '*' : key.KeyChar);
            }
        }
    }

    public static int Number(string label, int min, int max)
    {
        while (true)
        {
            if (int.TryParse(Read(label), out int value) && value >= min && value <= max) return value;
            Line($"Enter a whole number from {min} to {max}.", ConsoleColor.Red);
        }
    }

    public static DateOnly Date(string label, DateOnly? minimum = null)
    {
        while (true)
        {
            if (DateOnly.TryParseExact(Read(label + " (e.g. December 4, 2026)"), "MMMM d, yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) &&
                (minimum is null || date >= minimum.Value)) return date;
            Line(minimum is null ? "Enter a valid date." : $"Enter a valid date on or after {minimum:MMMM d, yyyy}.", ConsoleColor.Red);
        }
    }

    public static TimeOnly Time(string label, TimeOnly? after = null)
    {
        while (true)
        {
            string input = Read(label + " (h:mm AM/PM)");
            if (TimeOnly.TryParseExact(input, ["h:mm tt", "hh:mm tt"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) &&
                (after is null || time > after.Value)) return time;
            Line(after is null ? "Enter a valid time, e.g. 6:00 PM." : "Enter a time later than the start time.", ConsoleColor.Red);
        }
    }

    public static bool Confirm(string message) =>
        Menu("Confirm action", ["Cancel", "Confirm"], () => Line(message, ConsoleColor.Yellow)) == 1;

    public static void Message(string message, ConsoleColor color = ConsoleColor.Green)
    {
        Line(message, color);
        Pause();
    }

    public static void Pause()
    {
        Line("Press Enter to continue.", ConsoleColor.DarkGray);
        if (Console.IsInputRedirected)
        {
            if (Console.ReadLine() is null) throw new EndInput();
            return;
        }
        while (Console.ReadKey(true).Key is not (ConsoleKey.Enter or ConsoleKey.Escape)) { }
    }

    public static ConsoleColor StatusColor(string status) => status switch
    {
        "Approved" or "Present" or "Available" or "Returned" => ConsoleColor.Green,
        "Pending" or "Return Pending" or "Late" or "Rehearsal Not Held" => ConsoleColor.Yellow,
        "Rejected" or "Absent" or "Unavailable" => ConsoleColor.Red,
        _ => ConsoleColor.Gray
    };
}