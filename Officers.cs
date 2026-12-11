using static ChoirManagementSystem.Screen;

namespace ChoirManagementSystem;

internal partial class ChoirApp
{
    private void OfficerManagement()
    {
        if (!Director) return;
        var seats = Primary.Concat(Sections).ToArray();
        var headings = new Dictionary<int, string>
        {
            [0] = "Officers",
            [Primary.Length] = "Section Leaders",
            [seats.Length] = "Actions"
        };
        while (true)
        {
            var labels = seats.Select(seat =>
                $"{SeatLabel(seat)}: {SeatHolder(seat)?.FullName ?? "Vacant"}").ToList();
            labels.Add("More Management Options");
            labels.Add("Back");
            int choice = Menu("Officer Management", labels.ToArray(), headings: headings);
            if (choice < 0 || choice == seats.Length + 1) return;
            if (choice == seats.Length)
            {
                OtherOfficerOptions();
                continue;
            }

            string seat = seats[choice];
            var holder = SeatHolder(seat);
            if (holder is null) AssignVacancies(Sections.Contains(seat), seat);
            else if (Sections.Contains(seat))
                AssignPosition("Section Leader", Members.Where(m => m.Section == seat && m.Id != holder.Id));
            else UpdateOfficer(holder, seat);
        }
    }

    private static string SeatLabel(string seat) => seat == "Property Custodian" ? "Property Custodian 1" : seat;

    private Account? SeatHolder(string seat) => Sections.Contains(seat)
        ? PositionHolder("Section Leader", seat)
        : PositionHolder(seat, "");

    private void AssignVacancies(bool sectionLeaders, string? seat = null)
    {
        var seats = sectionLeaders ? Sections : Primary;
        while (true)
        {
            var vacant = seats.Where(s => SeatHolder(s) is null).ToArray();
            if (vacant.Length == 0)
            {
                Message("All seats in this group are filled.", ConsoleColor.Yellow);
                return;
            }
            if (seat is null)
            {
                int choice = Menu(sectionLeaders ? "Vacant Section Leader Seats" : "Vacant Officer Seats",
                    vacant.Select(SeatLabel).Append("Back").ToArray());
                if (choice < 0 || choice == vacant.Length) return;
                seat = vacant[choice];
            }
            var eligible = sectionLeaders ? Members.Where(m => m.Section == seat) : Members;
            if (!AssignPosition(sectionLeaders ? "Section Leader" : seat, eligible)) return;
            seat = null;
            if (seats.All(s => SeatHolder(s) != null)) return;
            if (Menu("Do you want to assign more?", ["Yes", "No"]) != 0) return;
        }
    }

    private void UpdateOfficer(Account officer, string oldPosition)
    {
        int action = Menu(oldPosition, ["Transfer This Position", "Move Officer to Another Position", "Back"]);
        if (action == 0) AssignPosition(oldPosition, Members.Where(m => m.Id != officer.Id));
        if (action != 1) return;

        string? next = Choose("New Position", Primary.Where(p => !officer.Roles.Contains(p) && EligibleForPosition(officer, p)));
        if (next is null || !Confirm($"Move {officer.FullName} from {oldPosition} to {next}? This replaces any current {next}."))
            return;
        officer.Roles.Remove(oldPosition);
        SetPosition(next, officer);
        Save();
        Message("Officer positions updated.");
    }

    private void OtherOfficerOptions()
    {
        int option = Menu("More Management Options", ["Assign Officer Roles", "Assign Section Leaders",
            "Set Student Assistant Duties", "View Financial Report", "Back"]);
        if (option == 0) AssignVacancies(false);
        if (option == 1) AssignVacancies(true);
        if (option == 2)
        {
            var assistant = Pick("Student Assistants", Members.Where(a => a.Roles.Contains("Student Assistant")), a => a.FullName);
            if (assistant is null) return;
            assistant.AssistantTask = Read("Assigned duties (leave blank to clear)", optional: true);
            Save();
            Message("Duties updated.");
        }
        if (option == 3) TreasuryReport();
    }

    // The original custodian role remains seat one in existing data.
    private static bool EligibleForPosition(Account member, string position) => position switch
    {
        "Property Custodian" => !member.Roles.Contains("Property Custodian 2"),
        "Property Custodian 2" => !member.Roles.Contains("Property Custodian"),
        _ => true
    };

    private bool AssignPosition(string position, IEnumerable<Account> eligible)
    {
        var member = Pick($"Assign {position}", eligible.Where(a => EligibleForPosition(a, position) && !a.Roles.Contains("Volunteer")), a => $"{a.FullName} (@{a.Username})");
        if (member is null) return false;
        var previous = PositionHolder(position, member.Section);
        string details = previous is null || previous.Id == member.Id ? "" : $" This replaces {previous.FullName}.";
        if (!Confirm($"Assign {member.FullName} as {position}?{details}")) return false;
        SetPosition(position, member);
        Save();
        Message("Assignment saved.");
        return true;
    }

