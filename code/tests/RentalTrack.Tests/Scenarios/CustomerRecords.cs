using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

public class CustomerRecords(AppFixture fx) : Scenario(fx)
{
    private string Row(int id) => Db.Text($"""
        SELECT CustNo, CustName, Addr1, City, State, Zip, Phone, Email, CreditLimit, TaxExempt, DiscountPct, StatusCd, CreatedDate
        FROM Customers WHERE CustomerID = {id}
        """);

    private const string Hill = "C101 | Hill Roofing | 137 Commerce Dr | Fairmont | MI | 00101 | 555-0101 | office1@example.com | 15000.0000 | 0 | 0.0000 | A | 2008-03-16";

    [Fact]
    public async Task Search_by_name_city_and_status()
    {
        Db.Exec("UPDATE Customers SET StatusCd = 'H' WHERE CustomerID = 10");
        await App.SignIn("CTR1");
        await App.Open(Screen.Customers);
        Assert.Equal(60, (await App.Table(Ui.Customers.List)).Rows.Count());
        await App.Set(Ui.Customers.Name, "marlow");
        await App.Press(Ui.Customers.Go);
        var t = await App.Table(Ui.Customers.List);
        Assert.Equal(["Number", "Name", "City", "State", "Phone", "Credit Limit", "Status", ""], t.Headers);
        Assert.Equal("Marlow Builders, Marlow Electric, Marlow Excavating, Marlow Landscaping, Marlow Masonry", string.Join(", ", t.Rows.Select(r => r.Cells[1])));
        Assert.Equal("C110 | Marlow Electric | Fairmont | MI | 555-0110 | $25,000 | Hold | New rental", t.Line(1));
        Assert.Equal("C132 | Marlow Excavating | Millbrook | OH | 555-0132 | $15,000 | Active | New rental", t.Line(2));
        await App.Set(Ui.Customers.City, "Fair");
        await App.Set(Ui.Customers.Status, "On hold");
        await App.Press(Ui.Customers.Go);
        Assert.Equal("Marlow Electric", string.Join(", ", (await App.Table(Ui.Customers.List)).Rows.Select(r => r.Cells[1])));
        await App.Set(Ui.Customers.City, "mont"); // the city has to start with it
        await App.Press(Ui.Customers.Go);
        Assert.Equal("No matches.", (await App.Table(Ui.Customers.List)).Note);

        await App.Open(Screen.Customers); // only the name is remembered
        Assert.Equal("marlow", await App.Read(Ui.Customers.Name));
        Assert.Equal(5, (await App.Table(Ui.Customers.List)).Rows.Count());
    }

