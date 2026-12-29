using System.Globalization;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace RentalTrack.Core;

/// <summary>Something the business rules don't allow. The message is what the user sees.</summary>
public class RuleException(string message) : Exception(message);

/// <summary>Someone else changed it since the page opened. The page shows what it is now, so the user can check and try again.</summary>
public sealed class ChangedException(string message) : RuleException(message);

/// <summary>The person signed in. Read once at sign-in, so changes take effect the next time they sign in.</summary>
public sealed record CurrentUser(int EmpId, string Code, string Name, string Role, int BranchId, string BranchName, string SessionId)
{
    /// <summary>Admins can do everything managers can.</summary>
    public bool IsManager => Role is "M" or "A";
    public bool IsAdmin => Role == "A";

    /// <summary>A last check behind the pages, which don't show others the button.</summary>
    public void MustBeManager()
    {
        if (!IsManager) throw new RuleException("Only a manager can do that.");
    }

    public void MustBeAdmin()
    {
        if (!IsAdmin) throw new RuleException("Only an admin can do that.");
    }
}

/// <summary>How amounts and dates look on screen. The same as in the old app.</summary>
public static class Fmt
{
    public static readonly CultureInfo Culture = MakeCulture();

    private static CultureInfo MakeCulture()
    {
        var c = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        c.NumberFormat.CurrencyNegativePattern = 0; // ($5.00)
        return CultureInfo.ReadOnly(c);
    }

    /// <summary>-$5.00, for totals and labels.</summary>
    public static string Money(decimal v) => v.ToString("$#,##0.00;-$#,##0.00", Culture);
    /// <summary>($5.00), for columns in most lists.</summary>
    public static string Usd(decimal v) => v.ToString("c", Culture);
    public static string UsdWhole(decimal v) => v.ToString("c0", Culture);
    /// <summary>5.00, for boxes you type in.</summary>
    public static string Plain(decimal v) => v.ToString("0.00", Culture);
    /// <summary>With every decimal it has.</summary>
    public static string Exact(decimal v) => v.ToString(Culture);
    /// <summary>5 or 7.5, for percents.</summary>
    public static string Percent(decimal v) => v.ToString("0.##", Culture);
    public static string Date(DateTime? d) => d?.ToString("MM/dd/yyyy", Culture) ?? "";
    /// <summary>The only format date boxes accept.</summary>
    public static string DateBox(DateTime d) => d.ToString("yyyy-MM-dd", Culture);
}

/// <summary>
/// Reads what people type. Uses the same conversions as the old app, so "$1,000" and "(5)" are still numbers.
/// </summary>
public static class Typed
{
    public static decimal? Number(string? text) =>
        WithCulture(() => Information.IsNumeric(text) ? Conversions.ToDecimal(text) : (decimal?)null);

    /// <summary>Question 11: payments, credits and repair costs are in whole cents.</summary>
    public static decimal WholeCents(decimal amount) =>
        decimal.Round(amount, 2) == amount ? amount : throw new RuleException("Amounts can't have fractions of a cent.");

    public static int? Whole(string? text) => int.TryParse(text, NumberStyles.Integer, Fmt.Culture, out var n) ? n : null;

    public static DateTime? Date(string? text) => DateTime.TryParse(text, Fmt.Culture, out var d) ? d : null;

    private static T WithCulture<T>(Func<T> f)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = Fmt.Culture;
        try { return f(); }
        finally { CultureInfo.CurrentCulture = before; }
    }
}

public static class Round
{
    /// <summary>To the cent, with half a cent going up. Used for every amount. Late fees too, since question 5.</summary>
    public static decimal HalfUp(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}

internal static class Text
{
    public static string? OrNull(this string s) => s == "" ? null : s;
}
