using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.FileProviders;
using DRW = DocumentFormat.OpenXml.Drawing;
using DRWW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using SS = DocumentFormat.OpenXml.Spreadsheet;
using WP = DocumentFormat.OpenXml.Wordprocessing;

namespace EngineeringFort.OpenXml;

/// <summary>
///     <para>
///         Provides bidirectional conversion between data objects and Open XML documents (Excel and Word).
///     </para>
///     <para>
///         Supports
///         <list type="bullet">
///             <item>extraction of structured data from existing documents, and</item>
///             <item>document generation from templates with data population via tagged content controls.</item>
///         </list>
///     </para>
/// </summary>
public class Converter
{
    #region Fields
    private readonly IFileProvider? _fileProvider;
    private readonly ILogger? _logger;
    private readonly UnitSystemService? _unitSystemService;
    #endregion

    #region Constructors
    public Converter() { }
    public Converter(ILogger logger, IFileProvider fileProvider, UnitSystemService unitSystemService)
    {
        _logger = logger;
        _fileProvider = fileProvider;
        _unitSystemService = unitSystemService;
    }
    #endregion

    #region Properties
    private SpreadsheetDocument? SpreadsheetDocument { get; set; }
    private WorkbookPart? WorkbookPart => SpreadsheetDocument?.WorkbookPart;
    private Workbook? Workbook => WorkbookPart?.Workbook;
    private Sheets? Sheets => Workbook?.Sheets;
    private SharedStringTablePart? SharedStringTablePart => WorkbookPart?.SharedStringTablePart;
    private SharedStringTable? SharedStringTable => SharedStringTablePart?.SharedStringTable;
    private WorkbookStylesPart? WorkbookStylesPart => WorkbookPart?.WorkbookStylesPart;
    private Stylesheet? Stylesheet => WorkbookStylesPart?.Stylesheet;
    private NumberingFormats? NumberingFormats => Stylesheet?.NumberingFormats;
    private CellFormats? CellFormats => Stylesheet?.CellFormats;
    private IEnumerable<WorksheetPart>? WorksheetParts => WorkbookPart?.WorksheetParts;

    protected WordprocessingDocument? WordprocessingDocument { get; set; }
    protected MainDocumentPart? MainDocumentPart => WordprocessingDocument?.MainDocumentPart;
    protected Document? Document => MainDocumentPart?.Document;
    protected Body? Body => Document?.Body;
    protected IEnumerable<SdtBlock>? SdtBlocks => Body?.Elements<SdtBlock>();
    #endregion

    #region Methods
    /// <summary>Extracts every named Excel Table found across the workbook's worksheets, keyed by table name.</summary>
    public Dictionary<string, Dictionary<string, string>[]> ExtractStringData(Stream stream)
    {
        using (SpreadsheetDocument = SpreadsheetDocument.Open(stream, isEditable: false))
        {
            var data = new Dictionary<string, Dictionary<string, string>[]>();
            foreach (var worksheetPart in WorksheetParts ?? throw new InvalidOperationException("WorksheetParts not found."))
            {
                var worksheet = worksheetPart.Worksheet;
                foreach (var table in worksheetPart.TableDefinitionParts.Select(tdp => tdp.Table))
                {
                    var tableName = table.Name?.Value ?? throw new InvalidOperationException("Table name not found.");
                    data[tableName] = ExtractStringData(worksheet, table);
                }
            }
            return data;
        }
    }

    private Dictionary<string, string>[] ExtractStringData(Worksheet worksheet, SS.Table table)
    {
        var sheetData = worksheet.GetFirstChild<SheetData>() ?? throw new InvalidOperationException("SheetData not found.");

        var tableReference = table.Reference?.Value ?? throw new InvalidOperationException("Table Reference not found.");
        var rangeParts = tableReference.Split(':');
        var startRowIndex = GetRowIndex(rangeParts[0]);
        var endRowIndex = GetRowIndex(rangeParts[^1]);
        var startColumnIndex = GetColumnIndex(rangeParts[0]);

        var tableColumns = table.TableColumns?.Elements<TableColumn>().ToArray()
            ?? throw new InvalidOperationException("TableColumns not found.");

        var rows = sheetData.Elements<Row>()
            .Where(r => startRowIndex < (r.RowIndex ?? throw new InvalidOperationException(nameof(r.RowIndex))) && r.RowIndex <= endRowIndex);

        return [.. rows.Select(row => ExtractStringData(row, tableColumns, startColumnIndex))];
    }

