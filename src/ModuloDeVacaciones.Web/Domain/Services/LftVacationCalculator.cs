namespace ModuloDeVacaciones.Web.Domain.Services;

/// <summary>
/// Motor de cálculo de vacaciones conforme al Artículo 76 de la Ley Federal del Trabajo
/// (Reforma "Vacaciones Dignas", México).
/// </summary>
public static class LftVacationCalculator
{
    /// <summary>
    /// Calcula los años completos de antigüedad efectiva a una fecha de referencia.
    /// En caso de reingreso, <paramref name="fechaIngresoEfectiva"/> reinicia el conteo.
    /// </summary>
    public static int CalcularAniosAntiguedad(DateOnly fechaIngresoEfectiva, DateOnly fechaReferencia)
    {
        if (fechaReferencia < fechaIngresoEfectiva)
        {
            return 0;
        }

        int anios = fechaReferencia.Year - fechaIngresoEfectiva.Year;
        var aniversarioEsteAnio = ObtenerAniversarioEnAnio(fechaIngresoEfectiva, fechaReferencia.Year);
        if (fechaReferencia < aniversarioEsteAnio)
        {
            anios--;
        }

        return Math.Max(0, anios);
    }

    /// <summary>
    /// Calcula los días de vacaciones por ley según la tabla LFT "Vacaciones Dignas":
    /// Año 1: 12 | Año 2: 14 | Año 3: 16 | Año 4: 18 | Año 5: 20 |
    /// Años 6-10: 22 | Años 11-15: 24 | +2 días por cada 5 años adicionales.
    /// </summary>
    public static int CalcularDiasPorLey(int aniosAntiguedad)
    {
        if (aniosAntiguedad <= 0)
        {
            return 0;
        }

        return aniosAntiguedad switch
        {
            1 => 12,
            2 => 14,
            3 => 16,
            4 => 18,
            5 => 20,
            _ => 22 + 2 * ((aniosAntiguedad - 6) / 5)
        };
    }

    public static int CalcularDiasPorLey(DateOnly fechaIngresoEfectiva, DateOnly fechaReferencia)
    {
        var anios = CalcularAniosAntiguedad(fechaIngresoEfectiva, fechaReferencia);
        return CalcularDiasPorLey(anios);
    }

    public static int CalcularDiasDisponibles(int diasLeyLft, int diasAprobadosOTomados)
    {
        return Math.Max(0, diasLeyLft - Math.Max(0, diasAprobadosOTomados));
    }

    public static DateOnly CalcularProximoAniversario(DateOnly fechaIngresoEfectiva, DateOnly fechaReferencia)
    {
        if (fechaReferencia < fechaIngresoEfectiva)
        {
            return ObtenerAniversarioEnAnio(fechaIngresoEfectiva, fechaIngresoEfectiva.Year + 1);
        }

        var aniversarioEsteAnio = ObtenerAniversarioEnAnio(fechaIngresoEfectiva, fechaReferencia.Year);
        if (aniversarioEsteAnio > fechaReferencia)
        {
            return aniversarioEsteAnio;
        }

        return ObtenerAniversarioEnAnio(fechaIngresoEfectiva, fechaReferencia.Year + 1);
    }

    public static DateOnly CalcularInicioCicloActual(DateOnly fechaIngresoEfectiva, DateOnly fechaReferencia)
    {
        var anios = CalcularAniosAntiguedad(fechaIngresoEfectiva, fechaReferencia);
        if (anios <= 0)
        {
            return fechaIngresoEfectiva;
        }

        return ObtenerAniversarioEnAnio(fechaIngresoEfectiva, fechaIngresoEfectiva.Year + anios);
    }

    private static DateOnly ObtenerAniversarioEnAnio(DateOnly fechaBase, int anio)
    {
        var diasEnMes = DateTime.DaysInMonth(anio, fechaBase.Month);
        var dia = Math.Min(fechaBase.Day, diasEnMes);
        return new DateOnly(anio, fechaBase.Month, dia);
    }
}
