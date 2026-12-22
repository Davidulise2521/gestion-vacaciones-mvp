using System.Text;
using ModuloDeVacaciones.Web.Application.Interfaces;
using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;

namespace ModuloDeVacaciones.Web.Application.Services;

public sealed class CsvExportService : ICsvExportService
{
    public string GenerarCsvVacacionesAprobadas(
        IEnumerable<SolicitudVacaciones> solicitudes,
        IEnumerable<Empleado> empleados,
        IEnumerable<Area> areas)
    {
        var empleadosMap = empleados.ToDictionary(e => e.WindId, StringComparer.OrdinalIgnoreCase);
        var areasMap = areas.ToDictionary(a => a.AreaId);

        var sb = new StringBuilder();
        sb.AppendLine("Folio,WindId,Empleado,Correo,Area,FechaSolicitud,FechaInicio,FechaFin,DiasAprobados,FechaLimiteUso,Estatus,PuntajePrioridad,NotificadoTressAt,Comentarios");

        var aprobadas = solicitudes
            .Where(s => s.Estatus == EstatusSolicitud.Aprobada)
            .OrderBy(s => s.FechaInicio)
            .ThenBy(s => s.SolicitudId);

        foreach (var s in aprobadas)
        {
            empleadosMap.TryGetValue(s.WindId, out var emp);
            var areaNombre = emp is not null && areasMap.TryGetValue(emp.AreaId, out var area)
                ? area.Nombre
                : "Sin área";

            var notificado = s.NotificadoTressAt.HasValue
                ? s.NotificadoTressAt.Value.ToString("yyyy-MM-dd HH:mm:ss")
                : string.Empty;

            sb.AppendLine(string.Join(",",
                Escape(s.SolicitudId),
                Escape(s.WindId),
                Escape(emp?.NombreCompleto ?? s.WindId),
                Escape(emp?.Correo ?? string.Empty),
                Escape(areaNombre),
                Escape(s.FechaSolicitud.ToString("yyyy-MM-dd")),
                Escape(s.FechaInicio.ToString("yyyy-MM-dd")),
                Escape(s.FechaFin.ToString("yyyy-MM-dd")),
                s.DiasSolicitados.ToString(),
                Escape(s.FechaLimiteUso.ToString("yyyy-MM-dd")),
                Escape(s.Estatus.ToString()),
                s.PuntajePrioridad.ToString(),
                Escape(notificado),
                Escape(s.Comentarios)));
        }

        return sb.ToString();
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }

        var clean = value.Replace("\r", " ").Replace("\n", " ");
        if (clean.Contains(',') || clean.Contains('"') || clean.Contains(';'))
        {
            return $"\"{clean.Replace("\"", "\"\"")}\"";
        }

        return clean;
    }
}
