namespace RentalTrack.Core;

/// <summary>What an invoice adds up to. Damage is never discounted or taxed. usp_Invoice_CalcTotals does the same when it's saved.</summary>
public sealed record InvoiceTotals(decimal Rental, decimal Discount, decimal Late, decimal Damage, decimal Tax)
{
    public decimal Total => Rental - Discount + Late + Damage + Tax;

    /// <summary>The discount is 5 for 5%. The tax rate is 0.06 for 6%.</summary>
    public static InvoiceTotals For(decimal rental, decimal late, decimal damage, decimal discountPct, decimal taxRate)
    {
        var discount = Round.HalfUp(rental * discountPct / 100);
        return new(rental, discount, late, damage, Round.HalfUp((rental - discount + late) * taxRate));
    }
}

public sealed record ReadyRental(int Id, string RentalNo, string CustName, DateTime? Returned, decimal Charges);
public sealed record DraftLine(string Type, string Descr, int Qty, decimal Amount);
/// <summary>An invoice before it's created.</summary>
public sealed record InvoiceDraft(int RentalId, string RentalNo, string CustName, List<DraftLine> Lines, InvoiceTotals Totals)
{
    public bool SameAs(InvoiceDraft other) => Totals == other.Totals && Lines.SequenceEqual(other.Lines);
}

public sealed record InvoiceRow(int Id, string InvoiceNo, string CustName, string RentalNo, DateTime Date, decimal Total, decimal Balance, string StatusCd);
public sealed record InvoiceLine(int Num, string Descr, int Qty, decimal Amount);
public sealed record PaymentRow(int Id, DateTime Date, decimal Amount, string Method, string Ref);
public sealed record CreditRow(string No, DateTime Date, decimal Amount, string Reason);
public sealed record BillTo(string Branch, string BranchAddress, string BranchCity, string BranchState, string BranchPhone,
    string CustName, string Address, string City, string State, string Zip);

public sealed record Invoice(int Id, string InvoiceNo, int CustomerId, string CustName, int RentalId, string RentalNo, DateTime Date, DateTime Due, string StatusCd,
    decimal Rental, decimal Discount, decimal Late, decimal Damage, decimal Tax, decimal Total, decimal Paid, string Po)
{
    public decimal Balance => Total - Paid;
    /// <summary>The percent it was made with (question 21). The database only keeps the amounts.</summary>
    public decimal DiscountPct => Rental == 0 ? 0 : Discount / Rental * 100;
    public bool IsOpen => StatusCd == "O";
    public string Status => StatusCd switch { "O" => "Open", "P" => "Paid", _ => "Void" };
    public bool CanCredit(CurrentUser user) => IsOpen && user.IsManager;
    public bool CanVoid(CurrentUser user) => IsOpen && Paid == 0 && user.IsManager;
}

/// <summary>A credit memo being filled in, with the balance as it was when it was opened.</summary>
public sealed record CreditForm(int InvoiceId, string InvoiceNo, decimal Balance)
{
    public string Amount { get; set; } = "";
    public string Reason { get; set; } = "";
}

public sealed class InvoiceService(Db db, RentalService rentals, DamageService damage)
{
    public Task<List<ReadyRental>> Ready() => db.Query("usp_Rental_ReadyToInvoice", null, r => new ReadyRental(
        r.Int("RentalID"), r.Str("RentalNo"), r.Str("CustName"), r.DateOrNull("ReturnDate"), r.Dec("RentalAmt") + r.Dec("LateFee") + r.Dec("DamageTotal")));

    /// <summary>Null if there's no such rental.</summary>
    public async Task<InvoiceDraft?> Draft(int rentalId)
    {
        if (await rentals.Get(rentalId) is not { } rental) return null;
        if (!rental.IsReturned) throw new RuleException($"Rental {rental.RentalNo} is not ready to invoice.");
        var lines = new List<DraftLine>();
        foreach (var i in await rentals.Items(rentalId))
        {
            lines.Add(new("R", i.Descr, i.Qty, i.Amount));
            if (i.LateFee > 0) lines.Add(new("L", "Late fee - " + i.Descr, 1, i.LateFee));
        }
        lines.AddRange((await damage.List(rentalId)).Select(d => new DraftLine("D", $"Damage - {d.Type}, {d.Equipment}", 1, d.Charge)));
        decimal Sum(string type) => lines.Where(l => l.Type == type).Sum(l => l.Amount);
        // No rate for the state means no tax
        var rate = Convert.ToDecimal(await db.Scalar("usp_Invoice_GetTaxRate", new { RentalID = rentalId }) ?? 0m);
        return new(rentalId, rental.RentalNo, rental.CustName, lines, InvoiceTotals.For(Sum("R"), Sum("L"), Sum("D"), rental.DiscountPct, rate));
    }

