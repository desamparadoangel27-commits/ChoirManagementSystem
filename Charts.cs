using System.Globalization;
using static ChoirManagementSystem.Screen;

namespace ChoirManagementSystem;

// Small drawing helpers for console bar charts. No third-party packages are needed.
internal static class Graph
{
    private const char Full = '█';
    private const char Empty = '░';
    public const double AtRisk = 75; // attendance below this percentage is flagged

    public static ConsoleColor RateColor(double rate) =>
        rate >= 90 ? ConsoleColor.Green : rate >= AtRisk ? ConsoleColor.Yellow : ConsoleColor.Red;

    public static string Fit(string text, int width) =>
        text.Length <= width ? text.PadRight(width) : text[..(width - 1)] + "…";

    // label  ██████████░░░░░░  note
    public static void Bar(string label, double value, double max, ConsoleColor color, string note,
        int labelWidth = 20, int width = 30)
    {
        int filled = max <= 0 ? 0 : (int)Math.Round(width * Math.Clamp(value / max, 0, 1));
        Write("  " + Fit(label, labelWidth) + " ", ConsoleColor.White);
        Write(new string(Full, filled), color);
        Write(new string(Empty, width - filled), ConsoleColor.DarkGray);
        Line("  " + note, ConsoleColor.Gray);
    }

    // One bar split into Present / Late / Absent / Not recorded.
    public static void Stacked(string label, int present, int late, int absent, int none,
        int labelWidth = 20, int width = 30)
    {
        int total = present + late + absent + none;
        Write("  " + Fit(label, labelWidth) + " ", ConsoleColor.White);
        if (total == 0) Write(new string(Empty, width), ConsoleColor.DarkGray);
        else
        {
            int[] counts = [present, late, absent, none];
            ConsoleColor[] colors = [ConsoleColor.Green, ConsoleColor.Yellow, ConsoleColor.Red, ConsoleColor.DarkGray];
            int used = 0;
            int cumulative = 0;
            for (int i = 0; i < counts.Length; i++)
            {
                cumulative += counts[i];
                int edge = (int)Math.Round((double)width * cumulative / total);
                Write(new string(i == 3 ? Empty : Full, edge - used), colors[i]);
                used = edge;
            }
        }
        Line($"  P {present}  L {late}  A {absent}", ConsoleColor.Gray);
    }

    public static void Legend()
    {
        Write("  ", ConsoleColor.Gray);
        Write("█ Present", ConsoleColor.Green);
        Write("   ", ConsoleColor.Gray);
        Write("█ Late", ConsoleColor.Yellow);
        Write("   ", ConsoleColor.Gray);
        Write("█ Absent", ConsoleColor.Red);
        Line("   ░ Not recorded", ConsoleColor.DarkGray);
    }

    public static void RateLegend() =>
        Line($"  Green 90% and up   Yellow {AtRisk}-89%   Red below {AtRisk}%", ConsoleColor.DarkGray);
}

internal partial class ChoirApp
{
    private sealed record MemberStat(Account Member, int Total, int Present, int Late, int Absent)
    {
        public int Attended => Present + Late;
        public double Rate => Total == 0 ? 0 : 100.0 * Attended / Total;
    }

    // ---------- Data helpers ----------

    // Rehearsal days that were held and already have attendance recorded.
    private List<Activity> HeldRehearsals() => OrderedEvents
        .Where(e => e.Kind == "Rehearsal" && !e.NotHeld && data.Attendance.Any(a => a.EventId == e.Id)).ToList();

    private static DateOnly JoinedOn(Account member) => DateOnly.FromDateTime(member.RequestedAt.LocalDateTime);

    private Attendance? RecordOf(Account member, Activity day) =>
        data.Attendance.Find(a => a.EventId == day.Id && a.MemberId == member.Id);

    // A rehearsal counts for a member unless it happened before they signed up (and has no record).
    private static bool CountsFor(Account member, Activity day, Attendance? record) =>
        record is not null || day.Date >= JoinedOn(member);

    private MemberStat StatFor(Account member, List<Activity> days)
    {
        int total = 0, present = 0, late = 0, absent = 0;
        foreach (var day in days)
        {
            var record = RecordOf(member, day);
            if (!CountsFor(member, day, record)) continue;
            total++;
            if (record?.Status == "Present") present++;
            else if (record?.Status == "Late") late++;
            else if (record?.Status == "Absent") absent++;
        }
        return new MemberStat(member, total, present, late, absent);
    }

