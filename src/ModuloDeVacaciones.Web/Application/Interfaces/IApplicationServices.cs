using ModuloDeVacaciones.Web.Application.DTOs;
using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;
using ModuloDeVacaciones.Web.Domain.Services;

namespace ModuloDeVacaciones.Web.Application.Interfaces;

public interface IClockService
{
    DateOnly Today { get; }
    DateTime Now { get; }
}

public interface IVacationRepository
{
    Task InitializeAsync();
    Task ResetDemoDataAsync();
    Task<IReadOnlyList<Area>> GetAreasAsync();
    Task<IReadOnlyList<Empleado>> GetEmpleadosAsync();
    Task<Empleado?> GetEmpleadoByWindIdAsync(string windId);
    Task<IReadOnlyList<Incidencia>> GetIncidenciasAsync();
    Task AddIncidenciaAsync(Incidencia incidencia);
    Task<IReadOnlyList<SolicitudVacaciones>> GetSolicitudesAsync();
    Task<SolicitudVacaciones?> GetSolicitudByIdAsync(string solicitudId);
    Task AddSolicitudAsync(SolicitudVacaciones solicitud);
    Task UpdateSolicitudAsync(SolicitudVacaciones solicitud);
    Task UpdateSolicitudesAsync(IEnumerable<SolicitudVacaciones> solicitudes);
    Task<IReadOnlyList<BitacoraAprobaciones>> GetBitacoraAsync();
    Task AddBitacoraAsync(BitacoraAprobaciones log);
    Task<string?> GetPasswordHashAsync(string windId);
}

public interface IAuthService
{
    event Action? OnAuthStateChanged;
    Empleado? CurrentUser { get; }
    bool IsAuthenticated { get; }
    Task InitializeAsync();
    Task<AuthLoginResult> LoginAsync(string windId, string password);
    Task LogoutAsync();
}

public interface IEmailNotificationService
{
    CorreoNotificacionTress GenerarCorreoAprobacionTress(
        SolicitudVacaciones solicitud,
        Empleado empleado,
        Area area,
        Empleado supervisor,
        Empleado? teamLeader);
}

public interface ICsvExportService
{
    string GenerarCsvVacacionesAprobadas(
        IEnumerable<SolicitudVacaciones> solicitudes,
        IEnumerable<Empleado> empleados,
        IEnumerable<Area> areas);
}

public interface IVacationWorkflowService
{
    Task<IReadOnlyList<Area>> ObtenerAreasAsync();
    Task<ResumenEmpleadoDto> ObtenerResumenEmpleadoAsync(string windId);
    Task<IReadOnlyList<CalendarioDiaDto>> ObtenerCalendarioAreaEmpleadoAsync(string windId, int anio, int mes);
    Task<RuleValidationResult> ValidarSolicitudEnTiempoRealAsync(string windId, DateOnly inicio, DateOnly fin);
    Task<ResultadoOperacion> CrearSolicitudAsync(string windId, DateOnly inicio, DateOnly fin, string comentarios);
    Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerSolicitudesDeEmpleadoAsync(string windId);
    Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerBandejaTeamLeaderAsync(string tlWindId, int? areaIdFiltro = null);
    Task<IReadOnlyList<Empleado>> ObtenerEquipoTeamLeaderAsync(string tlWindId);
    Task<IReadOnlyList<HeatmapFilaAreaDto>> ObtenerMapaCalorAsync(IEnumerable<int> areaIds, DateOnly inicio, int cantidadDias);
    Task<ResultadoOperacion> PreAprobarSolicitudAsync(string solicitudId, string tlWindId, string? comentario);
    Task<ResultadoOperacion> RechazarSolicitudAsync(string solicitudId, string actorWindId, string comentarioObligatorio);
    Task<IReadOnlyList<CapacidadAreaDto>> ObtenerCapacidadGlobalAreasAsync();
    Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerColaSupervisorAsync();
    Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerTodasLasSolicitudesAsync();
    Task<ResultadoOperacion> AprobarYNotificarTressAsync(string solicitudId, string supervisorWindId, string? comentario);
    Task<CorreoNotificacionTress?> ObtenerVistaPreviaCorreoTressAsync(string solicitudId, string supervisorWindId);
    Task<ResultadoOperacion> RegistrarIncidenciaAsync(string targetWindId, TipoIncidencia tipo, DateOnly fecha, int pesoPenalizacion, string observaciones, string actorWindId);
    Task<IReadOnlyList<Incidencia>> ObtenerIncidenciasRecientesEquipoAsync(string tlWindId);
    Task<IReadOnlyList<BitacoraAprobaciones>> ObtenerBitacoraGlobalAsync();
    Task<string> ExportarAprobadasCsvAsync();
    Task RestablecerDatosDemoAsync();
}
