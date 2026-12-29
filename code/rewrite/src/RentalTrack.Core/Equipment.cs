namespace RentalTrack.Core;

public sealed record Category(int Id, string Name, decimal Daily, decimal Weekly, decimal LateFeePct)
{
    /// <summary>5 for 5%. It's saved as 0.05.</summary>
    public string LateFeeText => Fmt.Percent(LateFeePct * 100);
}

public sealed record EquipmentRow(int Id, string Code, string Descr, string Category, decimal Daily, decimal Weekly, int Owned, int OnHand, bool Active);
public sealed record EquipmentDetail(int Id, string Code, string Descr, int CategoryId, decimal Daily, decimal Weekly, decimal Replacement);
public sealed record ShopHistory(DateTime Opened, DateTime? Closed, string Work, decimal? Cost);
public sealed record BranchStock(string Branch, int Owned, int OnHand);
public sealed record StockChange(DateTime Date, string Branch, int Change, string Reason, string RentalNo);
public sealed record EquipmentName(int Id, string Name);

/// <summary>What's typed on the equipment page.</summary>
public sealed class EquipmentForm
{
    public string Code { get; set; } = "";
    public string Descr { get; set; } = "";
    public int CategoryId { get; set; }
    public string Daily { get; set; } = "";
    public string Weekly { get; set; } = "";
    public string Replacement { get; set; } = "";
}

public sealed class EquipmentService(Db db, SettingsService settings)
{
    public Task<List<EquipmentRow>> List(int categoryId, string search, bool showInactive) => db.Query("usp_Equip_List",
        new { CategoryID = categoryId, Search = search.Trim().OrNull(), ShowInactive = showInactive }, r => new EquipmentRow(
            r.Int("EquipmentID"), r.Str("EquipCode"), r.Str("Descr"), r.Str("CatName"), r.Dec("DailyRate"), r.Dec("WeeklyRate"), r.Int("Owned"), r.Int("OnHand"), r.Bool("IsActive")));

    public Task<EquipmentDetail?> Get(int id) => db.One("usp_Equip_Get", new { EquipmentID = id }, r => new EquipmentDetail(
        id, r.Str("EquipCode"), r.Str("Descr"), r.Int("CategoryID"), r.Dec("DailyRate"), r.Dec("WeeklyRate"), r.Dec("ReplacementValue")));

    public Task<List<BranchStock>> Stock(int id) => db.Query("usp_Stock_GetByEquip", new { EquipmentID = id }, r => new BranchStock(
        r.Str("BranchName"), r.Int("QtyOwned"), r.Int("QtyOnHand")));

    public Task<List<ShopHistory>> ShopHistory(int id) => db.Query("usp_Maint_HistoryByEquip", new { EquipmentID = id }, r => new ShopHistory(
        r.Date("OpenDate"), r.DateOrNull("CloseDate"), r.Str("Descr"), r.Str("Cost") == "" ? null : r.Dec("Cost")));

    /// <summary>Adds it if the id is 0, with no stock at any branch. Gives back the id.</summary>
    public async Task<int> Save(CurrentUser user, int id, EquipmentForm f)
    {
        user.MustBeManager();
        var (code, descr) = (f.Code.Trim(), f.Descr.Trim());
        if (code == "" || descr == "") throw new RuleException("Code and description are required.");
        if (Typed.Number(f.Daily) is not { } daily || Typed.Number(f.Weekly) is not { } weekly || Typed.Number(f.Replacement) is not { } replacement)
            throw new RuleException("Rates and replacement value must be numbers.");
        if (daily < 0 || weekly < 0 || replacement < 0) throw new RuleException("Rates and replacement value can't be negative.");
        // Question 29. Inactive equipment counts too. Equipment that already shares a code can still be saved with it.
        if (!string.Equals(code, id == 0 ? null : (await Get(id))?.Code, StringComparison.OrdinalIgnoreCase)
            && Convert.ToInt32(await db.ScalarSql("SELECT COUNT(*) FROM Equipment WHERE EquipCode = @code AND EquipmentID <> @id", new { code, id })) > 0)
            throw new RuleException("That code is already used.");
        if (id != 0)
        {
            await db.Exec("usp_Equip_Update", new
            {
                EquipmentID = id, EquipCode = code, Descr = descr, CategoryID = f.CategoryId, DailyRate = daily, WeeklyRate = weekly, ReplacementValue = replacement
            });
            return id;
        }
        id = Convert.ToInt32(await db.Scalar("usp_Equip_Insert", new
        {
            EquipCode = code, Descr = descr, CategoryID = f.CategoryId, DailyRate = daily, WeeklyRate = weekly, ReplacementValue = replacement
        }));
        foreach (var b in await settings.Branches())
            await db.Exec("usp_Stock_InitBranch", new { EquipmentID = id, BranchID = b.Id, Qty = 0 });
        return id;
    }

    public async Task Deactivate(CurrentUser user, int id)
    {
        user.MustBeManager();
        if (Convert.ToInt32(await db.Scalar("usp_Equip_Deactivate", new { EquipmentID = id })) == 0) throw new RuleException("Equipment is out on a rental.");
    }

    public async Task Reactivate(CurrentUser user, int id)
    {
        user.MustBeManager();
        await db.Exec("usp_Equip_Reactivate", new { EquipmentID = id });
    }
}

public sealed class CategoryService(Db db)
{
    public Task<List<Category>> List() => db.Query("usp_Category_List", null, r => new Category(
        r.Int("CategoryID"), r.Str("CatName"), r.Dec("DefDailyRate"), r.Dec("DefWeeklyRate"), r.Dec("LateFeePct")));

