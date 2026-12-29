using System.Text.RegularExpressions;
using Microsoft.Playwright;
using RentalTrack.Tests.Apps;
using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Compare;

/// <summary>
/// Opens each page in both apps on the same data, lists the differences in the text, and saves a picture of each.
/// It isn't part of the normal run. Use compare.cmd.
/// </summary>
public class SideBySide(AppFixture fx)
{
    private sealed record Shot(string Name, string Who, Screen Screen, int Id = 0, Func<RentalApp, Task>? Then = null, bool Reset = false);

    private static readonly Shot[] Shots =
    [
        new("return", "CTR1", Screen.RentalReturn, 1048),
        new("return-error", "CTR1", Screen.RentalReturn, 1048, async a => { await a.SetInRow(Ui.Return.Items, 0, "Returning", "5"); await a.Press(Ui.Return.Recalculate); }),
        new("return-done-late", "CTR1", Screen.RentalReturn, 1041, a => a.Press(Ui.Return.Complete), true),
        new("return-done-part", "CTR1", Screen.RentalReturn, 1048, async a => { await a.SetInRow(Ui.Return.Items, 0, "Back", "off"); await a.Press(Ui.Return.Complete); }, true)
    ];

    [Fact(Explicit = true)]
    public async Task Compare_every_page()
    {
        var folder = Environment.GetEnvironmentVariable("RENTALTRACK_PICTURES")
            ?? throw new InvalidOperationException("Set RENTALTRACK_PICTURES to a folder for the pictures.");
        var only = Environment.GetEnvironmentVariable("RENTALTRACK_COMPARE") ?? "";
        Directory.CreateDirectory(folder);
        var report = new List<string>();
        foreach (var s in Shots.Where(s => s.Name.StartsWith(only)))
        {
            fx.Db.Reset();
            var text = new string[2];
            for (var i = 0; i < 2; i++)
            {
                if (s.Reset) fx.Db.Reset();
                var app = i == 0 ? await fx.NewPerson() : await fx.NewPersonOnTheOtherApp();
                try
                {
                    if (s.Who != "") await app.SignIn(s.Who);
                    await app.Open(s.Screen, s.Id);
                    if (s.Then != null) await s.Then(app);
                    await app.Page.ScreenshotAsync(new() { Path = Path.Combine(folder, $"{s.Name}-{(app is OldApp ? "old" : "new")}.png"), FullPage = true });
                    text[app is OldApp ? 0 : 1] = await app.Page.EvaluateAsync<string>(ReadPage);
                }
                catch (Exception ex)
                {
                    text[app is OldApp ? 0 : 1] = "Couldn't open it: " + ex.Message.Split('\n')[0];
                }
                await app.Page.Context.CloseAsync();
            }
            var (old, now) = (Words(text[0]), Words(text[1]));
            if (old.SequenceEqual(now)) { report.Add($"{s.Name}: same text"); continue; }
            var at = old.Zip(now).TakeWhile(p => p.First == p.Second).Count();
            report.Add($"{s.Name}: different from word {at}\n    old: {string.Join(" ", old.Skip(Math.Max(0, at - 3)).Take(25))}\n    new: {string.Join(" ", now.Skip(Math.Max(0, at - 3)).Take(25))}");
        }
        await File.WriteAllLinesAsync(Path.Combine(folder, "report.txt"), report, TestContext.Current.CancellationToken);
    }

    /// <summary>Everything a person can see, in order: text, [buttons], {boxes and lists}, and *bold red* style marks.</summary>
    private const string ReadPage = """
        () => {
          const out = [];
          const walk = n => {
            if (n.nodeType === 3) { if (n.textContent.trim()) out.push(n.textContent.trim()); return; }
            if (n.nodeType !== 1 || ["SCRIPT", "STYLE", "TITLE", "DIALOG"].includes(n.tagName)) return;
            const css = getComputedStyle(n);
            if (css.display === "none" || css.visibility === "hidden" || n.type === "hidden") return;
            if (n.tagName === "INPUT") {
              if (["submit", "button"].includes(n.type)) out.push("[" + n.value + "]");
              else if (["checkbox", "radio"].includes(n.type)) out.push(n.checked ? "{x}" : "{ }");
              else out.push("{" + n.type + ":" + n.value + "}");
              return;
            }
            if (n.tagName === "TEXTAREA") { out.push("{" + n.value + "}"); return; }
            if (n.tagName === "SELECT") { out.push("{" + n.selectedOptions[0]?.text + " of " + [...n.options].map(o => o.text).join(",") + "}"); return; }
            if (n.tagName === "BUTTON" && !n.classList.contains("link")) { out.push("[" + n.innerText + "]"); return; }
            if (n.tagName === "TR" && css.backgroundColor !== "rgba(0, 0, 0, 0)") out.push("(row " + css.backgroundColor + ")");
            n.childNodes.forEach(walk);
          };
          walk(document.body);
          return out.join(" ");
        }
        """;

    private static string[] Words(string s) => Regex.Split(Regex.Replace(Regex.Replace(s.Trim(), @"\s+([,.):;%])", "$1"), @"\(\s+", "("), @"\s+");
}
