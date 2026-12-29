namespace RentalTrack.Core;

public static class RentalPrice
{
    /// <summary>
    /// Full weeks, plus extra days at the daily rate. The extra days never cost more than another week (question 1).
    /// An extension is saved by usp_Rental_CalcAmount_Capped in the database, which has the same rule.
    /// </summary>
    public static decimal For(int days, decimal daily, decimal weekly, int qty)
    {
        days = Math.Max(days, 1);
        var each = days / 7 * weekly + Math.Min(days % 7 * daily, weekly);
        return each * qty;
    }

    public static int Days(DateTime start, DateTime due) => (due.Date - start.Date).Days;
}

public sealed record RentalRow(int Id, string RentalNo, string CustName, string Equipment, int ItemCount, DateTime Due, bool Late);
public sealed record FoundRental(int Id, string RentalNo, string CustName, DateTime Due, string StatusCd);
public sealed record DueRental(int Id, string RentalNo, string CustName, string Phone, DateTime Due, int DaysLate);
public sealed record RentalItem(int Id, string Code, string Descr, int Qty, int ReturnedQty, decimal Daily, decimal Weekly, decimal Amount, decimal LateFee);
public sealed record Extension(DateTime Date, DateTime From, DateTime To, string By, string Reason);
public sealed record RentalStatus(string Code, string Descr);

public sealed record Rental(int Id, string RentalNo, int CustomerId, string CustName, decimal DiscountPct, string StatusCd, string Status, string Branch, string WrittenBy,
    DateTime Start, DateTime Due, DateTime? Returned, decimal Amount, decimal LateFee, decimal Damage, string Po, string Notes)
{
    public bool IsOpen => StatusCd == "O";
    /// <summary>Everything is back and it hasn't been invoiced.</summary>
    public bool IsReturned => StatusCd == "R";
    public bool CanHaveDamage => IsOpen || IsReturned;
    public bool CanWaiveLateFee(CurrentUser user) => IsReturned && LateFee > 0 && user.IsManager;
    /// <summary>Question 13: once it has started, only managers can cancel it or delete its damage charges. The start date itself counts.</summary>
    public bool OnlyManagersCanUndo(DateTime today) => today.Date >= Start.Date;
    public bool CanCancel(CurrentUser user, DateTime today) => IsOpen && (user.IsManager || !OnlyManagersCanUndo(today));
    public bool CanDeleteDamage(CurrentUser user, DateTime today) => user.IsManager || !OnlyManagersCanUndo(today);
    public int DaysLate(DateTime today) => IsOpen ? Math.Max((today.Date - Due.Date).Days, 0) : 0;
}

/// <summary>An extension being filled in, with the due date as it was when it was opened.</summary>
public sealed record ExtendForm(int RentalId, string RentalNo, string CustName, DateTime Start, DateTime Due)
{
    public string NewDue { get; set; } = "";
    public string Reason { get; set; } = "";
}

public sealed class RentalService(Db db, SettingsService settings, CustomerService customers)
{
    public async Task<List<RentalRow>> List(string status, string search)
    {
        var today = await settings.Today();
        return await db.Query("usp_Rental_GetList", new { StatusCd = status.OrNull(), Search = search.Trim().OrNull() }, r => new RentalRow(
            r.Int("RentalID"), r.Str("RentalNo"), r.Str("CustName"), r.Str("EquipDescr"), r.Int("ItemCount"), r.Date("DueDate"),
            r.Str("StatusCd") == "O" && r.Date("DueDate") < today));
    }

    public Task<List<RentalStatus>> Statuses() =>
        db.QuerySql("SELECT StatusCd, StatusDesc FROM RentalStatus ORDER BY StatusDesc", null, r => new RentalStatus(r.Str("StatusCd"), r.Str("StatusDesc")));

    public Task<List<DueRental>> DueByTomorrow(int branchId) => db.Query("usp_Rental_DueToday", new { BranchID = branchId }, r => new DueRental(
        r.Int("RentalID"), r.Str("RentalNo"), r.Str("CustName"), r.Str("Phone"), r.Date("DueDate"), r.Int("DaysLate")));

    /// <summary>The rental with exactly this number, or null.</summary>
    public async Task<int?> IdByNumber(string rentalNo) => Convert.ToInt32(await db.Scalar("usp_Rental_GetByNo", new { RentalNo = rentalNo })) is > 0 and var id ? id : null;

    /// <summary>By part of the customer's name, or the whole PO number.</summary>
    public Task<List<FoundRental>> Find(string text) => db.Query("sp_RentalSearch", new { txt = text }, r => new FoundRental(
        r.Int("RentalID"), r.Str("RentalNo"), r.Str("CustName"), r.Date("DueDate"), r.Str("StatusCd")));

