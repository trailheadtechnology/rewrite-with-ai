using System.Diagnostics;
using Microsoft.Playwright;
using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Apps;

/// <summary>The Web Forms app in code/legacy, on IIS Express.</summary>
public sealed class OldApp(IPage page, string baseUrl, AppFixture fx) : RentalApp(page, baseUrl)
{
    public static Process Start(string codeRoot, int port)
    {
        var web = Path.Combine(codeRoot, "legacy", "RentalTrack.Web");
        if (!File.Exists(Path.Combine(web, "bin", "RentalTrack.Web.dll")))
            throw new InvalidOperationException("The old app isn't built. Run code\\tests\\run-tests.cmd old, which builds it first.");
        var iis = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IIS Express", "iisexpress.exe");
        var p = Process.Start(new ProcessStartInfo(iis, $"/path:\"{web}\" /port:{port} /systray:false /trace:error")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardInput = true
        })!;
        p.OutputDataReceived += (_, _) => { };
        p.BeginOutputReadLine();
        return p;
    }

    public override int RunNightlyJob() => Cmd.Run(Path.Combine(fx.CodeRoot, "legacy", "Jobs", "nightly.cmd"), fx.Db.Server).Code;

    protected override string MarkScript => "window.__was = true";
    protected override string SettledScript => "window.__was === undefined && document.readyState === 'complete'";

    private static readonly Dictionary<Screen, string> Pages = new()
    {
        [Screen.SignIn] = "Login.aspx", [Screen.Home] = "Default.aspx", [Screen.Rentals] = "Rentals.aspx", [Screen.Rental] = "RentalView.aspx",
        [Screen.RentalNew] = "RentalNew.aspx", [Screen.RentalItems] = "RentalNewItems.aspx", [Screen.RentalConfirm] = "RentalConfirm.aspx",
        [Screen.RentalReturn] = "RentalReturn.aspx", [Screen.RentalExtend] = "RentalExtend.aspx", [Screen.Damage] = "DamageCharge.aspx",
        [Screen.Customers] = "CustomerSearch.aspx", [Screen.Customer] = "CustomerEdit.aspx", [Screen.Statement] = "CustStatement.aspx",
        [Screen.Invoicing] = "InvoiceCreate.aspx", [Screen.Invoice] = "InvoiceView.aspx", [Screen.InvoicePrint] = "InvoicePrint.aspx",
        [Screen.CreditMemo] = "CreditMemo.aspx", [Screen.Payments] = "PaymentEntry.aspx", [Screen.EquipmentList] = "EquipmentList.aspx",
        [Screen.Equipment] = "EquipmentEdit.aspx", [Screen.Categories] = "Categories.aspx", [Screen.Inventory] = "InventoryAdjust.aspx",
        [Screen.Shop] = "Maintenance.aspx", [Screen.RentalsOut] = "rptRentalsOut.aspx", [Screen.Overdue] = "rptOverdue.aspx",
        [Screen.Utilization] = "rptUtilization.aspx", [Screen.Revenue] = "rptRevenue.aspx", [Screen.Aging] = "rptAging.aspx",
        [Screen.Settings] = "Settings.aspx", [Screen.Employees] = "Employees.aspx"
    };

    public override Screen Where
    {
        get
        {
            var file = new Uri(Page.Url).AbsolutePath.TrimStart('/');
            if (file == "") return Screen.Home;
            foreach (var (s, f) in Pages) if (f.Equals(file, StringComparison.OrdinalIgnoreCase)) return s;
            return Screen.Other;
        }
    }

    public override async Task Open(Screen screen, int id = 0)
    {
        // These pages work on whichever record was opened last, so that has to be opened first.
        switch (screen)
        {
            case Screen.RentalReturn or Screen.RentalExtend or Screen.Damage when id > 0:
                await Goto("/RentalView.aspx?id=" + id);
                break;
            case Screen.InvoicePrint or Screen.CreditMemo when id > 0:
                await Goto("/InvoiceView.aspx?id=" + id);
                break;
            case Screen.Statement when id > 0:
                await Goto("/CustomerEdit.aspx?id=" + id);
                break;
        }
        var query = screen switch
        {
            Screen.Rental or Screen.Invoice or Screen.Customer when id > 0 => "?id=" + id,
            Screen.Customer or Screen.Equipment => "?id=" + id,
            Screen.Invoicing when id > 0 => "?rental=" + id,
            Screen.Payments when id > 0 => "?cust=" + id,
            Screen.Overdue or Screen.RentalsOut when id > 0 => "?br=" + id,
            _ => ""
        };
        await Goto("/" + Pages[screen] + query);
    }

    public override Task OpenSignIn(string returnTo) => Goto("/Login.aspx?ret=" + Uri.EscapeDataString(returnTo));

    protected override string Css(string name) => Map.TryGetValue(name, out var css)
        ? css.StartsWith('#') || css.Contains(' ') ? css : "#MainContent_" + css
        : throw new ArgumentException("The old app has no control for " + name);

    private static readonly Dictionary<string, string> Map = new()
    {
        [Ui.SignIn.Code] = "#txtCode", [Ui.SignIn.Go] = "#btnLogin",
        [Ui.Header.User] = "#lblUser", [Ui.Header.BusinessDate] = "#lblBizDate", [Ui.Header.SignOut] = "#lnkLogout",

        [Ui.Home.Find] = "txtFind", [Ui.Home.Go] = "btnFind", [Ui.Home.Branch] = "ddlBranch", [Ui.Home.Found] = "gvFind", [Ui.Home.Due] = "gvDue",

        [Ui.Rentals.TabRentals] = "lnkTabRentals", [Ui.Rentals.TabCustomers] = "lnkTabCust", [Ui.Rentals.TabInvoices] = "lnkTabInv",
        [Ui.Rentals.Search] = "txtSearch", [Ui.Rentals.Status] = "ddlStatus", [Ui.Rentals.Go] = "btnSearch",
        [Ui.Rentals.RentalList] = "gvRentals", [Ui.Rentals.CustomerList] = "gvCust", [Ui.Rentals.InvoiceList] = "gvInv",

        [Ui.Rental.Number] = "lblNo", [Ui.Rental.Customer] = "lnkCust", [Ui.Rental.Status] = "lblStatus", [Ui.Rental.Branch] = "lblBranch",
        [Ui.Rental.WrittenBy] = "lblEmp", [Ui.Rental.Start] = "lblStart", [Ui.Rental.Due] = "lblDue", [Ui.Rental.Returned] = "lblReturned",
        [Ui.Rental.Invoice] = "lnkInv", [Ui.Rental.Amount] = "lblAmt", [Ui.Rental.LateFee] = "lblLate", [Ui.Rental.Damage] = "lblDamage",
        [Ui.Rental.Po] = "txtPO", [Ui.Rental.SavePo] = "btnPO", [Ui.Rental.Notes] = "txtNotes", [Ui.Rental.SaveNotes] = "btnNotes",
        [Ui.Rental.ReturnButton] = "btnReturn", [Ui.Rental.ExtendButton] = "btnExtend", [Ui.Rental.DamageButton] = "btnDamage",
        [Ui.Rental.InvoiceButton] = "btnInvoice", [Ui.Rental.WaiveButton] = "btnWaive", [Ui.Rental.CancelButton] = "btnCancel",
        [Ui.Rental.Items] = "gvItems", [Ui.Rental.Extensions] = "gvExt", [Ui.Rental.DamageList] = "gvDmg",

        [Ui.New.Customer] = "ddlCustomer", [Ui.New.Credit] = "lblCredit", [Ui.New.Branch] = "ddlBranch", [Ui.New.Start] = "txtStart",
        [Ui.New.Due] = "txtDue", [Ui.New.Po] = "txtPO", [Ui.New.Notes] = "txtNotes", [Ui.New.Next] = "btnNext",

        [Ui.Items.Heading] = "lblHead", [Ui.Items.Category] = "ddlCat", [Ui.Items.Equipment] = "ddlEquip", [Ui.Items.Qty] = "txtQty",
        [Ui.Items.Add] = "btnAdd", [Ui.Items.List] = "gvItems", [Ui.Items.Back] = "btnBack", [Ui.Items.Next] = "btnNext",

        [Ui.Confirm.Details] = "#main table.frm", [Ui.Confirm.Lines] = "#main table.grid", [Ui.Confirm.Back] = "btnBack", [Ui.Confirm.Create] = "btnSave",

        [Ui.Return.Number] = "lblNo", [Ui.Return.Info] = "lblInfo", [Ui.Return.Date] = "txtRetDate", [Ui.Return.Recalculate] = "btnCalc",
        [Ui.Return.Items] = "gvReturn", [Ui.Return.Complete] = "btnReturn", [Ui.Return.Done] = "lblDone", [Ui.Return.Fees] = "gvFees",
        [Ui.Return.InvoiceNow] = "lnkInvoice",

        [Ui.Extend.Number] = "lblNo", [Ui.Extend.Customer] = "lblCust", [Ui.Extend.CurrentDue] = "lblDue", [Ui.Extend.NewDue] = "txtNewDue",
        [Ui.Extend.Reason] = "txtReason", [Ui.Extend.Save] = "btnSave",

        [Ui.Damage.Number] = "lblNo", [Ui.Damage.Item] = "ddlItem", [Ui.Damage.Type] = "ddlType", [Ui.Damage.Cost] = "txtCost",
        [Ui.Damage.Calculate] = "btnCalc", [Ui.Damage.Charge] = "lblCharge", [Ui.Damage.Notes] = "txtNotes", [Ui.Damage.Add] = "btnAdd",
        [Ui.Damage.List] = "gvDamage",

        [Ui.Customers.Name] = "txtName", [Ui.Customers.City] = "txtCity", [Ui.Customers.Status] = "ddlStat", [Ui.Customers.Go] = "btnGo",
        [Ui.Customers.New] = "btnNew", [Ui.Customers.List] = "GridView1",

        [Ui.Customer.Title] = "lblTitle", [Ui.Customer.Name] = "txtName", [Ui.Customer.Address] = "txtAddr", [Ui.Customer.City] = "txtCity",
        [Ui.Customer.State] = "txtState", [Ui.Customer.Zip] = "txtZip", [Ui.Customer.Phone] = "txtPhone", [Ui.Customer.Email] = "txtEmail",
        [Ui.Customer.Limit] = "txtLimit", [Ui.Customer.Discount] = "txtDisc", [Ui.Customer.TaxExempt] = "chkExempt",
        [Ui.Customer.Save] = "btnSave", [Ui.Customer.Hold] = "btnHold", [Ui.Customer.NameRequired] = "rfvName",
        [Ui.Customer.Balance] = "lblBal", [Ui.Customer.PastDue] = "lblPast", [Ui.Customer.Contacts] = "gvContacts",
        [Ui.Customer.ContactName] = "txtCName", [Ui.Customer.ContactPhone] = "txtCPhone", [Ui.Customer.ContactEmail] = "txtCEmail",
        [Ui.Customer.ContactPrimary] = "chkCPrimary", [Ui.Customer.AddContact] = "btnAddContact", [Ui.Customer.NoteText] = "txtNote",
        [Ui.Customer.AddNote] = "btnAddNote", [Ui.Customer.History] = "gvHist",

        [Ui.Statement.Customer] = "lblCust", [Ui.Statement.From] = "txtFrom", [Ui.Statement.To] = "txtTo", [Ui.Statement.Run] = "btnRun",
        [Ui.Statement.List] = "#main table.grid",

        [Ui.Invoicing.Ready] = "gvReady", [Ui.Invoicing.Heading] = "lblHead", [Ui.Invoicing.Lines] = "gvLines", [Ui.Invoicing.Rental] = "lblRent",
        [Ui.Invoicing.Discount] = "lblDisc", [Ui.Invoicing.Late] = "lblLate", [Ui.Invoicing.Damage] = "lblDmg", [Ui.Invoicing.Tax] = "lblTax",
        [Ui.Invoicing.Total] = "lblTotal", [Ui.Invoicing.Create] = "btnCreate",

        [Ui.Invoice.Number] = "lblNo", [Ui.Invoice.Customer] = "lblCust", [Ui.Invoice.Rental] = "lnkRental", [Ui.Invoice.Date] = "lblDate",
        [Ui.Invoice.Status] = "lblStatus", [Ui.Invoice.Due] = "txtDue", [Ui.Invoice.ChangeDue] = "btnDue", [Ui.Invoice.Lines] = "gvLines",
        [Ui.Invoice.Totals] = "#main table.totals", [Ui.Invoice.Print] = "lnkPrint", [Ui.Invoice.Pay] = "lnkPay", [Ui.Invoice.Credit] = "lnkCredit",
        [Ui.Invoice.Void] = "btnVoid", [Ui.Invoice.Payments] = "gvPay", [Ui.Invoice.Credits] = "gvCM",

        [Ui.Print.Lines] = "#form1 table.grid", [Ui.Print.Totals] = "#form1 table.totals",

        [Ui.Credit.Number] = "lblInv", [Ui.Credit.Balance] = "lblBal", [Ui.Credit.Amount] = "txtAmt", [Ui.Credit.Reason] = "txtReason", [Ui.Credit.Save] = "btnSave",

        [Ui.Payments.Customer] = "ddlCust", [Ui.Payments.Open] = "gvOpen", [Ui.Payments.Method] = "ddlMethod", [Ui.Payments.Ref] = "txtRef",
        [Ui.Payments.Post] = "btnPost", [Ui.Payments.Recent] = "gvRecent",

        [Ui.EquipmentList.Category] = "ddlCat", [Ui.EquipmentList.Find] = "txtFind", [Ui.EquipmentList.Inactive] = "chkInactive",
        [Ui.EquipmentList.Go] = "btnFind", [Ui.EquipmentList.List] = "gvEquip",

        [Ui.Equipment.Title] = "lblTitle", [Ui.Equipment.Code] = "txtCode", [Ui.Equipment.Descr] = "txtDescr", [Ui.Equipment.Category] = "ddlCat",
        [Ui.Equipment.Daily] = "txtDaily", [Ui.Equipment.Weekly] = "txtWeekly", [Ui.Equipment.Replacement] = "txtRepl", [Ui.Equipment.Save] = "btnSave",
        [Ui.Equipment.Stock] = "gvStock", [Ui.Equipment.History] = "gvMaint",

        [Ui.Categories.List] = "gvCats", [Ui.Categories.Name] = "txtName", [Ui.Categories.Daily] = "txtD", [Ui.Categories.Weekly] = "txtW",
        [Ui.Categories.LateFee] = "txtL", [Ui.Categories.Add] = "btnAdd",

        [Ui.Inventory.Equipment] = "ddlEquip", [Ui.Inventory.Stock] = "gvStock", [Ui.Inventory.Branch] = "ddlBranch", [Ui.Inventory.Change] = "txtChg",
        [Ui.Inventory.Reason] = "txtReason", [Ui.Inventory.Adjust] = "btnAdjust", [Ui.Inventory.From] = "ddlFrom", [Ui.Inventory.To] = "ddlTo",
        [Ui.Inventory.Qty] = "txtXfer", [Ui.Inventory.Transfer] = "btnXfer", [Ui.Inventory.Log] = "gvLog",

        [Ui.Shop.ShowOpen] = "rblStatus_0", [Ui.Shop.ShowClosed] = "rblStatus_1", [Ui.Shop.List] = "gvMaint", [Ui.Shop.Closing] = "lblClosing",
        [Ui.Shop.Cost] = "txtCost", [Ui.Shop.Close] = "btnClose", [Ui.Shop.Equipment] = "ddlEquip", [Ui.Shop.Branch] = "ddlBranch",
        [Ui.Shop.Qty] = "txtQty", [Ui.Shop.Work] = "txtWork", [Ui.Shop.Send] = "btnOpen",

        [Ui.RentalsOut.Branch] = "ddlBranch", [Ui.RentalsOut.Count] = "lblCount", [Ui.RentalsOut.List] = "gvRpt",
        [Ui.Overdue.Branch] = "ddlBranch", [Ui.Overdue.List] = "gvRpt",
        [Ui.Utilization.List] = "gvUtil",
        [Ui.Revenue.From] = "txtFrom", [Ui.Revenue.To] = "txtTo", [Ui.Revenue.Branch] = "ddlBranch", [Ui.Revenue.Run] = "btnRun", [Ui.Revenue.List] = "#main table.grid",
        [Ui.Aging.AsOf] = "txtAsOf", [Ui.Aging.Run] = "btnRun", [Ui.Aging.DetailTitle] = "lblDetail", [Ui.Aging.Detail] = "gvDetail", [Ui.Aging.List] = "gvAging",

        [Ui.Settings.List] = "gvSet",
        [Ui.Employees.List] = "gvEmp", [Ui.Employees.Mode] = "lblMode", [Ui.Employees.Code] = "txtCode", [Ui.Employees.First] = "txtFirst",
        [Ui.Employees.Last] = "txtLast", [Ui.Employees.Branch] = "ddlBranch", [Ui.Employees.Role] = "ddlRole", [Ui.Employees.Active] = "chkActive",
        [Ui.Employees.Save] = "btnSave"
    };
}
