using ModuloDeVacaciones.Web.Domain.Enums;

namespace ModuloDeVacaciones.Web.Domain.Entities;

public class Incidencia
{
    public string IncidenciaId { get; set; } = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
    public string WindId { get; set; } = string.Empty;
    public TipoIncidencia Tipo { get; set; }
    public int PesoPenalizacion { get; set; }
    public DateOnly FechaIncidencia { get; set; }
    public string Observaciones { get; set; } = string.Empty;
    public string RegistradoPor { get; set; } = string.Empty;
}
