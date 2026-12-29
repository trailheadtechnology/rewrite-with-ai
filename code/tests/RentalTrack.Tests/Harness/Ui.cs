namespace RentalTrack.Tests.Harness;

public enum Screen
{
    SignIn, Home, Rentals, Rental, RentalNew, RentalItems, RentalConfirm, RentalReturn, RentalExtend, Damage,
    Customers, Customer, Statement, Invoicing, Invoice, InvoicePrint, CreditMemo, Payments,
    EquipmentList, Equipment, Categories, Inventory, Shop, RentalsOut, Overdue, Utilization, Revenue, Aging,
    Settings, Employees, Other
}

/// <summary>
/// The things on each screen that scenarios use. These are names, not selectors.
/// Apps/OldApp.cs and Apps/NewApp.cs turn them into each app's own controls.
/// </summary>
public static class Ui
{
    public static class SignIn
    {
        public const string Code = "signin-code", Go = "signin-go";
    }

    public static class Header
    {
        public const string User = "hdr-user", BusinessDate = "hdr-bizdate", SignOut = "hdr-signout";
    }

    public static class Home
    {
        public const string Find = "home-find", Go = "home-go", Branch = "home-branch",
            Found = "home-found", Due = "home-due";
    }

    public static class Rentals
    {
        public const string TabRentals = "rentals-tab-rentals", TabCustomers = "rentals-tab-customers", TabInvoices = "rentals-tab-invoices",
            Search = "rentals-search", Status = "rentals-status", Go = "rentals-go",
            RentalList = "rentals-list", CustomerList = "rentals-customers", InvoiceList = "rentals-invoices";
    }

    public static class Rental
    {
        public const string Number = "rental-no", Customer = "rental-customer", Status = "rental-status", Branch = "rental-branch",
            WrittenBy = "rental-emp", Start = "rental-start", Due = "rental-due", Returned = "rental-returned", Invoice = "rental-invoice",
            Amount = "rental-amount", LateFee = "rental-latefee", Damage = "rental-damage", Po = "rental-po", SavePo = "rental-po-save",
            Notes = "rental-notes", SaveNotes = "rental-notes-save",
            ReturnButton = "rental-btn-return", ExtendButton = "rental-btn-extend", DamageButton = "rental-btn-damage",
            InvoiceButton = "rental-btn-invoice", WaiveButton = "rental-btn-waive", CancelButton = "rental-btn-cancel",
            Items = "rental-items", Extensions = "rental-extensions", DamageList = "rental-damages";
    }

    public static class New
    {
        public const string Customer = "new-customer", Credit = "new-credit", Branch = "new-branch", Start = "new-start", Due = "new-due",
            Po = "new-po", Notes = "new-notes", Next = "new-next";
    }

    public static class Items
    {
        public const string Heading = "items-heading", Category = "items-category", Equipment = "items-equipment", Qty = "items-qty",
            Add = "items-add", List = "items-list", Back = "items-back", Next = "items-next";
    }

    public static class Confirm
    {
        public const string Details = "confirm-details", Lines = "confirm-lines", Back = "confirm-back", Create = "confirm-create";
    }

    public static class Return
    {
        public const string Number = "return-no", Info = "return-info", Date = "return-date", Recalculate = "return-recalc",
            Items = "return-items", Complete = "return-complete", Done = "return-done", Fees = "return-fees", InvoiceNow = "return-invoice";
    }

    public static class Extend
    {
        public const string Number = "extend-no", Customer = "extend-customer", CurrentDue = "extend-current", NewDue = "extend-newdue",
            Reason = "extend-reason", Save = "extend-save";
    }

    public static class Damage
    {
        public const string Number = "damage-no", Item = "damage-item", Type = "damage-type", Cost = "damage-cost", Calculate = "damage-calc",
            Charge = "damage-charge", Notes = "damage-notes", Add = "damage-add", List = "damage-list";
    }

    public static class Customers
    {
        public const string Name = "customers-name", City = "customers-city", Status = "customers-status", Go = "customers-go",
            New = "customers-new", List = "customers-list";
    }

