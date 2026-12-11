using System.Diagnostics;
using static ChoirManagementSystem.Screen;

namespace ChoirManagementSystem;

internal partial class ChoirApp
{
    private void About()
    {
        if (!Director) return;
        while (true)
        {
            int option = Menu("About Our Choir", ["View Choir Information", "Edit Choir Information", "Back"]);
            if (option < 0 || option == 2) return;
            var choir = data.Choir;
            if (option == 0)
            {
                ShowChoirInfo(choir);
                continue;
            }
            string name = Read("Choir name");
            string description = Read("Description");
            string facebook = Read("Facebook link", optional: true);
            string instagram = Read("Instagram link", optional: true);
            string other = Read("Other links (separate with spaces)", optional: true);
            choir.Name = name;
            choir.Description = description;
            choir.Facebook = facebook;
            choir.Instagram = instagram;
            choir.OtherLinks = other;
            Save();
            Message("Choir information updated.");
        }
    }

    // Shows the choir profile. Each link is also a menu choice that opens it in the browser.
    private static void ShowChoirInfo(ChoirProfile choir)
    {
        var links = new List<(string Label, string Url)>();
        AddLink(links, "Facebook", choir.Facebook);
        AddLink(links, "Instagram", choir.Instagram);
        foreach (string part in choir.OtherLinks.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries))
            AddLink(links, null, part);

