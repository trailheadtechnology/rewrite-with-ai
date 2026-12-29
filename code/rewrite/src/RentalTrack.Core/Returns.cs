namespace RentalTrack.Core;

public static class LateFee
{
    /// <summary>Days late that aren't charged.</summary>
    public const int FreeDays = 1;

    /// <summary>What one line owes for coming back late. The percent is a fraction, so 5% is 0.05.</summary>
    public static decimal For(int daysLate, decimal dailyRate, decimal percent, int qty)
    {
        var charged = daysLate - FreeDays;
        return charged <= 0 ? 0 : Round.HalfUp(charged * (dailyRate * percent) * qty);
    }

    public static int DaysLate(DateTime due, DateTime returned) => (returned.Date - due.Date).Days;
}

public sealed record OpenItem(int RentalItemId, string Descr, int QtyOut, decimal DailyRate, decimal LateFeePct);
public sealed record ItemLateFee(string Descr, int ReturnedQty, decimal LateFee);

/// <summary>What the user typed for one line of a return.</summary>
public sealed class ReturnLine(OpenItem item)
{
    public OpenItem Item => item;
    public bool Back { get; set; } = true;
    public string Qty { get; set; } = item.QtyOut.ToString();
    public decimal Fee { get; set; }
}

/// <summary>A return being filled in. What's out is read when it's opened, and checked again when it's saved.</summary>
public sealed record ReturnForm(int RentalId, string RentalNo, string CustName, DateTime Start, DateTime Due, List<ReturnLine> Lines)
{
    public string Date { get; set; } = "";
    public decimal TotalFee { get; set; }
}

public sealed class ReturnService(Db db, SettingsService settings)
{
    /// <summary>Null if the rental doesn't exist or isn't open.</summary>
    public async Task<ReturnForm?> Open(int rentalId)
    {
        var form = await db.One("usp_Rental_Get", new { RentalID = rentalId }, r => r.Str("StatusCd") != "O" ? null! :
            new ReturnForm(rentalId, r.Str("RentalNo"), r.Str("CustName"), r.Date("StartDate"), r.Date("DueDate"), []));
        if (form == null) return null;
        form.Lines.AddRange(await db.Query("usp_Return_GetOpenItems", new { RentalID = rentalId }, r => new ReturnLine(
            new OpenItem(r.Int("RentalItemID"), r.Str("Descr"), r.Int("QtyOut"), r.Dec("DailyRate"), r.Dec("LateFeePct")))));
        form.Date = Fmt.DateBox(await settings.Today());
        await Recalculate(form);
        return form;
    }

    /// <summary>Works out the late fees for what's checked, as of the return date.</summary>
    public async Task Recalculate(ReturnForm form)
    {
        var date = await CheckDate(form);
        var fees = CheckLines(form).ToDictionary(x => x.Line, x => Fee(form, x.Line, x.Qty, date));
        foreach (var l in form.Lines) l.Fee = fees.GetValueOrDefault(l);
        form.TotalFee = fees.Values.Sum();
    }

    /// <summary>Saves the return, unless someone else returned or extended it first (question 9). True if everything on the rental is back.</summary>
    public async Task<bool> Complete(ReturnForm form)
    {
        var date = await CheckDate(form);
        var lines = CheckLines(form);
        if (lines.Count == 0) throw new RuleException("Nothing checked.");
        return await db.Together(async () =>
        {
            await db.LockRental(form.RentalId);
            var now = await Open(form.RentalId) ?? throw new ChangedException("Someone else already returned this rental.");
            var stillOut = now.Lines.ToDictionary(l => l.Item.RentalItemId, l => l.Item.QtyOut);
            if (now.Due != form.Due || lines.Any(l => stillOut.GetValueOrDefault(l.Line.Item.RentalItemId) != l.Line.Item.QtyOut))
                throw new ChangedException("Someone else changed this rental. Check what's still out and try again.");
            // One line at a time, because the stock trigger only handles one row
            foreach (var (line, qty) in lines)
                await db.Exec("usp_Return_Item", new { RentalItemID = line.Item.RentalItemId, Qty = qty, LateFee = Fee(form, line, qty, date) });
            await db.Exec("usp_Return_Complete", new { RentalID = form.RentalId, ReturnDate = date });
            return await db.One("usp_Rental_Get", new { RentalID = form.RentalId }, r => r.Str("StatusCd")) == "R";
        });
    }

    public Task<List<ItemLateFee>> Fees(int rentalId) => db.Query("usp_LateFee_GetByRental", new { RentalID = rentalId },
        r => new ItemLateFee(r.Str("Descr"), r.Int("ReturnedQty"), r.Dec("LateFee")));

    private static decimal Fee(ReturnForm form, ReturnLine line, int qty, DateTime date) =>
        LateFee.For(LateFee.DaysLate(form.Due, date), line.Item.DailyRate, line.Item.LateFeePct, qty);

    private async Task<DateTime> CheckDate(ReturnForm form)
    {
        var date = Typed.Date(form.Date) ?? throw new RuleException("Enter a valid return date.");
        if (date < form.Start || date > await settings.Today())
            throw new RuleException("Return date must be between the start date and today.");
        return date;
    }

    private static List<(ReturnLine Line, int Qty)> CheckLines(ReturnForm form)
    {
        var ok = new List<(ReturnLine, int)>();
        for (var i = 0; i < form.Lines.Count; i++)
        {
            var l = form.Lines[i];
            if (!l.Back) continue;
            if (Typed.Whole(l.Qty) is not { } qty || qty < 1 || qty > l.Item.QtyOut)
                throw new RuleException($"Check the quantity on line {i + 1}.");
            ok.Add((l, qty));
        }
        return ok;
    }
}