    public async Task Add(CurrentUser user, string name, string daily, string weekly, string lateFee)
    {
        user.MustBeManager();
        if (name.Trim() == "" || Rates(daily, weekly, lateFee) is not { } r) throw new RuleException("Fill in every field.");
        await Save(0, name.Trim(), r);
    }

    public async Task Update(CurrentUser user, int id, string name, string daily, string weekly, string lateFee)
    {
        user.MustBeManager();
        await Save(id, name, Rates(daily, weekly, lateFee) ?? throw new RuleException("Rates must be numbers."));
    }

    public async Task Delete(CurrentUser user, int id)
    {
        user.MustBeManager();
        if (Convert.ToInt32(await db.Scalar("usp_Category_Delete", new { CategoryID = id })) == 0) throw new RuleException("Category has equipment in it.");
    }

    /// <summary>Copies the category's rates to all its active equipment.</summary>
    public async Task ApplyRates(CurrentUser user, int id)
    {
        user.MustBeManager();
        await db.Exec("usp_Category_ApplyRates", new { CategoryID = id });
    }

    private static (decimal Daily, decimal Weekly, decimal LateFee)? Rates(string daily, string weekly, string lateFee) =>
        Typed.Number(daily) is not { } d || Typed.Number(weekly) is not { } w || Typed.Number(lateFee) is not { } l ? null
        : d < 0 || w < 0 || l < 0 ? throw new RuleException("Rates and late fee can't be negative.")
        : (d, w, l / 100);

    private Task Save(int id, string name, (decimal Daily, decimal Weekly, decimal LateFee) r) => db.Exec("usp_Category_Save", new
    {
        CategoryID = id, CatName = name, DefDailyRate = r.Daily, DefWeeklyRate = r.Weekly, LateFeePct = r.LateFee
    });
}

public sealed class StockService(Db db)
{
    /// <summary>Active equipment, by code.</summary>
    public Task<List<EquipmentName>> Equipment() => db.QuerySql("SELECT EquipmentID, EquipCode + ' ' + Descr AS D FROM Equipment WHERE IsActive = 1 ORDER BY EquipCode",
        null, r => new EquipmentName(r.Int("EquipmentID"), r.Str("D")));

    /// <summary>The last 30 changes at every branch.</summary>
    public Task<List<StockChange>> Log(int equipmentId) => db.Query("usp_InvLog_List", new { EquipmentID = equipmentId }, r => new StockChange(
        r.Date("LogDate"), r.Str("BranchName"), r.Int("QtyChange"), r.Str("Reason"), r.Str("RentalNo")));

    public async Task<int> OnHand(int equipmentId, int branchId) =>
        Convert.ToInt32(await db.Scalar("usp_CheckAvailability", new { EquipmentID = equipmentId, BranchID = branchId }));

    /// <summary>Changes what the branch owns and has on hand by the same number.</summary>
    public async Task Adjust(CurrentUser user, int equipmentId, int branchId, string changeText, string reason)
    {
        user.MustBeManager();
        if (Typed.Whole(changeText) is not { } change || change == 0 || reason.Trim() == "") throw new RuleException("Enter a change and a reason.");
        if ((long)await OnHand(equipmentId, branchId) + change < 0) throw new RuleException("That would take stock below zero.");
        await db.Exec("usp_Stock_Adjust", new { EquipmentID = equipmentId, BranchID = branchId, QtyChange = change, Reason = reason });
    }

    public async Task Transfer(CurrentUser user, int equipmentId, int fromBranch, int toBranch, string qtyText)
    {
        user.MustBeManager();
        if (Typed.Whole(qtyText) is not { } qty || qty < 1 || fromBranch == toBranch) throw new RuleException("Enter a quantity and two different branches.");
        if (await OnHand(equipmentId, fromBranch) < qty) throw new RuleException("Not enough on hand.");
        await db.Exec("usp_Stock_Transfer", new { EquipmentID = equipmentId, FromBranch = fromBranch, ToBranch = toBranch, Qty = qty });
    }
}

public sealed record ShopOrder(int Id, DateTime Opened, string Equipment, string Branch, int Qty, string Work, decimal? Cost);

/// <summary>Equipment being repaired. It's owned but not on hand until the order is closed.</summary>
public sealed class ShopService(Db db, StockService stock)
{
    public Task<List<ShopOrder>> List(bool open) => db.Query("usp_Maint_List", new { StatusCd = open ? "O" : "C" }, r => new ShopOrder(
        r.Int("MaintID"), r.Date("OpenDate"), r.Str("EquipDescr"), r.Str("BranchName"), r.Int("Qty"), r.Str("Descr"), r.Str("Cost") == "" ? null : r.Dec("Cost")));

    public Task<List<EquipmentName>> Equipment() => db.QuerySql("SELECT EquipmentID, Descr FROM Equipment WHERE IsActive = 1 ORDER BY Descr",
        null, r => new EquipmentName(r.Int("EquipmentID"), r.Str("Descr")));

    public async Task Send(int equipmentId, int branchId, string qtyText, string work)
    {
        if (Typed.Whole(qtyText) is not { } qty || qty < 1 || work.Trim() == "") throw new RuleException("Enter a quantity and the work needed.");
        if (await stock.OnHand(equipmentId, branchId) < qty) throw new RuleException("Not enough on hand at that branch.");
        await db.Exec("usp_Maint_Open", new { EquipmentID = equipmentId, BranchID = branchId, Qty = qty, Descr = work });
    }

    /// <summary>Puts the equipment back on hand. Does nothing if someone else already closed it.</summary>
    public async Task Close(int id, string costText)
    {
        if (Typed.Number(costText) is not { } cost || cost < 0) throw new RuleException("Enter the cost.");
        await db.Exec("usp_Maint_Close", new { MaintID = id, Cost = cost });
    }
}
