using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using EngineeringFort.OpenXml;

namespace EngineeringFort.Tests.OpenXml;

public class ConverterTest
{
    private static MethodInfo SetMethod { get; } =
        typeof(Converter).GetMethod("Set", BindingFlags.NonPublic | BindingFlags.Instance, [typeof(SdtElement), typeof(object), typeof(string)])
        ?? throw new MissingMethodException(nameof(Converter), "Set");

    private static MethodInfo StaticMethod(string name) =>
        typeof(Converter).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException(nameof(Converter), name);

    [Theory]
    [InlineData(123.0, "0.0", "123.0 kgf/cm²")]
    [InlineData(123.456789, null, "123.457 kgf/cm²")]
    [InlineData(123.456789, "G6", "123.457 kgf/cm²")]
    [InlineData(123.456789, "F6", "123.456789 kgf/cm²")]
    [InlineData(123.456789, "0.0 omit", "123.5")]
    [InlineData(123.456789, "0.0# omit", "123.46")]
    [InlineData(123.456789, "0.0## omit", "123.457")]
    [InlineData(123.456789, "G6 omit", "123.457")]
    [InlineData(123.456789, "F6 omit", "123.456789")]
    [InlineData(1.23456789, "G6 omit", "1.23457")]
    [InlineData(1.23456789, "F6 omit", "1.234568")]
    public void Converter_Format_ShouldBeCorrect(double quantityValue, string? format, string expectedResult)
    {
        // Arrange
        var stress = UnitsNet.Pressure.FromKilogramsForcePerSquareCentimeter(quantityValue);

        // Act
        var formatMethod = StaticMethod("Format");
        var actualResult = formatMethod.Invoke(obj: null, parameters: [stress, format]);

        // Assert
        Assert.Equal(expectedResult, actualResult);
    }

    public static TheoryData<byte[]> Images400By300 => new()
    {
        // PNG: signature, IHDR length and type, width 400, height 300.
        { [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52, 0, 0, 0x01, 0x90, 0, 0, 0x01, 0x2C] },
        // JPEG: SOI, an APP0 to skip, SOF0 with precision, height 300, width 400, then the rest of the frame.
        { [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x06, 0, 0, 0, 0, 0xFF, 0xC0, 0, 0x11, 0x08, 0x01, 0x2C, 0x01, 0x90, 0x03, 0, 0, 0, 0, 0] },
    };

    [Theory]
    [MemberData(nameof(Images400By300))]
    public void Converter_TryGetImageAspect_ShouldReadHeaderFromCurrentPosition(byte[] header)
    {
        // Arrange
        byte[] before = [1, 2, 3];
        using var stream = new MemoryStream([.. before, .. header]);
        stream.Position = before.Length;
        var method = StaticMethod("TryGetImageAspect");
        object?[] arguments = [stream, null];

        // Act
        var read = method.Invoke(obj: null, parameters: arguments) is true;

        // Assert
        Assert.True(read);
        Assert.Equal(0.75, Assert.IsType<double>(arguments[1]), precision: 6);
        Assert.Equal(before.Length, stream.Position);
    }

    [Fact]
    public void Converter_MergeRows_ShouldMergeRunsOfAGroupAndUnwrapTheRows()
    {
        // Arrange: three rows, the first two of one group; column B merges by nothing they share.
        int[] groups = [1, 1, 2];
        SdtRow[] rows = [.. groups.Select((group, i) => Row(("A", $"a{group}"), ("B", $"b{i}")))];
        var table = new Table(rows);
        (string, Func<int, object?>)[] merges = [("A", group => group), ("B", _ => new object()), ("C", group => group)];
        var method = StaticMethod("MergeRows").MakeGenericMethod(typeof(int));

        // Act
        method.Invoke(obj: null, parameters: [rows, groups, merges]);

        // Assert
        Assert.Empty(table.Descendants<SdtElement>());
        var cells = table.Elements<TableRow>().Select(row => row.Elements<TableCell>().ToArray()).ToArray();
        Assert.Equal(3, cells.Length);
        Assert.Equal(MergedCellValues.Restart, cells[0][0].TableCellProperties?.VerticalMerge?.Val?.Value);
        Assert.Equal("a1", cells[0][0].InnerText);
        Assert.NotNull(cells[1][0].TableCellProperties?.VerticalMerge);
        Assert.Null(cells[1][0].TableCellProperties?.VerticalMerge?.Val);
        Assert.Equal("", cells[1][0].InnerText);
        Assert.Null(cells[2][0].TableCellProperties?.VerticalMerge);
        Assert.All(cells, row => Assert.Null(row[1].TableCellProperties?.VerticalMerge));
    }

