using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>What the app makes of numbers typed in unusual ways. The replacement value is a good box to try, because the old app has no limits on it.</summary>
public class OddNumbers(AppFixture fx) : Scenario(fx)
{
    private const string Negative = "Rates and replacement value can't be negative.";

    [Theory]
    [InlineData("$1,234.50", "1234.5000")]
    [InlineData("1,2,3", "123.0000")]
    [InlineData(" 75 ", "75.0000")]
    [InlineData("(20)", "-20.0000", Negative)] // question 19: refuse negative numbers
    [InlineData("20-", "-20.0000", Negative)]
    [InlineData("+8", "8.0000")]
    [InlineData("1e3", "1000.0000")]
    [InlineData("1E-2", "0.0100")]
    [InlineData(".5", "0.5000")]
    [InlineData("5.", "5.0000")]
    [InlineData("&H10", "16.0000")]
    [InlineData("&O17", "15.0000")]
    [InlineData("12.34567", "12.3457")]
    [InlineData("0.00005", "0.0001")]
    [InlineData("1 000", "Rates and replacement value must be numbers.")]
    [InlineData("5%", "Rates and replacement value must be numbers.")]
    [InlineData("$", "Rates and replacement value must be numbers.")]
    [InlineData("-$4", "-4.0000", Negative)]
    [InlineData("1.2.3", "Rates and replacement value must be numbers.")]
    [InlineData("€5", "Rates and replacement value must be numbers.")]
    [InlineData("1d", "Rates and replacement value must be numbers.")]
    [InlineData("True", "Rates and replacement value must be numbers.")]
    public async Task Numbers_typed_in_unusual_ways(string typed, string result, string? newResult = null)
    {
        result = Decided("Question 19: refuse negative numbers, and only whole numbers for days", result, newResult ?? result);
        await App.SignIn("MGR1");
        await App.Open(Screen.Equipment, 1);
        await App.Set(Ui.Equipment.Replacement, typed);
        await App.Press(Ui.Equipment.Save);
        Assert.Equal(result, await App.Ok() == "Saved." ? Db.Text("SELECT ReplacementValue FROM Equipment WHERE EquipmentID = 1") : await App.Error());
    }
}
