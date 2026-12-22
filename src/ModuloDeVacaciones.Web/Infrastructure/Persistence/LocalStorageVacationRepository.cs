using System.Text.Json;
using ModuloDeVacaciones.Web.Application.Interfaces;
using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Infrastructure.Services;

namespace ModuloDeVacaciones.Web.Infrastructure.Persistence;

public sealed class LocalStorageVacationRepository : IVacationRepository
{
    private const string StorageKey = "vacaciones_lft_mvp_store_v1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly BrowserInteropService _browser;
    private readonly IClockService _clock;
    private VacationStoreState? _state;

    public LocalStorageVacationRepository(BrowserInteropService browser, IClockService clock)
    {
        _browser = browser;
        _clock = clock;
    }

    public async Task InitializeAsync()
    {
        if (_state is not null)
        {
            return;
        }

        var raw = await _browser.GetLocalStorageItemAsync(StorageKey);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<VacationStoreState>(raw, JsonOptions);
                if (loaded is not null && loaded.Areas.Count > 0 && loaded.Empleados.Count > 0)
                {
                    _state = loaded;
                    return;
                }
            }
            catch
            {
                // Si el estado guardado estuviera corrupto, regenerar datos semilla limpios
            }
        }

        _state = SeedDataFactory.Create(_clock.Today, _clock.Now);
        await PersistAsync();
    }

    public async Task ResetDemoDataAsync()
    {
        _state = SeedDataFactory.Create(_clock.Today, _clock.Now);
        await PersistAsync();
    }

    public async Task<IReadOnlyList<Area>> GetAreasAsync()
    {
        await InitializeAsync();
        return _state!.Areas;
    }

    public async Task<IReadOnlyList<Empleado>> GetEmpleadosAsync()
    {
        await InitializeAsync();
        return _state!.Empleados;
    }

    public async Task<Empleado?> GetEmpleadoByWindIdAsync(string windId)
    {
        await InitializeAsync();
        return _state!.Empleados.FirstOrDefault(e => string.Equals(e.WindId, windId, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyList<Incidencia>> GetIncidenciasAsync()
    {
        await InitializeAsync();
        return _state!.Incidencias;
    }

    public async Task AddIncidenciaAsync(Incidencia incidencia)
    {
        await InitializeAsync();
        _state!.Incidencias.Add(incidencia);
        await PersistAsync();
    }

    public async Task<IReadOnlyList<SolicitudVacaciones>> GetSolicitudesAsync()
    {
        await InitializeAsync();
        return _state!.Solicitudes;
    }

    public async Task<SolicitudVacaciones?> GetSolicitudByIdAsync(string solicitudId)
    {
        await InitializeAsync();
        return _state!.Solicitudes.FirstOrDefault(s => string.Equals(s.SolicitudId, solicitudId, StringComparison.OrdinalIgnoreCase));
    }

    public async Task AddSolicitudAsync(SolicitudVacaciones solicitud)
    {
        await InitializeAsync();
        _state!.Solicitudes.Add(solicitud);
        await PersistAsync();
    }

    public async Task UpdateSolicitudAsync(SolicitudVacaciones solicitud)
    {
        await InitializeAsync();
        var idx = _state!.Solicitudes.FindIndex(s => string.Equals(s.SolicitudId, solicitud.SolicitudId, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
        {
            _state.Solicitudes[idx] = solicitud;
            await PersistAsync();
        }
    }

    public async Task UpdateSolicitudesAsync(IEnumerable<SolicitudVacaciones> solicitudes)
    {
        await InitializeAsync();
        _state!.Solicitudes = solicitudes.ToList();
        await PersistAsync();
    }

    public async Task<IReadOnlyList<BitacoraAprobaciones>> GetBitacoraAsync()
    {
        await InitializeAsync();
        return _state!.Bitacora;
    }

    public async Task AddBitacoraAsync(BitacoraAprobaciones log)
    {
        await InitializeAsync();
        _state!.Bitacora.Add(log);
        await PersistAsync();
    }

    public async Task<string?> GetPasswordHashAsync(string windId)
    {
        await InitializeAsync();
        return _state!.CredencialesHash.TryGetValue(windId, out var hash) ? hash : null;
    }

    private async Task PersistAsync()
    {
        if (_state is null)
        {
            return;
        }

        var json = JsonSerializer.Serialize(_state, JsonOptions);
        await _browser.SetLocalStorageItemAsync(StorageKey, json);
    }
}
