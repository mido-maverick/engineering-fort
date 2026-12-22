using DocumentFormat.OpenXml.Spreadsheet;
using System.Globalization;

namespace EngineeringFort.OpenXml;

/// <summary>
/// How tall Excel makes a row of wrapped text, estimated from a sheet's column widths and fonts, so
/// that a viewer showing the stored height — a preview, a phone, LibreOffice — shows every line.
/// CJK fonts such as 標楷體 set a CJK character an em wide and the rest about half. Excel keeps the
/// height a file stores only where the row is marked custom, and prints with the printer's metrics,
/// which can wrap a line that the screen does not: a sheet that cannot spare the line keeps blank
/// lines below its text.
/// </summary>
internal sealed class RowHeightEstimator
{
    #region Fields
    private const double PointsPerPixel = 0.75;

    /// <summary>A column's width unit is its default font's digit, about half an em: Calibri 11's is 7 px.</summary>
    private const double DigitPerEm = 0.5;

    /// <summary>
    /// What a column leaves beside its text, in pixels: the 5 of ECMA-376 §18.3.1.13, and 3 more
    /// that Excel wraps short of, found by fitting some 700 rows of 9 pt 標楷體 to their text in it.
    /// </summary>
    private const double ColumnPaddingPixels = 8;

    /// <summary>
    /// What one level of a cell's indent takes from its text, in pixels: about a character of the
    /// default font, counted a little wide so that an estimate errs towards a row too tall.
    /// </summary>
    private const double IndentPixels = 10;

    private const double DefaultFontSize = 11;

    /// <summary>Excel's width when a sheet sets none.</summary>
    private const double DefaultColumnWidth = 8.43;

    /// <summary>Excel's row height when a sheet sets none, in points.</summary>
    private const double ExcelDefaultRowHeight = 15;

    /// <summary>A half-width character's share of an em.</summary>
    private const double HalfWidth = 0.5;

    /// <summary>A line of a CJK font in Excel, in ems: three lines of 8 pt 標楷體 take 33.75 pt.</summary>
    private const double LineHeight = 1.4;

    /// <summary>
    /// What Excel does not start a line with, which it carries down with the character before it:
    /// punctuation and closing brackets and quotes, in code point order.
    /// </summary>
    private const string NoLineStart = "!%),.:;?]}、。〉》」』】〕〞！），．：；？］｝～";

    /// <summary>Row heights, and each line of a row, go by whole pixels.</summary>
    private const double HeightStep = 0.75;

    /// <summary>The tallest row Excel allows.</summary>
    private const double MaxHeight = 409.5;

    /// <summary>The first character set an em wide: CJK, its punctuation, and the symbols CJK fonts draw full width.</summary>
    private const char FirstFullWidth = ' ';

    private const char FirstHalfWidthForm = '｡';
    private const char LastHalfWidthForm = 'ￜ';

    private readonly double _pixelsPerUnit;
    private readonly double _defaultWidth;
    private readonly Dictionary<int, double> _widths = [];
    private readonly double[] _fontSizes;
    private readonly uint[] _styleFonts;
    private readonly uint[] _styleIndents;
    private readonly bool[] _styleCentred;
    private readonly double _defaultFontSize;
    #endregion

    #region Constructors
    public RowHeightEstimator(Worksheet sheet, Stylesheet? styles)
    {
        _fontSizes = [.. styles?.Fonts?.Elements<Font>().Select(font => font.FontSize?.Val?.Value ?? DefaultFontSize) ?? []];
        CellFormat[] formats = [.. styles?.CellFormats?.Elements<CellFormat>() ?? []];
        _styleFonts = [.. formats.Select(format => format.FontId?.Value ?? 0)];
        _styleIndents = [.. formats.Select(format => format.Alignment?.Indent?.Value ?? 0)];
        _styleCentred = [.. formats.Select(format => format.Alignment?.Vertical?.Value == VerticalAlignmentValues.Center)];

        var baseFont = styles?.CellStyleFormats?.Elements<CellFormat>().FirstOrDefault()?.FontId?.Value ?? 0;
        _defaultFontSize = baseFont < _fontSizes.Length ? _fontSizes[baseFont] : DefaultFontSize;
        _pixelsPerUnit = Math.Round(_defaultFontSize / PointsPerPixel * DigitPerEm);

        var sheetFormat = sheet.GetFirstChild<SheetFormatProperties>();
        _defaultWidth = sheetFormat?.DefaultColumnWidth?.Value ?? DefaultColumnWidth;
        DefaultRowHeight = sheetFormat?.DefaultRowHeight?.Value ?? ExcelDefaultRowHeight;
        foreach (var column in sheet.GetFirstChild<Columns>()?.Elements<Column>() ?? [])
        {
            if (column is not { Min.Value: var min, Max.Value: var max, Width.Value: var width }) continue;
            for (var index = (int)min - 1; index < max; index++) _widths[index] = width;
        }
    }
    #endregion