    private Account? PositionHolder(string position, string section) =>
        Members.FirstOrDefault(a => a.Roles.Contains(position) && (position != "Section Leader" || a.Section == section));

    private void SetPosition(string position, Account member)
    {
        foreach (var a in Members)
        {
            if (position != "Section Leader" || a.Section == member.Section) a.Roles.Remove(position);
        }
        member.Roles.Add(position);
    }

    private void CreativeManagement()
    {
        if (!Director && !Has("President")) return;
        string? position = Choose("Creative/Media Team Assignments", Creative);
        if (position is not null) AssignPosition(position, Members);
    }

    private void OfficerMode()
    {
        var modes = new List<(string Label, Action Run)>();
        if (Has("President")) modes.Add(("President Mode", PresidentMode));
        if (Has("Secretary")) modes.Add(("Secretary Mode", SecretaryMode));
        if (Has("Treasurer")) modes.Add(("Treasurer Mode", Treasury));
        if (Has("Student Assistant")) modes.Add(("Student Assistant Mode", AssistantMode));
        if (Has("Property Custodian") || Has("Property Custodian 2")) modes.Add(("Property Custodian Mode", Inventory));
        if (Creative.Any(Has)) modes.Add(("Creative/Media Team Mode", MediaMode));
        while (true)
        {
            int choice = Menu("Officer Mode", modes.Select(m => m.Label).Append("Back").ToArray());
            if (choice < 0 || choice == modes.Count) return;
            modes[choice].Run();
        }
    }

    private void PresidentMode()
    {
        if (!Has("President")) return;
        while (true)
        {
            int option = Menu("President Mode", ["Add Songs", "Edit Performance Schedule", "View Member Progress", "Back"]);
            if (option < 0 || option == 3) return;
            try
            {
                if (option == 0) AddSong();
                if (option == 1) Calendar(manage: true, performancesOnly: true);
                if (option == 2) MemberProgress();
            }
            catch (CancelInput) { }
        }
    }

    private void SecretaryMode()
    {
        if (!Has("Secretary")) return;
        while (true)
        {
            int option = Menu("Secretary Mode", ["Record Attendance (Present / Late / Absent)", "View Attendance by Section",
                "Review Absence Reasons", "View Section Headcounts", "View Choir Calendar", "Attendance Charts", "Back"]);
            if (option < 0 || option == 6) return;
            try
            {
                if (option == 0) RecordAttendance();
                if (option == 1) AttendanceBySection(Sections);
                if (option == 2) ReviewAbsenceRequests();
                if (option == 3) Headcounts();
                if (option == 4) Calendar();
                if (option == 5) AttendanceCharts();
            }
            catch (CancelInput) { }
        }
    }

    private void Headcounts()
    {
        while (true)
        {
            int option = Menu("Section Headcounts", ["Choir Roster Headcount", "Headcount per Rehearsal", "Back"]);
            if (option < 0 || option == 2) return;
            if (option == 0) RosterHeadcount();
            else RehearsalHeadcounts();
        }
    }

    // Registered singers per section (volunteers are not counted here).
    private void RosterHeadcount()
    {
        Header("Choir Roster Headcount");
        var rows = Sections.Select(name => new[] { name, Singers.Count(m => m.Section == name).ToString() }).ToList();
        rows.Add(["Total", Singers.Count().ToString()]);
        Table(["Section", "Members"], rows, r => r[0] == "Total" ? ConsoleColor.Yellow : ConsoleColor.White, rightAlign: [1]);
        Line();
        PrintRosterChart();
        Pause();
    }

    // Pick a rehearsal date, then see who is Present, Late, Absent or Pending that day.
    private void RehearsalHeadcounts()
    {
        while (true)
        {
            var rehearsal = Pick("Select a Rehearsal Date", OrderedEvents.Where(e => e.Kind == "Rehearsal" && !e.NotHeld),
                e => EventLabel(e) + (e.WithVolunteers ? " | with volunteers" : ""));
            if (rehearsal is null) return;
            ShowRehearsalHeadcount(rehearsal);
        }
    }

    // "Pending" means attendance has not been recorded yet for that person.
    private string RehearsalStatus(Activity rehearsal, Account m) =>
        data.Attendance.Find(a => a.EventId == rehearsal.Id && a.MemberId == m.Id)?.Status ?? "Pending";

