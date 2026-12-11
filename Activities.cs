using System.Globalization;
using static ChoirManagementSystem.Screen;

namespace ChoirManagementSystem;

internal partial class ChoirApp
{
    private static string EventLabel(Activity e) => $"{e.Date:MMM d, yyyy} | {e.Kind} | {e.Title}";
    private IEnumerable<Activity> OrderedEvents => data.Events.OrderBy(e => e.Date).ThenBy(e => e.Start);

    private void Calendar() => Calendar(Director);

    // performancesOnly: the President may add and edit performance schedules only.
    private void Calendar(bool manage, bool performancesOnly = false)
    {
        manage = manage && (Director || Has("President"));
        performancesOnly = performancesOnly && !Director;
        Header("Choir Calendar");
        int month = Number("Month (1–12)", 1, 12);
        int year = Number("Year", 1, 9999);
        while (true)
        {
            var events = OrderedEvents.Where(e => e.Date.Month == month && e.Date.Year == year).ToList();
            string[] options = manage
                ? performancesOnly
                    ? new[] { "Add Performance Schedule", "Edit Performance Schedule", "Back" }
                    : new[] { "Add Schedule", "Edit Schedule", "Back" }
                : new[] { "Request Absence", "Back" };
            var requested = data.Absences.Where(a => !manage && a.MemberId == Current.Id)
                .Select(a => a.EventId).ToHashSet();
            int option = Menu("Choir Calendar", options, () => DrawCalendar(month, year, events, requested));
            if (option < 0 || option == options.Length - 1) return;
            if (manage)
            {
                Activity? original = null;
                if (option == 1)
                {
                    original = Pick("Edit Schedule",
                        events.Where(e => !performancesOnly || e.Kind == "Performance/Mass").ToList(), EventLabel);
                    if (original is null) continue;
                }
                var item = SaveSchedule(original, performancesOnly);
                if (item is not null)
                {
                    month = item.Date.Month;
                    year = item.Date.Year;
                }
            }
            else RequestAbsence(events, requested);
        }
    }

    private static void DrawCalendar(int month, int year, List<Activity> events, HashSet<Guid> requested)
    {
        var first = new DateOnly(year, month, 1);
        string title = first.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        string Rule(char left, char middle, char right) =>
            left + string.Join(middle, Enumerable.Repeat("─────", 7)) + right;

        Line(title.PadLeft((43 + title.Length) / 2), ConsoleColor.Cyan);
        Line(Rule('┌', '┬', '┐'), ConsoleColor.Cyan);
        Line("│ Sun │ Mon │ Tue │ Wed │ Thu │ Fri │ Sat │", ConsoleColor.Yellow);
        Line(Rule('├', '┼', '┤'), ConsoleColor.Cyan);
        int offset = (int)first.DayOfWeek;
        int days = DateTime.DaysInMonth(year, month);
        int weeks = (offset + days + 6) / 7;
        for (int week = 0; week < weeks; week++)
        {
            Write("│", ConsoleColor.Cyan);
            for (int column = 0; column < 7; column++)
            {
                int day = week * 7 + column - offset + 1;
                if (day < 1 || day > days)
                {
                    Write("     ", ConsoleColor.Gray);
                    Write("│", ConsoleColor.Cyan);
                    continue;
                }
                bool rehearsal = events.Any(e => e.Date.Day == day && !e.NotHeld && e.Kind == "Rehearsal");
                bool mass = events.Any(e => e.Date.Day == day && e.Kind == "Performance/Mass");
                string mark = rehearsal && mass ? "♫" : rehearsal ? "♪" : mass ? "★" : " ";
                var color = rehearsal && mass ? ConsoleColor.Magenta
                    : rehearsal ? ConsoleColor.Cyan : mass ? ConsoleColor.Green : ConsoleColor.Gray;
                if (events.Any(e => e.Date.Day == day && requested.Contains(e.Id)))
                {
                    mark = "!";
                    color = ConsoleColor.Red;
                }
                Write($" {day,2}{mark} ", color);
                Write("│", ConsoleColor.Cyan);
            }
            Line();
        }
        Line(Rule('└', '┴', '┘'), ConsoleColor.Cyan);
        Write("  ♪ Rehearsal", ConsoleColor.Cyan);
        Write("    ★ Performance/Mass", ConsoleColor.Green);
        Line("    ♫ Both", ConsoleColor.Magenta);

        if (events.Any(e => requested.Contains(e.Id)))
            Line("  ! You requested an absence for an activity that day", ConsoleColor.Red);

        Section("Schedule for " + title);
        if (events.Count == 0)
        {
            Line("  No scheduled activities.", ConsoleColor.Yellow);
            Line();
            return;
        }
        var rows = events.Select(e =>
        {
            string start = e.Start.ToString("h:mm tt", CultureInfo.InvariantCulture);
            string end = e.End.ToString("h:mm tt", CultureInfo.InvariantCulture);
            string type = (e.Kind == "Rehearsal" ? "♪ Rehearsal" : "★ Performance/Mass") + (e.NotHeld ? " (Not Held)" : "");
            return new[]
            {
                e.Date.ToString("ddd, MMM d", CultureInfo.InvariantCulture), $"{start} – {end}",
                type, e.WithVolunteers ? "Members + Volunteers" : "Members only", e.Title, e.Venue, e.Description
            };
        }).ToList();
        Table(["Date", "Time", "Type", "For", "Title", "Venue", "Notes"], rows,
            row => row[2].Contains("Not Held") ? ConsoleColor.Yellow
                : row[2].StartsWith('♪') ? ConsoleColor.Cyan : ConsoleColor.Green);
        Line();
    }

