using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;

namespace ModuloDeVacaciones.Web.Domain.Services;

public sealed record PrioridadIncidenciasResult(
    int TotalIncidencias90Dias,
    int PesoPenalizacionTotal,
    int PuntajePrioridad,
    NivelSemaforoIncidencias Semaforo,
    IReadOnlyList<Incidencia> IncidenciasRecientes,
    string? AdvertenciaOperativa);

/// <summary>
/// Calcula el puntaje de prioridad operativa basado en incidencias de los últimos 90 días.
/// IMPORTANTE: Las incidencias nunca bloquean el derecho a solicitar vacaciones; solo priorizan.
/// </summary>
public static class PriorityScoringService
{
    public const int VentanaDiasIncidencias = 90;
    public const int PuntajeBase = 100;

    public static int ObtenerPesoSugerido(TipoIncidencia tipo) => tipo switch
    {
        TipoIncidencia.Falta => 15,
        TipoIncidencia.IncumplimientoProduccion => 10,
        TipoIncidencia.Disciplinaria => 25,
        _ => 10
    };

    public static string ObtenerEtiquetaTipo(TipoIncidencia tipo) => tipo switch
    {
        TipoIncidencia.Falta => "Falta injustificada",
        TipoIncidencia.IncumplimientoProduccion => "Incumplimiento de producción",
        TipoIncidencia.Disciplinaria => "Incidencia disciplinaria",
        _ => tipo.ToString()
    };

    public static PrioridadIncidenciasResult EvaluarPrioridad(
        string windId,
        IEnumerable<Incidencia> todasLasIncidencias,
        DateOnly fechaReferencia)
    {
        var fechaCorte = fechaReferencia.AddDays(-VentanaDiasIncidencias);
        var recientes = todasLasIncidencias
            .Where(i => string.Equals(i.WindId, windId, StringComparison.OrdinalIgnoreCase)
                        && i.FechaIncidencia >= fechaCorte
                        && i.FechaIncidencia <= fechaReferencia)
            .OrderByDescending(i => i.FechaIncidencia)
            .ToList();

        var total = recientes.Count;
        var pesoTotal = recientes.Sum(i => Math.Max(0, i.PesoPenalizacion));
        var puntaje = Math.Max(0, PuntajeBase - pesoTotal);

        var semaforo = total switch
        {
            0 => NivelSemaforoIncidencias.Verde,
            <= 2 => NivelSemaforoIncidencias.Ambar,
            _ => NivelSemaforoIncidencias.Rojo
        };

        string? advertencia = total > 0
            ? $"Registro de {total} incidencia(s) en los últimos {VentanaDiasIncidencias} días (penalización: -{pesoTotal} pts). Esto no bloquea tu derecho a vacaciones, pero influye en el orden de priorización del Team Leader."
            : null;

        return new PrioridadIncidenciasResult(
            TotalIncidencias90Dias: total,
            PesoPenalizacionTotal: pesoTotal,
            PuntajePrioridad: puntaje,
            Semaforo: semaforo,
            IncidenciasRecientes: recientes,
            AdvertenciaOperativa: advertencia);
    }
}
