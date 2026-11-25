using DocumentFormat.OpenXml.Spreadsheet;

namespace EngineeringFort.OpenXml;

/// <summary>The room a sheet's printed page has for its rows, from its paper, margins and scale.</summary>
internal static class PrintPage
{
    #region Fields
    private const double PointsPerInch = 72;
    private const double PointsPerMillimetre = PointsPerInch / 25.4;
    private const double Percent = 100;

    /// <summary>Excel's scale where a sheet saves none: full size.</summary>
    private const uint FullScale = 100;

    /// <summary>Excel's paper when a sheet names none: Letter.</summary>
    private const uint DefaultPaperSize = 1;

    /// <summary>
    /// What a page is counted short of its room: Excel lays a page out in its printer's dots,
    /// rounding each row, and breaks a page itself before a row it has no room for. A page that
    /// breaks before Excel would leaves a little space at its foot; one that breaks after leaves
    /// a page of one or two rows.
    /// </summary>
    private const double Slack = 0.03;

    /// <summary>Paper sizes by ECMA-376's numbers (§18.3.1.63), short side and long side, in points.</summary>
    private static readonly Dictionary<uint, (double Short, double Long)> PaperSizes = new()
    {
        [DefaultPaperSize] = (8.5 * PointsPerInch, 11 * PointsPerInch), // Letter
        [5] = (8.5 * PointsPerInch, 14 * PointsPerInch), // Legal
        [8] = (297 * PointsPerMillimetre, 420 * PointsPerMillimetre), // A3
        [9] = (210 * PointsPerMillimetre, 297 * PointsPerMillimetre), // A4
        [11] = (148 * PointsPerMillimetre, 210 * PointsPerMillimetre), // A5
    };
    #endregion

    #region Methods
    /// <summary>
    /// The percent <paramref name="sheet"/> prints at: the scale it saved, or full size where it
    /// saved none and does not fit itself to its pages; <see langword="null"/> where it fits itself
    /// and no scale Excel worked out was saved.
    /// </summary>
    public static uint? Scale(Worksheet sheet) =>
        sheet.GetFirstChild<PageSetup>()?.Scale?.Value
        ?? (sheet.SheetProperties?.PageSetupProperties?.FitToPage?.Value is true ? null : FullScale);

    /// <summary>
    /// The height, in points at the sheet's own size, a page of <paramref name="sheet"/> printed at
    /// <paramref name="scale"/> percent has for rows after the first <paramref name="headerRows"/>,
    /// which every page repeats; <see cref="double.PositiveInfinity"/> where its paper or margins
    /// are not known, or no scale is, as when it fits itself to its pages.
    /// </summary>
    public static double RowsHeight(Worksheet sheet, uint headerRows, uint? scale, double defaultRowHeight)
    {
        if (scale is not { } percent || percent is 0 ||
            sheet.GetFirstChild<PageMargins>() is not { Top.Value: var top, Bottom.Value: var bottom } ||
            sheet.GetFirstChild<PageSetup>() is not { } setup ||
            !PaperSizes.TryGetValue(setup.PaperSize?.Value ?? DefaultPaperSize, out var paper))
            return double.PositiveInfinity;

        var paperHeight = setup.Orientation?.Value == OrientationValues.Landscape ? paper.Short : paper.Long;
        var printed = (paperHeight - (top + bottom) * PointsPerInch) / (percent / Percent);

        var heights = sheet.GetFirstChild<SheetData>()?.Elements<Row>()
            .Where(row => row.RowIndex?.Value <= headerRows)
            .ToDictionary(row => row.RowIndex!.Value, row => row.Height?.Value ?? defaultRowHeight) ?? [];
        var headings = Enumerable.Range(1, (int)headerRows).Sum(row => heights.GetValueOrDefault((uint)row, defaultRowHeight));

        return (printed - headings) * (1 - Slack);
    }
    #endregion
}
