namespace ChoirManagementSystem;

internal class ChoirData
{
    public int FormatVersion { get; set; }
    public ChoirProfile Choir { get; set; } = new();
    public List<Account> Accounts { get; set; } = [];
    public List<Song> Songs { get; set; } = [];
    public List<Activity> Events { get; set; } = [];
    public List<Attendance> Attendance { get; set; } = [];
    public List<Absence> Absences { get; set; } = [];
    public List<Assessment> Assessments { get; set; } = [];
    public List<SongAssessment> SongAssessments { get; set; } = [];
    public List<Asset> Properties { get; set; } = [];
    public List<Loan> Loans { get; set; } = [];
    public List<SongShare> Shares { get; set; } = [];
    public List<TreasuryEntry> Treasury { get; set; } = [];
}
internal class ChoirProfile
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Organization { get; set; } = "";
    public string Description { get; set; } = "";
    public string Facebook { get; set; } = "";
    public string Instagram { get; set; } = "";
    public string OtherLinks { get; set; } = "";
}
internal class Account
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string FullName { get; set; } = "";
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Section { get; init; } = "";
    public bool IsDirector { get; init; }
    public string Status { get; set; } = "Pending";
    public DateTimeOffset RequestedAt { get; init; } = DateTimeOffset.Now;
    public List<string> Roles { get; set; } = [];
    public string AssistantTask { get; set; } = "";
}
internal class Song
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Pdf { get; set; } = "";
    public string Mp3 { get; set; } = "";
    public bool Priority { get; set; }
}
internal record SongShare(Guid SongId, Guid MemberId, DateTimeOffset SharedAt);
internal class Activity
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Kind { get; init; } = "";
    public string Title { get; init; } = "";
    public DateOnly Date { get; init; }
    public TimeOnly Start { get; init; }
    public TimeOnly End { get; init; }
    public string Venue { get; init; } = "";
    public string Description { get; init; } = "";
    public bool NotHeld { get; set; }
    // True when volunteers are also expected (their attendance is recorded separately).
    public bool WithVolunteers { get; init; }
}
internal record Attendance(Guid EventId, Guid MemberId, string Status, Guid RecordedBy);
internal record Absence(Guid EventId, Guid MemberId, string Reason, DateTimeOffset SubmittedAt);
internal record Assessment(Guid MemberId, Guid AuthorId, string Kind, string Content, DateTimeOffset Date)
{
    // Set for a section leader's assessment: the rehearsal it was given for.
    public Guid? EventId { get; init; }
}
// A member's own rating of one song (1-5 per criterion). One per member per song, editable.
internal class SongAssessment
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid SongId { get; init; }
    public Guid MemberId { get; init; }
    public Dictionary<string, int> Ratings { get; set; } = [];
    public string Notes { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.Now;
}
internal class Asset
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}
internal class Loan
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid PropertyId { get; init; }
    public Guid MemberId { get; init; }
    public int Quantity { get; init; }
    public DateOnly Due { get; init; }
    public string Purpose { get; init; } = "";
    public string Status { get; set; } = "Pending";
    public DateTimeOffset RequestedAt { get; init; } = DateTimeOffset.Now;
    public DateOnly? BorrowedAt { get; set; }
    public DateOnly? ReturnedAt { get; set; }
}
internal record TreasuryEntry(DateOnly Date, string Kind, decimal Amount, string Description, Guid AuthorId);
