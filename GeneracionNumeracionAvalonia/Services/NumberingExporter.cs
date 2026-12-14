using System.IO;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using GeneracionNumeracionAvalonia.Models;

namespace GeneracionNumeracionAvalonia.Services;

public interface INumberingExporter
{
    Task ExportAsync(NumberingRequest request, OutputFormat format, string path);
}

public sealed class NumberingExporter : INumberingExporter
{
    public const string CsvSeparator = ";";

    public Task ExportAsync(NumberingRequest request, OutputFormat format, string path) =>
        // Fuera del hilo de la interfaz para que la ventana no se congele con rangos grandes.
        Task.Run(() =>
        {
            if (format == OutputFormat.Csv)
                WriteCsv(request, path);
            else
                WriteExcel(request, path);
        });

    static void WriteCsv(NumberingRequest request, string path)
    {
        // UTF-8 con BOM: Excel abre bien los acentos de la cabecera.
        using var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.WriteLine(string.Join(CsvSeparator, request.Headers()));
        foreach (var row in request.Rows())
            writer.WriteLine(string.Join(CsvSeparator, row));
    }

    static void WriteExcel(NumberingRequest request, string path)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Hoja1");

        var headers = request.Headers();
        for (int column = 0; column < headers.Count; column++)
            sheet.Cell(1, column + 1).Value = headers[column];

        int rowNumber = 2;
        foreach (var row in request.Rows())
        {
            for (int column = 0; column < row.Length; column++)
                // Se guarda como texto para conservar los ceros a la izquierda ("0001").
                sheet.Cell(rowNumber, column + 1).Value = row[column];
            rowNumber++;
        }

        workbook.SaveAs(path);
    }
}
