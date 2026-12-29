namespace RentalTrack.Core;

public sealed record DamageType(int Id, string Descr, decimal DefaultCost);
public sealed record DamageCharge(int Id, string Equipment, string Type, decimal RepairCost, decimal Charge, string Notes);

/// <summary>What the customer pays for a repair, and whether it was lowered to the limit.</summary>
public sealed record DamagePrice(decimal Charge, bool Lowered)
{
    /// <summary>
    /// Repair cost plus 15%, rounded to the cent. One charge is never more than one unit costs to replace,
    /// and all charges on a line together never more than the whole line (question 7).
    /// </summary>
    public static DamagePrice For(decimal repairCost, decimal replacement, int qty, decimal alreadyCharged)
    {
        var full = Round.HalfUp(repairCost * 1.15m);
        var most = Math.Min(replacement, Math.Max(replacement * qty - alreadyCharged, 0));
        return full > most ? new(most, true) : new(full, false);
    }
}

public sealed class DamageService(Db db, RentalService rentals, SettingsService settings)
{
    public Task<List<DamageType>> Types() => db.Query("usp_DamageType_List", null, r => new DamageType(r.Int("DamageTypeID"), r.Str("DamageDesc"), r.Dec("DefaultCost")));

    public Task<List<DamageCharge>> List(int rentalId) => db.Query("usp_Damage_ListByRental", new { RentalID = rentalId }, r => new DamageCharge(
        r.Int("DamageID"), r.Str("Descr"), r.Str("DamageDesc"), r.Dec("RepairCost"), r.Dec("ChargeAmt"), r.Str("Notes")));

    /// <summary>For showing before it's added. Any number, even zero or less.</summary>
    public Task<DamagePrice> Preview(int rentalItemId, string cost) =>
        Price(rentalItemId, Typed.WholeCents(Typed.Number(cost) ?? throw new RuleException("Enter the repair cost.")));

    public async Task Add(CurrentUser user, int rentalId, int rentalItemId, int typeId, string costText, string notes)
    {
        if (Typed.Number(costText) is not { } cost || cost <= 0) throw new RuleException("Enter the repair cost.");
        Typed.WholeCents(cost);
        await db.Together(async () =>
        {
            await db.LockRental(rentalId);
            var price = await Price(rentalItemId, cost);
            if (price is { Lowered: true, Charge: 0 }) throw new RuleException("This equipment is already charged up to its replacement value.");
            await db.Exec("usp_Damage_Insert", new
            {
                RentalID = rentalId, RentalItemID = rentalItemId, DamageTypeID = typeId, RepairCost = cost, ChargeAmt = price.Charge, Notes = notes, EmpID = user.EmpId
            });
        });
    }

    public async Task Delete(CurrentUser user, int rentalId, int id)
    {
        if ((await rentals.Get(rentalId))?.CanDeleteDamage(user, await settings.Today()) != true) user.MustBeManager();
        await db.Exec("usp_Damage_Delete", new { DamageID = id });
    }

    private async Task<DamagePrice> Price(int rentalItemId, decimal cost) => (await db.QuerySql("""
        SELECT i.Qty, e.ReplacementValue, ISNULL((SELECT SUM(ChargeAmt) FROM DamageCharges WHERE RentalItemID = i.RentalItemID), 0) AS Charged
        FROM RentalItems i INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID WHERE i.RentalItemID = @rentalItemId
        """, new { rentalItemId }, r => DamagePrice.For(cost, r.Dec("ReplacementValue"), r.Int("Qty"), r.Dec("Charged")))).Single();
}
