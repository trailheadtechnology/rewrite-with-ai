namespace RentalTrack.Web;

/// <summary>Sends bookmarks of the old app's pages to the new ones.</summary>
public static class OldAddresses
{
    public static void MapOldAddresses(this WebApplication app) => app.MapGet("/{page}.aspx", (string page, HttpRequest req) =>
    {
        string? Id(string name) => int.TryParse(req.Query[name], out var n) && n > 0 ? n.ToString() : null;
        var id = Id("id");
        return Results.LocalRedirect(page.ToLowerInvariant() switch
        {
            "login" => "/signin",
            "rentals" or "rentalreturn" or "rentalextend" or "damagecharge" => "/rentals",
            "rentalview" => id != null ? $"/rentals/{id}" : "/rentals",
            "rentalnew" or "rentalnewitems" or "rentalconfirm" => "/rentals/new",
            "customersearch" or "custstatement" => "/customers",
            "customeredit" => id != null ? $"/customers/{id}" : "/customers",
            "invoicecreate" => Id("rental") is { } r ? $"/invoicing/{r}" : "/invoicing",
            "invoiceview" => id != null ? $"/invoices/{id}" : "/rentals",
            "invoiceprint" or "creditmemo" => "/rentals",
            "paymententry" => Id("cust") is { } c ? $"/payments?customer={c}" : "/payments",
            "equipmentlist" => "/equipment",
            "equipmentedit" => id != null ? $"/equipment/{id}" : "/equipment",
            "categories" => "/equipment/categories",
            "inventoryadjust" => "/equipment/inventory",
            "maintenance" => "/shop",
            "rptrentalsout" => "/reports/rentals-out" + (Id("br") is { } b ? $"?branch={b}" : ""),
            "rptoverdue" => "/reports/overdue" + (Id("br") is { } b ? $"?branch={b}" : ""),
            "rptutilization" => "/reports/utilization",
            "rptrevenue" => "/reports/revenue",
            "rptaging" => "/reports/aging",
            "settings" => "/settings",
            "employees" => "/employees",
            _ => "/"
        });
    });
}
