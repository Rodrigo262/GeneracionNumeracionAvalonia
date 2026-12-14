using GeneracionNumeracionAvalonia.Models;

namespace GeneradorNumeracionTest;

public class NumberingRequestTests
{
    [Test]
    public void Rows_ZeroPadded_SplitsRangeIntoConsecutiveColumns()
    {
        var request = new NumberingRequest(Start: 1, End: 6, Counters: 2, ZeroPadded: true);

        Assert.That(request.Rows(), Is.EqualTo(new[]
        {
            new[] { "0001", "0004" },
            new[] { "0002", "0005" },
            new[] { "0003", "0006" },
        }));
    }

    [Test]
    public void Rows_PlainFormat_AlsoOffsetsEachColumn()
    {
        // Antes, con formato "1", todas las columnas repetían el mismo número.
        var request = new NumberingRequest(Start: 1, End: 100, Counters: 2, ZeroPadded: false);

        var rows = request.Rows().ToList();

        Assert.Multiple(() =>
        {
            Assert.That(rows, Has.Count.EqualTo(50));
            Assert.That(rows[0], Is.EqualTo(new[] { "1", "51" }));
            Assert.That(rows[^1], Is.EqualTo(new[] { "50", "100" }));
        });
    }

    [Test]
    public void Remainder_IsDroppedAndReported()
    {
        var request = new NumberingRequest(Start: 1, End: 51, Counters: 2, ZeroPadded: true);

        Assert.Multiple(() =>
        {
            Assert.That(request.RowsPerCounter, Is.EqualTo(25));
            Assert.That(request.Remainder, Is.EqualTo(1));
            Assert.That(request.Rows().Last(), Is.EqualTo(new[] { "0025", "0050" }));
        });
    }

    [Test]
    public void Headers_AreNumberedFromOne()
    {
        var request = new NumberingRequest(0, 9, 3, true);

        Assert.That(request.Headers(), Is.EqualTo(new[] { "Numerador 1", "Numerador 2", "Numerador 3" }));
    }

    [TestCase(1, "1 Numerador del 1 a 100")]
    [TestCase(4, "4 Numeradores del 1 a 100")]
    public void SuggestedFileName_UsesSingularOrPlural(int counters, string expected)
    {
        Assert.That(new NumberingRequest(1, 100, counters, true).SuggestedFileName(), Is.EqualTo(expected));
    }

    [Test]
    public void FitsInExcel_ChecksColumnAndRowLimits()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new NumberingRequest(1, 100, 2, true).FitsInExcel, Is.True);
            Assert.That(new NumberingRequest(1, 20_000, 20_000, true).FitsInExcel, Is.False);
            Assert.That(new NumberingRequest(1, 2_000_000, 1, true).FitsInExcel, Is.False);
        });
    }

    [TestCase("a.xlsx", OutputFormat.Excel)]
    [TestCase("a.CSV", OutputFormat.Csv)]
    [TestCase("a.txt", null)]
    public void OutputFormat_FromPath(string path, OutputFormat? expected)
    {
        Assert.That(OutputFormatExtensions.FromPath(path), Is.EqualTo(expected));
    }
}