    private static ConsoleColor HeadcountColor(string status) => status switch
    {
        "Present" => ConsoleColor.Green,
        "Late" => ConsoleColor.Yellow,
        "Absent" => ConsoleColor.Red,
        _ => ConsoleColor.Gray   // Pending
    };

    private static string HeadcountSummary(List<string> statuses) =>
        $"Present {statuses.Count(x => x == "Present")} | Late {statuses.Count(x => x == "Late")} | " +
        $"Absent {statuses.Count(x => x == "Absent")} | Pending {statuses.Count(x => x == "Pending")}";

    // sections: which sections to show (all by default). includeVolunteers: false hides volunteers.
    private void ShowRehearsalHeadcount(Activity rehearsal, IReadOnlyCollection<string>? sections = null,
        bool includeVolunteers = true)
    {
        var shown = sections ?? Sections;
        bool showVolunteers = includeVolunteers && rehearsal.WithVolunteers;
        Header("Rehearsal Headcount");
        Line(EventLabel(rehearsal) + (rehearsal.WithVolunteers ? " | with volunteers" : " | members only"), ConsoleColor.Cyan);
        Line();

        var singerStatuses = Singers.Where(m => shown.Contains(m.Section)).Select(m => RehearsalStatus(rehearsal, m)).ToList();
        Line("  Singers    : " + HeadcountSummary(singerStatuses), ConsoleColor.White);
        int attended = singerStatuses.Count(x => x == "Present" || x == "Late");
        List<Account> volunteers = [];
        if (showVolunteers)
        {
            volunteers = Members.Where(m => m.Roles.Contains("Volunteer")).OrderBy(m => m.Section).ThenBy(m => m.FullName).ToList();
            var volunteerStatuses = volunteers.Select(m => RehearsalStatus(rehearsal, m)).ToList();
            Line("  Volunteers : " + HeadcountSummary(volunteerStatuses), ConsoleColor.White);
            int volunteersAttended = volunteerStatuses.Count(x => x == "Present" || x == "Late");
            Line($"  Attended (Present + Late): {attended} singers + {volunteersAttended} volunteers = {attended + volunteersAttended}",
                ConsoleColor.Yellow);
        }
        else
            Line($"  Attended (Present + Late): {attended}", ConsoleColor.Yellow);

        foreach (string section in shown)
        {
            var roster = Singers.Where(m => m.Section == section).OrderBy(m => m.FullName).ToList();
            var statuses = roster.Select(m => RehearsalStatus(rehearsal, m)).ToList();
            Section($"{section} ({statuses.Count(x => x == "Present" || x == "Late")} of {roster.Count} here)");
            if (roster.Count == 0) Line("  No members.", ConsoleColor.Gray);
            else Table(["Member", "Status"], roster.Select((m, i) => new[] { m.FullName, statuses[i] }).ToList(),
                r => HeadcountColor(r[1]));
        }

        if (showVolunteers)
        {
            Section("Volunteers");
            if (volunteers.Count == 0) Line("  No volunteers.", ConsoleColor.Gray);
            else Table(["Volunteer", "Section", "Status"],
                volunteers.Select(m => new[] { m.FullName, m.Section, RehearsalStatus(rehearsal, m) }).ToList(),
                r => HeadcountColor(r[2]));
        }
        Line();
        Line("  Green = Present   Yellow = Late   Red = Absent   Gray = Pending (not recorded yet)", ConsoleColor.DarkGray);
        Line();
        Pause();
    }

    // ---------- Treasurer ----------

    private void Treasury()
    {
        if (!Has("Treasurer") && !Director) return;
        while (true)
        {
            int option = Menu("Treasurer Mode", ["View Ledger (Money In and Out)", "Record Income (Money In)",
                "Record Expense (Money Out)", "Back"], TreasurySummary);
            if (option < 0 || option == 3) return;
            try
            {
                if (option == 0) TreasuryReport();
                else AddTreasuryEntry(option == 1 ? "Income" : "Expense");
            }
            catch (CancelInput) { }
        }
    }

    private void TreasurySummary()
    {
        decimal income = data.Treasury.Where(x => x.Kind == "Income").Sum(x => x.Amount);
        decimal expense = data.Treasury.Where(x => x.Kind != "Income").Sum(x => x.Amount);
        decimal balance = income - expense;
        Line($"  Money In   : PHP {income:N2}", ConsoleColor.Green);
        Line($"  Money Out  : PHP {expense:N2}", ConsoleColor.Red);
        Line($"  Balance    : PHP {balance:N2}", balance >= 0 ? ConsoleColor.Cyan : ConsoleColor.Red);
        Line();
    }

