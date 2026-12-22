using ModuloDeVacaciones.Web.Domain.Enums;

namespace ModuloDeVacaciones.Web.Domain.Entities;

public class SolicitudVacaciones
{
    public string SolicitudId { get; set; } = string.Empty;
    public string WindId { get; set; } = string.Empty;
    public DateOnly FechaSolicitud { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public int DiasSolicitados { get; set; }
    public DateOnly FechaLimiteUso { get; set; }
    public EstatusSolicitud Estatus { get; set; } = EstatusSolicitud.PendienteTL;
    public int PuntajePrioridad { get; set; } = 100;
    public DateTime? NotificadoTressAt { get; set; }
    public string Comentarios { get; set; } = string.Empty;
}