    public Task<Rental?> Get(int id) => db.One("usp_Rental_Get", new { RentalID = id }, r => new Rental(
        id, r.Str("RentalNo"), r.Int("CustomerID"), r.Str("CustName"), r.Dec("DiscountPct"), r.Str("StatusCd"), r.Str("StatusDesc"), r.Str("BranchName"), r.Str("EmpName"),
        r.Date("StartDate"), r.Date("DueDate"), r.DateOrNull("ReturnDate"), r.Dec("RentalAmt"), r.Dec("LateFee"), r.Dec("DamageTotal"), r.Str("PONumber"), r.Str("Notes")));

    public Task<List<RentalItem>> Items(int id) => db.Query("usp_RentalItems_Get", new { RentalID = id }, r => new RentalItem(
        r.Int("RentalItemID"), r.Str("EquipCode"), r.Str("Descr"), r.Int("Qty"), r.Int("ReturnedQty"), r.Dec("DailyRate"), r.Dec("WeeklyRate"), r.Dec("LineAmt"), r.Dec("LateFee")));

    public Task<List<Extension>> Extensions(int id) => db.Query("usp_RentalExt_GetByRental", new { RentalID = id }, r => new Extension(
        r.Date("ExtDate"), r.Date("OldDueDate"), r.Date("NewDueDate"), r.Str("EmpCode"), r.Str("Reason")));

    public Task SavePo(int id, string po) => db.Exec("usp_Rental_UpdatePO", new { RentalID = id, PONumber = po.Trim() });

    /// <summary>Keeps the first 500 letters.</summary>
    public Task SaveNotes(int id, string notes) => db.Exec("usp_Rental_UpdateNotes", new { RentalID = id, Notes = notes.Length > 500 ? notes[..500] : notes });

    public async Task WaiveLateFee(CurrentUser user, int id)
    {
        user.MustBeManager();
        await db.Exec("usp_LateFee_Waive", new { RentalID = id, EmpID = user.EmpId });
    }

    /// <summary>Only while everything is still out, and not with damage charges (question 14).</summary>
    public Task Cancel(CurrentUser user, int id) => db.Together(async () =>
    {
        await db.LockRental(id);
        var rental = await Get(id);
        if (rental is not { IsOpen: true }) throw new RuleException("This rental isn't open any more.");
        if (!rental.CanCancel(user, await settings.Today())) user.MustBeManager();
        if (Convert.ToInt32(await db.ScalarSql("SELECT COUNT(*) FROM RentalItems WHERE ReturnedQty > 0 AND RentalID = @id", new { id })) > 0)
            throw new RuleException("Some equipment is already back. Return the rest instead.");
        if (rental.Damage > 0) throw new RuleException("This rental has damage charges, so it can't be cancelled.");
        await db.Exec("usp_Rental_Cancel", new { RentalID = id });
    });

    /// <summary>Gives back the new due date.</summary>
    public async Task<DateTime> Extend(CurrentUser user, ExtendForm form)
    {
        var due = Typed.Date(form.NewDue) ?? throw new RuleException("Enter a valid date.");
        if (due <= form.Due) throw new RuleException("New due date must be after the current one.");
        var max = await settings.MaxRentalDays();
        if ((due - form.Start).Days > max && !user.IsManager) throw new RuleException($"Only a manager can go past {max} days.");
        await db.Together(async () =>
        {
            await db.LockRental(form.RentalId);
            await CheckCredit(user, form, due);
            await db.Exec("usp_Rental_Extend", new { RentalID = form.RentalId, NewDueDate = due, EmpID = user.EmpId, form.Reason });
            // That priced it the old app's way. This is the price with the extra days capped.
            await db.Exec("usp_Rental_CalcAmount_Capped", new { RentalID = form.RentalId });
        });
        return due;
    }

    /// <summary>Question 3: the same checks as a new rental. Credit used already has the rental's price until now in it.</summary>
    private async Task CheckCredit(CurrentUser user, ExtendForm form, DateTime due)
    {
        if (user.IsManager) return;
        var rental = (await Get(form.RentalId))!;
        var credit = await customers.Credit(rental.CustomerId);
        if (credit.OnHold) throw new RuleException("Customer is on hold. A manager has to extend this rental.");
        var price = (await Items(form.RentalId)).Sum(i => RentalPrice.For(RentalPrice.Days(form.Start, due), i.Daily, i.Weekly, i.Qty));
        if (!credit.Covers(price - rental.Amount))
            throw new RuleException("This extension puts the customer over their credit limit. A manager has to do it.");
    }
}
