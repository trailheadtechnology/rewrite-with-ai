namespace RentalTrack.Core;

public sealed record DashCounts(int OpenRentals, int Overdue, int ToInvoice, decimal OpenAr, int InShop);
public sealed record Activity(DateTime Date, string Text);
public sealed record RentalOut(int RentalId, string RentalNo, string CustName, string Equipment, int QtyOut, DateTime Start, DateTime Due, decimal Amount);
public sealed record OverdueItem(int RentalId, string RentalNo, string CustName, string Phone, string Equipment, int Qty, DateTime Due, int DaysLate, decimal LateFee);
public sealed record RevenueMonth(int Year, int Month, int Invoices, decimal Rental, decimal Discount, decimal Late, decimal Damage, decimal Tax, decimal Total);
public sealed record AgingRow(int CustomerId, string CustName, decimal Current, decimal To30, decimal To60, decimal Over60, decimal Total);
public sealed record AgingInvoice(int Id, string InvoiceNo, DateTime Date, DateTime Due, int DaysPast, decimal Balance);

public sealed record EquipmentUse(string Category, string Equipment, int Owned, int OnHand, int Rentals90)
{
    public int Out => Owned - OnHand;
    private decimal? Used => Owned == 0 ? null : (decimal)Out / Owned;
    public string UsedText => Used?.ToString("P1", Fmt.Culture) ?? "";
    /// <summary>Three quarters or more is out.</summary>
    public bool Busy => Owned > 0 && Used >= 0.75m;
}

public sealed class ReportService(Db db, SettingsService settings)
{
    public async Task<DashCounts> Counts(int branchId) => (await db.One("usp_Dash_Counts", new { BranchID = branchId }, r => new DashCounts(
        r.Int("OpenRentals"), r.Int("Overdue"), r.Int("ToInvoice"), r.Dec("OpenAR"), r.Int("InShop"))))!;

    public Task<List<Activity>> RecentActivity() => db.Query("usp_Dash_RecentActivity", null, r => new Activity(r.Date("ActDate"), r.Str("Msg")));

    /// <summary>Branch 0 is every branch.</summary>
    public Task<List<RentalOut>> RentalsOut(int branchId) => db.QuerySql("""
        SELECT r.RentalID, r.RentalNo, c.CustName, e.Descr, i.Qty - i.ReturnedQty AS QtyOut, r.StartDate, r.DueDate, i.LineAmt
        FROM Rentals r WITH (NOLOCK)
        INNER JOIN RentalItems i WITH (NOLOCK) ON i.RentalID = r.RentalID
        INNER JOIN Customers c ON c.CustomerID = r.CustomerID
        INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
        WHERE r.StatusCd = 'O' AND i.ReturnedQty < i.Qty AND (@br = 0 OR r.BranchID = @br)
        ORDER BY r.DueDate, r.RentalNo, i.RentalItemID
        """, new { br = branchId }, r => new RentalOut(
        r.Int("RentalID"), r.Str("RentalNo"), r.Str("CustName"), r.Str("Descr"), r.Int("QtyOut"), r.Date("StartDate"), r.Date("DueDate"), r.Dec("LineAmt")));

    /// <summary>With what the late fee would be if it all came back today.</summary>
    public Task<List<OverdueItem>> Overdue(int branchId) => db.Query("rpt_Overdue", new { BranchID = branchId }, r => new OverdueItem(
        r.Int("RentalID"), r.Str("RentalNo"), r.Str("CustName"), r.Str("Phone"), r.Str("Descr"), r.Int("QtyOut"), r.Date("DueDate"), r.Int("DaysLate"),
        LateFee.For(r.Int("DaysLate"), r.Dec("DailyRate"), r.Dec("LateFeePct"), r.Int("QtyOut"))));

    public Task<List<EquipmentUse>> Utilization() => db.QuerySql("""
        SELECT c.CatName, e.Descr, SUM(s.QtyOwned) AS Owned, SUM(s.QtyOnHand) AS OnHand,
            (SELECT COUNT(*) FROM RentalItems i WITH (NOLOCK) INNER JOIN Rentals r WITH (NOLOCK) ON r.RentalID = i.RentalID
              WHERE i.EquipmentID = e.EquipmentID AND r.StatusCd <> 'C' AND r.StartDate >= DATEADD(day, -90, dbo.fnBizDate())) AS Cnt90
        FROM Equipment e INNER JOIN EquipmentCategories c ON c.CategoryID = e.CategoryID
        INNER JOIN InventoryStock s WITH (NOLOCK) ON s.EquipmentID = e.EquipmentID
        WHERE e.IsActive = 1 GROUP BY c.CatName, e.Descr, e.EquipmentID ORDER BY c.CatName, e.Descr
        """, null, r => new EquipmentUse(r.Str("CatName"), r.Str("Descr"), r.Int("Owned"), r.Int("OnHand"), r.Int("Cnt90")));

    /// <summary>The first of this month to today.</summary>
    public async Task<(DateTime From, DateTime To)> ThisMonth()
    {
        var today = await settings.Today();
        return (new DateTime(today.Year, today.Month, 1), today);
    }

    /// <summary>By invoice date, without void invoices. Credit memos aren't taken off.</summary>
    public Task<List<RevenueMonth>> Revenue(CurrentUser user, DateTime from, DateTime to, int branchId)
    {
        user.MustBeManager();
        return db.QuerySql("""
            SELECT YEAR(i.InvoiceDate) AS Y, MONTH(i.InvoiceDate) AS M, COUNT(*) AS Cnt, SUM(i.RentalAmt) AS A1, SUM(i.DiscountAmt) AS A2,
                SUM(i.LateFeeAmt) AS A3, SUM(i.DamageAmt) AS A4, SUM(i.TaxAmt) AS A5, SUM(i.TotalAmt) AS A6
            FROM Invoices i WITH (NOLOCK) INNER JOIN Rentals r WITH (NOLOCK) ON r.RentalID = i.RentalID
            WHERE i.StatusCd <> 'V' AND i.InvoiceDate BETWEEN @d1 AND @d2 AND (@br = 0 OR r.BranchID = @br)
            GROUP BY YEAR(i.InvoiceDate), MONTH(i.InvoiceDate) ORDER BY 1, 2
            """, new { d1 = from, d2 = to, br = branchId }, r => new RevenueMonth(
            r.Int("Y"), r.Int("M"), r.Int("Cnt"), r.Dec("A1"), r.Dec("A2"), r.Dec("A3"), r.Dec("A4"), r.Dec("A5"), r.Dec("A6")));
    }

    /// <summary>What's owed now, by how late it is on the date given.</summary>
    public Task<List<AgingRow>> Aging(CurrentUser user, DateTime asOf)
    {
        user.MustBeManager();
        return db.Query("rpt_Aging", new { AsOf = asOf }, r => new AgingRow(
            r.Int("CustomerID"), r.Str("CustName"), r.Dec("CurrentAmt"), r.Dec("D30"), r.Dec("D60"), r.Dec("D90"), r.Dec("TotalDue")));
    }

    public Task<List<AgingInvoice>> AgingDetail(CurrentUser user, int customerId, DateTime asOf)
    {
        user.MustBeManager();
        return db.Query("rpt_AgingDetail", new { CustomerID = customerId, AsOf = asOf }, r => new AgingInvoice(
            r.Int("InvoiceID"), r.Str("InvoiceNo"), r.Date("InvoiceDate"), r.Date("DueDate"), r.Int("DaysPast"), r.Dec("Balance")));
    }
}
