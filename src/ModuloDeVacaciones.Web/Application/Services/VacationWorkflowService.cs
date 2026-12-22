using ModuloDeVacaciones.Web.Application.DTOs;
using ModuloDeVacaciones.Web.Application.Interfaces;
using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;
using ModuloDeVacaciones.Web.Domain.Services;

namespace ModuloDeVacaciones.Web.Application.Services;

public sealed class VacationWorkflowService : IVacationWorkflowService
{
    private readonly IVacationRepository _repository;
    private readonly IEmailNotificationService _emailService;
    private readonly ICsvExportService _csvService;
    private readonly IClockService _clock;

    public VacationWorkflowService(
        IVacationRepository repository,
        IEmailNotificationService emailService,
        ICsvExportService csvService,
        IClockService clock)
    {
        _repository = repository;
        _emailService = emailService;
        _csvService = csvService;
        _clock = clock;
    }

    private async Task SincronizarExpiracionesAsync()
    {
        await _repository.InitializeAsync();
        var solicitudes = (await _repository.GetSolicitudesAsync()).ToList();
        var hoy = _clock.Today;
        var modificadas = new List<SolicitudVacaciones>();

        foreach (var sol in solicitudes)
        {
            if (VacationRulesEngine.EstaExpirada(sol, hoy))
            {
                sol.Estatus = EstatusSolicitud.Expirada;
                modificadas.Add(sol);
                await _repository.AddBitacoraAsync(new BitacoraAprobaciones
                {
                    SolicitudId = sol.SolicitudId,
                    ActorWindId = "SISTEMA",
                    Accion = "Expirada",
                    Comentario = $"Solicitud expirada automáticamente al superar vigencia ({sol.FechaLimiteUso:dd/MM/yyyy}) o fecha de inicio.",
                    FechaHora = _clock.Now
                });
            }
        }

        if (modificadas.Count > 0)
        {
            await _repository.UpdateSolicitudesAsync(solicitudes);
        }
    }

    public async Task<IReadOnlyList<Area>> ObtenerAreasAsync()
    {
        await _repository.InitializeAsync();
        return await _repository.GetAreasAsync();
    }

