using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace RentalTrack.Tests.Harness;

/// <summary>
/// One person using the app in a browser.
/// Scenarios only use the names in <see cref="Ui"/>. Each app says how those names map to its own URLs and controls.
/// </summary>
public abstract class RentalApp(IPage page, string baseUrl)
{
    public IPage Page => page;
    public string BaseUrl => baseUrl;

    /// <summary>The CSS selector for a name in <see cref="Ui"/>.</summary>
    protected abstract string Css(string name);

    /// <summary>Goes to a screen by its URL, doing whatever the app needs to have the right record open.</summary>
    public abstract Task Open(Screen screen, int id = 0);

    /// <summary>Opens the sign-in page with a page to go to afterward.</summary>
    public abstract Task OpenSignIn(string returnTo);

    /// <summary>The screen that's showing now.</summary>
    public abstract Screen Where { get; }

    /// <summary>Script that notes the state of the page before an action.</summary>
    protected abstract string MarkScript { get; }

    /// <summary>Script that is true once the page has loaded, or has finished reacting since the mark.</summary>
    protected abstract string SettledScript { get; }

    /// <summary>Runs the app's nightly job and gives back its exit code.</summary>
    public abstract int RunNightlyJob();

    protected async Task Goto(string path)
    {
        await page.GotoAsync(baseUrl + path);
        await Settled();
    }

    private Task Settled() => page.WaitForFunctionAsync(SettledScript);

    private async Task Act(Func<Task> action)
    {
        await page.EvaluateAsync(MarkScript);
        await action();
        await Settled();
    }

    public async Task SignIn(string code)
    {
        if (Where != Screen.SignIn) await Goto("/");
        await Set(Ui.SignIn.Code, code);
        await Press(Ui.SignIn.Go);
    }

    /// <summary>Types text, picks a list item by its text, or ticks a box ("on" or "off").</summary>
    public Task Set(string field, string value) => Put(page.Locator(Css(field)), value);

    private static async Task Put(ILocator loc, string value)
    {
        var kind = await loc.EvaluateAsync<string>("e => e.tagName === 'SELECT' ? 'select' : e.type");
        if (kind == "select") await loc.SelectOptionAsync(new SelectOptionValue { Label = value });
        else if (kind is "checkbox") await loc.SetCheckedAsync(value == "on");
        else await loc.FillAsync(value);
    }

    /// <summary>Picks the list item that starts with this text.</summary>
    public async Task Pick(string list, string start)
    {
        var all = await page.Locator(Css(list)).Locator("option").AllTextContentsAsync();
        await Set(list, all.FirstOrDefault(o => o.StartsWith(start, StringComparison.Ordinal))
            ?? throw new ArgumentException($"No '{start}' in: {string.Join("; ", all)}"));
    }

    /// <summary>Changes a list that makes the page react by itself.</summary>
    public Task Choose(string field, string value) => Act(() => Set(field, value));

    public Task Press(string button) => Act(() => page.Locator(Css(button)).ClickAsync());

    /// <summary>Presses the Enter key in a box.</summary>
    public Task PressEnter(string field) => Act(() => page.Locator(Css(field)).PressAsync("Enter"));

    /// <summary>Presses a button that the page itself refuses, so nothing is sent.</summary>
    public virtual Task PressBlocked(string button) => page.Locator(Css(button)).ClickAsync();

    /// <summary>Clicks a link by its text, in the page or the menu.</summary>
    public Task Follow(string linkText) =>
        Act(() => page.GetByRole(AriaRole.Link, new() { Name = linkText, Exact = true }).First.ClickAsync());

    public Task PressInRow(string table, int row, string linkText) =>
        Act(() => DataRow(table, row).GetByText(linkText, new() { Exact = true }).ClickAsync());

    public Task PressPage(string table, string pageText) =>
        Act(() => page.Locator(Css(table)).Locator("tr").Last.GetByText(pageText, new() { Exact = true }).ClickAsync());

    public async Task SetInRow(string table, int row, string header, string value)
    {
        var i = Array.IndexOf((await Table(table)).Headers, header);
        await Put(DataRow(table, row).Locator("td").Nth(i).Locator("input"), value);
    }

    private ILocator DataRow(string table, int row) =>
        page.Locator(Css(table)).Locator("tr:has(> td)").Nth(row);

    /// <summary>The text of a label, or the value of an input. Empty if it isn't there.</summary>
    public async Task<string> Read(string name)
    {
        var loc = page.Locator(Css(name));
        if (await loc.CountAsync() == 0) return "";
        return Clean(await loc.First.EvaluateAsync<string>("""
            e => e.tagName === 'SELECT' ? (e.selectedIndex < 0 ? '' : e.options[e.selectedIndex].text)
               : e.type === 'checkbox' ? (e.checked ? 'on' : 'off')
               : (e.tagName === 'INPUT' || e.tagName === 'TEXTAREA') ? e.value : e.innerText
            """));
    }

    public async Task<string[]> Options(string list) =>
        (await page.Locator(Css(list)).Locator("option").AllTextContentsAsync()).Select(Clean).ToArray();

    public async Task<bool> Shows(string name)
    {
        var loc = page.Locator(Css(name));
        return await loc.CountAsync() > 0 && await loc.First.IsVisibleAsync();
    }

    public Task<bool> Enabled(string name) => page.Locator(Css(name)).IsEnabledAsync();

    public Task<string> Error() => Messages(".err");
    public Task<string> Ok() => Messages(".ok");

    private async Task<string> Messages(string css) =>
        string.Join(" ", (await page.Locator(css).AllInnerTextsAsync()).Select(Clean).Where(t => t != ""));

    /// <summary>Everything in the body of the page, with spacing evened out.</summary>
    public async Task<string> PageText() => Clean(await page.Locator("body").InnerTextAsync());

    public async Task<string[]> Menu() => (await page.Locator("#nav a").AllInnerTextsAsync()).Select(Clean).ToArray();

    public async Task<Table> Table(string name)
    {
        var loc = page.Locator(Css(name));
        if (await loc.CountAsync() == 0) return new Table();
        return await loc.First.EvaluateAsync<Table>("""
            t => {
              const clean = s => (s || '').replace(/\s+/g, ' ').trim();
              const cell = c => {
                const parts = [...c.querySelectorAll('input:not([type=hidden])')]
                  .map(i => i.type === 'checkbox' ? (i.checked ? '[x]' : '[ ]') : '[' + i.value + ']');
                const txt = clean(c.innerText);
                if (txt) parts.push(txt);
                return parts.join(' ');
              };
              const out = { exists: t.tagName === 'TABLE', headers: [], rows: [], note: '', pager: '' };
              if (!out.exists) return out;
              for (const r of t.rows) {
                const cells = [...r.cells];
                if (cells.every(c => c.tagName === 'TH')) { out.headers = cells.map(cell); continue; }
                if (r.classList.contains('pager') || cells[0].querySelector('table')) { out.pager = cell(cells[0]); continue; }
                if (cells.length === 1 && cells[0].colSpan > 1) { out.note = cell(cells[0]); continue; }
                out.rows.push({ cells: cells.map(cell), late: r.classList.contains('late'), background: r.style.backgroundColor || '' });
              }
              return out;
            }
            """);
    }

    protected static string Clean(string? s) => Regex.Replace(s ?? "", @"\s+", " ").Trim();
}