    private Dictionary<string, string> ExtractStringData(Row row, TableColumn[] tableColumns, uint startColumnIndex)
    {
        var rowData = new Dictionary<string, string>();
        foreach (var tableColumn in tableColumns)
        {
            var tableColumnName = tableColumn.Name?.Value ?? throw new InvalidOperationException("Table column name not found.");
            rowData[tableColumnName] = "";
        }

        foreach (var cell in row.Elements<Cell>())
        {
            var cellReference = cell.CellReference?.Value;
            if (cellReference is null) continue;

            var offset = (int)GetColumnIndex(cellReference) - (int)startColumnIndex;
            if (offset < 0 || offset >= tableColumns.Length) continue; // belongs to another table on this row

            var tableColumnName = tableColumns[offset].Name?.Value ?? throw new InvalidOperationException("Table column name not found.");
            rowData[tableColumnName] = ExtractStringData(cell);
        }

        return rowData;
    }

    private string ExtractStringData(Cell cell)
    {
        var cellDataType = cell.DataType;

        var cellFormat = GetCellFormat(cell);
        var cellNumberFormatId = cellFormat?.NumberFormatId;
        var cellNumberingFormat = cellNumberFormatId is not null ? GetNumberingFormat(cellNumberFormatId) : null;

        var cellText = cell.CellValue?.Text ?? cell.InlineString?.InnerText ?? "";

        if (cellDataType is not null)
        {
            if (cellDataType.Value == CellValues.SharedString)
                return SharedStringTable?.ElementAt(int.Parse(cellText)).InnerText ?? "";
            if (cellDataType.Value == CellValues.Boolean)
                return (cellText is "1").ToString();
            return cellText;
        }

        if (cellNumberingFormat is not null)
        {
            var obj = ExtractData(cellText, cellNumberingFormat);
            var formatCode = cellNumberingFormat.FormatCode?.Value;
            if (obj is not null && formatCode is not null)
            {
                formatCode = formatCode.Replace("_ ", "");
                return obj switch
                {
                    int i => i.ToString(formatCode),
                    double d => d.ToString(formatCode),
                    DateOnly date => date.ToString(formatCode),
                    _ => obj.ToString() ?? "",
                };
            }
            return obj?.ToString() ?? "";
        }

        return cellText;
    }

    private static uint GetRowIndex(string cellReference) =>
        uint.Parse(new string([.. cellReference.Where(char.IsDigit)]));

    /// <summary>1-based column index from a cell reference's column letters (A=1, Z=26, AA=27, ...).</summary>
    private static uint GetColumnIndex(string cellReference)
    {
        uint index = 0;
        foreach (var c in cellReference.TakeWhile(char.IsLetter))
            index = index * 26 + (uint)(char.ToUpperInvariant(c) - 'A' + 1);
        return index;
    }

