namespace RentalTrack.Tests.Harness;

/// <summary>A table as the user sees it.</summary>
public sealed class Table
{
    public bool Exists { get; set; }
    public string[] Headers { get; set; } = [];
    public Row[] Rows { get; set; } = [];
    /// <summary>Text shown in place of rows, such as "None."</summary>
    public string Note { get; set; } = "";
    public string Pager { get; set; } = "";

    public sealed class Row
    {
        public string[] Cells { get; set; } = [];
        public bool Late { get; set; }
        public string Background { get; set; } = "";
    }

    public string Cell(int row, string header)
    {
        var i = Array.IndexOf(Headers, header);
        if (i < 0) throw new ArgumentException($"No column '{header}'. There is: {string.Join(", ", Headers)}");
        return Rows[row].Cells[i];
    }

    /// <summary>One line of text for each row, with the cells separated by " | ". An empty cell is "-".</summary>
    public string Text => string.Join("\n", Rows.Select((_, i) => Line(i)));

    public string Line(int row) => string.Join(" | ", Rows[row].Cells.Select(c => c == "" ? "-" : c));

    public int Find(string text)
    {
        var i = Array.FindIndex(Rows, r => r.Cells.Contains(text));
        if (i < 0) throw new ArgumentException($"No row with '{text}' in:\n{Text}");
        return i;
    }
}