    private Activity? SaveSchedule(Activity? original, bool performancesOnly = false)
    {
        if (!Director && !Has("President")) return null;
        string? kind = performancesOnly && !Director
            ? "Performance/Mass"
            : Choose("Schedule Type", ["Performance/Mass", "Rehearsal"]);
        if (kind is null) return null;
        string? audience = Choose("Who attends?", ["Members only", "Members and volunteers"]);
        if (audience is null) return null;
        string title = Read("Title");
        DateOnly date = Date("Event date");
        TimeOnly start = Time("Start time");
        TimeOnly end = Time("End time", start);
        var item = new Activity
        {
            Id = original?.Id ?? Guid.NewGuid(),
            NotHeld = kind == "Rehearsal" && original?.NotHeld == true,
            Kind = kind,
            Title = title,
            Date = date,
            Start = start,
            End = end,
            WithVolunteers = audience == "Members and volunteers",
            Venue = Read("Venue"),
            Description = Read("Description")
        };
        if (original is null) data.Events.Add(item);
        else data.Events[data.Events.IndexOf(original)] = item;
        Save();
        Message(original is null ? "Schedule added." : "Schedule updated.");
        return item;
    }

    // Members can only submit the reason for an absence.
    private void RequestAbsence(IEnumerable<Activity> events, HashSet<Guid> requested)
    {
        if (Director) return;
        var item = Pick("Select Event for Absence Request", events.Where(e => !e.NotHeld),
            e => EventLabel(e) + (requested.Contains(e.Id) ? " [Already requested]" : ""),
            e => requested.Contains(e.Id) ? ConsoleColor.Red : ConsoleColor.White);
        if (item is null) return;
        string reason = Read(requested.Contains(item.Id) ? "Updated reason for absence" : "Reason for absence");
        data.Absences.RemoveAll(a => a.EventId == item.Id && a.MemberId == Current.Id);
        data.Absences.Add(new Absence(item.Id, Current.Id, reason, DateTimeOffset.Now));
        Save();
        Message("Absence reason submitted.");
    }

