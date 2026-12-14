using System;

namespace GeneracionNumeracionAvalonia.Models;

/// <summary>
/// Formato del archivo generado. El orden coincide con el del ComboBox de la vista.
/// </summary>
public enum OutputFormat
{
    Excel = 0,
    Csv = 1,
}

public static class OutputFormatExtensions
{
    public static string Extension(this OutputFormat format) => format switch
    {
        OutputFormat.Csv => ".csv",
        _ => ".xlsx",
    };

    /// <summary>Deduce el formato a partir de la extensión de una ruta, o null si no es conocida.</summary>
    public static OutputFormat? FromPath(string path)
    {
        if (path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return OutputFormat.Excel;
        if (path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return OutputFormat.Csv;
        return null;
    }
}