    private void AddTreasuryEntry(string kind)
    {
        Header(kind == "Income" ? "Record Income (Money In)" : "Record Expense (Money Out)");
        DateOnly date = Date("Entry date");
        decimal amount;
        while (!decimal.TryParse(Read("Amount in PHP"), System.Globalization.NumberStyles.AllowDecimalPoint,
                   System.Globalization.CultureInfo.InvariantCulture, out amount) ||
               amount <= 0 || amount > 1_000_000_000m || decimal.Round(amount, 2) != amount)
            Line("Enter a positive amount up to 1000000000 with at most two decimal places.", ConsoleColor.Red);
        data.Treasury.Add(new TreasuryEntry(date, kind, amount, Read("Description"), Current.Id));
        Save();
        Message("Financial entry saved.");
    }

    private void TreasuryReport()
    {
        Header("Financial Ledger (PHP)");
        if (data.Treasury.Count == 0) Line("  No entries yet.", ConsoleColor.Yellow);
        else
        {
            decimal balance = 0;
            var rows = new List<string[]>();
            foreach (var entry in data.Treasury.OrderBy(x => x.Date))
            {
                bool income = entry.Kind == "Income";
                balance += income ? entry.Amount : -entry.Amount;
                rows.Add([entry.Date.ToString("yyyy-MM-dd"), entry.Description,
                    income ? entry.Amount.ToString("N2") : "", income ? "" : entry.Amount.ToString("N2"),
                    balance.ToString("N2"), Name(entry.AuthorId)]);
            }
            Table(["Date", "Description", "Money In", "Money Out", "Balance", "Recorded By"], rows,
                r => r[2].Length > 0 ? ConsoleColor.Green : ConsoleColor.Red, rightAlign: [2, 3, 4]);
        }
        Line();
        PrintTreasuryChart();
        TreasurySummary();
        Pause();
    }

    private void AssistantMode()
    {
        if (!Has("Student Assistant")) return;
        Header("Director-Assigned Duties");
        Message(string.IsNullOrWhiteSpace(Current.AssistantTask) ? "No duties assigned." : Current.AssistantTask, ConsoleColor.Gray);
    }

    private void MediaMode()
    {
        if (!Creative.Any(Has)) return;
        int option = Menu("Creative/Media Team Mode", ["View Choir Calendar", "Back"],
            () => Line(string.Join(", ", Current.Roles.Where(Creative.Contains))));
        if (option == 0) Calendar();
    }

    private void LeaderMode()
    {
        if (!Has("Section Leader")) return;
        while (true)
        {
            int option = Menu($"{Current.Section} Section Leader Mode",
                ["View Section Members", "View Section Attendance", "Assess Members After Rehearsal", "Assigned Songs", "Choir Calendar", "Section Attendance Charts", "Back"]);
            if (option < 0 || option == 6) return;
            var ownSection = Singers.Where(a => a.Section == Current.Section).OrderBy(a => a.FullName);
            if (option == 0)
            {
                Header(Current.Section + " Members");
                Section(Current.Section);
                foreach (var member in ownSection) Bullet(member.FullName);
                Line();
                Pause();
            }
            if (option == 1) AttendanceBySection([Current.Section]);
            if (option == 2) AssessAfterRehearsal();
            if (option == 3) Practice();
            if (option == 4) Calendar();
            if (option == 5) AttendanceCharts([Current.Section]);
        }
    }

    private bool Assessed(Activity rehearsal, Account member) => data.Assessments.Any(a => a.MemberId == member.Id &&
        a.AuthorId == Current.Id && a.Kind == "Section Leader Assessment" && a.EventId == rehearsal.Id);

    // The section leader gives each member feedback for a rehearsal that already took place.
    private void AssessAfterRehearsal()
    {
        if (!Has("Section Leader")) return;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var held = OrderedEvents.Where(e => e.Kind == "Rehearsal" && !e.NotHeld && e.Date <= today)
            .OrderByDescending(e => e.Date).ToList();
        if (held.Count == 0)
        {
            Message("No rehearsal has taken place yet.", ConsoleColor.Yellow);
            return;
        }
        var rehearsal = Pick("Select Rehearsal", held, e => EventLabel(e) + (e.Date == today ? "  (Today)" : ""));
        if (rehearsal is null) return;
        while (true)
        {
            var roster = Singers.Where(a => a.Section == Current.Section && a.Id != Current.Id)
                .OrderBy(a => a.FullName).ToList();
            var member = Pick($"{rehearsal.Title} — Assess Member", roster,
                a => $"{a.FullName}   [{(Assessed(rehearsal, a) ? "Done" : "Not yet")}]",
                a => Assessed(rehearsal, a) ? ConsoleColor.Green : ConsoleColor.Yellow);
            if (member is null) return;
            AddAssessment(member, "Section Leader Assessment", rehearsal);
        }
    }
}