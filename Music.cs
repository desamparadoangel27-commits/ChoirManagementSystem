using System.ComponentModel;
using System.Diagnostics;
using static ChoirManagementSystem.Screen;

namespace ChoirManagementSystem;

internal partial class ChoirApp
{
    private static readonly string[] Categories = ["Masses", "Ceremonies", "Others"];

    private void Repertoire()
    {
        if (!Director && !Has("President")) return;
        while (true)
        {
            var songs = Categories.SelectMany(category => data.Songs.Where(s => s.Category == category)
                .OrderBy(s => s.Title)).ToList();

            // One heading above the first song of each category (empty categories are skipped).
            var headings = new Dictionary<int, string>();
            int start = 0;
            foreach (var name in Categories)
            {
                int count = songs.Count(s => s.Category == name);
                if (count == 0) continue;
                headings[start] = name;
                start += count;
            }
            headings[songs.Count] = "Actions";

            int option = Menu("Repertoire and Music Library",
                songs.Select(s => $"{s.Title}" + (s.Priority ? "  ★" : "")).Append("Add Song").Append("Back").ToArray(), () =>
                {
                    if (songs.Count == 0) Line("  No songs yet.", ConsoleColor.Yellow);
                    else Table(["Category", "Title", "PDF", "MP3", "Priority"], songs.Select(s => new[]
                    {
                        s.Category, s.Title, Check(MediaExists(s.Pdf, ".pdf")), Check(MediaExists(s.Mp3, ".mp3")),
                        s.Priority ? "★" : ""
                    }).ToList());
                    Line();
                    Line("Select a song or action below.");
                }, headings: headings);
            if (option < 0 || option == songs.Count + 1) return;
            if (option == songs.Count) AddSong();
            else if (Director) ManageSong(songs[option]);
            else if (Menu(songs[option].Title, ["Edit Song", "Back"]) == 0) EditSong(songs[option]);
        }
    }

    // Used by the Director (library) and the President (President Mode).
    private void AddSong()
    {
        if (!Director && !Has("President")) return;
        var song = ReadSong();
        if (song is null) return;
        data.Songs.Add(song);
        Save();
        Message("Song added.");
    }

    private static string Check(bool available) => available ? "✓" : "✗";

    private static Song? ReadSong()
    {
        string? category = Choose("Song Category", Categories);
        if (category is null) return null;
        return new Song
        {
            Category = category,
            Title = Read("Song title"),
            Pdf = ReadMediaPath(".pdf"),
            Mp3 = ReadMediaPath(".mp3")
        };
    }

    private static string ReadMediaPath(string extension)
    {
        while (true)
        {
            string value = Read(extension[1..].ToUpperInvariant() + " file path", optional: true).Trim('"');
            if (value.Length == 0) return "";
            if (Path.GetExtension(value).Equals(extension, StringComparison.OrdinalIgnoreCase)) return value;
            Line($"Enter a {extension} file path or leave it blank.", ConsoleColor.Red);
        }
    }

    private void ManageSong(Song song)
    {
        while (true)
        {
            bool pdf = MediaExists(song.Pdf, ".pdf");
            bool mp3 = MediaExists(song.Mp3, ".mp3");
            int option = Menu(song.Title,
                [MediaLabel("View PDF", pdf), MediaLabel("View MP3", mp3), "Share Song to Volunteers",
                    song.Priority ? "Remove Priority" : "Assign as Priority Song", "Edit Song", "Delete Song", "Back"],
                colors: [MediaColor(pdf), MediaColor(mp3), ConsoleColor.Gray, ConsoleColor.Gray,
                    ConsoleColor.Gray, ConsoleColor.Gray, ConsoleColor.Gray]);
            if (option < 0 || option == 6) return;
            if (option == 0) OpenMedia(song.Pdf, ".pdf");
            if (option == 1) OpenMedia(song.Mp3, ".mp3");
            if (option == 2)
            {
                var volunteers = Members.Where(a => a.Roles.Contains("Volunteer")).ToList();
                if (volunteers.Count == 0)
                {
                    Message("No volunteers have registered.", ConsoleColor.Yellow);
                    continue;
                }
                if (!Confirm($"Share {song.Title} with all {volunteers.Count} current volunteers?")) continue;
                foreach (var volunteer in volunteers)
                {
                    data.Shares.RemoveAll(s => s.MemberId == volunteer.Id && s.SongId == song.Id);
                    data.Shares.Add(new SongShare(song.Id, volunteer.Id, DateTimeOffset.Now));
                }
                Save();
                Message("Song shared.");
            }
            if (option == 3)
            {
                song.Priority = !song.Priority;
                Save();
                Message(song.Priority ? "Assigned as a priority song." : "Priority assignment removed.");
            }
            if (option == 4)
            {
                EditSong(song);
            }
            if (option == 5 && Confirm($"Delete {song.Title} and its volunteer shares?"))
            {
                data.Shares.RemoveAll(s => s.SongId == song.Id);
                data.SongAssessments.RemoveAll(a => a.SongId == song.Id);
                data.Songs.Remove(song);
                Save();
                Message("Song deleted.");
                return;
            }
        }
    }

