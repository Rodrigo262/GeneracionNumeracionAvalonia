using System.Collections.Generic;
using System.Globalization;
using GeneracionNumeracionAvalonia.Resources;

namespace GeneracionNumeracionAvalonia.Models;

/// <summary>
/// Reparte el rango [Start, End] entre <see cref="Counters"/> columnas consecutivas.
/// Ejemplo: 1..100 con 2 numeradores → columna 1 = 1..50, columna 2 = 51..100.
/// </summary>
public sealed record NumberingRequest(int Start, int End, int Counters, bool ZeroPadded)
{
    /// <summary>Límites de una hoja de Excel (la fila 1 es la cabecera).</summary>
    public const int ExcelMaxColumns = 16_384;
    public const int ExcelMaxRows = 1_048_576;

    public int TotalNumbers => End - Start + 1;

    /// <summary>Filas de datos (números por numerador).</summary>
    public int RowsPerCounter => TotalNumbers / Counters;

    /// <summary>Registros que quedan fuera cuando el rango no se reparte a partes iguales.</summary>
    public int Remainder => TotalNumbers % Counters;

    public bool FitsInExcel => Counters <= ExcelMaxColumns && RowsPerCounter + 1 <= ExcelMaxRows;

    public IReadOnlyList<string> Headers()
    {
        var headers = new string[Counters];
        for (int i = 0; i < Counters; i++)
            headers[i] = AppResources.Numerador + (i + 1);
        return headers;
    }

    public IEnumerable<string[]> Rows()
    {
        int rows = RowsPerCounter;
        for (int row = 0; row < rows; row++)
        {
            var line = new string[Counters];
            for (int column = 0; column < Counters; column++)
                line[column] = Format(Start + row + (rows * column));
            yield return line;
        }
    }

    public string SuggestedFileName()
    {
        var label = Counters == 1 ? AppResources.NumeradorDel : AppResources.NumeradoresDel;
        return $"{Counters} {label} {Start} {AppResources.A} {End}";
    }

    /// <summary>Número tal como saldrá en el archivo.</summary>
    public string Format(int value) =>
        ZeroPadded ? value.ToString("D4", CultureInfo.InvariantCulture) : value.ToString(CultureInfo.InvariantCulture);
}
