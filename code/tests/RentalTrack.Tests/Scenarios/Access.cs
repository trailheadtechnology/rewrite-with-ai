using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Signing in, and what each role can open.</summary>
public class Access(AppFixture fx) : Scenario(fx)
{
    private const string Everyone = "Home, Rentals, New Rental, Customers, Invoicing, Payments, Equipment, Shop, Rentals Out, Overdue, Utilization";

    [Theory]
    [InlineData("CTR1", "Luis Ferrante (Main Yard)", Everyone)]
    [InlineData("mgr2", "Helen Brandt (East)", Everyone + ", Revenue, Aging")]
    [InlineData(" ADMIN ", "Dana Whitlock (Main Yard)", Everyone + ", Revenue, Aging, Settings, Employees")]
    public async Task Signing_in_shows_who_you_are_and_your_menu(string code, string who, string menu)
    {
        await App.SignIn(code);
        Assert.Equal(Screen.Home, App.Where);
        Assert.Equal(who, await App.Read(Ui.Header.User));
        Assert.Equal("Business date 10/19/2026", await App.Read(Ui.Header.BusinessDate));
        Assert.Equal(menu, string.Join(", ", await App.Menu()));
    }

    [Theory]
    [InlineData("NOPE")]
    [InlineData("OLD1")] // no longer active
    [InlineData("")]
    public async Task Unknown_and_inactive_codes_are_refused(string code)
    {
        await App.SignIn(code);
        Assert.Equal(Screen.SignIn, App.Where);
        Assert.Equal("Employee code not found.", await App.Error());
    }

    [Fact]
    public async Task You_have_to_sign_in_and_then_go_where_you_were_going()
    {
        await App.Open(Screen.Invoice, 888);
        Assert.Equal(Screen.SignIn, App.Where);
        await App.SignIn("CTR1");
        Assert.Equal(Screen.Invoice, App.Where);
        Assert.Equal("INV-5888", await App.Read(Ui.Invoice.Number));
    }

    [Theory]
    [InlineData("http://example.com/")]
    [InlineData("//example.com/")]
    [InlineData("/\\example.com/")]
    public async Task Signing_in_never_goes_to_another_site(string to)
    {
        await App.OpenSignIn(to);
        await App.SignIn("CTR1");
        Assert.Equal(Screen.Home, App.Where);
        Assert.StartsWith(App.BaseUrl, App.Page.Url);
    }

    [Fact]
    public async Task Signing_out()
    {
        await App.SignIn("CTR1");
        await App.Press(Ui.Header.SignOut);
        Assert.Equal(Screen.SignIn, App.Where);
        await App.Open(Screen.Rentals);
        Assert.Equal(Screen.SignIn, App.Where);
    }

    [Fact]
    public async Task Signing_out_in_one_tab_signs_out_the_others()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 1048);
        await App.Set(Ui.Rental.Po, "PO-LATE");
        var other = await NewTab();
        await other.Open(Screen.Home);
        await other.Press(Ui.Header.SignOut);
        await App.Press(Ui.Rental.SavePo);
        Assert.Equal(Screen.SignIn, App.Where);
        Assert.Equal("0", Db.Text("SELECT COUNT(*) FROM Rentals WHERE PONumber = 'PO-LATE'"));
    }

    [Theory]
    [InlineData("CTR1", Screen.Revenue, Screen.Home)]
    [InlineData("CTR1", Screen.Aging, Screen.Home)]
    [InlineData("CTR1", Screen.Settings, Screen.Home)]
    [InlineData("CTR1", Screen.Employees, Screen.Home)]
    [InlineData("MGR1", Screen.Revenue, Screen.Revenue)]
    [InlineData("MGR1", Screen.Aging, Screen.Aging)]
    [InlineData("MGR1", Screen.Settings, Screen.Home)]
    [InlineData("MGR1", Screen.Employees, Screen.Home)]
    [InlineData("MGR1", Screen.Categories, Screen.Categories)]
    [InlineData("MGR1", Screen.Inventory, Screen.Inventory)]
    [InlineData("ADMIN", Screen.Settings, Screen.Settings)]
    [InlineData("ADMIN", Screen.Employees, Screen.Employees)]
    [InlineData("ADMIN", Screen.Inventory, Screen.Inventory)]
    public async Task Pages_for_managers_and_admins_send_others_away(string who, Screen page, Screen lands)
    {
        await App.SignIn(who);
        await App.Open(page);
        Assert.Equal(lands, App.Where);
    }
}