    #region Properties
    /// <summary>The height of a row the sheet sets none for, in points.</summary>
    public double DefaultRowHeight { get; }
    #endregion

    #region Methods
    /// <summary>
    /// The height <paramref name="text"/> needs in the column at <paramref name="column"/>, styled
    /// <paramref name="style"/>, and <paramref name="uncentredExtraLines"/> lines more where it wraps
    /// — a paragraph of it takes more than a line — unless the style centres it vertically.
    /// </summary>
    public double Height(int column, uint? style, string text, int uncentredExtraLines = 0)
    {
        if (text.Length is 0) return 0;

        var (size, indent, centred) = style is { } index && index < _styleFonts.Length
            ? (_styleFonts[index] < _fontSizes.Length ? _fontSizes[_styleFonts[index]] : _defaultFontSize, _styleIndents[index] * IndentPixels, _styleCentred[index])
            : (_defaultFontSize, 0.0, false);
        var width = (_widths.GetValueOrDefault(column, _defaultWidth) * _pixelsPerUnit - ColumnPaddingPixels - indent) * PointsPerPixel;

        var paragraphs = text.ReplaceLineEndings("\n").Split('\n');
        var lines = paragraphs.Sum(paragraph => Lines(paragraph, width / size));
        if (!centred && lines > paragraphs.Length) lines += uncentredExtraLines;
        var line = Math.Ceiling(size * LineHeight / HeightStep) * HeightStep;
        return Math.Min(lines * line, MaxHeight);
    }

    /// <summary>A value as a cell shows it, for <see cref="Height"/>.</summary>
    public static string Text(object? value) => value switch
    {
        null => "",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };

    /// <summary>
    /// The lines <paramref name="paragraph"/> wraps to in <paramref name="ems"/> ems: CJK breaks
    /// after any character, other text between words, and a word too long for a line by character.
    /// </summary>
    private static int Lines(string paragraph, double ems)
    {
        if (ems <= 0) return 1;

        var lines = 1;
        var used = 0.0;
        foreach (var unit in Units(paragraph))
        {
            var width = unit.Sum(Width);
            if (used + width <= ems) { used += width; continue; }
            if (width <= ems) { lines++; used = width; continue; }

            foreach (var c in unit)
            {
                if (used + Width(c) > ems && used > 0) { lines++; used = 0; }
                used += Width(c);
            }
        }
        return lines;
    }

    /// <summary>
    /// What a line may not break inside: a full-width character alone, or a word with the space
    /// after it, either with what <see cref="NoLineStart"/> lists after it.
    /// </summary>
    private static List<string> Units(string paragraph)
    {
        var units = new List<string>();
        var start = 0;
        for (var i = 0; i < paragraph.Length; i++)
        {
            var c = paragraph[i];
            if (i == start && units.Count > 0 && NoLineStart.Contains(c))
            {
                units[^1] += c;
                start = i + 1;
            }
            else if (IsFullWidth(c))
            {
                if (i > start && NoLineStart.Contains(c))
                {
                    // Ends the half-width word before it, as 「CO2，」.
                    units.Add(paragraph[start..(i + 1)]);
                }
                else
                {
                    if (i > start) units.Add(paragraph[start..i]);
                    units.Add(c.ToString());
                }
                start = i + 1;
            }
            else if (c == ' ')
            {
                units.Add(paragraph[start..(i + 1)]);
                start = i + 1;
            }
        }
        if (start < paragraph.Length) units.Add(paragraph[start..]);
        return units;
    }

    private static double Width(char c) => IsFullWidth(c) ? 1 : HalfWidth;

    private static bool IsFullWidth(char c) =>
        c >= FirstFullWidth && c is not (>= FirstHalfWidthForm and <= LastHalfWidthForm);
    #endregion
}