    private void AttendanceManagement()
    {
        if (!Director) return;
        while (true)
        {
            int option = Menu("Monitor Attendance", ["View Attendance by Section", "Record or Update Attendance",
                "Review Absence Requests", "Set Rehearsal Status", "Back"]);
            if (option < 0 || option == 4) return;
            if (option == 0) AttendanceBySection(Sections);
            if (option == 1) RecordAttendance();
            if (option == 2) ReviewAbsenceRequests();
            if (option == 3)
            {
                var rehearsal = Pick("Rehearsals", OrderedEvents.Where(e => e.Kind == "Rehearsal"),
                    e => EventLabel(e) + (e.NotHeld ? " | Rehearsal Not Held" : ""));
                if (rehearsal is null) continue;
                string status = rehearsal.NotHeld ? "Restore rehearsal and its existing attendance?" :
                    "Mark Rehearsal Not Held? Existing attendance will be hidden while this status is active.";
                if (!Confirm(status)) continue;
                rehearsal.NotHeld = !rehearsal.NotHeld;
                Save();
                Message("Rehearsal status updated.");
            }
        }
    }

    private void ReviewAbsenceRequests()
    {
        if (!Director && !Has("Secretary")) return;
        var request = Pick("Absence Requests", data.Absences.OrderByDescending(a => a.SubmittedAt),
            a => $"{Name(a.MemberId)} | {EventFor(a.EventId)} | {a.SubmittedAt:g}");
        if (request is null) return;
        Header("Absence Reason");
        Line($"Member:    {Name(request.MemberId)}", ConsoleColor.White);
        Line($"Event:     {EventFor(request.EventId)}", ConsoleColor.White);
        Line($"Submitted: {request.SubmittedAt:g}", ConsoleColor.White);
        Line();
        Line("Reason: " + request.Reason, ConsoleColor.Yellow);
        Line();
        Pause();
    }

    private string EventFor(Guid id) => data.Events.Find(e => e.Id == id) is Activity e ? EventLabel(e) : "Unknown event";

    private string AttendanceStatus(Activity item, Account member) =>
        data.Attendance.Find(a => a.EventId == item.Id && a.MemberId == member.Id)?.Status ?? "Not recorded";

    // Attendance is recorded one event at a time. Changes are staged until the
    // Director/Secretary confirms the roster, then a clear status summary is shown.
    private void RecordAttendance()
    {
        if (!Director && !Has("Secretary")) return;
        while (true)
        {
            var item = Pick("Select a Rehearsal / Event", OrderedEvents.Where(e => !e.NotHeld), EventLabel);
            if (item is null) return;

            var changes = new List<(Account Member, string Status)>();
            foreach (string section in Sections)
            {
                var roster = Singers.Where(a => a.Section == section).OrderBy(a => a.FullName).ToList();
                if (roster.Count == 0) continue;
                Section(section);
                foreach (var member in roster)
                {
                    string current = AttendanceStatus(item, member);
                    int choice = Menu($"{member.FullName} — {section}",
                        ["Present", "Late", "Absent", "Keep current / Skip"],
                        () => Line($"Current attendance: {current}", StatusColor(current)));
                    if (choice >= 0 && choice <= 2)
                        changes.Add((member, new[] { "Present", "Late", "Absent" }[choice]));
                }
            }

            if (item.WithVolunteers)
            {
                var volunteers = Members.Where(a => a.Roles.Contains("Volunteer"))
                    .OrderBy(a => a.Section).ThenBy(a => a.FullName).ToList();
                if (volunteers.Count > 0)
                {
                    Section("Volunteers");
                    foreach (var member in volunteers)
                    {
                        string current = AttendanceStatus(item, member);
                        int choice = Menu($"{member.FullName} ({member.Section})",
                            ["Present", "Late", "Absent", "Keep current / Skip"],
                            () => Line($"Current attendance: {current}", StatusColor(current)));
                        if (choice >= 0 && choice <= 2)
                            changes.Add((member, new[] { "Present", "Late", "Absent" }[choice]));
                    }
                }
            }

            if (changes.Count == 0)
            {
                Message("No attendance changes were selected.", ConsoleColor.Yellow);
            }
            else if (Confirm($"Save {changes.Count} attendance record(s) for {EventLabel(item)}?"))
            {
                foreach (var (member, status) in changes)
                {
                    data.Attendance.RemoveAll(a => a.EventId == item.Id && a.MemberId == member.Id);
                    data.Attendance.Add(new Attendance(item.Id, member.Id, status, Current.Id));
                }
                Save();
                Message("Attendance confirmed and saved.");
                ShowAttendanceSummary(item);
            }
            else
            {
                Message("Attendance changes were not saved.", ConsoleColor.Yellow);
            }

            if (Menu("Record another rehearsal?", ["No, return", "Yes, add another"], escape: false) == 0)
                return;
        }
    }

