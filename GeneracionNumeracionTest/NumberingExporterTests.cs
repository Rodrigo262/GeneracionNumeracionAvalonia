using ClosedXML.Excel;
using GeneracionNumeracionAvalonia.Models;
using GeneracionNumeracionAvalonia.Services;

namespace GeneradorNumeracionTest;

public class NumberingExporterTests
{
    string _directory = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "GeneracionNumeracionTest", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, recursive: true);

    [Test]
    public async Task Csv_WritesHeaderAndRowsSeparatedBySemicolon()
    {
        var path = Path.Combine(_directory, "out.csv");

        await new NumberingExporter().ExportAsync(new NumberingRequest(1, 4, 2, true), OutputFormat.Csv, path);

        Assert.That(await File.ReadAllLinesAsync(path), Is.EqualTo(new[]
        {
            "Numerador 1;Numerador 2",
            "0001;0003",
            "0002;0004",
        }));
    }

    [Test]
    public async Task Excel_WritesTextCellsKeepingLeadingZeros()
    {
        var path = Path.Combine(_directory, "out.xlsx");

        await new NumberingExporter().ExportAsync(new NumberingRequest(1, 30, 30, true), OutputFormat.Excel, path);

        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheet(1);
        Assert.Multiple(() =>
        {
            Assert.That(sheet.Cell(1, 1).GetString(), Is.EqualTo("Numerador 1"));
            // 30 columnas: comprueba que pasa de la Z a la AD.
            Assert.That(sheet.Cell("AD1").GetString(), Is.EqualTo("Numerador 30"));
            Assert.That(sheet.Cell(2, 1).GetString(), Is.EqualTo("0001"));
            Assert.That(sheet.Cell("AD2").GetString(), Is.EqualTo("0030"));
            Assert.That(sheet.LastRowUsed()!.RowNumber(), Is.EqualTo(2));
        });
    }
}