    private List<MemberStat> StatsFor(IEnumerable<string> sections, List<Activity> days) =>
        Singers.Where(m => sections.Contains(m.Section))
            .OrderBy(m => Array.IndexOf(Sections, m.Section)).ThenBy(m => m.FullName)
            .Select(m => StatFor(m, days)).ToList();

    private static double PooledRate(List<MemberStat> stats)
    {
        int total = stats.Sum(s => s.Total);
        return total == 0 ? 0 : 100.0 * stats.Sum(s => s.Attended) / total;
    }

    private int CurrentStreak(Account member, List<Activity> days)
    {
        int streak = 0;
        for (int i = days.Count - 1; i >= 0; i--)
        {
            var record = RecordOf(member, days[i]);
            if (record?.Status is "Present" or "Late") streak++;
            else break;
        }
        return streak;
    }

    // ---------- Chart menu (Director, Secretary, Section Leader) ----------

    private void AttendanceCharts() => AttendanceCharts(null);

    // sections: null = every section (Director/Secretary); a Section Leader passes only their own.
    private void AttendanceCharts(IReadOnlyCollection<string>? sections)
    {
        bool all = Director || Has("Secretary");
        if (sections is null)
        {
            if (!all) return;
            sections = Sections;
        }
        else if (!all && !Has("Section Leader")) return;

        while (true)
        {
            var days = HeldRehearsals();
            int option = Menu("Attendance Charts", [
                "Days Attended vs. Rehearsal Days", "Attendance Rate Ranking", "Attendance by Voice Section",
                "Attendance Trend per Rehearsal", "Present / Late / Absent Breakdown", "Attendance Heatmap",
                "At-Risk Members and Streaks", "Back"], () =>
                {
                    Line($"  {days.Count} rehearsal day(s) with recorded attendance. Present and Late count as attended.",
                        ConsoleColor.Cyan);
                    Line();
                });
            if (option < 0 || option == 7) return;
            if (days.Count == 0)
            {
                Message("No rehearsal attendance has been recorded yet.", ConsoleColor.Yellow);
                continue;
            }
            var stats = StatsFor(sections, days);
            if (stats.Count == 0)
            {
                Message("There are no members to chart.", ConsoleColor.Yellow);
                continue;
            }
            switch (option)
            {
                case 0: DaysAttendedChart(stats, days, sections); break;
                case 1: RateRankingChart(stats); break;
                case 2: SectionChart(stats, sections); break;
                case 3: TrendChart(stats, days); break;
                case 4: BreakdownChart(stats, sections); break;
                case 5: HeatmapChart(stats, days, sections); break;
                case 6: AtRiskChart(stats, days); break;
            }
        }
    }

    // 1) Days attended out of the rehearsal days, one bar per member.
    private static void DaysAttendedChart(List<MemberStat> stats, List<Activity> days, IEnumerable<string> sections)
    {
        Header("Days Attended vs. Rehearsal Days");
        Line($"  Full bar = every rehearsal day that counts for the member ({days.Count} recorded in all).", ConsoleColor.Gray);
        foreach (string name in sections)
        {
            var group = stats.Where(s => s.Member.Section == name).ToList();
            if (group.Count == 0) continue;
            Section(name);
            foreach (var s in group)
                Graph.Bar(s.Member.FullName, s.Attended, s.Total, Graph.RateColor(s.Rate),
                    $"{s.Attended}/{s.Total} days  {s.Rate:0}%");
        }
        Line();
        Graph.RateLegend();
        Line();
        Pause();
    }

    // 2) Everyone ranked from best to worst attendance rate.
    private static void RateRankingChart(List<MemberStat> stats)
    {
        Header("Attendance Rate Ranking");
        Line();
        foreach (var s in stats.OrderByDescending(x => x.Rate).ThenBy(x => x.Member.FullName))
            Graph.Bar(s.Member.FullName, s.Rate, 100, Graph.RateColor(s.Rate), $"{s.Rate:0.#}%  ({s.Member.Section})");
        Line();
        Graph.RateLegend();
        Line();
        Pause();
    }

    // 3) Average attendance rate of each voice section.
    private static void SectionChart(List<MemberStat> stats, IEnumerable<string> sections)
    {
        Header("Attendance by Voice Section");
        Line();
        foreach (string name in sections)
        {
            var group = stats.Where(s => s.Member.Section == name).ToList();
            double rate = PooledRate(group);
            Graph.Bar(name, rate, 100, Graph.RateColor(rate),
                group.Count == 0 ? "No members" : $"{rate:0.#}%  ({group.Count} members)");
        }
        Line();
        Graph.RateLegend();
        Line();
        Pause();
    }