    private void ShowAttendanceSummary(Activity item)
    {
        Header("Confirmed Attendance — " + item.Date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture));
        Line(item.Title + " | " + item.Kind, ConsoleColor.Cyan);
        var records = data.Attendance.Where(a => a.EventId == item.Id)
            .Select(a => (Record: a, Member: data.Accounts.Find(m => m.Id == a.MemberId)))
            .Where(x => x.Member is not null)
            .OrderBy(x => x.Member!.Section).ThenBy(x => x.Member!.FullName).ToList();

        foreach (string status in new[] { "Present", "Late", "Absent" })
        {
            Section(status + $" ({records.Count(x => x.Record.Status == status)})");
            var rows = records.Where(x => x.Record.Status == status)
                .Select(x => new[] { x.Member!.FullName, x.Member!.Section }).ToList();
            if (rows.Count == 0) Line("  None.", ConsoleColor.Gray);
            else Table(["Member", "Section"], rows, _ => StatusColor(status));
        }

        var absent = records.Where(x => x.Record.Status == "Absent").ToList();
        if (absent.Count > 0)
        {
            Section("Absent Member Details");
            var selected = Pick("Select an absent member to view their reason",
                absent.Select(x => x.Record).ToList(),
                a => $"{Name(a.MemberId)} | {Reason(a)}", _ => ConsoleColor.Red);
            if (selected is not null)
            {
                Line($"Member: {Name(selected.MemberId)}", ConsoleColor.White);
                Line($"Reason: {Reason(selected)}", ConsoleColor.Yellow);
                Line();
                Pause();
            }
        }
        else
        {
            Line("There are no absent members for this rehearsal.", ConsoleColor.Green);
            Pause();
        }
    }

    // Attendance by date: pick a date, then see each section's members with their status.
    // Volunteers are shown too when that day includes volunteers (Director / Secretary only).
    private void AttendanceBySection(IEnumerable<string> sections)
    {
        bool seesAll = Director || Has("Secretary");
        if (!seesAll && !Has("Section Leader")) return;
        var sectionList = sections.ToList();
        while (true)
        {
            var item = Pick("Select a Date", OrderedEvents,
                e => EventLabel(e) + (e.NotHeld ? " | Rehearsal Not Held" : e.WithVolunteers ? " | with volunteers" : ""));
            if (item is null) return;
            if (item.NotHeld)
            {
                Message("Rehearsal Not Held.", ConsoleColor.Yellow);
                continue;
            }
            ShowRehearsalHeadcount(item, sectionList, includeVolunteers: seesAll);

            if (!Director) continue;
            var absent = data.Attendance.Where(a => a.EventId == item.Id && a.Status == "Absent").ToList();
            if (absent.Count == 0) continue;
            var record = Pick("Absent Member Details", absent, a => $"{Name(a.MemberId)} | {Reason(a)}", _ => ConsoleColor.Red);
            if (record is null) continue;
            Line($"Member: {Name(record.MemberId)}", ConsoleColor.White);
            Line($"Reason: {Reason(record)}", ConsoleColor.Yellow);
            Line();
            Pause();
        }
    }

    private string Reason(Attendance record) => data.Absences.Find(a =>
        a.EventId == record.EventId && a.MemberId == record.MemberId)?.Reason ?? "No reason provided.";

    private List<string[]> AttendanceRows(Account member, bool withName, bool withReason, bool withSection = false)
    {
        var rows = new List<string[]>();
        bool volunteer = member.Roles.Contains("Volunteer");
        foreach (var ev in OrderedEvents.Where(x => !x.NotHeld && (!volunteer || x.WithVolunteers)))
        {
            var record = data.Attendance.Find(a => a.EventId == ev.Id && a.MemberId == member.Id);
            if (record is null) continue;
            var cells = new List<string>();
            if (withName) cells.Add(member.FullName + (withSection ? $" ({member.Section})" : ""));
            cells.Add(ev.Date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture));
            cells.Add(ev.Kind);
            cells.Add(ev.Title);
            cells.Add(record.Status);
            if (withReason) cells.Add(record.Status == "Absent" ? Reason(record) : "");
            rows.Add(cells.ToArray());
        }
        return rows;
    }

    private void PrintAttendance(Account member)
    {
        var rows = AttendanceRows(member, withName: false, withReason: true);
        if (rows.Count == 0)
        {
            Line("  No attendance records yet.", ConsoleColor.Yellow);
            return;
        }
        Table(["Date", "Type", "Event", "Status", "Reason"], rows, r => StatusColor(r[3]));
    }

    private void MyAttendance()
    {
        if (Director) return;
        Header("Monitor My Attendance");
        PrintAttendance(Current);
        PrintAttendanceChart(Current, "You");
        Line();
        Pause();
    }

    // ---------- Evaluations and assessments ----------

    // What a member rates about each song in the Practice Center (1 = needs work, 5 = confident).
    private static readonly (string Name, string Hint)[] Criteria =
    [
        ("Lyrics", "Do you know the words?"),
        ("Intonation", "Do you sing on pitch?"),
        ("Rhythm", "Do you keep the beat and note lengths?"),
        ("Breath Control", "Can you hold the long phrases?"),
        ("Diction", "Are your words clear?"),
        ("Dynamics", "Do you follow the soft and loud marks?")
    ];


    private int CountAssessments(Account member, string kind) =>
        data.Assessments.Count(a => a.MemberId == member.Id && a.Kind == kind);

    private int ReadRating(string label, int? current)
    {
        while (true)
        {
            string input = Read(label, optional: current is not null);
            if (input.Length == 0 && current is not null) return current.Value;
            if (int.TryParse(input, out int value) && value >= 1 && value <= 5) return value;
            Line("Enter a whole number from 1 to 5.", ConsoleColor.Red);
        }
    }

    // Create or edit the signed-in member's self-assessment for one song.
    private void SelfAssess(Song song, SongAssessment? existing)
    {
        if (Director) return;
        Header("Self-Assessment — " + song.Title);
        Line("Rate yourself from 1 (needs a lot of practice) to 5 (confident).", ConsoleColor.Gray);
        if (existing is not null) Line("Editing your saved answers. Press Enter to keep a value.", ConsoleColor.Yellow);
        Line();
        var ratings = new Dictionary<string, int>();
        foreach (var (name, hint) in Criteria)
        {
            int? current = existing is not null && existing.Ratings.TryGetValue(name, out int old) ? old : null;
            ratings[name] = ReadRating($"{name} - {hint} (1-5)", current);
        }
        string notes = Read("Notes: what will you practice next?", optional: true);
        if (notes.Length == 0 && existing is not null) notes = existing.Notes;
        if (existing is null)
            data.SongAssessments.Add(new SongAssessment { SongId = song.Id, MemberId = Current.Id, Ratings = ratings, Notes = notes });
        else
        {
            existing.Ratings = ratings;
            existing.Notes = notes;
            existing.UpdatedAt = DateTimeOffset.Now;
        }
        Save();
        Message("Self-assessment saved. You can edit it any time from this song.");
    }

    private static void PrintSongAssessment(Song song, SongAssessment record)
    {
        Line($"  {Note} {song.Title}  ·  updated {record.UpdatedAt:MMM d, yyyy}", ConsoleColor.Cyan);
        var rows = new List<string[]>();
        int points = 0;
        int rated = 0;
        foreach (var (name, _) in Criteria)
        {
            if (!record.Ratings.TryGetValue(name, out int score) || score is < 1 or > 5)
            {
                rows.Add([name, "Unrated", "—", "—"]);
                continue;
            }
            points += score;
            rated++;
            string meaning = score switch
            {
                1 => "Needs a lot of practice",
                2 => "Needs more practice",
                3 => "Developing",
                4 => "Almost confident",
                5 => "Confident",
                _ => "Not rated"
            };
            rows.Add([name, $"{score} out of 5", $"{score * 20}%", meaning]);
        }
        Table(["Skill", "Rating", "Score", "What it means"], rows);
        if (rated > 0)
            Line($"  Overall: {points}/{rated * 5} points ({100.0 * points / (rated * 5):0.#}%) across {rated} rated skills.");
        if (record.Notes.Length > 0) Line("      Notes: " + record.Notes, ConsoleColor.Gray);
    }

    private void PrintSongAssessments(Account member)
    {
        var list = data.SongAssessments.Where(a => a.MemberId == member.Id).OrderByDescending(a => a.UpdatedAt).ToList();
        if (list.Count == 0) Line("  No song self-assessments yet.", ConsoleColor.Yellow);
        foreach (var record in list)
        {
            var song = data.Songs.Find(s => s.Id == record.SongId);
            if (song is not null) PrintSongAssessment(song, record);
        }
    }

    // Section by section, with the members listed under each one.
    private void PrintEvaluationOverview()
    {
        foreach (string section in Sections)
        {
            Section(section);
            Line("  Section Leader: " + (PositionHolder("Section Leader", section)?.FullName ?? "Unassigned"), ConsoleColor.Gray);
            var roster = Singers.Where(a => a.Section == section).OrderBy(a => a.FullName).ToList();
            if (roster.Count == 0) Line("  No members yet.", ConsoleColor.Yellow);
            foreach (var member in roster)
                Bullet($"{member.FullName}   Song Self-Assessments: {data.SongAssessments.Count(a => a.MemberId == member.Id)}" +
                    $"  |  Leader's Assessments: {CountAssessments(member, "Section Leader Assessment")}");
        }
        Line();
    }

    private void Evaluations()
    {
        if (!Director) return;
        while (true)
        {
            int selected = Menu("Evaluations and Assessments", Sections.Append("Back").ToArray(), PrintEvaluationOverview);
            if (selected < 0 || selected == Sections.Length) return;
            string section = Sections[selected];
            while (true)
            {
                var roster = Singers.Where(a => a.Section == section).OrderBy(a => a.FullName).ToList();
                var member = Pick($"{section} — Select Member", roster, a =>
                    $"{a.FullName}   Self: {data.SongAssessments.Count(x => x.MemberId == a.Id)}  |  Leader: {CountAssessments(a, "Section Leader Assessment")}");
                if (member is null) break;
                int option = Menu(member.FullName + " — Assessments", ["Give Feedback", "Back"], () =>
                {
                    Line($"{member.Section} | @{member.Username}", ConsoleColor.Gray);
                    Section("Song Self-Assessments");
                    PrintSongAssessments(member);
                    Section("Leader's Assessment and Feedback");
                    PrintAssessments(data.Assessments.Where(a => a.MemberId == member.Id));
                    Line();
                });
                if (option == 0) AddAssessment(member, "Director Feedback");
            }
        }
    }

    private void PrintAssessments(IEnumerable<Assessment> records)
    {
        var list = records.OrderByDescending(a => a.Date).ToList();
        if (list.Count == 0) Line("  No assessments yet.", ConsoleColor.Yellow);
        else
        {
            var rows = list.Select(record =>
            {
                var rehearsal = data.Events.Find(e => e.Id == record.EventId);
                string context = rehearsal is null ? record.Kind : $"{rehearsal.Title} ({rehearsal.Date:MMM d, yyyy})";
                return new[] { record.Date.ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture), context, Name(record.AuthorId), record.Content };
            }).ToList();
            Table(["Recorded", "Rehearsal / type", "From", "Feedback"], rows, wrap: true);
        }
    }

    // Member dashboard: feedback from the section leader, grouped by rehearsal day.
    private void MyAssessments()
    {
        if (Director) return;
        var today = DateOnly.FromDateTime(DateTime.Today);
        while (true)
        {
            var received = data.Assessments.Where(a => a.MemberId == Current.Id &&
                a.Kind == "Section Leader Assessment" && a.EventId is not null).ToList();
            var days = received.Select(a => a.EventId!.Value).Distinct()
                .Select(id => data.Events.Find(e => e.Id == id)).OfType<Activity>()
                .OrderByDescending(e => e.Date).ToList();
            var director = data.Assessments.Where(a => a.MemberId == Current.Id && a.Kind == "Director Feedback").ToList();

            var entries = new List<(string Label, Action Open)>();
            foreach (var day in days)
            {
                var items = received.Where(a => a.EventId == day.Id).ToList();
                entries.Add(($"{day.Date:MMM d, yyyy}  {day.Title}" + (day.Date == today ? "  (Today)" : ""), () =>
                {
                    Header("Leader's Assessment — " + day.Date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture));
                    Line(day.Title, ConsoleColor.Gray);
                    Line();
                    PrintAssessments(items);
                    Line();
                    Pause();
                }
                ));
            }
            if (director.Count > 0)
                entries.Add(("Feedback from the Director", () =>
                {
                    Header("Feedback from the Director");
                    PrintAssessments(director);
                    Line();
                    Pause();
                }
                ));

            int choice = Menu("My Leader's Assessment", entries.Select(x => x.Label).Append("Back").ToArray(), () =>
            {
                if (days.Any(d => d.Date == today))
                    Line("  You have feedback from today's rehearsal.", ConsoleColor.Green);
                else if (entries.Count == 0)
                    Line("  No feedback yet. Your section leader gives it after a rehearsal.", ConsoleColor.Yellow);
                else Line("  Pick a rehearsal day to read your feedback.", ConsoleColor.Gray);
                Line();
            });
            if (choice < 0 || choice == entries.Count) return;
            entries[choice].Open();
        }
    }

    // kind "Section Leader Assessment" is given for one rehearsal and can be edited by re-submitting.
    private void AddAssessment(Account member, string kind, Activity? rehearsal = null)
    {
        bool allowed = kind switch
        {
            "Director Feedback" => Director,
            "Section Leader Assessment" => Has("Section Leader") && rehearsal is not null &&
                member.Section == Current.Section && member.Id != Current.Id,
            _ => false
        };
        if (!allowed || member.Status != "Approved") return;
        Header(kind);
        Line(member.FullName);
        Guid? eventId = kind == "Section Leader Assessment" ? rehearsal!.Id : null;
        if (eventId is not null)
        {
            Line($"Rehearsal: {rehearsal!.Title} ({rehearsal.Date:MMM d, yyyy})", ConsoleColor.Gray);
            var previous = data.Assessments.Find(a => a.MemberId == member.Id && a.AuthorId == Current.Id &&
                a.Kind == kind && a.EventId == eventId);
            if (previous is not null) Line("Current feedback: " + previous.Content, ConsoleColor.Yellow);
        }
        string content = Read(eventId is null ? "Content" : "Feedback (replaces any current feedback)");
        if (eventId is not null)
            data.Assessments.RemoveAll(a => a.MemberId == member.Id && a.AuthorId == Current.Id &&
                a.Kind == kind && a.EventId == eventId);
        data.Assessments.Add(new Assessment(member.Id, Current.Id, kind, content, DateTimeOffset.Now) { EventId = eventId });
        Save();
        Message("Record saved.");
    }
}