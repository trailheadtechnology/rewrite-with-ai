using RentalTrack.Core;

namespace RentalTrack.Web;

public static class Services
{
    /// <summary>None of these keep anything between calls, so everyone shares one of each.</summary>
    public static void AddRentalTrack(this IServiceCollection s) => s
        .AddSingleton<SettingsService>().AddSingleton<StaffService>()
        .AddSingleton<RentalService>().AddSingleton<NewRentalService>().AddSingleton<ReturnService>().AddSingleton<DamageService>()
        .AddSingleton<InvoiceService>().AddSingleton<PaymentService>()
        .AddSingleton<CustomerService>()
        .AddSingleton<EquipmentService>().AddSingleton<CategoryService>().AddSingleton<StockService>().AddSingleton<ShopService>()
        .AddSingleton<ReportService>();
}