    [Fact]
    public async Task New_rental_link_starts_a_rental_for_that_customer()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customers);
        await App.Set(Ui.Customers.Name, "Pine");
        await App.Press(Ui.Customers.Go);
        await App.PressInRow(Ui.Customers.List, 0, "New rental");
        Assert.Equal(Screen.RentalNew, App.Where);
        Assert.Equal("Pine Homes (C105)", await App.Read(Ui.New.Customer));
        Assert.Equal("Credit used $1,685.25 of $25,000.00", await App.Read(Ui.New.Credit));
    }

    [Fact]
    public async Task Customer_page_shows_balance_contacts_notes_and_rentals()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 1);
        Assert.Equal("Hill Roofing (C101)", await App.Read(Ui.Customer.Title));
        Assert.Equal("15000.00", await App.Read(Ui.Customer.Limit));
        Assert.Equal("0", await App.Read(Ui.Customer.Discount));
        Assert.Equal("$1,047.35", await App.Read(Ui.Customer.Balance));
        Assert.Equal("$1,047.35 past due", await App.Read(Ui.Customer.PastDue));
        Assert.Equal("Jordan Achterberg | 555-0101 | contact1@example.com | [x] | Delete", (await App.Table(Ui.Customer.Contacts)).Text);
        Assert.Contains("03/11/2025 CTR1: Call before delivery, gate is locked until 7.", await App.PageText());
        var h = await App.Table(Ui.Customer.History);
        Assert.Equal(["Rental", "Start", "Due", "Status", "Total"], h.Headers);
        Assert.Equal("R-2041 | 10/07/2026 | 10/14/2026 | Open | $580.00", h.Line(0));
        Assert.False(await App.Shows(Ui.Customer.Hold));
    }

    [Fact]
    public async Task Past_due_shows_only_the_part_that_is_late()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 18);
        Assert.Equal("$7,449.00", await App.Read(Ui.Customer.Balance));
        Assert.Equal("$1,885.25 past due", await App.Read(Ui.Customer.PastDue)); // INV-5843 and INV-5979
        Db.SetBusinessDate("2026-07-01"); // the day INV-5843 is due isn't late
        await App.Open(Screen.Customer, 18);
        Assert.Equal("", await App.Read(Ui.Customer.PastDue));
    }

    [Fact]
    public async Task Adding_a_customer()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customers);
        await App.Press(Ui.Customers.New);
        Assert.Equal("New Customer", await App.Read(Ui.Customer.Title));
        Assert.Equal("5000.00", await App.Read(Ui.Customer.Limit));
        Assert.Equal("0", await App.Read(Ui.Customer.Discount));
        Assert.False(await App.Shows(Ui.Customer.AddContact));
        await App.Set(Ui.Customer.Name, " Test & Sons ");
        await App.Set(Ui.Customer.Address, "1 Main St");
        await App.Set(Ui.Customer.City, "Fairmont");
        await App.Set(Ui.Customer.State, "mi");
        await App.Set(Ui.Customer.Zip, "00199");
        await App.Set(Ui.Customer.Phone, "555-0199");
        await App.Set(Ui.Customer.Email, "test@example.com");
        var canChange = Decided("Question 12: only managers can change the credit limit and tax exempt", true, false);
        Assert.Equal(canChange, await App.Enabled(Ui.Customer.Limit));
        Assert.Equal(canChange, await App.Enabled(Ui.Customer.TaxExempt));
        if (canChange)
        {
            await App.Set(Ui.Customer.Limit, "7,500");
            await App.Set(Ui.Customer.TaxExempt, "on");
        }
        await App.Set(Ui.Customer.Discount, "10");
        await App.Press(Ui.Customer.Save);

        Assert.Equal("Saved.", await App.Ok());
        Assert.Equal("Test & Sons (C161)", await App.Read(Ui.Customer.Title));
        Assert.True(await App.Shows(Ui.Customer.AddContact));
        var terms = Decided("Question 12: only managers can change the credit limit and tax exempt", "7500.0000 | 1", "5000.0000 | 0");
        Assert.Equal($"C161 | Test & Sons | 1 Main St | Fairmont | MI | 00199 | 555-0199 | test@example.com | {terms} | 10.0000 | A | 2026-10-19", Row(61));
        await App.Press(Ui.Customer.Save); // saves the same customer again, not another one
        Assert.Equal("61", Db.Text("SELECT COUNT(*) FROM Customers"));
    }

    [Theory]
    [InlineData("CTR1", "10", null)]
    [InlineData("CTR1", "10.01", "Discounts over 10% need a manager.")]
    [InlineData("CTR1", "25.01", "Discount can't be more than 25%.")]
    [InlineData("MGR1", "10.01", null)]
    [InlineData("MGR1", "25", null)]
    [InlineData("MGR1", "25.01", "Discount can't be more than 25%.")]
    [InlineData("ADMIN", "26", "Discount can't be more than 25%.")]
    [InlineData("MGR1", "-0.01", "Discount can't be more than 25%.")]
    [InlineData("MGR1", "ten", "Credit limit and discount must be numbers.")]
    [InlineData("MGR1", "", "Credit limit and discount must be numbers.")]
    public async Task Discount_limits(string who, string discount, string? error)
    {
        await App.SignIn(who);
        await App.Open(Screen.Customer, 1);
        await App.Set(Ui.Customer.Discount, discount);
        await App.Press(Ui.Customer.Save);

        if (error == null)
        {
            Assert.Equal("Saved.", await App.Ok());
            Assert.Equal($"{decimal.Parse(discount):0.0000}", Db.Text("SELECT DiscountPct FROM Customers WHERE CustomerID = 1"));
        }
        else
        {
            Assert.Equal(error, await App.Error());
            Assert.Equal(Hill, Row(1));
        }
    }

    [Fact]
    public async Task Counter_staff_cannot_save_a_customer_who_already_has_a_bigger_discount()
    {
        Db.Exec("UPDATE Customers SET DiscountPct = 15 WHERE CustomerID = 1");
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 1);
        await App.Set(Ui.Customer.Phone, "555-9999");
        await App.Press(Ui.Customer.Save);
        const string decision = "Question 27: check the discount only when it's changed";
        Assert.Equal(Decided(decision, "Discounts over 10% need a manager.", ""), await App.Error());
        Assert.Equal(Decided(decision, "555-0101", "555-9999"), Db.Text("SELECT Phone FROM Customers WHERE CustomerID = 1"));
        // Changing it still needs a manager, unless it goes to 10 or less
        await App.Set(Ui.Customer.Discount, "14");
        await App.Press(Ui.Customer.Save);
        Assert.Equal("Discounts over 10% need a manager.", await App.Error());
        await App.Set(Ui.Customer.Discount, "10");
        await App.Press(Ui.Customer.Save);
        Assert.Equal("10.0000", Db.Text("SELECT DiscountPct FROM Customers WHERE CustomerID = 1"));
    }

    [Theory]
    [InlineData("abc", null)]
    [InlineData("", null)]
    [InlineData("99999", "99999.0000")]
    [InlineData("0", "0.0000")]
    [InlineData("-100", "-100.0000", "Credit limit can't be negative.")] // question 19: refuse negative numbers
    public async Task Counter_staff_can_change_the_credit_limit_to_any_number(string limit, string? saved, string? newError = null)
    {
        await App.SignIn(Decided("Question 12: only managers can change the credit limit and tax exempt", "CTR1", "MGR1"));
        await App.Open(Screen.Customer, 1);
        await App.Set(Ui.Customer.Limit, limit);
        await App.Press(Ui.Customer.Save);
        if (Decided("Question 19: refuse negative limits", null, newError) is { } error)
        {
            Assert.Equal(error, await App.Error());
            saved = null;
        }
        else if (saved == null) Assert.Equal("Credit limit and discount must be numbers.", await App.Error());
        Assert.Equal(saved ?? "15000.0000", Db.Text("SELECT CreditLimit FROM Customers WHERE CustomerID = 1"));
    }

    [Fact]
    public async Task Counter_staff_saving_a_customer_keep_the_limit_and_tax_exempt_a_manager_set()
    {
        Db.Exec("UPDATE Customers SET CreditLimit = 20000.5, TaxExempt = 1 WHERE CustomerID = 1");
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 1);
        var canChange = Decided("Question 12: only managers can change the credit limit and tax exempt", true, false);
        Assert.Equal(canChange, await App.Enabled(Ui.Customer.Limit));
        Assert.Equal(canChange, await App.Enabled(Ui.Customer.TaxExempt));
        await App.Set(Ui.Customer.Phone, "555-9999");
        await App.Press(Ui.Customer.Save);
        Assert.Equal("Saved.", await App.Ok());
        Assert.Equal("555-9999 | 20000.5000 | 1", Db.Text("SELECT Phone, CreditLimit, TaxExempt FROM Customers WHERE CustomerID = 1"));
    }

    [Fact]
    public async Task A_name_is_required()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 1);
        await App.Set(Ui.Customer.Name, "");
        await App.PressBlocked(Ui.Customer.Save);
        Assert.Equal("Required", await App.Read(Ui.Customer.NameRequired));
        Assert.True(await App.Shows(Ui.Customer.NameRequired));
        Assert.Equal(Hill, Row(1));
    }

    [Fact]
    public async Task A_manager_can_put_a_customer_on_hold_and_release_them()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Customer, 1);
        await App.Press(Ui.Customer.Hold);
        Assert.Equal("Hill Roofing (C101) - ON HOLD", await App.Read(Ui.Customer.Title));
        Assert.Equal("H", Db.Text("SELECT StatusCd FROM Customers WHERE CustomerID = 1"));
        await App.Press(Ui.Customer.Hold);
        Assert.Equal("Hill Roofing (C101)", await App.Read(Ui.Customer.Title));
        Assert.Equal(Hill, Row(1));
    }

    [Fact]
    public async Task Contacts_can_be_added_and_deleted()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 1);
        await App.Press(Ui.Customer.AddContact);
        Assert.Equal("Enter the contact's name.", await App.Error());
        await App.Set(Ui.Customer.ContactName, "Sam Pell");
        await App.Set(Ui.Customer.ContactPhone, "555-0170");
        await App.Set(Ui.Customer.ContactEmail, "sam@example.com");
        await App.Set(Ui.Customer.ContactPrimary, "on");
        await App.Press(Ui.Customer.AddContact);

        // A new primary contact replaces the old one
        Assert.Equal("Sam Pell | 555-0170 | sam@example.com | 1\nJordan Achterberg | 555-0101 | contact1@example.com | 0",
            Db.Text("SELECT ContactName, Phone, Email, IsPrimary FROM CustomerContacts WHERE CustomerID = 1 ORDER BY IsPrimary DESC"));
        Assert.Equal("Sam Pell | 555-0170 | sam@example.com | [x] | Delete\nJordan Achterberg | 555-0101 | contact1@example.com | [ ] | Delete",
            (await App.Table(Ui.Customer.Contacts)).Text);
        await App.PressInRow(Ui.Customer.Contacts, 0, "Delete");
        Assert.Equal("Jordan Achterberg | 555-0101 | contact1@example.com | [ ] | Delete", (await App.Table(Ui.Customer.Contacts)).Text);
    }

    [Fact]
    public async Task Notes_can_be_added()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 1);
        await App.Press(Ui.Customer.AddNote);
        Assert.Equal("Enter a note.", await App.Error());
        await App.Set(Ui.Customer.NoteText, "Wants < 5 days & no 'extras'");
        await App.Press(Ui.Customer.AddNote);
        Assert.Contains("10/19/2026 CTR1: Wants < 5 days & no 'extras' 03/11/2025 CTR1: Call before", await App.PageText());
        Assert.Equal("", await App.Read(Ui.Customer.NoteText));
        Assert.Equal("1 | Wants < 5 days & no 'extras' | 4 | 2026-10-19", Db.Text("SELECT TOP 1 CustomerID, NoteText, EnteredBy, EnteredDate FROM CustomerNotes ORDER BY NoteID DESC"));
    }

    [Fact]
    public async Task Statement_runs_a_balance_from_the_opening_balance()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Statement, 11); // Quarry Hill Masonry
        Assert.Equal("Quarry Hill Masonry", await App.Read(Ui.Statement.Customer));
        Assert.Equal("2026-07-19", await App.Read(Ui.Statement.From));
        Assert.Equal("2026-10-19", await App.Read(Ui.Statement.To));
        await App.Set(Ui.Statement.From, "2026-09-13");
        await App.Set(Ui.Statement.To, "2026-09-18"); // both ends count
        await App.Press(Ui.Statement.Run);
        var t = await App.Table(Ui.Statement.List);
        Assert.Equal(["Date", "Type", "Ref", "Amount", "Balance"], t.Headers);
        Assert.Equal("""
            Opening balance | $63.60
            09/13/2026 | Invoice | INV-5989 | $2,610.80 | $2,674.40
            09/18/2026 | Payment | INV-5989 | -$1,280.40 | $1,394.00
            09/18/2026 | Credit | CM-109 | -$25.00 | $1,369.00
            Balance due | $1,369.00
            """.ReplaceLineEndings("\n"), t.Text);
        await App.Set(Ui.Statement.From, "2026-09-14");
        await App.Set(Ui.Statement.To, "2026-09-17");
        await App.Press(Ui.Statement.Run);
        Assert.Equal("Opening balance | $2,674.40\nBalance due | $2,674.40", (await App.Table(Ui.Statement.List)).Text);
        await App.Set(Ui.Statement.To, "");
        await App.Press(Ui.Statement.Run);
        Assert.Equal("Enter valid dates.", await App.Error());
    }

    [Fact]
    public async Task Enter_presses_the_button_that_goes_with_the_box()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customers);
        await App.Set(Ui.Customers.Name, "marlow");
        await App.PressEnter(Ui.Customers.Name);
        Assert.Equal(5, (await App.Table(Ui.Customers.List)).Rows.Count());

        await App.Open(Screen.Customer, 1);
        await App.Set(Ui.Customer.NoteText, "Called about the lift.");
        await App.PressEnter(Ui.Customer.NoteText);
        Assert.Contains("Called about the lift.", await App.PageText());
        Assert.Equal("Called about the lift.", Db.Text("SELECT NoteText FROM CustomerNotes WHERE CustomerID = 1 AND NoteText LIKE 'Called%'"));
        await App.Set(Ui.Customer.Phone, "555-0199");
        await App.PressEnter(Ui.Customer.Phone);
        Assert.Equal("555-0199", Db.Text("SELECT Phone FROM Customers WHERE CustomerID = 1"));
    }

    [Fact]
    public async Task An_unknown_customer_goes_to_the_search()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Customer, 99999);
        Assert.Equal(Screen.Customers, App.Where);
    }
}