    public async Task<ResumenEmpleadoDto> ObtenerResumenEmpleadoAsync(string windId)
    {
        await SincronizarExpiracionesAsync();
        var hoy = _clock.Today;
        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var incidencias = await _repository.GetIncidenciasAsync();

        var emp = empleados.FirstOrDefault(e => string.Equals(e.WindId, windId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No se encontró el empleado {windId}.");
        var area = areas.First(a => a.AreaId == emp.AreaId);
        var tl = emp.TeamLeaderId is not null
            ? empleados.FirstOrDefault(e => string.Equals(e.WindId, emp.TeamLeaderId, StringComparison.OrdinalIgnoreCase))
            : null;

        var anios = LftVacationCalculator.CalcularAniosAntiguedad(emp.FechaIngresoEfectiva, hoy);
        var diasLey = LftVacationCalculator.CalcularDiasPorLey(anios);
        var diasAprobados = VacationRulesEngine.CalcularDiasAprobadosCicloActual(emp, solicitudes, hoy);
        var diasEnTramite = VacationRulesEngine.CalcularDiasEnTramite(emp.WindId, solicitudes);
        var diasDisponibles = LftVacationCalculator.CalcularDiasDisponibles(diasLey, diasAprobados);
        var saldoParaNuevas = Math.Max(0, diasDisponibles - diasEnTramite);
        var proximoAniversario = LftVacationCalculator.CalcularProximoAniversario(emp.FechaIngresoEfectiva, hoy);
        var prioridad = PriorityScoringService.EvaluarPrioridad(emp.WindId, incidencias, hoy);

        return new ResumenEmpleadoDto(
            Empleado: emp,
            Area: area,
            TeamLeaderNombre: tl?.NombreCompleto,
            AniosAntiguedad: anios,
            DiasPorLeyLft: diasLey,
            DiasAprobadosOTomados: diasAprobados,
            DiasEnTramite: diasEnTramite,
            DiasDisponibles: diasDisponibles,
            SaldoParaNuevasSolicitudes: saldoParaNuevas,
            ProximoAniversario: proximoAniversario,
            FechaMinimaAnticipacion: hoy.AddDays(VacationRulesEngine.DiasAnticipacionMinima),
            FechaLimiteVigenciaNuevaSolicitud: VacationRulesEngine.CalcularFechaLimiteUso(hoy),
            PrioridadIncidencias: prioridad);
    }

    public async Task<IReadOnlyList<CalendarioDiaDto>> ObtenerCalendarioAreaEmpleadoAsync(string windId, int anio, int mes)
    {
        await SincronizarExpiracionesAsync();
        var hoy = _clock.Today;
        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();

        var emp = empleados.First(e => string.Equals(e.WindId, windId, StringComparison.OrdinalIgnoreCase));
        var area = areas.First(a => a.AreaId == emp.AreaId);

        var fechaMinima = hoy.AddDays(VacationRulesEngine.DiasAnticipacionMinima);
        var fechaMaxima = VacationRulesEngine.CalcularFechaLimiteUso(hoy);
        var diasEnMes = DateTime.DaysInMonth(anio, mes);

        var solicitudesPropias = solicitudes
            .Where(s => string.Equals(s.WindId, emp.WindId, StringComparison.OrdinalIgnoreCase)
                        && s.Estatus is EstatusSolicitud.PendienteTL or EstatusSolicitud.PreAprobada or EstatusSolicitud.Aprobada)
            .ToList();

        var resultado = new List<CalendarioDiaDto>(diasEnMes);
        for (int dia = 1; dia <= diasEnMes; dia++)
        {
            var fecha = new DateOnly(anio, mes, dia);

            var propia = solicitudesPropias.FirstOrDefault(s => fecha >= s.FechaInicio && fecha <= s.FechaFin);
            if (propia is not null)
            {
                var etiquetaPropia = propia.Estatus switch
                {
                    EstatusSolicitud.Aprobada => "Vacaciones aprobadas",
                    EstatusSolicitud.PreAprobada => "Tu solicitud (Pre-aprobada)",
                    _ => "Tu solicitud (Pendiente TL)"
                };

                resultado.Add(new CalendarioDiaDto(fecha, EstadoDiaCalendario.SolicitudPropia, etiquetaPropia, $"Folio {propia.SolicitudId}"));
                continue;
            }

            if (fecha < fechaMinima)
            {
                var motivo = fecha < hoy
                    ? "Fecha pasada"
                    : $"Bloqueado por regla de anticipación ({VacationRulesEngine.DiasAnticipacionMinima} días naturales)";
                resultado.Add(new CalendarioDiaDto(fecha, EstadoDiaCalendario.BloqueadoRegla, "No disponible", motivo));
                continue;
            }

            if (fecha > fechaMaxima)
            {
                resultado.Add(new CalendarioDiaDto(
                    fecha,
                    EstadoDiaCalendario.BloqueadoRegla,
                    "Fuera de vigencia",
                    $"Excede ventana de vigencia de {VacationRulesEngine.MesesVigenciaSolicitud} meses ({fechaMaxima:dd/MM/yyyy})"));
                continue;
            }

            // Privacidad estricta: NO exponer quién tiene ocupado el cupo del área
            var cupoLleno = VacationRulesEngine.HayTraslapeDeCapacidadEnArea(
                area, fecha, fecha, empleados, solicitudes);

            if (cupoLleno)
            {
                resultado.Add(new CalendarioDiaDto(
                    fecha,
                    EstadoDiaCalendario.CupoLleno,
                    "Cupo de área lleno",
                    "Cupo de área lleno"));
            }
            else
            {
                resultado.Add(new CalendarioDiaDto(
                    fecha,
                    EstadoDiaCalendario.Disponible,
                    "Disponible",
                    $"Disponible para solicitar en {area.Nombre}"));
            }
        }

        return resultado;
    }

    public async Task<RuleValidationResult> ValidarSolicitudEnTiempoRealAsync(string windId, DateOnly inicio, DateOnly fin)
    {
        await SincronizarExpiracionesAsync();
        var hoy = _clock.Today;
        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var incidencias = await _repository.GetIncidenciasAsync();

        var emp = empleados.First(e => string.Equals(e.WindId, windId, StringComparison.OrdinalIgnoreCase));
        var area = areas.First(a => a.AreaId == emp.AreaId);

        return VacationRulesEngine.ValidarNuevaSolicitud(
            emp, area, inicio, fin, hoy, empleados, solicitudes, incidencias);
    }

    public async Task<ResultadoOperacion> CrearSolicitudAsync(string windId, DateOnly inicio, DateOnly fin, string comentarios)
    {
        await SincronizarExpiracionesAsync();
        var hoy = _clock.Today;
        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var incidencias = await _repository.GetIncidenciasAsync();

        var emp = empleados.FirstOrDefault(e => string.Equals(e.WindId, windId, StringComparison.OrdinalIgnoreCase));
        if (emp is null)
        {
            return ResultadoOperacion.Fail("Empleado no encontrado.");
        }

        var area = areas.First(a => a.AreaId == emp.AreaId);
        var validacion = VacationRulesEngine.ValidarNuevaSolicitud(
            emp, area, inicio, fin, hoy, empleados, solicitudes, incidencias);

        if (!validacion.EsValido)
        {
            return ResultadoOperacion.Fail("La solicitud no cumple con las reglas de negocio vigentes.", validacion.Errores);
        }

        var consecutivo = solicitudes.Count + 1;
        var folio = $"SOL-{hoy.Year}-{consecutivo:D3}";
        while (solicitudes.Any(s => string.Equals(s.SolicitudId, folio, StringComparison.OrdinalIgnoreCase)))
        {
            consecutivo++;
            folio = $"SOL-{hoy.Year}-{consecutivo:D3}";
        }

        var nueva = new SolicitudVacaciones
        {
            SolicitudId = folio,
            WindId = emp.WindId,
            FechaSolicitud = hoy,
            FechaInicio = inicio,
            FechaFin = fin,
            DiasSolicitados = validacion.DiasCalculados,
            FechaLimiteUso = validacion.FechaLimiteUso,
            Estatus = EstatusSolicitud.PendienteTL,
            PuntajePrioridad = validacion.PuntajePrioridad,
            Comentarios = comentarios?.Trim() ?? string.Empty
        };

        await _repository.AddSolicitudAsync(nueva);
        await _repository.AddBitacoraAsync(new BitacoraAprobaciones
        {
            SolicitudId = nueva.SolicitudId,
            ActorWindId = emp.WindId,
            Accion = "Solicitada",
            Comentario = string.IsNullOrWhiteSpace(nueva.Comentarios)
                ? $"Solicitud registrada del {inicio:dd/MM/yyyy} al {fin:dd/MM/yyyy} ({nueva.DiasSolicitados} días)."
                : nueva.Comentarios,
            FechaHora = _clock.Now
        });

        return ResultadoOperacion.Ok(
            $"Solicitud {nueva.SolicitudId} enviada correctamente para revisión de tu Team Leader.",
            nueva.SolicitudId,
            validacion.Advertencias);
    }

    public async Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerSolicitudesDeEmpleadoAsync(string windId)
    {
        await SincronizarExpiracionesAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var propias = solicitudes
            .Where(s => string.Equals(s.WindId, windId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(s => s.FechaSolicitud)
            .ThenByDescending(s => s.SolicitudId)
            .ToList();

        return await ConstruirDetallesSolicitudesAsync(propias);
    }

    public async Task<IReadOnlyList<Empleado>> ObtenerEquipoTeamLeaderAsync(string tlWindId)
    {
        await _repository.InitializeAsync();
        var empleados = await _repository.GetEmpleadosAsync();
        var tl = empleados.FirstOrDefault(e => string.Equals(e.WindId, tlWindId, StringComparison.OrdinalIgnoreCase));
        if (tl is null)
        {
            return Array.Empty<Empleado>();
        }

        var areasCargo = tl.AreasACargo.Count > 0 ? tl.AreasACargo : new List<int> { tl.AreaId };

        return empleados
            .Where(e => e.Estatus == EstatusEmpleado.Activo
                        && e.Rol == RolEmpleado.Empleado
                        && (string.Equals(e.TeamLeaderId, tl.WindId, StringComparison.OrdinalIgnoreCase)
                            || areasCargo.Contains(e.AreaId)))
            .OrderBy(e => e.AreaId)
            .ThenBy(e => e.NombreCompleto)
            .ToList();
    }

    public async Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerBandejaTeamLeaderAsync(string tlWindId, int? areaIdFiltro = null)
    {
        await SincronizarExpiracionesAsync();
        var empleados = await _repository.GetEmpleadosAsync();
        var tl = empleados.FirstOrDefault(e => string.Equals(e.WindId, tlWindId, StringComparison.OrdinalIgnoreCase));
        if (tl is null)
        {
            return Array.Empty<SolicitudDetalleDto>();
        }

        var areasCargo = tl.AreasACargo.Count > 0 ? tl.AreasACargo : new List<int> { tl.AreaId };
        var equipoWindIds = empleados
            .Where(e => (string.Equals(e.TeamLeaderId, tl.WindId, StringComparison.OrdinalIgnoreCase) || areasCargo.Contains(e.AreaId))
                        && (!areaIdFiltro.HasValue || e.AreaId == areaIdFiltro.Value))
            .Select(e => e.WindId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var solicitudes = await _repository.GetSolicitudesAsync();
        var delEquipo = solicitudes
            .Where(s => equipoWindIds.Contains(s.WindId))
            .ToList();

        var detalles = await ConstruirDetallesSolicitudesAsync(delEquipo);

        // Ordenar automáticamente: PendienteTL primero, y de menor a mayor incidencias (mayor PuntajePrioridad primero)
        return detalles
            .OrderBy(d => d.Solicitud.Estatus == EstatusSolicitud.PendienteTL ? 0 : 1)
            .ThenBy(d => d.Prioridad.TotalIncidencias90Dias)
            .ThenByDescending(d => d.Prioridad.PuntajePrioridad)
            .ThenBy(d => d.Solicitud.FechaSolicitud)
            .ThenBy(d => d.Solicitud.FechaInicio)
            .ToList();
    }

    public async Task<IReadOnlyList<HeatmapFilaAreaDto>> ObtenerMapaCalorAsync(IEnumerable<int> areaIds, DateOnly inicio, int cantidadDias)
    {
        await SincronizarExpiracionesAsync();
        var targetAreas = areaIds.ToHashSet();
        var areas = (await _repository.GetAreasAsync())
            .Where(a => targetAreas.Count == 0 || targetAreas.Contains(a.AreaId))
            .OrderBy(a => a.AreaId)
            .ToList();
        var empleados = await _repository.GetEmpleadosAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();

        var empleadosMap = empleados.ToDictionary(e => e.WindId, StringComparer.OrdinalIgnoreCase);
        var filas = new List<HeatmapFilaAreaDto>();

        foreach (var area in areas)
        {
            var activosArea = empleados.Count(e => e.AreaId == area.AreaId && e.Estatus == EstatusEmpleado.Activo);
            var solicitudesArea = solicitudes
                .Where(s => empleadosMap.TryGetValue(s.WindId, out var emp)
                            && emp.AreaId == area.AreaId
                            && s.Estatus is EstatusSolicitud.PendienteTL or EstatusSolicitud.PreAprobada or EstatusSolicitud.Aprobada)
                .ToList();

            var celdas = new List<HeatmapCeldaDto>(cantidadDias);
            for (int i = 0; i < cantidadDias; i++)
            {
                var fecha = inicio.AddDays(i);
                var confirmados = solicitudesArea
                    .Where(s => s.Estatus is EstatusSolicitud.PreAprobada or EstatusSolicitud.Aprobada
                                && fecha >= s.FechaInicio && fecha <= s.FechaFin)
                    .Select(s => empleadosMap[s.WindId].NombreCompleto)
                    .ToList();

                var pendientes = solicitudesArea
                    .Where(s => s.Estatus == EstatusSolicitud.PendienteTL
                                && fecha >= s.FechaInicio && fecha <= s.FechaFin)
                    .Select(s => empleadosMap[s.WindId].NombreCompleto)
                    .ToList();

                celdas.Add(new HeatmapCeldaDto(
                    Fecha: fecha,
                    ConfirmadosCount: confirmados.Count,
                    PendientesCount: pendientes.Count,
                    CapacidadMaxima: area.MaxAusentesSimultaneos,
                    NombresConfirmados: confirmados,
                    NombresPendientes: pendientes));
            }

            filas.Add(new HeatmapFilaAreaDto(area, activosArea, celdas));
        }

        return filas;
    }

    public async Task<ResultadoOperacion> PreAprobarSolicitudAsync(string solicitudId, string tlWindId, string? comentario)
    {
        await SincronizarExpiracionesAsync();
        var hoy = _clock.Today;
        var solicitud = await _repository.GetSolicitudByIdAsync(solicitudId);
        if (solicitud is null)
        {
            return ResultadoOperacion.Fail("Solicitud no encontrada.");
        }

        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var incidencias = await _repository.GetIncidenciasAsync();

        var emp = empleados.First(e => string.Equals(e.WindId, solicitud.WindId, StringComparison.OrdinalIgnoreCase));
        var area = areas.First(a => a.AreaId == emp.AreaId);

        var validacion = VacationRulesEngine.ValidarTransicionAprobacion(
            solicitud, emp, area, EstatusSolicitud.PreAprobada, hoy, empleados, solicitudes, incidencias);

        if (!validacion.EsValido)
        {
            return ResultadoOperacion.Fail("No es posible pre-aprobar la solicitud.", validacion.Errores);
        }

        solicitud.Estatus = EstatusSolicitud.PreAprobada;
        solicitud.PuntajePrioridad = validacion.PuntajePrioridad;
        await _repository.UpdateSolicitudAsync(solicitud);

        await _repository.AddBitacoraAsync(new BitacoraAprobaciones
        {
            SolicitudId = solicitud.SolicitudId,
            ActorWindId = tlWindId,
            Accion = "PreAprobada",
            Comentario = string.IsNullOrWhiteSpace(comentario)
                ? "Pre-aprobada por Team Leader; turnada a aprobación final de Supervisor."
                : comentario.Trim(),
            FechaHora = _clock.Now
        });

        return ResultadoOperacion.Ok(
            $"Solicitud {solicitud.SolicitudId} pre-aprobada y enviada a la cola del Supervisor.",
            solicitud.SolicitudId,
            validacion.Advertencias);
    }

    public async Task<ResultadoOperacion> RechazarSolicitudAsync(string solicitudId, string actorWindId, string comentarioObligatorio)
    {
        await SincronizarExpiracionesAsync();
        if (string.IsNullOrWhiteSpace(comentarioObligatorio) || comentarioObligatorio.Trim().Length < 5)
        {
            return ResultadoOperacion.Fail("Debes capturar un comentario o sugerencia de fecha alterna (mínimo 5 caracteres).");
        }

        var solicitud = await _repository.GetSolicitudByIdAsync(solicitudId);
        if (solicitud is null)
        {
            return ResultadoOperacion.Fail("Solicitud no encontrada.");
        }

        if (solicitud.Estatus is not (EstatusSolicitud.PendienteTL or EstatusSolicitud.PreAprobada))
        {
            return ResultadoOperacion.Fail("Solo se pueden rechazar solicitudes en estatus Pendiente TL o Pre-Aprobada.");
        }

        solicitud.Estatus = EstatusSolicitud.Rechazada;
        solicitud.Comentarios = comentarioObligatorio.Trim();
        await _repository.UpdateSolicitudAsync(solicitud);

        await _repository.AddBitacoraAsync(new BitacoraAprobaciones
        {
            SolicitudId = solicitud.SolicitudId,
            ActorWindId = actorWindId,
            Accion = "Rechazada",
            Comentario = comentarioObligatorio.Trim(),
            FechaHora = _clock.Now
        });

        return ResultadoOperacion.Ok($"Solicitud {solicitud.SolicitudId} actualizada como Rechazada con retroalimentación.", solicitud.SolicitudId);
    }

    public async Task<IReadOnlyList<CapacidadAreaDto>> ObtenerCapacidadGlobalAreasAsync()
    {
        await SincronizarExpiracionesAsync();
        var hoy = _clock.Today;
        var en30Dias = hoy.AddDays(30);
        var areas = await _repository.GetAreasAsync();
        var empleados = await _repository.GetEmpleadosAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();

        var resultado = new List<CapacidadAreaDto>();
        foreach (var area in areas.OrderBy(a => a.AreaId))
        {
            var activosArea = empleados
                .Where(e => e.AreaId == area.AreaId && e.Estatus == EstatusEmpleado.Activo)
                .ToList();
            var windIdsArea = activosArea.Select(e => e.WindId).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var solicitudesArea = solicitudes
                .Where(s => windIdsArea.Contains(s.WindId))
                .ToList();

            var ausentesHoy = solicitudesArea.Count(s =>
                s.Estatus == EstatusSolicitud.Aprobada
                && hoy >= s.FechaInicio && hoy <= s.FechaFin);

            var ausentesProximos = solicitudesArea
                .Where(s => s.Estatus is EstatusSolicitud.PreAprobada or EstatusSolicitud.Aprobada
                            && VacationRulesEngine.TraslapanFechas(s.FechaInicio, s.FechaFin, hoy, en30Dias))
                .Select(s => s.WindId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            var pendientesTl = solicitudesArea.Count(s => s.Estatus == EstatusSolicitud.PendienteTL);
            var preAprobadas = solicitudesArea.Count(s => s.Estatus == EstatusSolicitud.PreAprobada);
            var aprobadasFuturas = solicitudesArea.Count(s => s.Estatus == EstatusSolicitud.Aprobada && s.FechaFin >= hoy);

            var totalActivos = activosArea.Count;
            var presentesHoy = Math.Max(0, totalActivos - ausentesHoy);
            var cobertura = totalActivos > 0 ? Math.Round((presentesHoy * 100.0) / totalActivos, 1) : 100.0;

            resultado.Add(new CapacidadAreaDto(
                Area: area,
                TotalActivos: totalActivos,
                AusentesHoy: ausentesHoy,
                AusentesProximos30Dias: ausentesProximos,
                SolicitudesPendientesTl: pendientesTl,
                SolicitudesPreAprobadas: preAprobadas,
                SolicitudesAprobadasFuturas: aprobadasFuturas,
                PorcentajeCoberturaHoy: cobertura,
                CupoOcupadoHoy: ausentesHoy >= area.MaxAusentesSimultaneos));
        }

        return resultado;
    }

    public async Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerColaSupervisorAsync()
    {
        await SincronizarExpiracionesAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var preAprobadas = solicitudes
            .Where(s => s.Estatus == EstatusSolicitud.PreAprobada)
            .OrderBy(s => s.FechaInicio)
            .ThenByDescending(s => s.PuntajePrioridad)
            .ToList();

        return await ConstruirDetallesSolicitudesAsync(preAprobadas);
    }

    public async Task<IReadOnlyList<SolicitudDetalleDto>> ObtenerTodasLasSolicitudesAsync()
    {
        await SincronizarExpiracionesAsync();
        var solicitudes = (await _repository.GetSolicitudesAsync())
            .OrderByDescending(s => s.FechaSolicitud)
            .ThenByDescending(s => s.SolicitudId)
            .ToList();

        return await ConstruirDetallesSolicitudesAsync(solicitudes);
    }

    public async Task<ResultadoOperacion> AprobarYNotificarTressAsync(string solicitudId, string supervisorWindId, string? comentario)
    {
        await SincronizarExpiracionesAsync();
        var hoy = _clock.Today;
        var solicitud = await _repository.GetSolicitudByIdAsync(solicitudId);
        if (solicitud is null)
        {
            return ResultadoOperacion.Fail("Solicitud no encontrada.");
        }

        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var incidencias = await _repository.GetIncidenciasAsync();

        var emp = empleados.First(e => string.Equals(e.WindId, solicitud.WindId, StringComparison.OrdinalIgnoreCase));
        var area = areas.First(a => a.AreaId == emp.AreaId);
        var supervisor = empleados.First(e => string.Equals(e.WindId, supervisorWindId, StringComparison.OrdinalIgnoreCase));
        var tl = emp.TeamLeaderId is not null
            ? empleados.FirstOrDefault(e => string.Equals(e.WindId, emp.TeamLeaderId, StringComparison.OrdinalIgnoreCase))
            : null;

        var validacion = VacationRulesEngine.ValidarTransicionAprobacion(
            solicitud, emp, area, EstatusSolicitud.Aprobada, hoy, empleados, solicitudes, incidencias);

        if (!validacion.EsValido)
        {
            return ResultadoOperacion.Fail("No se puede aprobar la solicitud al revalidar las reglas de negocio.", validacion.Errores);
        }

        solicitud.Estatus = EstatusSolicitud.Aprobada;
        solicitud.NotificadoTressAt = _clock.Now;
        solicitud.PuntajePrioridad = validacion.PuntajePrioridad;

        await _repository.UpdateSolicitudAsync(solicitud);

        await _repository.AddBitacoraAsync(new BitacoraAprobaciones
        {
            SolicitudId = solicitud.SolicitudId,
            ActorWindId = supervisorWindId,
            Accion = "Aprobada y Notificada a Tress",
            Comentario = string.IsNullOrWhiteSpace(comentario)
                ? "Aprobación definitiva por Supervisor y generación de notificación oficial a TressAdmin@conduent.com."
                : comentario.Trim(),
            FechaHora = _clock.Now
        });

        var correo = _emailService.GenerarCorreoAprobacionTress(solicitud, emp, area, supervisor, tl);

        return ResultadoOperacion.Ok(
            $"Solicitud {solicitud.SolicitudId} aprobada definitivamente y notificación a Tress preparada.",
            solicitud.SolicitudId,
            validacion.Advertencias,
            correo);
    }

    public async Task<CorreoNotificacionTress?> ObtenerVistaPreviaCorreoTressAsync(string solicitudId, string supervisorWindId)
    {
        await _repository.InitializeAsync();
        var solicitud = await _repository.GetSolicitudByIdAsync(solicitudId);
        if (solicitud is null)
        {
            return null;
        }

        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var emp = empleados.First(e => string.Equals(e.WindId, solicitud.WindId, StringComparison.OrdinalIgnoreCase));
        var area = areas.First(a => a.AreaId == emp.AreaId);
        var supervisor = empleados.First(e => string.Equals(e.WindId, supervisorWindId, StringComparison.OrdinalIgnoreCase));
        var tl = emp.TeamLeaderId is not null
            ? empleados.FirstOrDefault(e => string.Equals(e.WindId, emp.TeamLeaderId, StringComparison.OrdinalIgnoreCase))
            : null;

        return _emailService.GenerarCorreoAprobacionTress(solicitud, emp, area, supervisor, tl);
    }

    public async Task<ResultadoOperacion> RegistrarIncidenciaAsync(
        string targetWindId,
        TipoIncidencia tipo,
        DateOnly fecha,
        int pesoPenalizacion,
        string observaciones,
        string actorWindId)
    {
        await _repository.InitializeAsync();
        var emp = await _repository.GetEmpleadoByWindIdAsync(targetWindId);
        if (emp is null)
        {
            return ResultadoOperacion.Fail("Colaborador no encontrado.");
        }

        if (fecha > _clock.Today)
        {
            return ResultadoOperacion.Fail("La fecha de la incidencia no puede ser futura.");
        }

        if (string.IsNullOrWhiteSpace(observaciones))
        {
            return ResultadoOperacion.Fail("Captura una breve observación de la incidencia.");
        }

        var incidencia = new Incidencia
        {
            IncidenciaId = $"INC-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            WindId = emp.WindId,
            Tipo = tipo,
            PesoPenalizacion = Math.Clamp(pesoPenalizacion, 1, 50),
            FechaIncidencia = fecha,
            Observaciones = observaciones.Trim(),
            RegistradoPor = actorWindId
        };

        await _repository.AddIncidenciaAsync(incidencia);

        // Recalcular PuntajePrioridad en solicitudes PendienteTL/PreAprobada del empleado
        var todasIncidencias = await _repository.GetIncidenciasAsync();
        var solicitudes = (await _repository.GetSolicitudesAsync()).ToList();
        var eval = PriorityScoringService.EvaluarPrioridad(emp.WindId, todasIncidencias, _clock.Today);
        var huboCambios = false;

        foreach (var sol in solicitudes.Where(s =>
                     string.Equals(s.WindId, emp.WindId, StringComparison.OrdinalIgnoreCase)
                     && s.Estatus is EstatusSolicitud.PendienteTL or EstatusSolicitud.PreAprobada))
        {
            sol.PuntajePrioridad = eval.PuntajePrioridad;
            huboCambios = true;
        }

        if (huboCambios)
        {
            await _repository.UpdateSolicitudesAsync(solicitudes);
        }

        return ResultadoOperacion.Ok(
            $"Incidencia registrada para {emp.NombreCompleto}. Nuevo puntaje de prioridad (90 días): {eval.PuntajePrioridad}/100.");
    }

    public async Task<IReadOnlyList<Incidencia>> ObtenerIncidenciasRecientesEquipoAsync(string tlWindId)
    {
        await _repository.InitializeAsync();
        var equipo = await ObtenerEquipoTeamLeaderAsync(tlWindId);
        var windIds = equipo.Select(e => e.WindId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var corte = _clock.Today.AddDays(-PriorityScoringService.VentanaDiasIncidencias);
        var incidencias = await _repository.GetIncidenciasAsync();

        return incidencias
            .Where(i => windIds.Contains(i.WindId) && i.FechaIncidencia >= corte)
            .OrderByDescending(i => i.FechaIncidencia)
            .ToList();
    }

    public async Task<IReadOnlyList<BitacoraAprobaciones>> ObtenerBitacoraGlobalAsync()
    {
        await _repository.InitializeAsync();
        return (await _repository.GetBitacoraAsync())
            .OrderByDescending(b => b.FechaHora)
            .ToList();
    }

    public async Task<string> ExportarAprobadasCsvAsync()
    {
        await SincronizarExpiracionesAsync();
        var solicitudes = await _repository.GetSolicitudesAsync();
        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();

        return _csvService.GenerarCsvVacacionesAprobadas(solicitudes, empleados, areas);
    }

    public async Task RestablecerDatosDemoAsync()
    {
        await _repository.ResetDemoDataAsync();
    }

    private async Task<IReadOnlyList<SolicitudDetalleDto>> ConstruirDetallesSolicitudesAsync(IReadOnlyList<SolicitudVacaciones> subconjunto)
    {
        var hoy = _clock.Today;
        var empleados = await _repository.GetEmpleadosAsync();
        var areas = await _repository.GetAreasAsync();
        var todasSolicitudes = await _repository.GetSolicitudesAsync();
        var incidencias = await _repository.GetIncidenciasAsync();
        var bitacora = await _repository.GetBitacoraAsync();

        var empMap = empleados.ToDictionary(e => e.WindId, StringComparer.OrdinalIgnoreCase);
        var areaMap = areas.ToDictionary(a => a.AreaId);
        var bitacoraPorSolicitud = bitacora
            .GroupBy(b => b.SolicitudId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<BitacoraAprobaciones>)g.OrderBy(x => x.FechaHora).ToList(), StringComparer.OrdinalIgnoreCase);

        var resultado = new List<SolicitudDetalleDto>(subconjunto.Count);

        foreach (var sol in subconjunto)
        {
            var emp = empMap[sol.WindId];
            var area = areaMap[emp.AreaId];
            var prioridad = PriorityScoringService.EvaluarPrioridad(emp.WindId, incidencias, hoy);

            // Detectar conflictos o fechas cercanas (<= 3 días) con otras solicitudes activas en la misma área
            var conflictos = todasSolicitudes
                .Where(otra => !string.Equals(otra.SolicitudId, sol.SolicitudId, StringComparison.OrdinalIgnoreCase)
                               && otra.Estatus is EstatusSolicitud.PendienteTL or EstatusSolicitud.PreAprobada or EstatusSolicitud.Aprobada
                               && empMap.TryGetValue(otra.WindId, out var otroEmp)
                               && otroEmp.AreaId == emp.AreaId
                               && VacationRulesEngine.SonFechasCercanasOTraslapadas(sol.FechaInicio, sol.FechaFin, otra.FechaInicio, otra.FechaFin))
                .ToList();

            string? mensajeConflicto = null;
            if (conflictos.Count > 0 && sol.Estatus is EstatusSolicitud.PendienteTL or EstatusSolicitud.PreAprobada)
            {
                var traslapeExacto = conflictos.Any(c =>
                    VacationRulesEngine.TraslapanFechas(sol.FechaInicio, sol.FechaFin, c.FechaInicio, c.FechaFin));
                var nombres = string.Join(", ", conflictos.Select(c => $"{empMap[c.WindId].NombreCompleto} ({c.FechaInicio:dd/MM}-{c.FechaFin:dd/MM})"));
                mensajeConflicto = traslapeExacto
                    ? $"Traslape directo en {area.Nombre} con: {nombres}."
                    : $"Fechas cercanas (±3 días) en {area.Nombre} con: {nombres}.";
            }

            bitacoraPorSolicitud.TryGetValue(sol.SolicitudId, out var logs);

            resultado.Add(new SolicitudDetalleDto(
                Solicitud: sol,
                Empleado: emp,
                Area: area,
                Prioridad: prioridad,
                TieneConflictoCercano: mensajeConflicto is not null,
                MensajeConflicto: mensajeConflicto,
                Bitacora: logs ?? Array.Empty<BitacoraAprobaciones>()));
        }

        return resultado;
    }
}