    /// <summary>Gives back the new invoice's id. If charges changed since the preview, the user has to see them first (question 10).</summary>
    public Task<int> Create(CurrentUser user, InvoiceDraft draft) => db.Together(async () =>
    {
        await db.LockRental(draft.RentalId);
        if ((await rentals.Get(draft.RentalId))?.IsReturned != true) throw new RuleException("This rental has already been invoiced.");
        if (!draft.SameAs((await Draft(draft.RentalId))!))
            throw new ChangedException("The charges have changed. Check them, then click Create Invoice again.");
        var id = Convert.ToInt32(await db.Scalar("usp_Invoice_Create", new { RentalID = draft.RentalId, EmpID = user.EmpId }));
        foreach (var l in draft.Lines)
            await db.Exec("usp_InvoiceLine_Insert", new { InvoiceID = id, LineType = l.Type, l.Descr, l.Qty, Amt = l.Amount });
        await db.Exec("usp_Invoice_CalcTotals", new { InvoiceID = id });
        return id;
    });

    /// <summary>The newest 200 that match.</summary>
    public Task<List<InvoiceRow>> List(string search) => db.Query("usp_Invoice_GetList", new { Search = search.Trim().OrNull() }, r => new InvoiceRow(
        r.Int("InvoiceID"), r.Str("InvoiceNo"), r.Str("CustName"), r.Str("RentalNo"), r.Date("InvoiceDate"), r.Dec("TotalAmt"), r.Dec("Balance"), r.Str("StatusCd")));

    /// <summary>The invoice a rental is on now. Void ones don't count.</summary>
    public async Task<(int Id, string No)?> ForRental(int rentalId)
    {
        var list = await db.Query("usp_Invoice_GetByRental", new { RentalID = rentalId }, r => (r.Int("InvoiceID"), r.Str("InvoiceNo")));
        return list.Count > 0 ? list[0] : null;
    }

    public Task<Invoice?> Get(int id) => db.One("usp_Invoice_Get", new { InvoiceID = id }, r => new Invoice(
        id, r.Str("InvoiceNo"), r.Int("CustomerID"), r.Str("CustName"), r.Int("RentalID"), r.Str("RentalNo"), r.Date("InvoiceDate"), r.Date("DueDate"), r.Str("StatusCd"),
        r.Dec("RentalAmt"), r.Dec("DiscountAmt"), r.Dec("LateFeeAmt"), r.Dec("DamageAmt"), r.Dec("TaxAmt"), r.Dec("TotalAmt"), r.Dec("AmtPaid"), r.Str("PONumber")));

    public Task<List<InvoiceLine>> Lines(int id) => db.Query("usp_InvoiceLines_Get", new { InvoiceID = id }, r => new InvoiceLine(
        r.Int("LineNum"), r.Str("Descr"), r.Int("Qty"), r.Dec("Amt")));

    public Task<List<PaymentRow>> Payments(int id) => db.Query("usp_Payment_ListByInvoice", new { InvoiceID = id }, r => new PaymentRow(
        r.Int("PaymentID"), r.Date("PayDate"), r.Dec("Amt"), r.Str("PayMethod"), r.Str("RefNo")));

    public Task<List<CreditRow>> Credits(int id) => db.Query("usp_CreditMemo_ListByInvoice", new { InvoiceID = id }, r => new CreditRow(
        r.Str("CMNo"), r.Date("CMDate"), r.Dec("Amt"), r.Str("Reason")));

    public async Task<BillTo> BillTo(int id) => (await db.One("usp_Invoice_GetBillTo", new { InvoiceID = id }, r => new BillTo(
        r.Str("BranchName"), r.Str("BranchAddr"), r.Str("BranchCity"), r.Str("BranchState"), r.Str("BranchPhone"),
        r.Str("CustName"), r.Str("Addr1"), r.Str("City"), r.Str("State"), r.Str("Zip"))))!;

    /// <summary>Keeps the date it was first printed.</summary>
    public Task MarkPrinted(int id) => db.Exec("usp_Invoice_MarkPrinted", new { InvoiceID = id });

    /// <summary>Any date, on any invoice.</summary>
    public async Task ChangeDueDate(CurrentUser user, int id, string date)
    {
        user.MustBeManager();
        await db.Exec("usp_Invoice_UpdateDueDate", new { InvoiceID = id, DueDate = Typed.Date(date) ?? throw new RuleException("Bad date.") });
    }

