using RentalTrack.Core;

namespace RentalTrack.Web;

public static class Services
{
    public static void AddRentalTrack(this IServiceCollection s)
    {
        s.AddSingleton<SettingsService>();
        s.AddSingleton<StaffService>();
        s.AddSingleton<ReturnService>();
    }
}