    private void EditSong(Song song)
    {
        var updated = ReadSong();
        if (updated is null) return;
        song.Title = updated.Title;
        song.Category = updated.Category;
        song.Pdf = updated.Pdf;
        song.Mp3 = updated.Mp3;
        Save();
        Message("Song updated.");
    }

    private void Practice()
    {
        if (Director) return;
        while (true)
        {
            var song = Pick("Assigned Songs", data.Songs.Where(s => s.Priority).OrderBy(s => s.Title), s => s.Title);
            if (song is null) return;
            PlaySong(song, selfAssessment: true);
        }
    }

    private void PlaySong(Song song, bool selfAssessment = false)
    {
        while (true)
        {
            bool pdf = MediaExists(song.Pdf, ".pdf");
            bool mp3 = MediaExists(song.Mp3, ".mp3");
            var mine = selfAssessment
                ? data.SongAssessments.Find(a => a.SongId == song.Id && a.MemberId == Current.Id) : null;
            var labels = new List<string>
            {
                MediaLabel("Play MP3", mp3), MediaLabel("View Music Sheet (PDF)", pdf), MediaLabel("View Both", pdf && mp3)
            };
            var colors = new List<ConsoleColor> { MediaColor(mp3), MediaColor(pdf), MediaColor(pdf && mp3) };
            if (selfAssessment)
            {
                labels.Add(mine is null ? "Self-Assessment" : "Edit My Self-Assessment");
                colors.Add(ConsoleColor.Cyan);
            }
            labels.Add("Back");
            colors.Add(ConsoleColor.Gray);
            int choice = Menu(song.Title, labels.ToArray(), () =>
            {
                if (mine is null) return;
                Section("My Self-Assessment");
                PrintSongAssessment(song, mine);
                Line();
            }, colors: colors.ToArray());
            if (choice < 0 || choice == labels.Count - 1) return;
            if (choice == 0) OpenMedia(song.Mp3, ".mp3");
            if (choice == 1) OpenMedia(song.Pdf, ".pdf");
            if (choice == 2)
            {
                if (!pdf || !mp3) Message("Both files must be available.", ConsoleColor.Red);
                else
                {
                    OpenMedia(song.Mp3, ".mp3");
                    OpenMedia(song.Pdf, ".pdf");
                }
            }
            if (selfAssessment && choice == 3) SelfAssess(song, mine);
        }
    }

    private static bool MediaExists(string path, string extension) => File.Exists(path) &&
        string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase);
    private static string MediaLabel(string label, bool available) => available ? label : label + " (Unavailable)";
    private static ConsoleColor MediaColor(bool available) => available ? ConsoleColor.Green : ConsoleColor.Red;

    private static void OpenMedia(string path, string extension)
    {
        if (!MediaExists(path, extension))
        {
            Message("File unavailable. Check the stored path.", ConsoleColor.Red);
            return;
        }
        try
        {
            using var process = Process.Start(new ProcessStartInfo(Path.GetFullPath(path)) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException or PlatformNotSupportedException)
        {
            Message("Could not open the file. Check that a default application is installed.", ConsoleColor.Red);
        }
    }
}