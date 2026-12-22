using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Services;

namespace ModuloDeVacaciones.Web.Application.DTOs;

public sealed record AuthLoginResult(bool Exito, string Mensaje, Empleado? Empleado = null);

public sealed class ResultadoOperacion
{
    public bool Exito { get; init; }
    public string Mensaje { get; init; } = string.Empty;
    public IReadOnlyList<string> Errores { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Advertencias { get; init; } = Array.Empty<string>();
    public string? SolicitudId { get; init; }
    public CorreoNotificacionTress? CorreoGenerado { get; init; }

    public static ResultadoOperacion Ok(
        string mensaje,
        string? solicitudId = null,
        IReadOnlyList<string>? advertencias = null,
        CorreoNotificacionTress? correo = null) => new()
    {
        Exito = true,
        Mensaje = mensaje,
        SolicitudId = solicitudId,
        Advertencias = advertencias ?? Array.Empty<string>(),
        CorreoGenerado = correo
    };

    public static ResultadoOperacion Fail(string mensaje, IReadOnlyList<string>? errores = null) => new()
    {
        Exito = false,
        Mensaje = mensaje,
        Errores = errores ?? new[] { mensaje }
    };
}

public sealed record ResumenEmpleadoDto(
    Empleado Empleado,
    Area Area,
    string? TeamLeaderNombre,
    int AniosAntiguedad,
    int DiasPorLeyLft,
    int DiasAprobadosOTomados,
    int DiasEnTramite,
    int DiasDisponibles,
    int SaldoParaNuevasSolicitudes,
    DateOnly ProximoAniversario,
    DateOnly FechaMinimaAnticipacion,
    DateOnly FechaLimiteVigenciaNuevaSolicitud,
    PrioridadIncidenciasResult PrioridadIncidencias);

public enum EstadoDiaCalendario
{
    Disponible = 1,
    BloqueadoRegla = 2,
    CupoLleno = 3,
    SolicitudPropia = 4
}

public sealed record CalendarioDiaDto(
    DateOnly Fecha,
    EstadoDiaCalendario Estado,
    string Etiqueta,
    string DescripcionPrivada);

public sealed record SolicitudDetalleDto(
    SolicitudVacaciones Solicitud,
    Empleado Empleado,
    Area Area,
    PrioridadIncidenciasResult Prioridad,
    bool TieneConflictoCercano,
    string? MensajeConflicto,
    IReadOnlyList<BitacoraAprobaciones> Bitacora);

public sealed record CapacidadAreaDto(
    Area Area,
    int TotalActivos,
    int AusentesHoy,
    int AusentesProximos30Dias,
    int SolicitudesPendientesTl,
    int SolicitudesPreAprobadas,
    int SolicitudesAprobadasFuturas,
    double PorcentajeCoberturaHoy,
    bool CupoOcupadoHoy);

public sealed record HeatmapCeldaDto(
    DateOnly Fecha,
    int ConfirmadosCount,
    int PendientesCount,
    int CapacidadMaxima,
    IReadOnlyList<string> NombresConfirmados,
    IReadOnlyList<string> NombresPendientes);

public sealed record HeatmapFilaAreaDto(
    Area Area,
    int TotalActivos,
    IReadOnlyList<HeatmapCeldaDto> Dias);