    private static object? ExtractData(string text, SS.NumberingFormat numberingFormat)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var format = numberingFormat.FormatCode?.Value;
        return format switch
        {
            "#,##0_" or
            "#,##0_ " or
            "# ##0_" or
            "# ##0_ " or
            "0_" or
            "0_ " => int.Parse(text.Split('.')[0]),
            "0.0_" or
            "0.0_ " or
            "0.00_" or
            "0.00_ " or
            "0.000_" or
            "0.000_ " or
            "0.0000_" or
            "0.0000_ " or
            "0.00000_" or
            "0.00000_ " => double.Parse(text),
            "[$-800404]e/m/d;@" => DateOnly.FromDateTime(DateTime.FromOADate(double.Parse(text))),
            null => text,
            _ => throw new NotSupportedException($"Unsupported format: '{format}'."),
        };
    }

    private CellFormat? GetCellFormat(Cell cell)
    {
        var styleIndex = (int?)cell.StyleIndex?.Value ?? 0;
        return CellFormats?.ElementAt(styleIndex) as CellFormat;
    }

    private SS.NumberingFormat? GetNumberingFormat(UInt32Value numberFormatId)
    {
        return NumberingFormats?.Elements<SS.NumberingFormat>().FirstOrDefault(nf => nf.NumberFormatId == numberFormatId);
    }

    public virtual void GenerateDocument(Stream stream, object? dataModel = null)
    {
        WordprocessingDocument = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        WordprocessingDocument.AddMainDocumentPart().Document = new Document(new Body(new Paragraph(new WP.Run(new WP.Text("Hello!")))));
        WordprocessingDocument.Dispose();
        WordprocessingDocument = null;
    }

    public void GenerateDocument(string templatePath, Stream stream, IEnumerable<(string tag, IEnumerable<object> dataModels)> sections)
    {
        using var template = OpenTemplate(templatePath) as WordprocessingDocument
            ?? throw new InvalidOperationException();
        WordprocessingDocument = template.Clone(stream, isEditable: true);
        if (Body is null) throw new InvalidOperationException();
        if (SdtBlocks is null) throw new InvalidOperationException();
        foreach (var section in sections)
        {
            var templateBlock = SdtBlocks.FirstOrDefault(sdt => sdt.SdtProperties?.GetFirstChild<Tag>()?.Val?.Value == section.tag);
            if (templateBlock is null) continue;
            var generatedBlocks = GenerateElements(templateBlock, section.dataModels);
        }
        Body.Elements<OpenXmlElement>()
            .Where(e =>
                e is not (SdtBlock or SectionProperties) ||
                e is SdtBlock sdt &&
                !sections.Select(s => s.tag).Contains(sdt.SdtProperties?.GetFirstChild<Tag>()?.Val?.Value))
            .ToList()
            .ForEach(e => e.Remove());
        WordprocessingDocument?.Dispose();
        WordprocessingDocument = null;
    }

    protected OpenXmlPackage OpenTemplate(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();

        if (_fileProvider is not null)
        {
            var fileInfo = _fileProvider.GetFileInfo(path);
            if (fileInfo.Exists)
            {
                using var stream = fileInfo.CreateReadStream();
                var memoryStream = new MemoryStream();
                stream.CopyTo(memoryStream);
                memoryStream.Position = 0;
                return extension switch
                {
                    ".docx" or ".dotx" => WordprocessingDocument.Open(memoryStream, isEditable: false),
                    ".xlsx" or ".xltx" => SpreadsheetDocument.Open(memoryStream, isEditable: false),
                    _ => throw new NotSupportedException(),
                };
            }
        }

        return extension switch
        {
            ".docx" or ".dotx" => WordprocessingDocument.Open(path, isEditable: false),
            ".xlsx" or ".xltx" => SpreadsheetDocument.Open(path, isEditable: false),
            _ => throw new NotSupportedException(),
        };
    }

    /// <summary>The tag that names <paramref name="sdtElement"/>, if it has one.</summary>
    protected static string? TagOf(SdtElement sdtElement) => sdtElement.SdtProperties?.GetFirstChild<Tag>()?.Val?.Value;

    private void InjectIndex(SdtElement itemSdtElement, int index, string indexTag = "Index")
    {
        var indexSdtElement = itemSdtElement.Descendants<SdtElement>().FirstOrDefault(sdt => sdt.SdtProperties?.GetFirstChild<Tag>()?.Val?.Value == indexTag);
        var indexText = index.ToString();

        switch (indexSdtElement)
        {
            case SdtRun or SdtCell:
                Set(indexSdtElement, indexText);
                break;
            case null:
                throw new InvalidOperationException();
            default:
                throw new NotSupportedException();
        }
    }

    /// <param name="indexTag">Tag value identifying the index content control to populate within each generated element. Skipped if not found.</param>
    /// <param name="indexStart">The number assigned to the first generated element's index content control. Subsequent elements increment by 1.</param>
    protected TElement[] GenerateElements<TElement>(TElement template, IEnumerable<object> objects, string indexTag = "Index", int indexStart = 1)
        where TElement : OpenXmlCompositeElement
    {
        var objectArray = objects.ToArray();
        var elements = new TElement[objectArray.Length];
        var previousElement = template;
        for (var i = 0; i < objectArray.Length; i++)
        {
            var element = (TElement)template.Clone();
            previousElement.InsertAfterSelf(element);
            if (element is SdtElement sdtElement)
            {
                Set(sdtElement, objectArray[i]);
                try { InjectIndex(sdtElement, indexStart + i, indexTag); }
                catch (Exception e) when (e is InvalidOperationException or NotSupportedException) { }
            }
            previousElement = element;
            elements[i] = element;
        }
        template.Remove();
        return elements;
    }

    /// <param name="indexTag">Tag value identifying the index content control to populate within each generated element. Skipped if not found.</param>
    /// <param name="indexStart">The number assigned to the first generated element's index content control. Subsequent elements increment by 1.</param>
    protected TElement[] GenerateElements<TElement>(TElement[] templates, IEnumerable<object> objects, string indexTag = "Index", int indexStart = 1)
        where TElement : OpenXmlCompositeElement
    {
        var objectArray = objects.ToArray();
        var elements = new TElement[objectArray.Length];
        var previousElement = templates.Last();
        for (var i = 0; i < objectArray.Length; i++)
        {
            var obj = objectArray[i];
            var type = obj.GetType();
            var name = type.Name;
            var displayName = type.GetCustomAttribute<DisplayAttribute>()?.Name;
            var localizedName = DisplayStrings.ResourceManager.GetString(name);
            var localizedDisplayName = displayName is not null ? DisplayStrings.ResourceManager.GetString(displayName) : null;
            var template = templates.OfType<SdtElement>().FirstOrDefault(sdt =>
            {
                var tagValue = sdt.SdtProperties?.GetFirstChild<Tag>()?.Val?.Value;
                return tagValue == name || tagValue == displayName || tagValue == localizedName || tagValue == localizedDisplayName;
            }) as OpenXmlCompositeElement ?? templates.First();
            var element = (TElement)template.Clone();
            previousElement.InsertAfterSelf(element);
            if (element is SdtElement sdtElement)
            {
                Set(sdtElement, obj);
                try { InjectIndex(sdtElement, indexStart + i, indexTag); }
                catch (Exception e) when (e is InvalidOperationException or NotSupportedException) { }
            }
            previousElement = element;
            elements[i] = element;
        }
        templates.ToList().ForEach(t => t.Remove());
        return elements;
    }

    /// <exception cref="NotSupportedException" />
    protected void Set(SdtElement sdtElement, string text)
    {
        _logger?.LogDebug("Setting '{SdtElementTag}' SdtElement text to '{Text}'.", sdtElement.SdtProperties?.GetFirstChild<Tag>()?.Val, text);

        switch (sdtElement)
        {
            case SdtRun sdtRun:
                Set(sdtRun, text);
                break;
            case SdtCell sdtCell:
                Set(sdtCell, text);
                break;
            case SdtBlock sdtBlock:
                Set(sdtBlock, text);
                break;
            default:
                throw new NotSupportedException();
        }

        _logger?.LogDebug("SdtElement text set.");
    }

    /// <exception cref="InvalidOperationException" />
    protected void Set(SdtRun sdtRun, string text)
    {
        var sdtContentRun = sdtRun.SdtContentRun ?? throw new InvalidOperationException();

        var runs = sdtContentRun.Elements<WP.Run>();
        if (!runs.Any()) throw new InvalidOperationException();
        foreach (var run in runs.Skip(1).ToList()) run.Remove();

        var firstRun = runs.First();
        var textElements = firstRun.Elements<WP.Text>();
        if (!textElements.Any()) throw new InvalidOperationException();
        foreach (var textElement in textElements.Skip(1).ToList()) textElement.Remove();

        textElements.First().Text = text;
    }

    /// <exception cref="InvalidOperationException" />
    protected void Set(SdtCell sdtCell, string text)
    {
        var sdtContentCell = sdtCell.SdtContentCell ?? throw new InvalidOperationException();
        var tableCell = sdtContentCell.GetFirstChild<TableCell>() ?? throw new InvalidOperationException();

        var paragraphs = tableCell.Elements<Paragraph>();
        if (!paragraphs.Any()) throw new InvalidOperationException();
        foreach (var paragraph in paragraphs.Skip(1).ToList()) paragraph.Remove();

        var runs = paragraphs.First().Elements<WP.Run>();
        if (!runs.Any()) throw new InvalidOperationException();
        foreach (var run in runs.Skip(1).ToList()) run.Remove();

        var firstRun = runs.First();
        var textElements = firstRun.Elements<WP.Text>();
        if (!textElements.Any()) throw new InvalidOperationException();
        foreach (var textElement in textElements.Skip(1).ToList()) textElement.Remove();

        textElements.First().Text = text;
    }

    /// <exception cref="InvalidOperationException" />
    protected void Set(SdtBlock sdtBlock, string text)
    {
        var sdtContentBlock = sdtBlock.SdtContentBlock ?? throw new InvalidOperationException();

        var paragraphs = sdtContentBlock.Elements<Paragraph>();
        if (!paragraphs.Any()) throw new InvalidOperationException();
        foreach (var paragraph in paragraphs.Skip(1).ToList()) paragraph.Remove();

        var runs = paragraphs.First().Elements<WP.Run>();
        if (!runs.Any()) throw new InvalidOperationException();
        foreach (var run in runs.Skip(1).ToList()) run.Remove();

        var firstRun = runs.First();
        var textElements = firstRun.Elements<WP.Text>();
        if (!textElements.Any()) throw new InvalidOperationException();
        foreach (var textElement in textElements.Skip(1).ToList()) textElement.Remove();

        SetMultiLine(firstRun, textElements.First(), text);
    }

    private static void SetMultiLine(WP.Run run, WP.Text firstText, string text)
    {
        var lines = (text ?? "").Replace("\r\n", "\n").Split('\n');
        firstText.Text = lines[0];
        firstText.Space = SpaceProcessingModeValues.Preserve;

        OpenXmlElement anchor = firstText;
        for (var i = 1; i < lines.Length; i++)
        {
            var br = run.InsertAfter(new WP.Break(), anchor);
            var t = run.InsertAfter(
                new WP.Text(lines[i]) { Space = SpaceProcessingModeValues.Preserve },
                br);
            anchor = t;
        }
    }

    /// <summary>
    /// Writes <paramref name="date"/> into the SDT, both as displayed text and (if the SDT is
    /// configured as a date-picker via <see cref="SdtContentDate"/>) as the control's stored
    /// <c>FullDate</c> metadata so Word's picker UI round-trips correctly.
    /// </summary>
    /// <param name="format">
    /// <list type="bullet">
    /// <item><c>"roc-long"</c>: ROC year long form, e.g. <c>115年5月28日</c>.</item>
    /// <item><c>"roc-short"</c> or <c>null</c>: ROC year short form, e.g. <c>115/5/28</c>.</item>
    /// <item>any other value: passed through to <see cref="DateOnly.ToString(string)"/> (Gregorian year).</item>
    /// </list>
    /// </param>
    protected void Set(SdtElement sdtElement, DateOnly date, string? format = null)
    {
        var sdtContentDate = sdtElement.SdtProperties?.GetFirstChild<SdtContentDate>();
        if (sdtContentDate is not null)
        {
            var dateTime = date.ToDateTime(TimeOnly.MinValue);
            if (sdtContentDate.FullDate is null) sdtContentDate.FullDate = new DateTimeValue(dateTime);
            else sdtContentDate.FullDate.Value = dateTime;
        }

        var text = format switch
        {
            "roc-long" => $"{date.Year - 1911}年{date.Month}月{date.Day}日",
            "roc-short" or null => $"{date.Year - 1911}/{date.Month}/{date.Day}",
            _ => date.ToString(format),
        };
        Set(sdtElement, text);
    }

    protected void Set(SdtBlock sdtBlock, Array array)
    {
        var table = sdtBlock.SdtContentBlock?.GetFirstChild<WP.Table>();
        var templates = table is not null ? table.Elements<SdtRow>().ToArray() : sdtBlock.SdtContentBlock?.Elements<SdtElement>().ToArray() ?? [];
        var objects = array.OfType<object>(); // TODO: use array.Cast<object>() instead to include null elements (sparse array)
        // A block with no item of its own inside is the item: it repeats itself, as a row does.
        if (templates.Length == 0) GenerateElements(sdtBlock, objects);
        else GenerateElements(templates, objects);
    }

    /// <exception cref="NotImplementedException" />
    /// <exception cref="NotSupportedException" />
    /// <exception cref="InvalidDataException">An image is neither PNG nor JPEG.</exception>
    protected void Set(SdtElement sdtElement, object? obj, string? format = null)
    {
        switch (obj)
        {
            case bool b:
                throw new NotImplementedException();
            case int or double or IQuantity:
                if (!TryChoose(sdtElement, obj)) Set(sdtElement, Format(obj, format));
                break;
            case DateOnly d:
                Set(sdtElement, d, format);
                break;
            case DateTime dt:
                Set(sdtElement, DateOnly.FromDateTime(dt), format);
                break;
            case Enum e:
                var enumName = e.ToString();
                var enumType = e.GetType();
                var enumMember = enumType.GetMember(e.ToString()).First();
                var displayAttribute = enumMember.GetCustomAttribute<DisplayAttribute>();
                var displayName = displayAttribute?.Name;
                var localizedName = DisplayStrings.ResourceManager.GetString(displayName ?? enumName);
                Set(sdtElement, localizedName ?? displayName ?? enumName);
                break;
            case char c:
                Set(sdtElement, c.ToString());
                break;
            case string s:
                Set(sdtElement, s);
                break;
            case null:
                sdtElement.Remove();
                break;
            case Stream image:
                try
                {
                    SetImage(sdtElement, image);
                }
                catch (NotSupportedException e)
                {
                    // Not to be skipped as an unsupported member is: a page without its picture reads as done.
                    throw new InvalidDataException($"The image for '{TagOf(sdtElement)}' is neither PNG nor JPEG.", e);
                }
                break;
            case Array a:
                switch (sdtElement)
                {
                    case SdtBlock sdtBlock:
                        Set(sdtBlock, a);
                        break;
                    // A row of a table repeats itself, as a block of rows does.
                    case SdtRow sdtRow:
                        GenerateElements(sdtRow, a.OfType<object>());
                        break;
                }
                break;
            case object when obj.GetType().IsClass:
                Populate(sdtElement, obj);
                break;
            default:
                throw new NotSupportedException();
        }
    }

    /// <summary>
    ///     Of the controls directly inside the control of a value, keeps the one tagged with
    ///     <paramref name="value"/>, unformatted, or the first where none is, as an item of an array takes its
    ///     template.
    /// </summary>
    /// <returns>Whether there are any, else the control is to show the value itself.</returns>
    private static bool TryChoose(SdtElement sdtElement, object value)
    {
        var choices = sdtElement.ChildElements
            .Where(e => e is SdtContentRun or SdtContentBlock)
            .SelectMany(e => e.Elements<SdtElement>())
            .ToArray();
        if (choices.Length == 0) return false;

        var tag = Convert.ToString(value, CultureInfo.InvariantCulture);
        var chosen = choices.FirstOrDefault(c => TagOf(c) == tag) ?? choices[0];
        foreach (var choice in choices.Where(c => c != chosen)) choice.Remove();
        return true;
    }

    private static string Format(object obj, string? format = null) => obj switch
    {
        int i => i.ToString(format ?? "G"),
        double d => d.ToString(format ?? QuantityFormat.DefaultPrecision),
        Enum e => e.ToString(format ?? "G"),
        IQuantity q => new QuantityFormat(format).Format(q),
        _ => obj.ToString() ?? "",
    };

    /// <summary>
    ///     Makes <paramref name="rows"/>, rows generated for <paramref name="objects"/> in the same order, plain table rows,
    ///     and down each column of <paramref name="merges"/> merges the cells of consecutive rows whose objects share its
    ///     group, the first of them keeping its text. A group is told by <see cref="object.Equals(object?, object?)"/>, not
    ///     by what the cells show, so two neighbours that only happen to read the same stay apart. A column not tagged in
    ///     the rows is left as it is.
    /// </summary>
    /// <param name="merges">Each column by the tag of its cell, and what of a row's object its cells merge by.</param>
    protected static void MergeRows<T>(IReadOnlyList<SdtRow> rows, IReadOnlyList<T> objects, IEnumerable<(string Tag, Func<T, object?> Group)> merges)
    {
        if (rows.Count != objects.Count) throw new ArgumentException("Rows and objects differ in number.", nameof(objects));

        var cells = rows.Select(Unwrap).ToArray();
        foreach (var (tag, group) in merges)
        {
            if (cells.Length == 0 || !cells[0].ContainsKey(tag)) continue;
            for (int start = 0, end; start < cells.Length; start = end)
            {
                var key = group(objects[start]);
                for (end = start + 1; end < cells.Length && Equals(group(objects[end]), key); end++) { }
                if (end - start < 2) continue;
                MergeDown(cells[start][tag], restart: true);
                for (var i = start + 1; i < end; i++) MergeDown(cells[i][tag], restart: false);
            }
        }
    }

    /// <summary>
    ///     Puts the table row of <paramref name="sdtRow"/> and its cells where their content controls were: Word merges the
    ///     plain cells of plain rows, and a document has no use for the controls once filled.
    /// </summary>
    /// <returns>The row's cells that had content controls, by their tags.</returns>
    protected static Dictionary<string, TableCell> Unwrap(SdtRow sdtRow)
    {
        Dictionary<string, TableCell> cells = [];
        foreach (var sdtCell in sdtRow.Descendants<SdtCell>().ToList())
        {
            if (sdtCell.SdtContentCell?.GetFirstChild<TableCell>() is not { } cell) continue;
            cell.Remove();
            sdtCell.InsertBeforeSelf(cell);
            sdtCell.Remove();
            if (TagOf(sdtCell) is { } tag) cells[tag] = cell;
        }
        foreach (var child in sdtRow.SdtContentRow?.ChildElements.ToList() ?? [])
        {
            child.Remove();
            sdtRow.InsertBeforeSelf(child);
        }
        sdtRow.Remove();
        return cells;
    }

    /// <summary>Starts a merge down at <paramref name="cell"/>, or merges it into the cell above, leaving it empty.</summary>
    private static void MergeDown(TableCell cell, bool restart)
    {
        var properties = cell.TableCellProperties ??= new TableCellProperties();
        properties.VerticalMerge = restart ? new VerticalMerge { Val = MergedCellValues.Restart } : new VerticalMerge();
        if (restart) return;

        // A cell merged into the one above shows nothing of its own, but must still hold a paragraph.
        var paragraphProperties = cell.GetFirstChild<Paragraph>()?.ParagraphProperties?.CloneNode(true);
        cell.RemoveAllChildren<Paragraph>();
        cell.AppendChild(paragraphProperties is null ? new Paragraph() : new Paragraph(paragraphProperties));
    }

    /// <summary>
    ///     Replaces the picture in <paramref name="sdtElement"/> with <paramref name="image"/>, a PNG or JPEG read from its
    ///     current position, as large as the picture's box allows in the image's own proportions: the template's picture is
    ///     the box, so how large an image may be is the template's to set. The picture replaced is dropped from the package
    ///     once nothing shows it, as a template's placeholder is once every block cloned from it has its own.
    /// </summary>
    /// <exception cref="InvalidOperationException">No document is open, or <paramref name="sdtElement"/> holds no picture.</exception>
    /// <exception cref="NotSupportedException"><paramref name="image"/> is neither PNG nor JPEG.</exception>
    protected void SetImage(SdtElement sdtElement, Stream image)
    {
        var mainDocumentPart = MainDocumentPart ?? throw new InvalidOperationException();
        var blip = sdtElement.Descendants<DRW.Blip>().FirstOrDefault() ?? throw new InvalidOperationException();
        var type = ImageTypeOf(image) ?? throw new NotSupportedException("The image is neither PNG nor JPEG.");
        if (TryGetImageAspect(image, out var heightOverWidth)) FitImage(sdtElement, heightOverWidth);

        var replaced = blip.Embed?.Value;
        var part = mainDocumentPart.AddImagePart(type);
        part.FeedData(image);
        blip.Embed = mainDocumentPart.GetIdOfPart(part);

        if (replaced is not null && Document is { } document && document.Descendants<DRW.Blip>().All(other => other.Embed?.Value != replaced))
            mainDocumentPart.DeletePart(replaced);
    }

    /// <summary>
    ///     Numbers every drawing of the document afresh, across its parts. A block cloned carries its drawings' ids, which
    ///     a document must not repeat: Word reports it as unreadable. Call once the document is generated.
    /// </summary>
    protected void RenumberDrawings()
    {
        if (MainDocumentPart is not { } mainDocumentPart) return;
        IEnumerable<OpenXmlPart> parts = [mainDocumentPart, .. mainDocumentPart.Parts.Select(pair => pair.OpenXmlPart)];
        uint id = 0;
        foreach (var properties in parts.Select(part => part.RootElement).OfType<OpenXmlPartRootElement>().SelectMany(root => root.Descendants<DRWW.DocProperties>()))
            properties.Id = ++id;
    }

    /// <summary>What <paramref name="image"/> is by its signature, rather than by a name it was given; its position is kept.</summary>
    private static PartTypeInfo? ImageTypeOf(Stream image)
    {
        Span<byte> signature = stackalloc byte[2];
        var start = image.Position;
        var read = image.Read(signature);
        image.Position = start;
        return read < 2 ? null : (signature[0], signature[1]) switch
        {
            (0x89, 0x50) => ImagePartType.Png,
            (0xFF, 0xD8) => ImagePartType.Jpeg,
            _ => null,
        };
    }

    /// <summary>
    ///     A PNG's or JPEG's height over its width in pixels, read from its header from its current position, which is
    ///     kept, so it can still be fed after.
    /// </summary>
    private static bool TryGetImageAspect(Stream image, out double heightOverWidth)
    {
        heightOverWidth = 0;
        if (!image.CanSeek) return false;
        var start = image.Position;
        try
        {
            Span<byte> signature = stackalloc byte[8];
            if (image.Read(signature) < 8) return false;

            // PNG: the signature, then the IHDR chunk: length(4) type(4) width(4) height(4), big-endian.
            if (signature[0] == 0x89 && signature[1] == 0x50 && signature[2] == 0x4E && signature[3] == 0x47)
            {
                Span<byte> ihdr = stackalloc byte[16];
                if (image.Read(ihdr) < 16) return false;
                var width = (ihdr[8] << 24) | (ihdr[9] << 16) | (ihdr[10] << 8) | ihdr[11];
                var height = (ihdr[12] << 24) | (ihdr[13] << 16) | (ihdr[14] << 8) | ihdr[15];
                if (width <= 0) return false;
                heightOverWidth = (double)height / width;
                return true;
            }

            // JPEG: the markers after SOI, to a start of frame (C0–CF but DHT, JPG and DAC): precision(1) height(2) width(2), big-endian.
            if (signature[0] == 0xFF && signature[1] == 0xD8)
            {
                image.Position = start + 2;
                Span<byte> marker = stackalloc byte[2];
                Span<byte> length = stackalloc byte[2];
                Span<byte> frame = stackalloc byte[5];
                while (image.Position < image.Length - 4)
                {
                    if (image.Read(marker) < 2) break;
                    if (marker[0] != 0xFF) { image.Position--; continue; }

                    var type = marker[1];
                    if (type is 0xD8 or 0xD9 or >= 0xD0 and <= 0xD7) continue;

                    if (image.Read(length) < 2) break;
                    if (type is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
                    {
                        if (image.Read(frame) < 5) break;
                        var height = (frame[1] << 8) | frame[2];
                        var width = (frame[3] << 8) | frame[4];
                        if (width <= 0) return false;
                        heightOverWidth = (double)height / width;
                        return true;
                    }
                    image.Position += ((length[0] << 8) | length[1]) - 2;
                }
            }

            return false;
        }
        finally
        {
            image.Position = start;
        }
    }

    /// <summary>Shrinks the picture's box in <paramref name="sdtElement"/> to <paramref name="heightOverWidth"/>, within the box it was.</summary>
    private static void FitImage(SdtElement sdtElement, double heightOverWidth)
    {
        if (heightOverWidth <= 0) return;
        if (sdtElement.Descendants<DRWW.Extent>().FirstOrDefault() is not { Cx: { } cx, Cy: { } cy } extent) return;

        long width = cx, height = cy;
        if (width * heightOverWidth > height) width = (long)Round(height / heightOverWidth);
        else height = (long)Round(width * heightOverWidth);

        extent.Cx = width;
        extent.Cy = height;
        if (sdtElement.Descendants<DRW.Extents>().FirstOrDefault() is { } shape)
        {
            shape.Cx = width;
            shape.Cy = height;
        }
    }

    protected void Populate(SdtElement container, object dataModel)
    {
        if (container is not (SdtBlock or SdtRun or SdtRow or SdtCell)) throw new NotSupportedException();

        _logger?.LogDebug("Populating {ContainerType} with {DataModelType}.", container.GetType().Name, dataModel.GetType().Name);

        var sdtElements = container.Descendants<SdtElement>().Reverse(); // HACK
        var properties = dataModel.GetType().GetProperties();
        foreach (var sdtElement in sdtElements)
        {
            var tagValue = sdtElement.SdtProperties?.GetFirstChild<Tag>()?.Val?.Value;
            if (tagValue is null) continue;

            var property = properties.FirstOrDefault(prop =>
            {
                var name = prop.Name;
                var displayName = prop.GetCustomAttribute<DisplayAttribute>()?.Name;
                var localizedName = DisplayStrings.ResourceManager.GetString(name);
                var localizedDisplayName = displayName is not null ? DisplayStrings.ResourceManager.GetString(displayName) : null;
                return tagValue == name || tagValue == displayName || tagValue == localizedName || tagValue == localizedDisplayName;
            });
            if (property is null) continue;

            var displayAttribute = property.GetCustomAttribute<DisplayAttribute>();
            var displayFormatAttribute = property.GetCustomAttribute<DisplayFormatAttribute>();
            var format = displayFormatAttribute?.DataFormatString ?? _unitSystemService?.GetFormats(property)?.FirstOrDefault();
            var propertyValue = property.GetValue(dataModel);
            try
            {
                Set(sdtElement, propertyValue, format);
            }
            catch (NotImplementedException ex)
            {
                _logger?.LogWarning(ex, "Skipped setting SdtElement '{SdtElementTag}' to '{PropertyValue}'. Operation not implemented.", tagValue, propertyValue);
                continue;
            }
            catch (NotSupportedException ex)
            {
                _logger?.LogWarning(ex, "Skipped setting SdtElement '{SdtElementTag}' to '{PropertyValue}'. Functionality not supported.", tagValue, propertyValue);
                continue;
            }
        }
        _logger?.LogDebug("Populated {ContainerType} with {DataModelType}.", container.GetType().Name, dataModel.GetType().Name);
    }
    #endregion
}
