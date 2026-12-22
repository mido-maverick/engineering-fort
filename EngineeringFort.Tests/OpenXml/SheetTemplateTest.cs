using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using EngineeringFort.OpenXml;

namespace EngineeringFort.Tests.OpenXml;

public class SheetTemplateTest
{
    private const string First = "First";
    private const string Second = "Second";
    private const string Token = "{name}";
    private const uint HeaderRows = 2;
    private const int ColumnCount = 3;
    private const double SampleHeight = 13.5;
    private const double ColumnWidth = 10.5;
    private const double DataFontSize = 8;
    private const uint FirstScale = 98;
    private const uint SecondScale = 97;
    private const int FixedSample = 0;
    private const int FittedSample = 1;
    private const uint DataStyle = 1;
    private const uint CentredStyle = 2;

    /// <summary>The sample rows' column that centres its text vertically; the others do not.</summary>
    private const int CentredColumn = 1;

    /// <summary>A line of <see cref="DataFontSize"/> text, in whole pixels.</summary>
    private const double DataLineHeight = 11.25;

    private const int ExtraLines = 2;

    /// <summary>A4's short side, the height of the template's landscape page, in points.</summary>
    private const double PaperHeight = 210 / 25.4 * 72;

    private const uint A4 = 9;
    private const double MarginInches = 0.5;
    private const double PointsPerInch = 72;

    /// <summary>Excel's row height, which the template's heading rows keep, setting none.</summary>
    private const double DefaultRowHeight = 15;

    /// <summary>What a page may be counted short of its room, at most.</summary>
    private const double PageSlack = 0.05;

    /// <summary>The scale Excel prints a sheet at that saves none and does not fit itself to its pages.</summary>
    private const uint FullScale = 100;

    /// <summary>Six full-width characters fill a line of the template's columns; a comma after the sixth takes it down with it.</summary>
    private const string CommaAfterAFullLine = "危危危危危危，危危危危危";

    /// <summary>As <see cref="CommaAfterAFullLine"/>, the comma after a half-width word that ends the line.</summary>
    private const string CommaAfterAHalfWidthWord = "危危危危危AB，危危危危危";

    /// <summary>Eight full-width characters, which wrap to two lines of the template's columns.</summary>
    private const string Wrapping = "危危危危危危危危";

    /// <summary>Two lines that do not wrap.</summary>
    private const string TwoParagraphs = "one\ntwo";

    private static readonly string Long = new('危', 60);