    // 4) How many singers came to each of the latest rehearsals.
    private void TrendChart(List<MemberStat> stats, List<Activity> days)
    {
        Header("Attendance Trend per Rehearsal");
        Line("  Singers present or late at the latest 12 rehearsals.", ConsoleColor.Gray);
        Line();
        foreach (var day in days.TakeLast(12))
        {
            int here = 0, eligible = 0;
            foreach (var s in stats)
            {
                var record = RecordOf(s.Member, day);
                if (!CountsFor(s.Member, day, record)) continue;
                eligible++;
                if (record?.Status is "Present" or "Late") here++;
            }
            double rate = eligible == 0 ? 0 : 100.0 * here / eligible;
            Graph.Bar(day.Date.ToString("MMM d", CultureInfo.InvariantCulture), here, eligible, Graph.RateColor(rate),
                $"{here}/{eligible} singers  {rate:0}%", labelWidth: 8);
        }
        Line();
        Graph.RateLegend();
        Line();
        Pause();
    }

    // 5) Present / Late / Absent split for the whole choir and for each section.
    private static void BreakdownChart(List<MemberStat> stats, IEnumerable<string> sections)
    {
        Header("Present / Late / Absent Breakdown");
        Graph.Legend();
        Line();
        Graph.Stacked("Whole choir", stats.Sum(s => s.Present), stats.Sum(s => s.Late), stats.Sum(s => s.Absent),
            stats.Sum(s => s.Total - s.Present - s.Late - s.Absent));
        Line();
        var rows = new List<string[]>();
        foreach (string name in sections)
        {
            var group = stats.Where(s => s.Member.Section == name).ToList();
            if (group.Count == 0) continue;
            int present = group.Sum(s => s.Present), late = group.Sum(s => s.Late), absent = group.Sum(s => s.Absent);
            int none = group.Sum(s => s.Total) - present - late - absent;
            Graph.Stacked(name, present, late, absent, none);
            rows.Add([name, present.ToString(), late.ToString(), absent.ToString(), none.ToString(),
                $"{PooledRate(group):0.#}%"]);
        }
        Line();
        if (rows.Count > 0)
            Table(["Section", "Present", "Late", "Absent", "Not recorded", "Rate"], rows, rightAlign: [1, 2, 3, 4, 5]);
        Line();
        Pause();
    }

    // 6) Members (rows) by rehearsal date (columns), coloured by status.
    private void HeatmapChart(List<MemberStat> stats, List<Activity> days, IEnumerable<string> sections)
    {
        var shown = days.TakeLast(10).ToList();
        Header("Attendance Heatmap");
        Line($"  Latest {shown.Count} rehearsal day(s), oldest on the left.", ConsoleColor.Gray);
        Line();
        Write(new string(' ', 23), ConsoleColor.Gray);
        foreach (var day in shown)
        {
            string text = day.Date.ToString("M/d", CultureInfo.InvariantCulture);
            Write(text.PadLeft((5 + text.Length) / 2).PadRight(5), ConsoleColor.Yellow);
        }
        Line();
        foreach (string name in sections)
        {
            var group = stats.Where(s => s.Member.Section == name).ToList();
            if (group.Count == 0) continue;
            Section(name);
            foreach (var s in group)
            {
                Write("  " + Graph.Fit(s.Member.FullName, 20) + " ", ConsoleColor.White);
                foreach (var day in shown)
                {
                    var record = RecordOf(s.Member, day);
                    (string glyph, ConsoleColor color) = record?.Status switch
                    {
                        "Present" => ("██", ConsoleColor.Green),
                        "Late" => ("▓▓", ConsoleColor.Yellow),
                        "Absent" => ("░░", ConsoleColor.Red),
                        _ => (" ·", ConsoleColor.DarkGray)
                    };
                    Write("  " + glyph + " ", color);
                }
                Line();
            }
        }
        Line();
        Write("  ", ConsoleColor.Gray);
        Write("██ Present", ConsoleColor.Green);
        Write("   ", ConsoleColor.Gray);
        Write("▓▓ Late", ConsoleColor.Yellow);
        Write("   ", ConsoleColor.Gray);
        Write("░░ Absent", ConsoleColor.Red);
        Line("    · Not recorded", ConsoleColor.DarkGray);
        Line();
        Pause();
    }

