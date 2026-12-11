using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ChoirManagementSystem;

internal sealed class Storage : IDisposable
{
    private readonly string path;
    private readonly FileStream sessionLock;
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public Storage(string directory)
    {
        Directory.CreateDirectory(directory);
        path = Path.Combine(directory, "choir.json");
        // One running instance prevents two sessions from overwriting each other's work.
        sessionLock = new FileStream(Path.Combine(directory, "session.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    public ChoirData Load()
    {
        if (!File.Exists(path))
        {
            var fresh = new ChoirData { FormatVersion = 1 };
            Save(fresh);
            return fresh;
        }
        var data = JsonSerializer.Deserialize<ChoirData>(File.ReadAllText(path), Options);
        if (data is null || data.FormatVersion != 1 || data.Choir is null || data.Accounts is null || data.Songs is null ||
            data.Events is null || data.Attendance is null || data.Absences is null ||
            data.Assessments is null || data.SongAssessments is null || data.Properties is null ||
            data.Loans is null || data.Shares is null || data.Treasury is null ||
            data.Accounts.Any(a => a is null || a.Roles is null || a.Username is null || a.PasswordHash is null) ||
            data.Accounts.Count(a => a.IsDirector) > 1 ||
            data.Accounts.Select(a => a.Id).Distinct().Count() != data.Accounts.Count ||
            data.Accounts.Select(a => a.Username).Distinct(StringComparer.OrdinalIgnoreCase).Count() != data.Accounts.Count ||
            data.Songs.Any(s => s is null) || data.Events.Any(e => e is null) ||
            data.Attendance.Any(a => a is null) || data.Absences.Any(a => a is null) ||
            data.Assessments.Any(a => a is null) || data.SongAssessments.Any(a => a is null || a.Ratings is null) ||
            data.Properties.Any(p => p is null) || data.Loans.Any(l => l is null) ||
            data.Shares.Any(s => s is null) || data.Treasury.Any(t => t is null))
            throw new JsonException("Invalid choir data structure.");
        return data;
    }

    public void Save(ChoirData data)
    {
        string temp = path + ".tmp";
        using (var file = File.Create(temp))
        {
            JsonSerializer.Serialize(file, data, Options);
            file.Flush(flushToDisk: true);
        }
        File.Move(temp, path, overwrite: true);
    }

    public void Dispose() => sessionLock.Dispose();
}

internal static class Passwords
{
    private const int Iterations = 600_000;
    public static bool ValidUsername(string value) =>
        Regex.IsMatch(value, @"\A[a-zA-Z0-9_]{3,24}\z");

    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(key);
    }

    public static bool Verify(string password, string? stored)
    {
        if (string.IsNullOrEmpty(stored)) return false;
        var parts = stored.Split('.');
        if (parts.Length != 2) return false;
        try
        {
            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expected = Convert.FromBase64String(parts[1]);
            if (salt.Length != 16 || expected.Length != 32) return false;
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
