using ModuloDeVacaciones.Web.Application.DTOs;
using ModuloDeVacaciones.Web.Application.Interfaces;
using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;
using ModuloDeVacaciones.Web.Infrastructure.Services;

namespace ModuloDeVacaciones.Web.Infrastructure.Auth;

public sealed class LocalStorageAuthService : IAuthService
{
    private const string SessionKey = "vacaciones_mvp_session_windid_v1";
    private readonly IVacationRepository _repository;
    private readonly BrowserInteropService _browser;
    private bool _initialized;

    public LocalStorageAuthService(IVacationRepository repository, BrowserInteropService browser)
    {
        _repository = repository;
        _browser = browser;
    }

    public event Action? OnAuthStateChanged;
    public Empleado? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _repository.InitializeAsync();
        var savedWindId = await _browser.GetLocalStorageItemAsync(SessionKey);
        if (!string.IsNullOrWhiteSpace(savedWindId))
        {
            var user = await _repository.GetEmpleadoByWindIdAsync(savedWindId.Trim());
            if (user is not null && user.Estatus == EstatusEmpleado.Activo)
            {
                CurrentUser = user;
            }
            else
            {
                await _browser.RemoveLocalStorageItemAsync(SessionKey);
            }
        }

        _initialized = true;
        OnAuthStateChanged?.Invoke();
    }

    public async Task<AuthLoginResult> LoginAsync(string windId, string password)
    {
        await _repository.InitializeAsync();

        var normalizedId = windId?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedId) || string.IsNullOrWhiteSpace(password))
        {
            return new AuthLoginResult(false, "Ingresa tu Wind ID y contraseña.");
        }

        var empleado = await _repository.GetEmpleadoByWindIdAsync(normalizedId);
        if (empleado is null)
        {
            return new AuthLoginResult(false, "Credenciales inválidas. Verifica tu Wind ID y contraseña.");
        }

        if (empleado.Estatus != EstatusEmpleado.Activo)
        {
            return new AuthLoginResult(false, "La cuenta asociada a este Wind ID no se encuentra activa.");
        }

        var expectedHash = await _repository.GetPasswordHashAsync(empleado.WindId);
        if (expectedHash is null || !PasswordHasher.Verify(password, expectedHash))
        {
            return new AuthLoginResult(false, "Credenciales inválidas. Verifica tu Wind ID y contraseña.");
        }

        CurrentUser = empleado;
        await _browser.SetLocalStorageItemAsync(SessionKey, empleado.WindId);
        OnAuthStateChanged?.Invoke();

        return new AuthLoginResult(true, $"Bienvenido(a), {empleado.NombreCompleto}.", empleado);
    }

    public async Task LogoutAsync()
    {
        CurrentUser = null;
        await _browser.RemoveLocalStorageItemAsync(SessionKey);
        OnAuthStateChanged?.Invoke();
    }
}
