using System.Text.Json;
using static ChoirManagementSystem.Screen;

namespace ChoirManagementSystem;

internal partial class ChoirApp(Storage storage, ChoirData data)
{
    private static readonly string[] Sections = ["Soprano", "Alto", "Tenor", "Bass"];
    private static readonly string[] Primary = ["President", "Secretary", "Treasurer", "Student Assistant", "Property Custodian", "Property Custodian 2"];
    private static readonly string[] Creative = ["Social Media Manager", "Graphic Designer", "Content Writer", "Proofreader"];
    private Account? signedIn;

    private Account Current => signedIn ?? throw new InvalidOperationException("Login required.");
    private bool Director => Current.IsDirector;
    private bool Has(string role) => !Director && Current.Status == "Approved" && Current.Roles.Contains(role);
    private IEnumerable<Account> Members => data.Accounts.Where(a => !a.IsDirector && a.Status == "Approved");
    // Approved choir members who are not volunteers (volunteers only see shared songs).
    private IEnumerable<Account> Singers => Members.Where(a => !a.Roles.Contains("Volunteer"));
    private string Name(Guid id) => data.Accounts.Find(a => a.Id == id)?.FullName ?? "Unknown member";
    private void Save() => storage.Save(data);

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length > 1 || (args.Length == 1 && args[0] != "--demo"))
            {
                Line("Usage: dotnet run [-- --demo]", ConsoleColor.Yellow);
                return 2;
            }
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            bool demo = args.Length == 1;
            string directory = Path.Combine(Environment.CurrentDirectory, demo ? "DemoData" : "Data");
            using var store = new Storage(directory);
            var app = new ChoirApp(store, store.Load());
            if (demo) app.InitializeDemo();
            app.Start();
            return 0;
        }
        catch (EndInput)
        {
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Line("The application could not read or save its data. Check permissions, close any other instance, and inspect the JSON file if it is invalid.", ConsoleColor.Red);
            Line(ex.Message, ConsoleColor.Red);
            return 1;
        }
    }

    private void Start()
    {
        while (true)
        {
            int selection = Menu("Choir Management System", ["Sign Up", "Log In", "Exit"], escape: false);
            if (selection == 2) return;
            try
            {
                if (selection == 0) SignUp();
                else LogIn();
            }
            catch (CancelInput) { }
        }
    }

    private void SignUp()
    {
        int option = Menu("Sign Up", ["Sign Up as Choir Director", "Sign Up as Member", "Sign Up as Volunteer", "Back"]);
        if (option < 0 || option == 3) return;
        bool director = option == 0;
        bool volunteer = option == 2;
        if (director && data.Accounts.Any(a => a.IsDirector))
        {
            Message("A Choir Director already exists.", ConsoleColor.Red);
            return;
        }
        Header(director ? "Choir Director Registration" : volunteer ? "Volunteer Registration" : "Member Registration");
        string fullName = Read("Full name");
        string username = NewUsername();
        string password = NewPassword();
        string section = "";
        if (director)
        {
            string choirName = Read("Choir name");
            string? type = Choose("Choir Type", ["Church", "School", "Organization", "Others"]);
            if (type is null) return;
            string organization = Read("Church, school, or organization name");
            data.Choir.Name = choirName;
            data.Choir.Type = type;
            data.Choir.Organization = organization;
        }
        else
        {
            string? chosen = Choose("Voice Section", Sections);
            if (chosen is null) return;
            section = chosen;
        }
        var account = new Account
        {
            FullName = fullName, Username = username, PasswordHash = Passwords.Hash(password),
            IsDirector = director, Status = director ? "Approved" : "Pending", Section = section, Roles = volunteer ? ["Volunteer"] : []
        };
        data.Accounts.Add(account);
        Save();
        if (director)
        {
            Message("Director account and choir created.");
            Dashboard(account);
        }
        else if (volunteer) Message("Your volunteer registration is waiting for approval.", ConsoleColor.Yellow);
        else Message("Your membership request is waiting for approval.", ConsoleColor.Yellow);
    }

    private string NewUsername(Guid? existingId = null)
    {
        while (true)
        {
            string username = Read("Username");
            if (!Passwords.ValidUsername(username))
                Line("Use 3–24 letters, digits, or underscores.", ConsoleColor.Red);
            else if (data.Accounts.Any(a => a.Id != existingId && a.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
                Line("That username is already in use.", ConsoleColor.Red);
            else return username;
        }
    }

    private static string NewPassword()
    {
        while (true)
        {
            string password = Read("New password", secret: true);
            if (password.Length < 12 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            {
                Line("Use at least 12 characters with a letter and a digit.", ConsoleColor.Red);
                continue;
            }
            if (Read("Confirm password", secret: true) == password) return password;
            Line("The passwords do not match.", ConsoleColor.Red);
        }
    }

    private void LogIn()
    {
        Header("Log In");
        string username = Read("Username");
        string password = Read("Password", secret: true);
        var account = data.Accounts.Find(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (account is null || !Passwords.Verify(password, account.PasswordHash))
        {
            Message("Incorrect username or password.", ConsoleColor.Red);
            return;
        }
        if (account.Status != "Approved")
        {
            Message($"Membership status: {account.Status}.", StatusColor(account.Status));
            return;
        }
        Dashboard(account);
    }

    private void Welcome()
    {
        string role = Director ? "Choir Director" : Has("Volunteer") ? "Volunteer" : Current.Section;
        Line($"  Welcome, {Current.FullName}  ·  {role}", ConsoleColor.Yellow);
        OverdueNotices();
        Line();
    }

    private void Dashboard(Account account)
    {
        signedIn = account;
        try
        {
            while (true)
            {
                var menu = new List<(string Label, Action Run)>();
                string title;
                if (Director)
                {
                    title = "Director Dashboard";
                    int pending = data.Accounts.Count(a => a.Status == "Pending");
                    menu.AddRange([
                        ("About Our Choir", About), ($"Member Requests ({pending} pending)", MemberRequests),
                        ("Choir Members", ChoirMembers), ("Officer Management", OfficerManagement),
                        ("Repertoire and Music Library", Repertoire), ("Evaluations and Assessments", Evaluations),
                        ("Choir Calendar", Calendar), ("Monitor Attendance", AttendanceManagement), ("Attendance Charts", AttendanceCharts),
                        ("Property and Borrowing", Inventory), ("Choir Volunteers", Volunteers),
                        ("My Profile", Profile), ("Change Password", ChangePassword)]);
                }
                else if (Has("Volunteer"))
                {
                    // Volunteers can only view the songs shared with them.
                    title = "Volunteer Dashboard";
                    menu.Add(("Songs Shared With Me", VolunteerAccess));
                }
                else
                {
                    title = "Member Dashboard";
                    menu.AddRange([
                        ("My Profile", Profile), ("Change Password", ChangePassword),
                        ("Practice Center", Practice), ("Choir Calendar", Calendar),
                        ("Monitor My Attendance", MyAttendance),
                        ("My Borrowed Properties", MyLoans)]);
                    // A section leader gives feedback to their section; they do not need the
                    // member-facing "My Leader's Assessment" shortcut on their own dashboard.
                    if (!Has("Section Leader"))
                        menu.Add(("My Leader's Assessment", MyAssessments));
                    if (Current.Roles.Any(r => Primary.Contains(r) || Creative.Contains(r)))
                        menu.Add(("Officer Mode", OfficerMode));
                    if (Has("Section Leader")) menu.Add(("Section Leader Mode", LeaderMode));
                }
                int choice = Menu(title, menu.Select(m => m.Label).Append("Log Out").ToArray(),
                    summary: Welcome, escape: false);
                if (choice == menu.Count) return;
                try { menu[choice].Run(); }
                catch (CancelInput) { }
            }
        }
        finally { signedIn = null; }
    }

    private void MemberRequests()
    {
        if (!Director) return;
        while (true)
        {
            var member = Pick("Member Requests", data.Accounts.Where(a => a.Status == "Pending"),
                a => $"{a.FullName} (@{a.Username}) | {(a.Roles.Contains("Volunteer") ? "Volunteer" : "Member")} | {a.Section} | {a.RequestedAt:MMM d, yyyy}",
                _ => ConsoleColor.Yellow);
            if (member is null) return;
            int choice = Menu("Membership Request", ["Accept", "Reject", "Back"],
                () => Line($"{member.FullName} (@{member.Username}) | {(member.Roles.Contains("Volunteer") ? "Volunteer" : "Member")} | {member.Section} | {member.RequestedAt:f} | {member.Status}", ConsoleColor.Yellow));
            if (choice is 0 or 1)
            {
                string status = choice == 0 ? "Approved" : "Rejected";
                if (!Confirm($"Mark {member.FullName}'s membership as {status}?")) continue;
                member.Status = status;
                Save();
                Message($"Membership {status.ToLowerInvariant()}.", StatusColor(status));
            }
        }
    }

    private void Profile()
    {
        Header("My Profile");
        Line($"Full name: {Current.FullName}");
        Line($"Username: {Current.Username}");
        Line($"Membership status: {Current.Status}", StatusColor(Current.Status));
        if (!Director)
        {
            var roles = Current.Roles.ToList();
            if (!roles.Any(r => r == "Section Leader" || Primary.Contains(r) || Creative.Contains(r)))
                roles.Insert(0, "Regular Member");
            Line($"Section: {Current.Section}");
            Line($"Roles: {string.Join(", ", roles)}");
            Pause();
            return;
        }
        if (Menu("My Profile", ["Edit Profile", "Back"], () =>
            Line($"{Current.FullName} (@{Current.Username}) | Choir Director")) != 0) return;
        string fullName = Read("Full name");
        string username = NewUsername(Current.Id);
        Current.FullName = fullName;
        Current.Username = username;
        Save();
        Message("Profile updated.");
    }

    private void ChangePassword()
    {
        Header("Change Password");
        if (!Passwords.Verify(Read("Current password", secret: true), Current.PasswordHash))
        {
            Message("Incorrect current password.", ConsoleColor.Red);
            return;
        }
        Current.PasswordHash = Passwords.Hash(NewPassword());
        Save();
        Message("Password changed. Please remember your new password. Keep it secure.");
    }
}
