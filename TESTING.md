# Testing checklist

Use the isolated demo data for practice. To repeat a demo from the original state, run from a fresh copy of the project in a separate folder. The checks below include manual checks for the Windows terminal and external media applications.

## Accounts and roles

- [ ] Open the app in a terminal. Confirm the starting screen contains Sign Up, Log In, and Exit. Try the arrow keys, Enter, Escape in a submenu, and password masking.
- [ ] In normal mode register a Director. Try to register a second Director. Check that the app refuses.
- [ ] Try an invalid username, an existing username with different capitalization, a short password, mismatched confirmation, and a wrong login password.
- [ ] Register a member. Log in before approval and check that the app displays Pending. Approve one request, reject another, and check their login outcomes.
- [ ] Change the Director's name, username, and password. Close and reopen the app and log in using the new credentials.
- [ ] Check that an approved member only sees authorized items. With the demo President, verify access to both President Mode and Section Leader Mode.
- [ ] Assign a section leader and verify the leader sees only their section. Change a primary officer's position and check that their other roles still work.

## Music, volunteering, and elections

- [ ] Create songs with no media, PDF only, MP3 only, and both. Open each valid file on a machine with a default viewer or player. Move a file and check the matching option becomes unavailable.
- [ ] Give one song priority and verify the Practice Center shows it. Remove priority and check that the member's list updates.
- [ ] Sign up as Volunteer from the first screen, approve the request, and log in. Check the volunteer dashboard shows only Songs Shared With Me. Confirm a regular member dashboard has no Sign Up as Volunteer option.
- [ ] Share a song. Verify the Director sees it listed for the volunteer and the volunteer can see the share date and play or view the available files.
- [ ] Open nominations for a position. Nominate two approved members, open voting, vote, try a second vote, and close voting. Review counts and confirm one of the highest scorers. Check that the role appears only after confirmation and that the history retains the results.

## Calendar, attendance, and evaluations

- [ ] In the same month, schedule a rehearsal and a performance on the same day. Check the combined marker, the weekly table, and member visibility.
- [ ] Try invalid dates and an end time earlier than the start time. Cancel an activity form halfway through and verify nothing was added.
- [ ] Submit an absence reason. Review it with the Director account. Record Absent, then update the same event/member record to Late. Check there is one record and that members see only their own attendance.
- [ ] Mark the rehearsal as not held. Check the event label and confirm the app blocks new attendance for the event. Restore it and check its earlier attendance appears again.
- [ ] Submit a member self-assessment, a section leader assessment, and Director feedback. Check the member's assessments, the Director's evaluations, and the member progress view.

- [ ] In President Mode, add and edit a song and a schedule. Enter December 4, 2026 and inspect the weekly agenda. Verify attendance stays attached after a schedule edit.
- [ ] In Choir Members, check the alphabetical roster and empty sections before opening the management menu.
- [ ] Fill both custodian seats with distinct members. Check inventory access from both accounts and confirm the first appointment survives the second.

## Inventory and storage

- [ ] Request a valid quantity and verify Pending. Try a quantity greater than the available stock.
- [ ] Approve one request, then try to approve a second request exceeding the remaining stock. Verify that approval immediately starts the loan and makes it selectable in Return Item.
- [ ] Request a return as the member. Confirm the return as Custodian. Verify the expected and actual dates and that the returned quantity becomes available.
- [ ] Try to approve or confirm a return for the Custodian's own loan from their Officer Mode. Check that the Director can handle that loan.
- [ ] Close and reopen the program. Verify the latest saved records load. Test malformed JSON only on a disposable copy and verify the program reports the error and preserves the file.

## Build verification

This revision was edited without a .NET SDK available, so run `dotnet build` first and fix any reported error before testing.

## Role modes and screens (revision)

