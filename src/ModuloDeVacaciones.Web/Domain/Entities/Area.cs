namespace ModuloDeVacaciones.Web.Domain.Entities;

public class Area
{
    public int AreaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int MaxAusentesSimultaneos { get; set; } = 1;
}
