using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Payments, reversals and credit memos. INV-5888 is Hill Roofing's only open invoice, for $1,047.35.</summary>
public class PaymentsAndCredits(AppFixture fx) : Scenario(fx)
{
    private string Inv(int id) => Db.Text($"SELECT StatusCd, TotalAmt, AmtPaid FROM Invoices WHERE InvoiceID = {id}");
    private string LastPayment() => Db.Text("SELECT TOP 1 InvoiceID, PayDate, Amt, PayMethod, RefNo, EmpID FROM Payments ORDER BY PaymentID DESC");
    private string PaymentCount() => Db.Text("SELECT COUNT(*) FROM Payments");

    [Theory]
    [InlineData("0.01", "O", "0.0100")]
    [InlineData("1047.34", "O", "1047.3400")]
    [InlineData("1047.35", "P", "1047.3500")]
    [InlineData("$1,000.00", "O", "1000.0000")]
    public async Task A_payment_up_to_the_balance_is_taken(string amount, string status, string paid)
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Payments, 1);
        Assert.Equal("INV-5888 | 07/30/2026 | $1,047.35 | $1,047.35 | []", (await App.Table(Ui.Payments.Open)).Text);
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", amount);
        await App.Set(Ui.Payments.Method, "Card");
        await App.Set(Ui.Payments.Ref, "4411");
        await App.Press(Ui.Payments.Post);

        Assert.Equal("Payment posted.", await App.Ok());
        Assert.Equal("", await App.Read(Ui.Payments.Ref));
        Assert.Equal($"{status} | 1047.3500 | {paid}", Inv(888));
        Assert.Equal($"888 | 2026-10-19 | {paid} | Card | 4411 | 4", LastPayment());
        if (status == "P") Assert.Equal("No open invoices.", (await App.Table(Ui.Payments.Open)).Note);
    }

    [Theory]
    [InlineData("10.005", "10.0050")]
    [InlineData("1047.349", "1047.3490")]
    public async Task Payments_with_part_of_a_cent(string amount, string oldPaid)
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Payments, 1);
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", amount);
        await App.Press(Ui.Payments.Post);
        const string decision = "Question 11: refuse more than two decimals";
        Assert.Equal(Decided(decision, "Payment posted.", ""), await App.Ok());
        Assert.Equal(Decided(decision, "", "Amounts can't have fractions of a cent."), await App.Error());
        Assert.Equal("O | 1047.3500 | " + Decided(decision, oldPaid, "0.0000"), Inv(888));
    }

    [Fact]
    public async Task A_credit_with_part_of_a_cent()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.CreditMemo, 888);
        await App.Set(Ui.Credit.Amount, "10.005");
        await App.Set(Ui.Credit.Reason, "Goodwill");
        await App.Press(Ui.Credit.Save);
        const string decision = "Question 11: refuse more than two decimals";
        if (IsNew) Assert.Equal("Amounts can't have fractions of a cent.", await App.Error());
        Assert.Equal("O | 1047.3500 | " + Decided(decision, "10.0050", "0.0000"), Inv(888));
    }

    [Theory]
    [InlineData("1047.36", "Payment is more than the balance.")]
    [InlineData("1047.351", "Payment is more than the balance.")]
    [InlineData("0", "Amounts must be more than zero.")]
    [InlineData("-5", "Amounts must be more than zero.")]
    [InlineData("(5)", "Amounts must be more than zero.")]
    [InlineData("ten", "Amounts must be more than zero.")]
    [InlineData("", "Enter an amount.")]
    [InlineData("  ", "Enter an amount.")]
    public async Task Other_amounts_are_refused(string amount, string error)
    {
        var before = PaymentCount();
        await App.SignIn("MGR1");
        await App.Open(Screen.Payments, 1);
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", amount);
        await App.Press(Ui.Payments.Post);

        Assert.Equal(error, await App.Error());
        Assert.Equal("O | 1047.3500 | 0.0000", Inv(888));
        Assert.Equal(before, PaymentCount());
    }

    [Fact]
    public async Task One_check_can_pay_several_invoices()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Payments, 18); // Copper Ridge Builders
        Assert.Equal("INV-5843, INV-5979, INV-6002, INV-6004", string.Join(", ", (await App.Table(Ui.Payments.Open)).Rows.Select(r => r.Cells[0])));
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", "1484");
        await App.SetInRow(Ui.Payments.Open, 2, "Pay", "100");
        await App.Set(Ui.Payments.Ref, "9001");
        await App.Press(Ui.Payments.Post);

        Assert.Equal("P | 1484.0000 | 1484.0000", Inv(843));
        Assert.Equal("O | 401.2500 | 0.0000", Inv(979));
        Assert.Equal("O | 1574.1000 | 100.0000", Inv(1002));
        Assert.Equal("INV-5979 | 10/08/2026 | $401.25 | $401.25 | []\nINV-6002 | 11/01/2026 | $1,574.10 | $1,474.10 | []\nINV-6004 | 11/04/2026 | $3,989.65 | $3,989.65 | []",
            (await App.Table(Ui.Payments.Open)).Text);
        var recent = await App.Table(Ui.Payments.Recent);
        Assert.Equal("10/19/2026 | INV-6002 | $100.00 | Check | 9001", recent.Line(0));
        Assert.Equal("10/19/2026 | INV-5843 | $1,484.00 | Check | 9001", recent.Line(1));
    }

    [Fact]
    public async Task One_bad_amount_stops_them_all()
    {
        var before = PaymentCount();
        await App.SignIn("CTR1");
        await App.Open(Screen.Payments, 18);
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", "100");
        await App.SetInRow(Ui.Payments.Open, 1, "Pay", "401.26");
        await App.Press(Ui.Payments.Post);
        Assert.Equal("Payment is more than the balance.", await App.Error());
        Assert.Equal(before, PaymentCount());
    }

    [Fact]
    public async Task Two_people_can_both_take_the_full_payment()
    {
        await App.SignIn("CTR1");
        var other = await Another("CTR2");
        await App.Open(Screen.Payments, 1);
        await other.Open(Screen.Payments, 1);
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", "1047.35");
        await App.Press(Ui.Payments.Post);
        await other.SetInRow(Ui.Payments.Open, 0, "Pay", "1047.35");
        await other.Press(Ui.Payments.Post);

        Assert.Equal(Decided(PaidTwice, "Payment posted.", ""), await other.Ok());
        Assert.Equal(Decided(PaidTwice, "", Changed), await other.Error());
        Assert.Equal(Decided(PaidTwice, "P | 1047.3500 | 2094.7000", "P | 1047.3500 | 1047.3500"), Inv(888));
    }

    private const string PaidTwice = "Question 8: check the balance again when saving and refuse the second one";
    private const string Changed = "Someone else changed what's owed on INV-5888. Check the balance and try again.";

    [Fact]
    public async Task Two_people_taking_the_same_part_payment()
    {
        await App.SignIn("CTR1");
        var other = await Another("CTR2");
        await App.Open(Screen.Payments, 1);
        await other.Open(Screen.Payments, 1);
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", "500");
        await App.Press(Ui.Payments.Post);
        await other.SetInRow(Ui.Payments.Open, 0, "Pay", "500");
        await other.Press(Ui.Payments.Post);

        Assert.Equal(Decided(PaidTwice, "", Changed), await other.Error());
        Assert.Equal("O | 1047.3500 | " + Decided(PaidTwice, "1000.0000", "500.0000"), Inv(888));
        if (!IsNew) return;
        // The new balance shows, with what was typed still there, so a second payment that's meant can be posted
        Assert.Equal("INV-5888 | 07/30/2026 | $1,047.35 | $547.35 | [500]", (await other.Table(Ui.Payments.Open)).Text);
        await other.Press(Ui.Payments.Post);
        Assert.Equal("O | 1047.3500 | 1000.0000", Inv(888));
    }

    [Fact]
    public async Task A_credit_after_someone_else_took_the_payment()
    {
        await App.SignIn("MGR1");
        var other = await Another("CTR2");
        await App.Open(Screen.CreditMemo, 888);
        await other.Open(Screen.Payments, 1);
        await other.SetInRow(Ui.Payments.Open, 0, "Pay", "1000");
        await other.Press(Ui.Payments.Post);
        await App.Set(Ui.Credit.Amount, "100");
        await App.Set(Ui.Credit.Reason, "Goodwill");
        await App.Press(Ui.Credit.Save);

        if (IsNew) Assert.Equal(Changed, await App.Error());
        Assert.Equal(Decided(PaidTwice, "P | 1047.3500 | 1100.0000", "O | 1047.3500 | 1000.0000"), Inv(888));
    }

    [Fact]
    public async Task The_customer_list_changes_the_invoices_and_is_remembered()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Payments);
        Assert.Equal("Ada Paving (C103)", await App.Read(Ui.Payments.Customer)); // the first by name
        Assert.Equal("No open invoices.", (await App.Table(Ui.Payments.Open)).Note);
        await App.Choose(Ui.Payments.Customer, "Hill Roofing (C101)");
        Assert.Equal("INV-5888", (await App.Table(Ui.Payments.Open)).Cell(0, "Invoice"));
        await App.Follow("Payments");
        Assert.Equal("Hill Roofing (C101)", await App.Read(Ui.Payments.Customer));
    }

    [Fact]
    public async Task Paying_does_not_take_a_customer_off_hold()
    {
        Db.Exec("UPDATE Customers SET StatusCd = 'H' WHERE CustomerID = 1");
        await App.SignIn("CTR1");
        await App.Open(Screen.Payments, 1);
        const string decision = "Question 26: keep the hold, and show it on the payment page";
        Assert.Equal(Decided(decision, false, true), (await App.PageText()).Contains("ON HOLD"));
        await App.SetInRow(Ui.Payments.Open, 0, "Pay", "1047.35");
        await App.Press(Ui.Payments.Post);
        Assert.Equal(Decided(decision, false, true), (await App.PageText()).Contains("ON HOLD"));
        Assert.Equal("H", Db.Text("SELECT StatusCd FROM Customers WHERE CustomerID = 1"));
    }

    [Fact]
    public async Task A_manager_can_reverse_a_payment_which_deletes_it()
    {
        var before = int.Parse(PaymentCount());
        Db.Exec("EXEC usp_Payment_Insert 888, 1047.35, 'Check', '77', 4");
        await App.SignIn("MGR1");
        await App.Open(Screen.Invoice, 888);
        Assert.Equal("Paid", await App.Read(Ui.Invoice.Status));
        Assert.Equal("10/19/2026 | $1,047.35 | Check | 77 | Reverse", (await App.Table(Ui.Invoice.Payments)).Text);
        await App.PressInRow(Ui.Invoice.Payments, 0, "Reverse");

        Assert.Equal("Open", await App.Read(Ui.Invoice.Status));
        Assert.Equal("None.", (await App.Table(Ui.Invoice.Payments)).Note);
        Assert.Equal("O | 1047.3500 | 0.0000", Inv(888));
        Assert.Equal(before.ToString(), PaymentCount());
    }

    [Theory]
    [InlineData("0.01", "O", "0.0100")]
    [InlineData("1047.34", "O", "1047.3400")]
    [InlineData("1047.35", "P", "1047.3500")]
    public async Task A_credit_up_to_the_balance_lowers_it(string amount, string status, string paid)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.CreditMemo, 888);
        Assert.Equal("INV-5888", await App.Read(Ui.Credit.Number));
        Assert.Equal("$1,047.35", await App.Read(Ui.Credit.Balance));
        await App.Set(Ui.Credit.Amount, amount);
        await App.Set(Ui.Credit.Reason, "Goodwill");
        await App.Press(Ui.Credit.Save);

        Assert.Equal(Screen.Invoice, App.Where);
        Assert.Equal($"{status} | 1047.3500 | {paid}", Inv(888));
        Assert.Equal($"CM-110 | 10/19/2026 | ${decimal.Parse(amount):#,##0.00} | Goodwill", (await App.Table(Ui.Invoice.Credits)).Text);
        Assert.Equal($"CM-110 | 888 | 1 | 2026-10-19 | {paid} | Goodwill | 2",
            Db.Text("SELECT TOP 1 CMNo, InvoiceID, CustomerID, CMDate, Amt, Reason, EmpID FROM CreditMemos ORDER BY CreditMemoID DESC"));
    }

    [Theory]
    [InlineData("1047.36", "x", "Credit must be between zero and the balance.")]
    [InlineData("0", "x", "Credit must be between zero and the balance.")]
    [InlineData("-1", "x", "Credit must be between zero and the balance.")]
    [InlineData("", "x", "Credit must be between zero and the balance.")]
    [InlineData("10", " ", "Enter a reason.")]
    public async Task Other_credits_are_refused(string amount, string reason, string error)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.CreditMemo, 888);
        await App.Set(Ui.Credit.Amount, amount);
        await App.Set(Ui.Credit.Reason, reason);
        await App.Press(Ui.Credit.Save);
        Assert.Equal(error, await App.Error());
        Assert.Equal("O | 1047.3500 | 0.0000", Inv(888));
        Assert.Equal("9", Db.Text("SELECT COUNT(*) FROM CreditMemos"));
    }

    [Theory]
    [InlineData("CTR1", 888)] // counter staff
    [InlineData("MGR1", 1000)] // paid
    public async Task Credit_memos_are_for_managers_and_open_invoices(string who, int id)
    {
        await App.SignIn(who);
        await App.Open(Screen.CreditMemo, id);
        Assert.Equal(Screen.Invoice, App.Where);
    }
}
