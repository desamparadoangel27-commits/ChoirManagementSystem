using static ChoirManagementSystem.Screen;

namespace ChoirManagementSystem;

internal partial class ChoirApp
{
    private bool CanManageInventory => Director || Has("Property Custodian") || Has("Property Custodian 2");

    // Older approvals already count against stock and can be returned immediately.
    private static bool CanRequestReturn(Loan loan) => loan.Status is "Borrowed" or "Approved";
    private static bool ReservesStock(Loan loan) => CanRequestReturn(loan) || loan.Status == "Return Pending";
    private void OverdueNotices()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        foreach (var loan in data.Loans.Where(l => l.MemberId == Current.Id && CanRequestReturn(l) && l.Due < today))
            Line($"OVERDUE: {PropertyName(loan.PropertyId)} x {loan.Quantity} was due {loan.Due:MMMM d, yyyy}. Please return it.", ConsoleColor.Red);
    }
    private int Available(Asset asset) => asset.Quantity - data.Loans
        .Where(l => l.PropertyId == asset.Id && ReservesStock(l)).Sum(l => l.Quantity);
    private string PropertyName(Guid id) => data.Properties.Find(p => p.Id == id)?.Name ?? "Unknown property";
    private string LoanLabel(Loan l) => $"{PropertyName(l.PropertyId)} × {l.Quantity} | {Name(l.MemberId)} | {(l.Status == "Approved" ? "Borrowed" : l.Status)} | Due {l.Due:MMMM d, yyyy}";

    private void Inventory()
    {
        if (!CanManageInventory) return;
        while (true)
        {
            int option = Menu("Property and Borrowing",
                ["Add Property", "View Property", "Update Property Information", "View Borrowing Requests",
                    "Confirm Returned Items", "Back"], PrintInventory);
            if (option < 0 || option == 5) return;
            if (option == 0)
            {
                string name = Read("Property name");
                int quantity = Number("Quantity", 1, 1_000_000);
                data.Properties.Add(new Asset { Name = name, Quantity = quantity });
                Save();
                Message("Property added.");
            }
            if (option is 1 or 2)
            {
                var asset = Pick("Select Property", data.Properties, p => $"{p.Name} | {p.Id}");
                if (asset is null) continue;
                if (option == 1)
                {
                    Header("Property Details");
                    Line($"{asset.Name} | ID: {asset.Id} | Total: {asset.Quantity} | Available: {Available(asset)}");
                    foreach (var loan in data.Loans.Where(l => l.PropertyId == asset.Id)) PrintLoan(loan);
                    Pause();
                }
                else
                {
                    string name = Read("New property name");
                    int reserved = asset.Quantity - Available(asset);
                    int quantity = Number("New total quantity", reserved, 1_000_000);
                    asset.Name = name;
                    asset.Quantity = quantity;
                    Save();
                    Message("Property updated.");
                }
            }
            if (option == 3) ReviewBorrowing();
            if (option == 4) ConfirmReturn();
        }
    }

    private void PrintInventory()
    {
        if (data.Properties.Count == 0)
        {
            Line("  No properties yet.", ConsoleColor.Yellow);
            Line();
            return;
        }
        var rows = data.Properties.Select(asset =>
        {
            int free = Available(asset);
            string borrowers = string.Join(", ", data.Loans.Where(l => l.PropertyId == asset.Id && ReservesStock(l))
                .GroupBy(l => l.MemberId)
                .Select(group => $"{Name(group.Key)} x {group.Sum(l => l.Quantity)}").DefaultIfEmpty("None"));
            return new[] { asset.Name, asset.Quantity.ToString(), free.ToString(), free > 0 ? "Available" : "Unavailable", borrowers };
        }).ToList();
        Table(["Property", "Items", "Free", "Status", "Borrower / Reservation"], rows,
            r => StatusColor(r[3]), rightAlign: [1, 2]);
        Line();
    }

    private void PrintLoan(Loan loan)
    {
        Line(LoanLabel(loan), StatusColor(loan.Status));
        Line($"  Requested: {loan.RequestedAt:g} | Borrowed: {loan.BorrowedAt?.ToString("yyyy-MM-dd") ?? "—"} | Returned: {loan.ReturnedAt?.ToString("yyyy-MM-dd") ?? "—"}");
        Line("  Purpose: " + loan.Purpose);
    }

    private void ReviewBorrowing()
    {
        if (!CanManageInventory) return;
        var loan = Pick("Borrowing Requests", data.Loans.OrderByDescending(l => l.RequestedAt),
            LoanLabel, l => StatusColor(l.Status));
        if (loan is null) return;
        if (loan.Status != "Pending" || loan.MemberId == Current.Id)
        {
            Header("Borrowing Details");
            PrintLoan(loan);
            Pause();
            return;
        }
        int option = Menu("Review Borrowing Request", ["Approve", "Reject", "Back"], () => PrintLoan(loan));
        if (option is not (0 or 1)) return;
        var property = data.Properties.Find(p => p.Id == loan.PropertyId);
        if (option == 0 && (property is null || Available(property) < loan.Quantity))
        {
            Message("There is insufficient stock to approve this request.", ConsoleColor.Red);
            return;
        }
        string status = option == 0 ? "Approved" : "Rejected";
        if (!Confirm($"Mark the request as {status}?")) return;
        loan.Status = option == 0 ? "Borrowed" : "Rejected";
        if (option == 0) loan.BorrowedAt = DateOnly.FromDateTime(DateTime.Today);
        Save();
        Message($"Request {status.ToLowerInvariant()}.", StatusColor(status));
    }

    private void ConfirmReturn()
    {
        if (!CanManageInventory) return;
        var loan = Pick("Confirm Returned Items", data.Loans.Where(l => l.Status == "Return Pending" && l.MemberId != Current.Id),
            LoanLabel, l => StatusColor(l.Status));
        if (loan is null || !Confirm("Confirm physical return? " + LoanLabel(loan))) return;
        loan.Status = "Returned";
        loan.ReturnedAt = DateOnly.FromDateTime(DateTime.Today);
        Save();
        Message("Return confirmed. The items are available again.");
    }

    private void MyLoans()
    {
        if (Director) return;
        while (true)
        {
            var own = data.Loans.Where(l => l.MemberId == Current.Id).OrderByDescending(l => l.RequestedAt);
            int option = Menu("My Borrowed Properties", ["View Borrowed Items and Request Status", "Request to Borrow", "Return Item", "Back"], OverdueNotices);
            if (option < 0 || option == 3) return;
            if (option == 0)
            {
                Header("My Borrowing Records");
                if (!own.Any()) Line("No borrowing records yet.", ConsoleColor.Yellow);
                foreach (var loan in own) PrintLoan(loan);
                Pause();
            }
            if (option == 1)
            {
                var asset = Pick("Available Properties", data.Properties.Where(p => Available(p) > 0),
                    p => $"{p.Name} | {Available(p)} available", _ => ConsoleColor.Green);
                if (asset is null) continue;
                int quantity = Number("Quantity", 1, Available(asset));
                DateOnly due = Date("Expected return date", DateOnly.FromDateTime(DateTime.Today));
                string purpose = Read("Purpose of borrowing", optional: true);
                data.Loans.Add(new Loan { MemberId = Current.Id, PropertyId = asset.Id, Quantity = quantity, Due = due, Purpose = purpose });
                Save();
                Message("Borrowing request submitted.", ConsoleColor.Yellow);
            }
            if (option == 2)
            {
                var loan = Pick("Return an Item", own.Where(CanRequestReturn), LoanLabel);
                if (loan is null || !Confirm($"Request return for {LoanLabel(loan)}?")) continue;
                loan.Status = "Return Pending";
                Save();
                Message("Return requested. An authorized officer must confirm the physical return.", ConsoleColor.Yellow);
            }
        }
    }
}
