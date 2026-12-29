namespace RentalTrack.Core;

public sealed class NightlyJob(Db db)
{
    /// <summary>In this order. The hold uses the new business date, so the date has to move first.</summary>
    private static readonly string[] Steps = ["job_StockCheck", "job_RollBusinessDate", "job_HoldPastDue", "job_PurgeLogs"];

    /// <summary>Runs every step, and stops at the first one that fails.</summary>
    public async Task<bool> Run(TextWriter log)
    {
        foreach (var step in Steps)
        {
            await log.WriteLineAsync($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {step}");
            try
            {
                await db.Exec(step);
            }
            catch (Exception ex)
            {
                await log.WriteLineAsync($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {step} failed. The steps after it didn't run. {ex.Message}");
                return false;
            }
        }
        return true;
    }
}
