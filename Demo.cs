namespace ChoirManagementSystem;

internal partial class ChoirApp
{
    private void InitializeDemo()
    {
        if (data.Accounts.Count > 0) return;

        const string password = "ChoirDemo2026!";
        var director = new Account
        {
            FullName = "Demo Director", Username = "demo_director", IsDirector = true,
            Status = "Approved", PasswordHash = Passwords.Hash(password)
        };
        var leader = new Account
        {
            FullName = "Demo President", Username = "demo_leader", Section = "Soprano",
            Status = "Approved", PasswordHash = Passwords.Hash(password), Roles = ["President", "Section Leader"]
        };
        var member = new Account
        {
            FullName = "Demo Singer", Username = "demo_member", Section = "Soprano",
            Status = "Approved", PasswordHash = Passwords.Hash(password)
        };
        var volunteer = new Account
        {
            FullName = "Demo Volunteer", Username = "demo_volunteer", Section = "Tenor",
            Status = "Approved", PasswordHash = Passwords.Hash(password), Roles = ["Volunteer"]
        };
        var secretary = new Account
        {
            FullName = "Demo Secretary", Username = "demo_secretary", Section = "Alto",
            Status = "Approved", PasswordHash = Passwords.Hash(password), Roles = ["Secretary"]
        };
        var treasurer = new Account
        {
            FullName = "Demo Treasurer", Username = "demo_treasurer", Section = "Bass",
            Status = "Approved", PasswordHash = Passwords.Hash(password), Roles = ["Treasurer"]
        };
        var custodian = new Account
        {
            FullName = "Demo Custodian", Username = "demo_custodian", Section = "Alto",
            Status = "Approved", PasswordHash = Passwords.Hash(password), Roles = ["Property Custodian"]
        };
        var pending = new Account
        {
            FullName = "Demo Applicant", Username = "demo_pending", Section = "Tenor",
            PasswordHash = Passwords.Hash(password)
        };
        var rejected = new Account
        {
            FullName = "Demo Rejected Applicant", Username = "demo_rejected", Section = "Bass",
            Status = "Rejected", PasswordHash = Passwords.Hash(password)
        };
        data.Accounts.AddRange([director, leader, member, custodian, pending, rejected, volunteer, secretary, treasurer]);
        data.Choir = new ChoirProfile
        {
            Name = "Demo Choir", Type = "School", Organization = "Sample University",
            Description = "Fictional choir used to practice the management workflows."
        };
        var song = new Song { Title = "Blessings (Demo)", Category = "Masses", Priority = true };
        var rehearsal = new Activity
        {
            Kind = "Rehearsal", Title = "Demo Rehearsal", Date = DateOnly.FromDateTime(DateTime.Today),
            Start = new TimeOnly(18, 0), End = new TimeOnly(20, 0), Venue = "Demo Chapel",
            Description = "Practice the opening piece."
        };
        var mass = new Activity
        {
            Kind = "Performance/Mass", Title = "Demo Sunday Mass", Date = new DateOnly(2026, 12, 6), WithVolunteers = true,
            Start = new TimeOnly(9, 0), End = new TimeOnly(10, 30), Venue = "Demo Chapel",
            Description = "Sing the processional."
        };
        data.Songs.Add(song);
        data.Events.AddRange([rehearsal, mass]);
        data.Treasury.Add(new TreasuryEntry(new DateOnly(2026, 12, 1), "Income", 1500m, "Member contributions", treasurer.Id));
        data.Treasury.Add(new TreasuryEntry(new DateOnly(2026, 12, 2), "Expense", 350m, "Printing of music sheets", treasurer.Id));
        data.Properties.Add(new Asset { Name = "Demo Music Stand", Quantity = 5 });
        data.Shares.Add(new SongShare(song.Id, volunteer.Id, DateTimeOffset.Now));
        data.Attendance.Add(new Attendance(rehearsal.Id, member.Id, "Present", director.Id));
        data.Attendance.Add(new Attendance(mass.Id, volunteer.Id, "Present", director.Id));
        // Eight past weekly rehearsals with varied attendance, so the attendance charts have data.
        Account[] singers = [member, leader, secretary, treasurer, custodian];
        for (int week = 1; week <= 8; week++)
        {
            var past = new Activity
            {
                Kind = "Rehearsal", Title = $"Weekly Rehearsal {9 - week}",
                Date = DateOnly.FromDateTime(DateTime.Today).AddDays(-7 * week),
                Start = new TimeOnly(18, 0), End = new TimeOnly(20, 0), Venue = "Demo Chapel",
                Description = "Regular practice."
            };
            data.Events.Add(past);
            for (int i = 0; i < singers.Length; i++)
            {
                int roll = (week * 7 + i * 3) % 10;
                string status = roll == 0 ? "Absent" : roll == 1 ? "Late" : "Present";
                if (i == 4 && week % 2 == 0) status = "Absent"; // the custodian misses every other week
                data.Attendance.Add(new Attendance(past.Id, singers[i].Id, status, director.Id));
            }
        }
        data.SongAssessments.Add(new SongAssessment
        {
            SongId = song.Id, MemberId = member.Id,
            Ratings = new Dictionary<string, int>
            {
                ["Lyrics"] = 4, ["Intonation"] = 3, ["Rhythm"] = 4, ["Breath Control"] = 2, ["Diction"] = 4, ["Dynamics"] = 3
            },
            Notes = "Work on breath control in the opening phrase."
        });
        data.Assessments.Add(new Assessment(member.Id, leader.Id, "Section Leader Assessment",
            "Good tone today. Watch your entrance in the second verse.", DateTimeOffset.Now) { EventId = rehearsal.Id });
        Save();
    }
}
