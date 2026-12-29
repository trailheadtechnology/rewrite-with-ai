namespace RentalTrack.Web;

/// <summary>Sends bookmarks of the old app's pages to the new ones.</summary>
public static class OldAddresses
{
    public static void MapOldAddresses(this WebApplication app) => app.MapGet("/{page}.aspx", (string page, HttpRequest req) =>
    {
        string? Id(string name) => int.TryParse(req.Query[name], out var n) && n > 0 ? n.ToString() : null;
        string Branch() => int.TryParse(req.Query["br"], out var b) ? $"?branch={b}" : "";
        var id = Id("id");
        var isNew = req.Query["id"] == "0";
        return Results.LocalRedirect(page.ToLowerInvariant() switch
        {
            "login" => "/signin",
            "rentals" or "rentalreturn" or "rentalextend" or "damagecharge" => "/rentals",
            "rentalview" => id != null ? $"/rentals/{id}" : "/rentals",
            "rentalnew" or "rentalnewitems" or "rentalconfirm" => "/rentals/new",
            "customersearch" or "custstatement" => "/customers",
            "customeredit" => id != null ? $"/customers/{id}" : isNew ? "/customers/new" : "/customers",
            "invoicecreate" => Id("rental") is { } r ? $"/invoicing/{r}" : "/invoicing",
            "invoiceview" => id != null ? $"/invoices/{id}" : "/rentals",
            "invoiceprint" or "creditmemo" => "/rentals",
            "paymententry" => Id("cust") is { } c ? $"/payments?customer={c}" : "/payments",
            "equipmentlist" => "/equipment",
            "equipmentedit" => id != null ? $"/equipment/{id}" : isNew ? "/equipment/new" : "/equipment",
            "categories" => "/equipment/categories",
            "inventoryadjust" => "/equipment/inventory",
            "maintenance" => "/shop",
            "rptrentalsout" => "/reports/rentals-out" + (Branch()),
            "rptoverdue" => "/reports/overdue" + (Branch()),
            "rptutilization" => "/reports/utilization",
            "rptrevenue" => "/reports/revenue",
            "rptaging" => "/reports/aging",
            "settings" => "/settings",
            "employees" => "/employees",
            _ => "/"
        });
    });
}