    public static class Customer
    {
        public const string Title = "customer-title", Name = "customer-name", Address = "customer-address", City = "customer-city",
            State = "customer-state", Zip = "customer-zip", Phone = "customer-phone", Email = "customer-email", Limit = "customer-limit",
            Discount = "customer-discount", TaxExempt = "customer-exempt", Save = "customer-save", Hold = "customer-hold",
            NameRequired = "customer-name-required", Balance = "customer-balance", PastDue = "customer-pastdue",
            Contacts = "customer-contacts", ContactName = "contact-name", ContactPhone = "contact-phone", ContactEmail = "contact-email",
            ContactPrimary = "contact-primary", AddContact = "contact-add", NoteText = "note-text", AddNote = "note-add",
            History = "customer-history";
    }

    public static class Statement
    {
        public const string Customer = "statement-customer", From = "statement-from", To = "statement-to", Run = "statement-run", List = "statement-list";
    }

    public static class Invoicing
    {
        public const string Ready = "invoicing-ready", Heading = "invoicing-heading", Lines = "invoicing-lines", Rental = "invoicing-rental",
            Discount = "invoicing-discount", Late = "invoicing-late", Damage = "invoicing-damage", Tax = "invoicing-tax",
            Total = "invoicing-total", Create = "invoicing-create";
    }

    public static class Invoice
    {
        public const string Number = "invoice-no", Customer = "invoice-customer", Rental = "invoice-rental", Date = "invoice-date",
            Status = "invoice-status", Due = "invoice-due", ChangeDue = "invoice-due-save", Lines = "invoice-lines", Totals = "invoice-totals",
            Print = "invoice-print", Pay = "invoice-pay", Credit = "invoice-credit", Void = "invoice-void",
            Payments = "invoice-payments", Credits = "invoice-credits";
    }

    public static class Print
    {
        public const string Lines = "print-lines", Totals = "print-totals";
    }

    public static class Credit
    {
        public const string Number = "credit-invoice", Balance = "credit-balance", Amount = "credit-amount", Reason = "credit-reason", Save = "credit-save";
    }

    public static class Payments
    {
        public const string Customer = "payments-customer", Open = "payments-open", Method = "payments-method", Ref = "payments-ref",
            Post = "payments-post", Recent = "payments-recent";
    }

    public static class EquipmentList
    {
        public const string Category = "equiplist-category", Find = "equiplist-find", Inactive = "equiplist-inactive", Go = "equiplist-go",
            List = "equiplist-list";
    }

    public static class Equipment
    {
        public const string Title = "equipment-title", Code = "equipment-code", Descr = "equipment-descr", Category = "equipment-category",
            Daily = "equipment-daily", Weekly = "equipment-weekly", Replacement = "equipment-replacement", Save = "equipment-save",
            Stock = "equipment-stock", History = "equipment-history";
    }

    public static class Categories
    {
        public const string List = "categories-list", Name = "categories-name", Daily = "categories-daily", Weekly = "categories-weekly",
            LateFee = "categories-latefee", Add = "categories-add";
    }

    public static class Inventory
    {
        public const string Equipment = "inventory-equipment", Stock = "inventory-stock", Branch = "inventory-branch", Change = "inventory-change",
            Reason = "inventory-reason", Adjust = "inventory-adjust", From = "inventory-from", To = "inventory-to", Qty = "inventory-qty",
            Transfer = "inventory-transfer", Log = "inventory-log";
    }

    public static class Shop
    {
        public const string ShowOpen = "shop-open", ShowClosed = "shop-closed", List = "shop-list", Closing = "shop-closing", Cost = "shop-cost",
            Close = "shop-close", Equipment = "shop-equipment", Branch = "shop-branch", Qty = "shop-qty", Work = "shop-work", Send = "shop-send";
    }

    public static class RentalsOut
    {
        public const string Branch = "out-branch", Count = "out-count", List = "out-list";
    }

    public static class Overdue
    {
        public const string Branch = "overdue-branch", List = "overdue-list";
    }

    public static class Utilization
    {
        public const string List = "utilization-list";
    }

    public static class Revenue
    {
        public const string From = "revenue-from", To = "revenue-to", Branch = "revenue-branch", Run = "revenue-run", List = "revenue-list";
    }

    public static class Aging
    {
        public const string AsOf = "aging-asof", Run = "aging-run", DetailTitle = "aging-detail-title", Detail = "aging-detail", List = "aging-list";
    }

    public static class Settings
    {
        public const string List = "settings-list";
    }

    public static class Employees
    {
        public const string List = "employees-list", Mode = "employees-mode", Code = "employees-code", First = "employees-first", Last = "employees-last",
            Branch = "employees-branch", Role = "employees-role", Active = "employees-active", Save = "employees-save";
    }
}