        while (true)
        {
            string[] choices = links.Select(l => "Open " + l.Label).Append("Back").ToArray();
            int option = Menu("Choir Information", choices, () => PrintChoirInfo(choir, links));
            if (option < 0 || option == links.Count) return;
            OpenLink(links[option].Url);
        }
    }

    private static void PrintChoirInfo(ChoirProfile choir, List<(string Label, string Url)> links)
    {
        Line();
        Line("  " + choir.Name.ToUpperInvariant(), ConsoleColor.Yellow);
        Line($"  {choir.Type} {Note} {choir.Organization}", ConsoleColor.Cyan);
        Section("About");
        Paragraph(choir.Description);
        Section("Links");
        if (links.Count == 0) Line("  No links added yet.", ConsoleColor.Yellow);
        foreach (var link in links)
        {
            Write($"  {Note} {link.Label,-18}", ConsoleColor.Yellow);
            Line(link.Url, ConsoleColor.Cyan);
        }
        Line();
    }

    // Adds a web link to the list. A missing label becomes the site name, e.g. "simplebooklet.com".
    private static void AddLink(List<(string Label, string Url)> links, string? label, string text)
    {
        text = text.Trim();
        if (text.Length == 0) return;
        if (!text.Contains("://")) text = "https://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) return;
        links.Add((label ?? uri.Host.Replace("www.", ""), text));
    }

    private static void OpenLink(string url)
    {
        if (Console.IsInputRedirected) return; // do not launch a browser during scripted tests
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception)
        {
            Message("Could not open the link. You can copy it from the screen instead.", ConsoleColor.Red);
        }
    }

    // Lists each voice section with its members underneath, one music note per name.
    private static void PrintRoster(IEnumerable<Account> accounts)
    {
        var list = accounts.ToList();
        foreach (string group in Sections)
        {
            Section(group);
            var roster = list.Where(a => a.Section == group).OrderBy(a => a.FullName).ToList();
            if (roster.Count == 0) Line("  No members yet.", ConsoleColor.Yellow);
            foreach (var member in roster) Bullet(member.FullName);
        }
        Line();
    }

    private void ChoirMembers()
    {
        if (!Director) return;
        while (true)
        {
            int selected = Menu("Choir Members", Sections.Append("Back").ToArray(), () => PrintRoster(Singers));
            if (selected < 0 || selected == Sections.Length) return;
            string section = Sections[selected];
            var member = Pick(section + " Members", Singers.Where(a => a.Section == section).OrderBy(a => a.FullName), a => a.FullName);
            if (member is null) continue;
            int option = Menu("Member Details", ["View Member's Progress", "Feedback Member", "Back"],
                () => Line($"{member.FullName} (@{member.Username}) | {member.Section}", ConsoleColor.Yellow));
            if (option == 0) ViewProgress(member);
            if (option == 1) AddAssessment(member, "Director Feedback");
        }
    }

    // Attendance and assessments of one member (used by the Director and the President).
    private void ViewProgress(Account member)
    {
        Header(member.FullName + " — Progress");
        Line($"{member.Section} | @{member.Username}", ConsoleColor.Gray);
        Section("Attendance");
        PrintAttendance(member);
        PrintAttendanceChart(member, "This member");
        Section("Song Self-Assessments");
        PrintSongAssessments(member);
        Section("Leader's Assessment and Feedback");
        PrintAssessments(data.Assessments.Where(a => a.MemberId == member.Id));
        Line();
        Pause();
    }

    private void MemberProgress()
    {
        if (!Director && !Has("President")) return;
        while (true)
        {
            string? section = Choose("Member Progress — Select Section", Sections);
            if (section is null) return;
            var member = Pick(section + " Members", Singers.Where(a => a.Section == section).OrderBy(a => a.FullName), a => a.FullName);
            if (member is not null) ViewProgress(member);
        }
    }

    private void Volunteers()
    {
        if (!Director) return;
        while (true)
        {
            int option = Menu("Choir Volunteers", ["View Volunteers", "Back"]);
            if (option < 0 || option == 1) return;
            if (option == 0)
            {
                Header("Choir Volunteers");
                foreach (string section in Sections)
                {
                    Section(section + " Volunteers");
                    var volunteers = Members.Where(a => a.Section == section && a.Roles.Contains("Volunteer")).ToList();
                    if (volunteers.Count == 0)
                    {
                        Line("  No volunteers yet.", ConsoleColor.Yellow);
                        continue;
                    }
                    foreach (var volunteer in volunteers)
                    {
                        var shares = data.Shares.Where(s => s.MemberId == volunteer.Id)
                            .Select(s => data.Songs.Find(song => song.Id == s.SongId)?.Title ?? "Unknown song");
                        var mass = data.Events.Where(e => e.WithVolunteers && !e.NotHeld)
                            .Select(e => (Event: e, Record: data.Attendance.Find(a => a.EventId == e.Id && a.MemberId == volunteer.Id)))
                            .Where(entry => entry.Record is not null)
                            .Select(entry => $"{entry.Event.Date:MMM d} {entry.Event.Title} ({entry.Record!.Status})");
                        Bullet($"{volunteer.FullName} | Songs Shared: {string.Join(", ", shares.DefaultIfEmpty("None"))}");
                        Line($"      Attendance: {string.Join(", ", mass.DefaultIfEmpty("None"))}", ConsoleColor.Gray);
                    }
                }
                Line();
                Pause();
            }
        }
    }

    // Volunteers can only view the songs shared with them, with their MP3 and PDF.
    private void VolunteerAccess()
    {
        if (!Has("Volunteer")) return;
        while (true)
        {
            var shared = (from share in data.Shares
                          where share.MemberId == Current.Id
                          join song in data.Songs on share.SongId equals song.Id
                          orderby share.SharedAt descending
                          select new { Song = song, share.SharedAt }).ToList();
            if (shared.Count == 0)
            {
                Message("No songs have been shared with you yet.", ConsoleColor.Yellow);
                return;
            }
            var entry = Pick("Songs Shared With Me", shared, s =>
                $"{s.Song.Title}   PDF {Check(MediaExists(s.Song.Pdf, ".pdf"))}  MP3 {Check(MediaExists(s.Song.Mp3, ".mp3"))}   shared {s.SharedAt:MMM d, yyyy}");
            if (entry is null) return;
            PlaySong(entry.Song);
        }
    }
}