    [Fact]
    public void Converter_Set_ShouldRepeatARowForEachOfAnArray()
    {
        // Arrange
        var template = Row(("A", ""));
        var table = new Table(template);
        object[] objects = [new { A = "x" }, new { A = "y" }];

        // Act
        SetMethod.Invoke(new Converter(), [template, objects, null]);

        // Assert
        Assert.Equal(["x", "y"], table.Elements<SdtRow>().Select(row => row.InnerText));
    }

    [Fact]
    public void Converter_Set_ShouldRepeatABlockWithoutItemsForEachOfAnArray()
    {
        // Arrange: a page, its table's cells tagged but not its rows
        var template = new SdtBlock(
            new SdtProperties(new Tag { Val = "Pages" }),
            new SdtContentBlock(new Table(new TableRow(new SdtCell(
                new SdtProperties(new Tag { Val = "A" }),
                new SdtContentCell(new TableCell(new Paragraph(new Run(new Text(""))))))))));
        var body = new Body(template);
        object[] objects = [new { A = "x" }, new { A = "y" }];

        // Act
        SetMethod.Invoke(new Converter(), [template, objects, null]);

        // Assert
        Assert.Equal(["x", "y"], body.Elements<SdtBlock>().Select(block => block.InnerText));
    }

    [Fact]
    public void Converter_GenerateDocument_ShouldKeepThePageSettingsAndNothingElseOutsideTheSections()
    {
        // Arrange: A4 with margins of its own, and text around the section
        const uint width = 11906, height = 16838; // 210 × 297 mm in twips
        const int top = 1134, bottom = 1134;
        const uint left = 1418, right = 992;
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.docx");
        try
        {
            using (var template = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document))
            {
                template.AddMainDocumentPart().Document = new Document(new Body(
                    new Paragraph(new Run(new Text("before"))),
                    new SdtBlock(
                        new SdtProperties(new Tag { Val = "Section" }),
                        new SdtContentBlock(new Paragraph(new Run(new Text(""))))),
                    new Paragraph(new Run(new Text("after"))),
                    new SectionProperties(
                        new PageSize { Width = width, Height = height },
                        new PageMargin { Top = top, Right = right, Bottom = bottom, Left = left })));
            }
            using var stream = new MemoryStream();

            // Act
            new Converter().GenerateDocument(path, stream, [("Section", ["x"])]);

            // Assert
            stream.Position = 0;
            using var document = WordprocessingDocument.Open(stream, isEditable: false);
            var body = document.MainDocumentPart?.Document?.Body;
            Assert.NotNull(body);
            Assert.Equal("x", body.InnerText);
            var page = Assert.IsType<SectionProperties>(body.LastChild);
            var size = page.GetFirstChild<PageSize>();
            Assert.Equal((width, height), (size?.Width?.Value, size?.Height?.Value));
            var margin = page.GetFirstChild<PageMargin>();
            Assert.Equal((top, bottom), (margin?.Top?.Value, margin?.Bottom?.Value));
            Assert.Equal((left, right), (margin?.Left?.Value, margin?.Right?.Value));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(1.5, "1.5×V/A")]
    [InlineData(1.0, "V/Av")]
    public void Converter_Set_ShouldKeepTheControlInsideTaggedWithTheValueElseTheFirst(double factor, string expected)
    {
        // Arrange — the first shows the value itself, in a control of the same tag
        const string tag = nameof(BeamCheck.ShearShapeFactor);
        var formula = Control(
            tag,
            Control("other", Control(tag, Text("?")), Text("×V/A")),
            Control("1", Text("V/Av")));
        var beam = new SdtRun(new SdtProperties(), new SdtContentRun(formula));

        // Act
        SetMethod.Invoke(new Converter(), [beam, new BeamCheck { ShearShapeFactor = factor }, null]);

        // Assert
        Assert.Equal(expected, beam.InnerText);

        static Run Text(string text) => new(new Text(text));
        static SdtRun Control(string tag, params OpenXmlElement[] content) =>
            new(new SdtProperties(new Tag { Val = tag }), new SdtContentRun(content));
    }

    private static SdtRow Row(params (string Tag, string Text)[] cells) => new(
        new SdtContentRow(new TableRow(cells.Select(cell => new SdtCell(
            new SdtProperties(new Tag { Val = cell.Tag }),
            new SdtContentCell(new TableCell(new Paragraph(new Run(new Text(cell.Text))))))))));
}