    /// <summary>
    /// Two template sheets, <see cref="Second"/> first: a title with a token, a heading row, two
    /// sample rows, a page break of their own, and each its own fitted scale, or, without
    /// <paramref name="savedScales"/>, neither a scale nor fitting.
    /// </summary>
    private static MemoryStream Template(bool savedScales = true)
    {
        var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();

            workbookPart.AddNewPart<WorkbookStylesPart>().Stylesheet = new Stylesheet(
                new Fonts(new Font(new FontSize { Val = 11 }), new Font(new FontSize { Val = DataFontSize })),
                new Fills(new Fill(new PatternFill { PatternType = PatternValues.None })),
                new Borders(new Border()),
                new CellStyleFormats(new CellFormat { FontId = 0 }),
                new CellFormats(
                    new CellFormat { FontId = 0 },
                    new CellFormat { FontId = 1, ApplyFont = true },
                    new CellFormat(new Alignment { Vertical = VerticalAlignmentValues.Center }) { FontId = 1, ApplyFont = true, ApplyAlignment = true }));

            workbookPart.AddNewPart<SharedStringTablePart>().SharedStringTable =
                new SharedStringTable(new SharedStringItem(new Text($"Title {Token}")));

            var second = TemplateSheet(workbookPart, savedScales ? SecondScale : null);
            var first = TemplateSheet(workbookPart, savedScales ? FirstScale : null);
            workbookPart.Workbook.AppendChild(new Sheets(
                new Sheet { Name = Second, SheetId = 1, Id = workbookPart.GetIdOfPart(second) },
                new Sheet { Name = First, SheetId = 2, Id = workbookPart.GetIdOfPart(first) }));
        }
        stream.Position = 0;
        return stream;
    }

    private static WorksheetPart TemplateSheet(WorkbookPart workbookPart, uint? scale)
    {
        var data = new SheetData(new Row(
            new Cell { CellReference = "A1", DataType = CellValues.SharedString, CellValue = new CellValue("0") })
        { RowIndex = 1 });
        for (var row = 2u; row <= HeaderRows; row++) data.Append(new Row { RowIndex = row });
        for (var row = HeaderRows + 1; row <= HeaderRows + 2; row++)
            data.Append(new Row(Enumerable.Range(0, ColumnCount).Select(column =>
                new Cell { CellReference = $"{SpreadsheetNames.ColumnName(column)}{row}", StyleIndex = column == CentredColumn ? CentredStyle : DataStyle }))
            { RowIndex = row, Height = SampleHeight, CustomHeight = true });

        var part = workbookPart.AddNewPart<WorksheetPart>();
        part.Worksheet = new Worksheet(
            new Columns(new Column { Min = 1, Max = ColumnCount, Width = ColumnWidth, CustomWidth = true }),
            data,
            new PageMargins { Left = MarginInches, Right = MarginInches, Top = MarginInches, Bottom = MarginInches, Header = 0, Footer = 0 },
            new PageSetup { PaperSize = A4, Orientation = OrientationValues.Landscape, Scale = scale, FitToHeight = 0 },
            new RowBreaks(new Break { Id = HeaderRows + 1, ManualPageBreak = true }) { Count = 1, ManualBreakCount = 1 });
        if (scale is not null) part.Worksheet.SheetProperties = new SheetProperties(new PageSetupProperties { FitToPage = true });
        return part;
    }

    /// <summary>
    /// A sheet of each template, each a fixed row, a short fitted row and a long one, a page
    /// asked to break after the first and after the last.
    /// </summary>
    private static SheetFill[] Fills { get; } =
    [
        Fill(First, "One"),
        Fill(Second, "Two"),
    ];

    private static SheetFill Fill(string template, string name) =>
        new(template, HeaderRows, name, new Dictionary<string, string> { [Token] = name }, rows =>
        {
            rows.Add(FixedSample, fitText: false, "fixed", 1);
            rows.NewPage();
            rows.Add(FittedSample, fitText: true, "short");
            rows.Add(FittedSample, fitText: true, "long", Long);
            rows.NewPage();
        });

    private static SpreadsheetDocument Written(IEnumerable<SheetFill> fills, bool savedScales = true)
    {
        using var template = Template(savedScales);
        var output = new MemoryStream();
        SheetTemplate.Write(template, output, fills);
        output.Position = 0;
        return SpreadsheetDocument.Open(output, isEditable: false);
    }

    private static WorkbookPart BookPart(SpreadsheetDocument document) =>
        document.WorkbookPart ?? throw new InvalidDataException("The document has no workbook.");

    private static Worksheet[] Worksheets(SpreadsheetDocument document) =>
    [
        .. BookPart(document).Workbook.Descendants<Sheet>()
            .Select(sheet => ((WorksheetPart)BookPart(document).GetPartById(sheet.Id?.Value ?? "")).Worksheet),
    ];

    private static Row[] Rows(Worksheet sheet) =>
        [.. sheet.Elements<SheetData>().SelectMany(data => data.Elements<Row>()).Where(row => row.RowIndex?.Value > HeaderRows)];

    [Fact]
    public void Write_ShouldWriteTheFillsInOrder_EachWithItsPrintTitles()
    {
        // Act
        using var document = Written(Fills);
        var part = BookPart(document);

        // Assert
        Assert.Equal(new[] { "One", "Two" }, part.Workbook.Descendants<Sheet>().Select(sheet => sheet.Name?.Value));
        Assert.Equal(2, part.WorksheetParts.Count());
        Assert.Equal(
            new[] { $"'One'!$1:${HeaderRows}", $"'Two'!$1:${HeaderRows}" },
            part.Workbook.Descendants<DefinedName>().Select(name => name.Text));
    }

    [Fact]
    public void Write_ShouldFillTokensAndValues()
    {
        // Act
        using var document = Written(Fills);
        var sheet = Worksheets(document)[0];

        // Assert
        Assert.Equal("Title One", sheet.Descendants<Cell>().First().InnerText);
        var fixedRow = Rows(sheet)[0].Elements<Cell>().ToArray();
        Assert.Equal("fixed", fixedRow[0].InnerText);
        Assert.Equal("1", fixedRow[1].CellValue?.Text);
        Assert.Null(fixedRow[1].DataType);
    }

    [Fact]
    public void Write_ShouldGrowAFittedRowWithItsText_AndKeepTheSampleHeightOtherwise()
    {
        // Act
        using var document = Written(Fills);
        var rows = Rows(Worksheets(document)[0]);

        // Assert
        Assert.Equal(SampleHeight, rows[0].Height?.Value);
        Assert.True(rows[0].CustomHeight?.Value);
        Assert.Equal(SampleHeight, rows[1].Height?.Value);
        var fitted = rows[2].Height?.Value;
        Assert.True(fitted > 3 * DataFontSize, $"{Long.Length} characters take only {fitted} pt.");
        Assert.True(rows[2].CustomHeight?.Value);
    }

    [Fact]
    public void Write_ShouldKeepExtraLinesBelowUncentredTextThatWraps_Only()
    {
        // Arrange
        var fill = new SheetFill(First, HeaderRows, "One", new Dictionary<string, string>(), rows =>
        {
            rows.Add(FittedSample, fitText: true, Wrapping);
            rows.Add(FittedSample, fitText: true, null, Wrapping);
            rows.Add(FittedSample, fitText: true, TwoParagraphs);
            rows.Add(FittedSample, fitText: true, "short");
        }, ExtraLines);

        // Act
        using var document = Written([fill]);
        var rows = Rows(Worksheets(document)[0]);

        // Assert
        Assert.Equal((2 + ExtraLines) * DataLineHeight, rows[0].Height?.Value);
        Assert.Equal(2 * DataLineHeight, rows[1].Height?.Value);
        Assert.Equal(2 * DataLineHeight, rows[2].Height?.Value);
        Assert.Equal(SampleHeight, rows[3].Height?.Value);
    }

    [Theory]
    [InlineData(CommaAfterAFullLine)]
    [InlineData(CommaAfterAHalfWidthWord)]
    public void Write_ShouldCarryAClosingCommaDownWithWhatIsBeforeIt(string text)
    {
        // Arrange
        var fill = new SheetFill(First, HeaderRows, "One", new Dictionary<string, string>(), rows =>
            rows.Add(FittedSample, fitText: true, text));

        // Act
        using var document = Written([fill]);

        // Assert: five characters, then what ends with the comma and four more, then the last.
        Assert.Equal(3 * DataLineHeight, Rows(Worksheets(document)[0])[0].Height?.Value);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Fits_ShouldHoldRowsToThePrintedPage_AndAnyRowOnAnEmptyOne(bool savedScales)
    {
        // Arrange
        var scale = savedScales ? Math.Min(FirstScale, SecondScale) : FullScale;
        var room = (PaperHeight - 2 * MarginInches * PointsPerInch) / (scale / 100.0) - HeaderRows * DefaultRowHeight;
        var onFirstPage = 0;
        var fill = new SheetFill(First, HeaderRows, "One", new Dictionary<string, string>(), rows =>
        {
            Assert.True(rows.Fits(double.MaxValue));
            while (rows.Fits(SampleHeight))
            {
                rows.Add(FixedSample, fitText: false);
                onFirstPage++;
            }
            rows.NewPage();
            rows.NewPage();
            rows.Add(FixedSample, fitText: false);
        });

        // Act
        using var document = Written([fill], savedScales);

        // Assert
        Assert.InRange(onFirstPage * SampleHeight, room * (1 - PageSlack) - SampleHeight, room);
        Assert.Equal(HeaderRows + (uint)onFirstPage, Assert.Single(Worksheets(document)[0].Descendants<Break>()).Id?.Value);
    }

    [Fact]
    public void Write_ShouldReplaceTheTemplatesBreaks_AndBreakAfterAllButTheLastRow()
    {
        // Act
        using var document = Written(Fills);

        // Assert
        var sheet = Worksheets(document)[0];
        Assert.Single(sheet.Elements<RowBreaks>());
        Assert.Equal(HeaderRows + 1, Assert.Single(sheet.Descendants<Break>()).Id?.Value);
    }

    [Fact]
    public void Write_ShouldPrintEverySheetAtTheLeastScale_Unfitted()
    {
        // Act
        using var document = Written(Fills);

        // Assert
        foreach (var sheet in Worksheets(document))
        {
            var pageSetup = Assert.Single(sheet.Elements<PageSetup>());
            Assert.Equal(Math.Min(FirstScale, SecondScale), pageSetup.Scale?.Value);
            Assert.Null(pageSetup.FitToHeight);
            Assert.Null(sheet.SheetProperties?.PageSetupProperties?.FitToPage);
        }
    }

    [Fact]
    public void Write_ShouldRefuseATemplateSheetItDoesNotHave()
    {
        Assert.Throws<InvalidDataException>(() => Written([Fill("Missing", "One")]));
    }

    [Theory]
    [InlineData(0, "A")]
    [InlineData(25, "Z")]
    [InlineData(26, "AA")]
    [InlineData(27, "AB")]
    [InlineData(701, "ZZ")]
    [InlineData(702, "AAA")]
    public void ColumnName_ShouldCountInLetters(int index, string expected)
    {
        Assert.Equal(expected, SpreadsheetNames.ColumnName(index));
    }

    [Fact]
    public void SheetName_ShouldStandInForRefusedCharacters_CutToLength_AndRefuseATakenName()
    {
        // Arrange
        var taken = new HashSet<string>();

        // Act
        var name = SpreadsheetNames.SheetName("A/B:" + new string('x', 40), taken);

        // Assert
        Assert.Equal("A_B_" + new string('x', 27), name);
        Assert.Throws<InvalidDataException>(() => SpreadsheetNames.SheetName(name, taken));
    }
}
