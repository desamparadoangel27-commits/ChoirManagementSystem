# Choir Management System

A C# console project for one choir and one Choir Director. It uses .NET 10, `System.IO`, and `System.Text.Json`. It builds without third-party packages.

## Run in Visual Studio Code

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Visual Studio Code. The Microsoft C# extension is optional for running the program and helpful for editing it.
2. Extract the ZIP and open the **ChoirManagementSystem** folder in VS Code. This folder contains `ChoirManagementSystem.csproj`.
3. Open **Terminal → New Terminal**. Run these commands in that folder.

   ```text
   dotnet --version
   dotnet build
   dotnet run
   ```

4. On the first run select **Sign Up → Sign Up as Choir Director**. Make the Director account, then use **Log Out** to return to the starting screen. Sign up a separate member, log back in as Director, and approve the request from **Member Requests**.

Use ↑ and ↓ to move, Enter to select, and Escape to go back in submenus or cancel a form. You can also type `/cancel` in a form. In a VS Code terminal, passwords are masked. For scripted input, send menu numbers one per line, use a blank line at pauses, and use `back` to simulate Escape in a submenu.

Usernames are case-insensitive and accept 3–24 ASCII letters, digits, or underscores. New passwords require at least 12 characters including a letter and a digit. Enter dates as a full English date such as `December 4, 2026` and times in 24-hour `HH:mm` format. Activities start and end on the same calendar date.

## Attendance charts

Charts are drawn in the terminal with block characters, so no extra packages are needed. They count only **rehearsal days that were held and have attendance recorded**. Present and Late count as attended. Anyone below 75% is flagged.

| Where | What you see |
|---|---|
| Director dashboard → **Attendance Charts** (also Secretary Mode → **Attendance Charts**) | Days attended vs. rehearsal days per member, attendance rate ranking, attendance by voice section, trend per rehearsal, Present/Late/Absent breakdown, heatmap, and an at-risk list with perfect-attendance and streak highlights |
| Section Leader Mode → **Section Attendance Charts** | The same charts, limited to the leader's own section |
| Member → **Monitor My Attendance** | The member's own days attended, status split, and a comparison with their section and the whole choir |
| Director or President → member progress | The same personal chart for the selected member |
| Secretary → Section Headcounts → Choir Roster Headcount | Bar chart of members per section |
| Treasurer or Director → ledger | Money in vs. money out for each of the latest six months |

A rehearsal that happened before a member signed up is not counted against them, unless attendance was recorded for it. A rehearsal day with no record for a member who had already joined counts as not attended. The code is in `Charts.cs`.

## Demo accounts and sample data

From the project folder, run:

```text
dotnet run -- --demo
```

All nine fictional accounts use **`ChoirDemo2026!`**. Keep these credentials for the demo only.

| Username | Starting access |
|---|---|
| `demo_director` | Choir Director |
| `demo_member` | Approved Soprano member |
| `demo_volunteer` | Approved Tenor volunteer (sees only shared songs) |
| `demo_secretary` | Approved Alto and Secretary |
| `demo_treasurer` | Approved Bass and Treasurer |
| `demo_leader` | Approved Soprano, President, and Section Leader |
| `demo_custodian` | Approved Alto and Property Custodian |
| `demo_pending` | Pending Tenor applicant |
| `demo_rejected` | Rejected Bass applicant |

The demo starts with a rehearsal dated on the day you start the demo, one song titled **Blessings (Demo)**, a Dec 6 Sunday Mass performance, two treasury entries, a share to the demo volunteer, attendance, a member self-assessment, and five music stands. The song has empty media paths so you can test how missing files are displayed. To check normal file opening, add your own PDF or MP3 with the Director account. Use a full path for convenience. Relative paths are resolved from the folder you run the program in.

## Program flow

