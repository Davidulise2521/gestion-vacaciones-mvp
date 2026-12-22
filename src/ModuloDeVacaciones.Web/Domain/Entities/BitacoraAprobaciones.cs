namespace ModuloDeVacaciones.Web.Domain.Entities;

public class BitacoraAprobaciones
{
    public string LogId { get; set; } = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
    public string SolicitudId { get; set; } = string.Empty;
    public string ActorWindId { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Comentario { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; } = DateTime.Now;
}