    // 7) Who needs a follow-up, who is perfect, and who is on a streak.
    private void AtRiskChart(List<MemberStat> stats, List<Activity> days)
    {
        Header("At-Risk Members and Streaks");
        Section($"Below {Graph.AtRisk}% attendance");
        var risky = stats.Where(s => s.Total > 0 && s.Rate < Graph.AtRisk).OrderBy(s => s.Rate).ToList();
        if (risky.Count == 0)
            Line($"  No one is below {Graph.AtRisk}%. Great job, choir!", ConsoleColor.Green);
        else
            Table(["Member", "Section", "Attended", "Rate"],
                risky.Select(s => new[] { s.Member.FullName, s.Member.Section, $"{s.Attended}/{s.Total}", $"{s.Rate:0.#}%" }).ToList(),
                _ => ConsoleColor.Red, rightAlign: [2, 3]);

        var perfect = stats.Where(s => s.Total > 0 && s.Attended == s.Total).ToList();
        if (perfect.Count > 0)
        {
            Section("Perfect attendance");
            foreach (var s in perfect) Bullet(s.Member.FullName, ConsoleColor.Green);
        }

        var streaks = stats.Select(s => (Member: s.Member, Streak: CurrentStreak(s.Member, days)))
            .Where(x => x.Streak >= 3).OrderByDescending(x => x.Streak).ThenBy(x => x.Member.FullName).Take(5).ToList();
        if (streaks.Count > 0)
        {
            Section("Longest current streaks");
            foreach (var x in streaks)
                Bullet($"{x.Member.FullName}: {x.Streak} rehearsals in a row", ConsoleColor.Green);
        }
        Line();
        Pause();
    }

    // ---------- Charts shown inside existing screens ----------

    // One member's attendance, compared with their section and the whole choir.
    // who: "You" on the member's own screen, "This member" for officers.
    private void PrintAttendanceChart(Account member, string who)
    {
        var days = HeldRehearsals();
        if (days.Count == 0) return;
        var mine = StatFor(member, days);
        if (mine.Total == 0) return;
        var singers = StatsFor(Sections, days);
        var sectionStats = singers.Where(s => s.Member.Section == member.Section).ToList();

        Section("Attendance Chart");
        Graph.Bar("Days attended", mine.Attended, mine.Total, Graph.RateColor(mine.Rate),
            $"{mine.Attended}/{mine.Total} rehearsal days");
        Graph.Stacked("Status", mine.Present, mine.Late, mine.Absent, mine.Total - mine.Attended - mine.Absent);
        Graph.Legend();
        Line();
        Graph.Bar(who, mine.Rate, 100, Graph.RateColor(mine.Rate), $"{mine.Rate:0.#}%");
        double sectionRate = PooledRate(sectionStats);
        Graph.Bar(member.Section + " average", sectionRate, 100, ConsoleColor.Cyan, $"{sectionRate:0.#}%");
        double choirRate = PooledRate(singers);
        Graph.Bar("Whole choir", choirRate, 100, ConsoleColor.Cyan, $"{choirRate:0.#}%");
        Line();
    }

    // Registered singers per section (used by the Secretary's roster headcount).
    private void PrintRosterChart()
    {
        Section("Members per Section");
        int most = Math.Max(1, Sections.Max(name => Singers.Count(m => m.Section == name)));
        foreach (string name in Sections)
        {
            int count = Singers.Count(m => m.Section == name);
            Graph.Bar(name, count, most, ConsoleColor.Cyan, count.ToString());
        }
        Line();
    }

    // Money in vs. money out for each of the latest six months (used by the ledger).
    private void PrintTreasuryChart()
    {
        var months = data.Treasury.GroupBy(t => new DateOnly(t.Date.Year, t.Date.Month, 1))
            .OrderBy(g => g.Key).TakeLast(6).ToList();
        if (months.Count == 0) return;
        decimal Income(IGrouping<DateOnly, TreasuryEntry> g) => g.Where(t => t.Kind == "Income").Sum(t => t.Amount);
        decimal Expense(IGrouping<DateOnly, TreasuryEntry> g) => g.Where(t => t.Kind != "Income").Sum(t => t.Amount);
        decimal max = months.Max(g => Math.Max(Income(g), Expense(g)));

        Section("Money In vs. Money Out (by month)");
        foreach (var month in months)
        {
            string label = month.Key.ToString("MMM yyyy", CultureInfo.InvariantCulture);
            Graph.Bar(label + " In", (double)Income(month), (double)max, ConsoleColor.Green,
                $"PHP {Income(month):N2}", labelWidth: 13);
            Graph.Bar(label + " Out", (double)Expense(month), (double)max, ConsoleColor.Red,
                $"PHP {Expense(month):N2}", labelWidth: 13);
        }
        Line();
    }
}