1. **Starting screen.** Sign Up collects a Director's account and choir details together or queues a new member. Log In verifies the credentials and membership status.
2. **Dashboard.** The Director dashboard links to the administrative modules. An approved member starts on the Member Dashboard. Role-specific options are added from the account's list of roles. A logged-in member can have both Officer Mode and Section Leader Mode.
3. **People and roles.** The Director approves applications and views approved members by section. Officer Management lists every officer and section leader seat. Select a name to update that seat, or use More Management Options to fill vacancies. After saving, choose Yes to assign another vacant seat in the same group. Two distinct members can serve as Property Custodian and Property Custodian 2. The other positions each have one holder. Each section has one Section Leader.
5. **Music and volunteers.** The Director sets priority songs for the Practice Center. A volunteer registers from **Sign Up → Sign Up as Volunteer** and waits for approval. Sharing a song records the song ID, each current volunteer's member ID, and the share date. A volunteer's dashboard has one option, **Songs Shared With Me**, where they can play the MP3 and open the PDF. Volunteers have no other access.
6. **Activities.** When a schedule is added, the officer chooses **Members only** or **Members and volunteers**. Volunteers have their own attendance list, and it is recorded only for events that include them. In **President Mode** the President can add songs, add or edit performance schedules, and view member progress (attendance, song self-assessments, and leader feedback). The Director creates and edits all events. The Secretary, in **Secretary Mode**, records attendance by selecting an event, reviewing members grouped by voice section, choosing Present, Late, Absent, or Keep current/Skip for each person, and confirming the batch. The summary separates Present, Late, and Absent members; selecting an absent member opens their recorded reason. The Secretary can then choose to record another event. Members only submit an absence reason for a specific event. The Director and Secretary can read those reasons. The Director can mark a rehearsal as not held. A rehearsal marked not held hides its individual attendance, which becomes visible again if restored. Section leaders can read attendance statuses for their section.
7. **Assessments.** A member rates each practice song in the **Practice Center**: open a song and choose **Self-Assessment** (Lyrics, Intonation, Rhythm, Breath Control, Diction, Dynamics, each from 1 to 5, plus notes). The rating summary uses explicit scores and plain-language descriptions instead of an ambiguous progress bar. The same menu lets the member edit it later. A section leader uses **Assess Members After Rehearsal** to write feedback for each member of their section for a rehearsal that already took place, and can re-submit to change it. Members read it under **My Leader's Assessment**, grouped by rehearsal day, with today's feedback flagged. The Director sees both in **Evaluations and Assessments**, listed per voice section.
8. **Inventory.** A member requests an available quantity. The Director or Property Custodian reviews the pending request. Approval immediately starts the loan and deducts its quantity from available stock. Older approved requests also appear under Return Item. The borrower sees a red dashboard notice beginning the day after the promised date until they request a return. The member requests a return. The Director or Custodian confirms the physical return and releases the stock. A custodian's own loan is handled by the Director.
9. **Other officer functions.** The Secretary also sees section headcounts, the attendance tables, and the calendar. The Treasurer manages money in and money out: a ledger table with a running balance, plus separate Record Income and Record Expense options. The Director can view the same ledger. The Student Assistant can read assigned duties. Creative/Media Team members can see their roles and the choir calendar.
10. **Look and feel.** Menus use a music note (♪) instead of numbers. The calendar schedule, attendance, treasury ledger, repertoire, and property list are shown as tables. Evaluations and Assessments list each voice section with its members underneath. Use a UTF-8 capable terminal font so the symbols display.

## Five-phase source guide

The ZIP includes the complete code for each file below. Use this order to read it. The same `dotnet build` and `dotnet run` commands work throughout the guide.

| Phase | Files and important code | How to try it |
|---|---|---|
| 1. Setup and core | `ChoirManagementSystem.csproj` targets .NET 10. `Models.cs` defines the stored records. `Storage.cs` loads and saves them and contains `Passwords.Hash` and `Passwords.Verify`. `Screen.cs` handles menus, input, validation, and colors. `Program.cs` starts the program through `Main`, `Start`, `SignUp`, and `LogIn`. | Run in a fresh project folder and register the first Director. Close and reopen the app to check persistence. |
| 2. Accounts and dashboards | `Program.cs` holds the signed-in account in `signedIn`. `Dashboard` builds each menu from the role checks. `MemberRequests` changes a membership status, and `Has` checks an approved member's roles. | Create a member account, observe the Pending status, approve it as Director, and log in again as the member. |
| 3. Choir management | `Choir.cs` manages the profile, member progress, and volunteer enrollment. `Officers.cs` handles appointments and officer management. `SetPosition` updates one role while preserving the member's other roles. | In demo mode, manage a primary position and check that the demo President has two kinds of access. |
| 4. Music and activities | `Music.cs` handles the catalogue and opens media using `Process.Start`. `Activities.cs` draws the shared calendar and stores schedules, attendance, absence reasons, and assessments. Event and member IDs link attendance and absence reasons. | Add an event and priority song as Director. Switch to a member and locate both. Submit an absence reason and self-assessment. |
| 5. Inventory and final checks | `Inventory.cs` controls the borrowing workflow. `Available` calculates free stock from the total minus reserved quantities. `Officers.cs` exposes features for individual roles and scopes section leaders. `Demo.cs` loads fictional demo records on first use. | Run the borrowing and access checks in [TESTING.md](TESTING.md). |

`ChoirApp` is a single C# class split across feature files, using the `partial` keyword. The feature methods share the same `data` object loaded by `Main`. Most methods follow a simple pattern: select a record, validate the input, change the record, and call `Save()`. The model uses GUIDs as stable record IDs so renaming someone does not break that person's attendance, loans, or assessments.

## JSON organization

The program creates `Data/choir.json` for normal use and `DemoData/choir.json` for demo mode. The files have the same structure, with separate named arrays for accounts, songs, schedules, attendance, absence requests, assessments, properties, loans, volunteer shares, and treasury entries. One snapshot per mode lets changes that affect several records save together. This project starts with its own schema and does not import the uploaded starter build's data.

The app writes a temporary file first and then replaces the saved snapshot. A session lock prevents simultaneous writes by multiple running instances in the same mode. If JSON cannot be loaded, the app reports an error and leaves that file available for recovery. Back up the data folder while the app is closed. Use separate folders or copies if you need independent practice runs.

Passwords and volunteer codes are stored as salted hashes. The project uses the static [.NET PBKDF2 API](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rfc2898derivebytes.pbkdf2?view=net-10.0). Role checks protect records within the app. On a shared computer, filesystem permissions control who can read or edit the JSON, which contains member records.