- [ ] President Mode shows only Add Songs, Edit Performance Schedule, and View Member Progress. Add a performance and edit it. Check that rehearsals cannot be edited from this mode.
- [ ] Secretary Mode: mark one member Present, change them to Late, then Absent. Check the status shows beside the name and a member sees it in Monitor My Attendance. Check the Secretary can read an absence reason.
- [ ] Treasurer Mode: record one income and one expense. Check the ledger shows the running balance and the Money In, Money Out, and Balance totals.
- [ ] Volunteer: log in as `demo_volunteer` and check the only option is Songs Shared With Me, with PDF and MP3 available when files exist.
- [ ] Evaluations and Assessments: check each section lists its members underneath, open a member, and give Director feedback.
- [ ] Check the menus show ♪ and the calendar schedule appears as a table.

## Volunteers, self-assessment, and leader feedback (revision 2)

- [ ] Add one rehearsal as **Members only** and one Mass as **Members and volunteers**. Check the calendar table's For column.
- [ ] As Secretary, record attendance for the members-only rehearsal. Check that the Volunteers choice does not appear. Record the Mass: check Members and Volunteers are separate lists.
- [ ] Secretary: View Attendance by Section shows a separate Volunteers table and ends without the browse step.
- [ ] As a member, open Practice Center, pick a song, choose Self-Assessment, save it, then choose Edit My Self-Assessment and press Enter to keep some values. Check the Director sees it under Evaluations and Assessments.
- [ ] As the section leader, use Assess Members After Rehearsal for a rehearsal dated today or earlier. Submit again for the same member and check there is only one entry. Log in as that member and open My Leader's Assessment.


## Attendance workflow updates (revision 3)

- [ ] As Director or Secretary, select a rehearsal/event and check that member names are processed in separate Soprano, Alto, Tenor, and Bass groups.
- [ ] Mark members Present, Late, or Absent; use Keep current / Skip for a member whose status should not change.
- [ ] Cancel the confirmation and verify staged attendance changes are not saved. Confirm another batch and verify the records are saved.
- [ ] Verify the result is grouped into separate Present, Late, and Absent tables, with counts.
- [ ] Select an absent member and verify the recorded absence reason is displayed (or "No reason provided" if none was submitted).
- [ ] Choose to add another rehearsal and verify a different event can be recorded without overwriting the first event's records.
- [ ] Log in as a Section Leader and verify "My Leader's Assessment" is not shown on the dashboard. Log in as a regular member and verify it remains available.
- [ ] Open a song self-assessment and verify each skill shows a score out of 5, a percentage, and a plain-language meaning instead of a block progress bar.

## Attendance charts (revision 4)

- [ ] Run `dotnet run -- --demo`, log in as `demo_director`, and open **Attendance Charts**. Check that all seven charts open and each returns to the menu.
- [ ] Days Attended vs. Rehearsal Days: the custodian shows fewer days than the others, and bars are red below 75%, yellow from 75% to 89%, and green from 90%.
- [ ] Attendance Heatmap: dates run oldest to newest, and Present, Late, Absent and not-recorded cells use different colours and symbols.
- [ ] At-Risk Members and Streaks: members under 75% are listed, and anyone with 3 or more attended rehearsals in a row appears under streaks.
- [ ] In a fresh normal-mode data folder with no attendance recorded, open Attendance Charts and check it says no attendance has been recorded yet.
- [ ] Record attendance for a new rehearsal as Secretary, then reopen the charts and check the new date appears in the trend chart. Mark a rehearsal as not held and check it disappears from every chart.
- [ ] Log in as `demo_leader` and open Section Leader Mode → Section Attendance Charts. Check only Soprano members appear.
- [ ] Log in as `demo_member` and open Monitor My Attendance. Check the chart shows the member's days, status split, and section and choir averages. Check a Director viewing the same member under Choir Members sees the same numbers.
- [ ] Open the Secretary's Choir Roster Headcount and the Treasurer's ledger and check the extra bar charts appear below the tables.
