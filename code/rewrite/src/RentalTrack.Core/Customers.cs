namespace RentalTrack.Core;

public sealed record CustomerRow(int Id, string No, string Name, string City, string State, string Phone, decimal CreditLimit, string StatusCd)
{
    public bool OnHold => StatusCd == "H";
}

public sealed record Customer(int Id, string No, string Name, string Address, string City, string State, string Zip, string Phone, string Email,
    decimal CreditLimit, decimal DiscountPct, bool TaxExempt, bool OnHold);

/// <summary>What a customer owes and has out, against their limit.</summary>
public sealed record Credit(decimal Used, decimal Limit, bool OnHold)
{
    public bool Covers(decimal more) => Used + more <= Limit;
}

public sealed record CustomerChoice(int Id, string Name);
public sealed record Balance(decimal Owed, decimal PastDue);
public sealed record Contact(int Id, string Name, string Phone, string Email, bool Primary);
public sealed record CustomerNote(DateTime Date, string By, string Text);
public sealed record PastRental(int Id, string RentalNo, DateTime Start, DateTime Due, string Status, decimal Total);
public sealed record StatementLine(DateTime Date, string Type, string Ref, decimal Amount, decimal Balance);
public sealed record Statement(decimal Opening, List<StatementLine> Lines)
{
    public decimal BalanceDue => Lines.Count > 0 ? Lines[^1].Balance : Opening;
}

/// <summary>What's typed on the customer page.</summary>
public sealed class CustomerForm
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Zip { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Limit { get; set; } = "5000.00";
    public string Discount { get; set; } = "0";
    public bool TaxExempt { get; set; }
    public bool HasName => Name.Trim() != "";
}

public sealed class CustomerService(Db db)
{
    /// <summary>The most anyone can give, and the most counter staff can give.</summary>
    private const decimal MaxDiscount = 25, MaxCounterDiscount = 10;

    /// <summary>Any part of the name, and the start of the city.</summary>
    public Task<List<CustomerRow>> Search(string name, string city = "", string status = "") => db.Query("usp_Customer_Search",
        new { Name = name.Trim(), City = city.Trim(), StatusCd = status }, r => new CustomerRow(
            r.Int("CustomerID"), r.Str("CustNo"), r.Str("CustName"), r.Str("City"), r.Str("State"), r.Str("Phone"), r.Dec("CreditLimit"), r.Str("StatusCd")));

    public Task<List<CustomerChoice>> Choices() => db.Query("usp_Customer_GetList", null, r => new CustomerChoice(r.Int("CustomerID"), r.Str("DisplayName")));

    public Task<Customer?> Get(int id) => db.One("usp_Customer_Get", new { CustomerID = id }, r => new Customer(
        id, r.Str("CustNo"), r.Str("CustName"), r.Str("Addr1"), r.Str("City"), r.Str("State"), r.Str("Zip"), r.Str("Phone"), r.Str("Email"),
        r.Dec("CreditLimit"), r.Dec("DiscountPct"), r.Bool("TaxExempt"), r.Str("StatusCd") == "H"));

    public async Task<Credit> Credit(int id) => (await db.One("usp_Rental_CheckCredit", new { CustomerID = id },
        r => new Credit(r.Dec("Exposure"), r.Dec("CreditLimit"), r.Str("StatusCd") == "H")))!;

