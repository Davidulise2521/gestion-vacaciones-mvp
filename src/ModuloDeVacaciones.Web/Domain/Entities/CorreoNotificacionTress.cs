namespace ModuloDeVacaciones.Web.Domain.Entities;

public class CorreoNotificacionTress
{
    public string SolicitudId { get; set; } = string.Empty;
    public string De { get; set; } = "vacaciones.operaciones@conduent.com";
    public string Para { get; set; } = "TressAdmin@conduent.com";
    public string ConCopia { get; set; } = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public string CuerpoTexto { get; set; } = string.Empty;
    public DateTime FechaGeneracion { get; set; } = DateTime.Now;
    public string NombreArchivoEml { get; set; } = string.Empty;
    public string ContenidoEml { get; set; } = string.Empty;
}
