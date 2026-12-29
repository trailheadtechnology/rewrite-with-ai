namespace RentalTrack.Core;

public sealed record EquipmentChoice(int Id, string Descr, decimal Daily, int OnHand);

public sealed class CartItem(int equipmentId, string descr, decimal daily, decimal weekly)
{
    public int EquipmentId => equipmentId;
    public string Descr => descr;
    /// <summary>The rates when it was added.</summary>
    public decimal Daily => daily;
    public decimal Weekly => weekly;
    public int Qty { get; set; }
}

/// <summary>A new rental, before it's created.</summary>
public sealed class RentalCart
{
    public int CustomerId { get; set; }
    public string CustName { get; set; } = "";
    public int BranchId { get; set; }
    public DateTime Start { get; set; }
    public DateTime Due { get; set; }
    public string Po { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<CartItem> Items { get; } = [];

    public int Days => RentalPrice.Days(Start, Due);
    public decimal Amount(CartItem item) => RentalPrice.For(Days, item.Daily, item.Weekly, item.Qty);
    public decimal Total => Items.Sum(Amount);
}

/// <summary>What's typed on the first page of a new rental.</summary>
public sealed class NewRentalForm
{
    public int CustomerId { get; set; }
    public int BranchId { get; set; }
    public string Start { get; set; } = "";
    public string Due { get; set; } = "";
    public string Po { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class NewRentalService(Db db, SettingsService settings, CustomerService customers)
{
    /// <summary>Question 28: any start date is allowed, but one that isn't today gets a warning. Empty if there's nothing to say.</summary>
    public async Task<string> StartWarning(RentalCart cart) =>
        cart.Start.Date == await settings.Today() ? "" : $"Check the start date. {Fmt.Date(cart.Start)} isn't today.";

    /// <summary>Checks the customer and dates. Keeps the equipment already picked, unless the branch changed.</summary>
    public async Task<RentalCart> Begin(CurrentUser user, NewRentalForm form, RentalCart? cart)
    {
        if (form.CustomerId == 0) throw new RuleException("Select a customer.");
        if (Typed.Date(form.Start) is not { } start || Typed.Date(form.Due) is not { } due) throw new RuleException("Enter valid dates.");
        if (due <= start) throw new RuleException("Due date must be after start date.");
        // Managers too. Only an extension lets a manager go past it.
        var max = await settings.MaxRentalDays();
        if (RentalPrice.Days(start, due) > max) throw new RuleException($"Rental is longer than the maximum of {max} days.");
        var customer = await customers.Get(form.CustomerId) ?? throw new RuleException("Select a customer.");
        if (customer.OnHold && !user.IsManager) throw new RuleException("Customer is on hold. A manager has to write this rental.");

        cart ??= new RentalCart();
        if (cart.BranchId != form.BranchId) cart.Items.Clear();
        (cart.CustomerId, cart.CustName, cart.BranchId) = (customer.Id, customer.Name, form.BranchId);
        (cart.Start, cart.Due, cart.Po, cart.Notes) = (start, due, form.Po.Trim(), form.Notes.Trim());
        return cart;
    }

    public Task<List<EquipmentChoice>> Equipment(int branchId, int categoryId) => db.Query("usp_Equip_ListForRental", new { BranchID = branchId, CategoryID = categoryId },
        r => new EquipmentChoice(r.Int("EquipmentID"), r.Str("Descr"), r.Dec("DailyRate"), r.Int("QtyOnHand")));

    public async Task Add(RentalCart cart, int equipmentId, string qtyText)
    {
        if (Typed.Whole(qtyText) is not { } qty || qty < 1) throw new RuleException("Enter a quantity.");
        if (equipmentId == 0) throw new RuleException("No equipment selected.");
        var item = cart.Items.Find(i => i.EquipmentId == equipmentId);
        var available = await Available(equipmentId, cart.BranchId);
        if ((long)qty + (item?.Qty ?? 0) > available) throw new RuleException($"Only {available} available.");
        if (item == null)
        {
            item = (await db.One("sp_GetEquipRates", new { EquipID = equipmentId },
                r => new CartItem(equipmentId, r.Str("Descr"), r.Dec("DailyRate"), r.Dec("WeeklyRate"))))!;
            cart.Items.Add(item);
        }
        item.Qty += qty;
    }

    /// <summary>Checks credit and stock again, then saves. Gives back the new rental's id.</summary>
    public async Task<int> Create(CurrentUser user, RentalCart cart)
    {
        if (!user.IsManager && !(await customers.Credit(cart.CustomerId)).Covers(cart.Total))
            throw new RuleException("This rental puts the customer over their credit limit. A manager has to write it.");
        foreach (var i in cart.Items)
            if (i.Qty > await Available(i.EquipmentId, cart.BranchId)) throw new RuleException($"{i.Descr} is no longer available.");

        var id = Convert.ToInt32(await db.Scalar("usp_Rental_Insert", new
        {
            CustomerID = cart.CustomerId, BranchID = cart.BranchId, EmpID = user.EmpId, StartDate = cart.Start, DueDate = cart.Due,
            PONumber = cart.Po.OrNull(), Notes = cart.Notes.OrNull(), RentalAmt = cart.Total
        }));
        // One item at a time, because the stock trigger only handles one row
        foreach (var i in cart.Items)
            await db.Exec("usp_RentalItem_Insert", new
            {
                RentalID = id, EquipmentID = i.EquipmentId, i.Qty, DailyRate = i.Daily, WeeklyRate = i.Weekly, LineAmt = cart.Amount(i)
            });
        return id;
    }

    private async Task<int> Available(int equipmentId, int branchId) =>
        Convert.ToInt32(await db.Scalar("usp_CheckAvailability", new { EquipmentID = equipmentId, BranchID = branchId }));
}