    /// <summary>Adds the customer if the id is 0. Gives back the id.</summary>
    public async Task<int> Save(CurrentUser user, int id, CustomerForm f)
    {
        if (!f.HasName) throw new RuleException("Enter a name.");
        var before = id == 0 ? null : await Get(id);
        // Question 12: only managers change the limit and tax exempt. For others they stay what they were, or start at the usual ones.
        var (limitText, exempt) = user.IsManager ? (f.Limit, f.TaxExempt)
            : before != null ? (Fmt.Exact(before.CreditLimit), before.TaxExempt) : (new CustomerForm().Limit, false);
        if (Typed.Number(limitText) is not { } limit || Typed.Number(f.Discount) is not { } discount)
            throw new RuleException("Credit limit and discount must be numbers.");
        if (limit < 0) throw new RuleException("Credit limit can't be negative.");
        if (discount is < 0 or > MaxDiscount) throw new RuleException("Discount can't be more than 25%.");
        // Question 27: not when a manager already gave it and it isn't being changed.
        if (discount > MaxCounterDiscount && discount != before?.DiscountPct && !user.IsManager) throw new RuleException("Discounts over 10% need a manager.");
        var (name, state) = (f.Name.Trim(), f.State.ToUpperInvariant());
        if (id == 0)
            return Convert.ToInt32(await db.Scalar("usp_Customer_Insert", new
            {
                CustName = name, Addr1 = f.Address, f.City, State = state, f.Zip, f.Phone, f.Email, CreditLimit = limit, TaxExempt = exempt, DiscountPct = discount
            }));
        await db.Exec("usp_Customer_Update", new
        {
            CustomerID = id, CustName = name, Addr1 = f.Address, f.City, State = state, f.Zip, f.Phone, f.Email, CreditLimit = limit, TaxExempt = exempt, DiscountPct = discount
        });
        return id;
    }

    public async Task SetHold(CurrentUser user, int id, bool hold)
    {
        user.MustBeManager();
        await db.Exec("usp_Customer_SetHold", new { CustomerID = id, Hold = hold });
    }

    public async Task<Balance> Balance(int id) => (await db.One("usp_Cust_GetBalance", new { CustomerID = id }, r => new Balance(r.Dec("Balance"), r.Dec("PastDue"))))!;

    public Task<List<Contact>> Contacts(int id) => db.Query("usp_CustContact_List", new { CustomerID = id }, r => new Contact(
        r.Int("ContactID"), r.Str("ContactName"), r.Str("Phone"), r.Str("Email"), r.Bool("IsPrimary")));

    public async Task AddContact(int id, string name, string phone, string email, bool primary)
    {
        if (name.Trim() == "") throw new RuleException("Enter the contact's name.");
        await db.Exec("usp_CustContact_Save", new { ContactID = 0, CustomerID = id, ContactName = name, Phone = phone, Email = email, IsPrimary = primary });
    }

    public Task DeleteContact(int contactId) => db.Exec("usp_CustContact_Delete", new { ContactID = contactId });

    public Task<List<CustomerNote>> Notes(int id) => db.Query("usp_CustNote_List", new { CustomerID = id }, r => new CustomerNote(
        r.Date("EnteredDate"), r.Str("EmpCode"), r.Str("NoteText")));

    public async Task AddNote(CurrentUser user, int id, string text)
    {
        if (text.Trim() == "") throw new RuleException("Enter a note.");
        await db.Exec("usp_CustNote_Add", new { CustomerID = id, NoteText = text, EmpID = user.EmpId });
    }

    /// <summary>The last 20.</summary>
    public Task<List<PastRental>> RecentRentals(int id) => db.Query("usp_Rental_HistoryByCustomer", new { CustomerID = id }, r => new PastRental(
        r.Int("RentalID"), r.Str("RentalNo"), r.Date("StartDate"), r.Date("DueDate"), r.Str("StatusDesc"), r.Dec("RentalAmt") + r.Dec("LateFee") + r.Dec("DamageTotal")));

    public async Task<Statement> Statement(int id, string fromText, string toText)
    {
        if (Typed.Date(fromText) is not { } from || Typed.Date(toText) is not { } to) throw new RuleException("Enter valid dates.");
        var (lines, opening) = await db.QueryWithTotal("usp_Cust_Statement", new { CustomerID = id, FromDate = from, ToDate = to }, r => new StatementLine(
            r.Date("TranDate"), r.Str("TranType"), r.Str("RefNo"), r.Dec("Amt"), 0));
        var start = Convert.ToDecimal(opening);
        var balance = start;
        return new(start, lines.ConvertAll(l => l with { Balance = balance += l.Amount }));
    }
}