    /// <summary>The rental can be invoiced again after this.</summary>
    public async Task Void(CurrentUser user, int id)
    {
        user.MustBeManager();
        if (Convert.ToInt32(await db.Scalar("usp_Invoice_Void", new { InvoiceID = id })) != 1)
            throw new RuleException("Can't void an invoice with payments.");
    }

    public async Task Credit(CurrentUser user, CreditForm form)
    {
        user.MustBeManager();
        if (Typed.Number(form.Amount) is not { } amount || amount <= 0 || amount > form.Balance)
            throw new RuleException("Credit must be between zero and the balance.");
        Typed.WholeCents(amount);
        if (form.Reason.Trim() == "") throw new RuleException("Enter a reason.");
        await db.Together(async () =>
        {
            await db.CheckBalance(form.InvoiceId, form.InvoiceNo, form.Balance);
            await db.Exec("usp_CreditMemo_Insert", new { InvoiceID = form.InvoiceId, Amt = amount, form.Reason, EmpID = user.EmpId });
        });
    }
}

internal static class Balances
{
    /// <summary>
    /// Question 8: refuses if the balance isn't what the page showed, so the same amount isn't taken twice.
    /// Others who want to change this invoice's payments wait until this step is done.
    /// </summary>
    public static async Task CheckBalance(this Db db, int invoiceId, string invoiceNo, decimal shown)
    {
        var now = await db.ScalarSql("SELECT TotalAmt - AmtPaid FROM Invoices WITH (UPDLOCK, HOLDLOCK) WHERE InvoiceID = @invoiceId AND StatusCd = 'O'", new { invoiceId });
        if (now is not decimal balance || balance != shown)
            throw new ChangedException($"Someone else changed what's owed on {invoiceNo}. Check the balance and try again.");
    }
}

public sealed record RecentPayment(DateTime Date, int InvoiceId, string InvoiceNo, decimal Amount, string Method, string Ref);

/// <summary>An unpaid invoice, with the balance when the page was opened, and what's typed next to it.</summary>
public sealed record OpenInvoice(int Id, string InvoiceNo, DateTime Due, decimal Total, decimal Balance)
{
    public string Pay { get; set; } = "";
}

public sealed class PaymentService(Db db)
{
    public static readonly string[] Methods = ["Check", "Card", "Cash", "ACH"];

    public Task<List<OpenInvoice>> Open(int customerId) => db.Query("usp_Invoice_OpenByCustomer", new { CustomerID = customerId }, r => new OpenInvoice(
        r.Int("InvoiceID"), r.Str("InvoiceNo"), r.Date("DueDate"), r.Dec("TotalAmt"), r.Dec("Balance")));

    public Task<List<RecentPayment>> Recent(int customerId) => db.Query("usp_Payment_RecentByCustomer", new { CustomerID = customerId }, r => new RecentPayment(
        r.Date("PayDate"), r.Int("InvoiceID"), r.Str("InvoiceNo"), r.Dec("Amt"), r.Str("PayMethod"), r.Str("RefNo")));

    /// <summary>One payment for each invoice with an amount. Nothing is saved unless every amount is right.</summary>
    public async Task Post(CurrentUser user, List<OpenInvoice> invoices, string method, string reference)
    {
        var pay = new List<(OpenInvoice Invoice, decimal Amount)>();
        foreach (var i in invoices.Where(i => i.Pay.Trim() != ""))
        {
            if (Typed.Number(i.Pay.Trim()) is not { } amount || amount <= 0) throw new RuleException("Amounts must be more than zero.");
            if (amount > i.Balance) throw new RuleException("Payment is more than the balance.");
            pay.Add((i, Typed.WholeCents(amount)));
        }
        if (pay.Count == 0) throw new RuleException("Enter an amount.");
        await db.Together(async () =>
        {
            foreach (var (i, _) in pay.OrderBy(p => p.Invoice.Id)) await db.CheckBalance(i.Id, i.InvoiceNo, i.Balance);
            foreach (var (i, amount) in pay)
                await db.Exec("usp_Payment_Insert", new { InvoiceID = i.Id, Amt = amount, PayMethod = method, RefNo = reference, EmpID = user.EmpId });
        });
    }

    /// <summary>Deletes the payment and opens the invoice again if it's no longer paid.</summary>
    public async Task Reverse(CurrentUser user, int paymentId)
    {
        user.MustBeManager();
        await db.Exec("usp_Payment_Delete", new { PaymentID = paymentId });
    }
}
