namespace RentalTrack.Core;

public sealed record DamageType(int Id, string Descr, decimal DefaultCost);
public sealed record DamageCharge(int Id, string Equipment, string Type, decimal RepairCost, decimal Charge, string Notes);

public sealed class DamageService(Db db)
{
    /// <summary>Repair cost plus 15%. The database lowers it to the replacement value when it's more than that.</summary>
    public static decimal ChargeFor(decimal repairCost) => Round.HalfUp(repairCost * 1.15m);

    public Task<List<DamageType>> Types() => db.Query("usp_DamageType_List", null, r => new DamageType(r.Int("DamageTypeID"), r.Str("DamageDesc"), r.Dec("DefaultCost")));

    public Task<List<DamageCharge>> List(int rentalId) => db.Query("usp_Damage_ListByRental", new { RentalID = rentalId }, r => new DamageCharge(
        r.Int("DamageID"), r.Str("Descr"), r.Str("DamageDesc"), r.Dec("RepairCost"), r.Dec("ChargeAmt"), r.Str("Notes")));

    /// <summary>For showing before it's added. Any number, even zero or less.</summary>
    public static decimal Preview(string cost) => ChargeFor(Typed.Number(cost) ?? throw new RuleException("Enter the repair cost."));

    public async Task Add(CurrentUser user, int rentalId, int rentalItemId, int typeId, string costText, string notes)
    {
        if (Typed.Number(costText) is not { } cost || cost <= 0) throw new RuleException("Enter the repair cost.");
        await db.Exec("usp_Damage_Insert", new
        {
            RentalID = rentalId, RentalItemID = rentalItemId, DamageTypeID = typeId, RepairCost = cost, ChargeAmt = ChargeFor(cost), Notes = notes, EmpID = user.EmpId
        });
    }

    public Task Delete(int id) => db.Exec("usp_Damage_Delete", new { DamageID = id });
}
