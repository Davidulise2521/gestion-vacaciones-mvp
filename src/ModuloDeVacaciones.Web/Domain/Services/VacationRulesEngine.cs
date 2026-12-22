using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;

namespace ModuloDeVacaciones.Web.Domain.Services;

public sealed class RuleValidationResult
{
    public List<string> Errores { get; } = new();
    public List<string> Advertencias { get; } = new();
    public bool EsValido => Errores.Count == 0;
    public int DiasCalculados { get; set; }
    public DateOnly FechaLimiteUso { get; set; }
    public int PuntajePrioridad { get; set; } = PriorityScoringService.PuntajeBase;
}

/// <summary>
/// Motor central de reglas de negocio para solicitud y aprobación de vacaciones.
/// </summary>
public static class VacationRulesEngine
{
    public const int DiasAnticipacionMinima = 15;
    public const int MesesVigenciaSolicitud = 2;
    public const int MinimoDiasContinuos = 1;
    public const int MaximoDiasContinuos = 7;
    public const int DiasCercaniaConflicto = 3;

    public static int CalcularDiasSolicitados(DateOnly fechaInicio, DateOnly fechaFin)
    {
        if (fechaFin < fechaInicio)
        {
            return 0;
        }

        return (fechaFin.DayNumber - fechaInicio.DayNumber) + 1;
    }

    public static DateOnly CalcularFechaLimiteUso(DateOnly fechaSolicitud)
        => fechaSolicitud.AddMonths(MesesVigenciaSolicitud);

    public static bool TraslapanFechas(DateOnly inicioA, DateOnly finA, DateOnly inicioB, DateOnly finB)
        => inicioA <= finB && inicioB <= finA;

    public static bool SonFechasCercanasOTraslapadas(
        DateOnly inicioA,
        DateOnly finA,
        DateOnly inicioB,
        DateOnly finB,
        int margenDias = DiasCercaniaConflicto)
    {
        var inicioExpandido = inicioA.AddDays(-margenDias);
        var finExpandido = finA.AddDays(margenDias);
        return TraslapanFechas(inicioExpandido, finExpandido, inicioB, finB);
    }

    public static bool EstaExpirada(SolicitudVacaciones solicitud, DateOnly fechaActual)
    {
        if (solicitud.Estatus is not (EstatusSolicitud.PendienteTL or EstatusSolicitud.PreAprobada))
        {
            return false;
        }

        return fechaActual > solicitud.FechaLimiteUso || fechaActual > solicitud.FechaInicio;
    }

    /// <summary>
    /// Cuenta los días aprobados del ciclo laboral actual del empleado.
    /// </summary>
    public static int CalcularDiasAprobadosCicloActual(
        Empleado empleado,
        IEnumerable<SolicitudVacaciones> solicitudes,
        DateOnly fechaReferencia)
    {
        var inicioCiclo = LftVacationCalculator.CalcularInicioCicloActual(empleado.FechaIngresoEfectiva, fechaReferencia);
        return solicitudes
            .Where(s => string.Equals(s.WindId, empleado.WindId, StringComparison.OrdinalIgnoreCase)
                        && s.Estatus == EstatusSolicitud.Aprobada
                        && s.FechaInicio >= inicioCiclo)
            .Sum(s => s.DiasSolicitados);
    }

    /// <summary>
    /// Cuenta los días actualmente en trámite (PendienteTL o PreAprobada) del empleado.
    /// </summary>
    public static int CalcularDiasEnTramite(
        string windId,
        IEnumerable<SolicitudVacaciones> solicitudes,
        string? excluirSolicitudId = null)
    {
        return solicitudes
            .Where(s => string.Equals(s.WindId, windId, StringComparison.OrdinalIgnoreCase)
                        && (s.Estatus == EstatusSolicitud.PendienteTL || s.Estatus == EstatusSolicitud.PreAprobada)
                        && !string.Equals(s.SolicitudId, excluirSolicitudId, StringComparison.OrdinalIgnoreCase))
            .Sum(s => s.DiasSolicitados);
    }

    /// <summary>
    /// Verifica si el cupo operativo del área está ocupado en al menos un día del rango solicitado,
    /// considerando solicitudes en estatus PreAprobada o Aprobada.
    /// </summary>
    public static bool HayTraslapeDeCapacidadEnArea(
        Area area,
        DateOnly fechaInicio,
        DateOnly fechaFin,
        IEnumerable<Empleado> empleados,
        IEnumerable<SolicitudVacaciones> solicitudes,
        string? excluirSolicitudId = null)
    {
        var empleadosDelArea = empleados
            .Where(e => e.AreaId == area.AreaId)
            .Select(e => e.WindId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var solicitudesOcupandoCupo = solicitudes
            .Where(s => empleadosDelArea.Contains(s.WindId)
                        && (s.Estatus == EstatusSolicitud.PreAprobada || s.Estatus == EstatusSolicitud.Aprobada)
                        && !string.Equals(s.SolicitudId, excluirSolicitudId, StringComparison.OrdinalIgnoreCase)
                        && TraslapanFechas(s.FechaInicio, s.FechaFin, fechaInicio, fechaFin))
            .ToList();

        if (solicitudesOcupandoCupo.Count == 0)
        {
            return false;
        }

        var maxPermitidos = Math.Max(1, area.MaxAusentesSimultaneos);
        for (var dia = fechaInicio; dia <= fechaFin; dia = dia.AddDays(1))
        {
            var concurrentes = solicitudesOcupandoCupo.Count(s => dia >= s.FechaInicio && dia <= s.FechaFin);
            if (concurrentes >= maxPermitidos)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Valida de forma estricta la creación de una nueva solicitud de vacaciones.
    /// </summary>
    public static RuleValidationResult ValidarNuevaSolicitud(
        Empleado empleado,
        Area area,
        DateOnly fechaInicio,
        DateOnly fechaFin,
        DateOnly fechaActual,
        IEnumerable<Empleado> todosLosEmpleados,
        IEnumerable<SolicitudVacaciones> todasLasSolicitudes,
        IEnumerable<Incidencia> todasLasIncidencias)
    {
        var resultado = new RuleValidationResult
        {
            FechaLimiteUso = CalcularFechaLimiteUso(fechaActual)
        };

        var listaSolicitudes = todasLasSolicitudes.ToList();
        var listaEmpleados = todosLosEmpleados.ToList();

        // 1. Estatus del empleado
        if (empleado.Estatus != EstatusEmpleado.Activo)
        {
            resultado.Errores.Add("El empleado no se encuentra en estatus Activo.");
        }

        // 2. Orden de fechas y bloque continuo (máx. 1 semana = 7 días naturales)
        if (fechaFin < fechaInicio)
        {
            resultado.Errores.Add("La fecha de fin debe ser igual o posterior a la fecha de inicio.");
            return resultado;
        }

        var diasSolicitados = CalcularDiasSolicitados(fechaInicio, fechaFin);
        resultado.DiasCalculados = diasSolicitados;

        if (diasSolicitados < MinimoDiasContinuos || diasSolicitados > MaximoDiasContinuos)
        {
            resultado.Errores.Add($"Solo se permite solicitar un bloque continuo de hasta 1 semana ({MaximoDiasContinuos} días naturales máximo por solicitud). Seleccionaste {diasSolicitados} días.");
        }

        // 3. Anticipación mínima de 15 días naturales
        var fechaMinimaInicio = fechaActual.AddDays(DiasAnticipacionMinima);
        if (fechaInicio < fechaMinimaInicio)
        {
            resultado.Errores.Add($"La fecha de inicio debe tener al menos {DiasAnticipacionMinima} días naturales de anticipación (disponible a partir del {fechaMinimaInicio:dd/MM/yyyy}).");
        }

        // 4. Vigencia máxima de 2 meses desde la fecha de solicitud
        if (fechaInicio > resultado.FechaLimiteUso || fechaFin > resultado.FechaLimiteUso)
        {
            resultado.Errores.Add($"Las fechas solicitadas exceden la vigencia máxima de {MesesVigenciaSolicitud} meses (límite: {resultado.FechaLimiteUso:dd/MM/yyyy}).");
        }

        // 5. Cálculo de saldo LFT ("Vacaciones Dignas")
        var diasPorLey = LftVacationCalculator.CalcularDiasPorLey(empleado.FechaIngresoEfectiva, fechaActual);
        var diasAprobados = CalcularDiasAprobadosCicloActual(empleado, listaSolicitudes, fechaActual);
        var diasDisponibles = LftVacationCalculator.CalcularDiasDisponibles(diasPorLey, diasAprobados);
        var diasEnTramite = CalcularDiasEnTramite(empleado.WindId, listaSolicitudes);
        var saldoEfectivoParaSolicitar = Math.Max(0, diasDisponibles - diasEnTramite);

        if (diasPorLey == 0)
        {
            var primerAniversario = LftVacationCalculator.CalcularProximoAniversario(empleado.FechaIngresoEfectiva, fechaActual);
            resultado.Errores.Add($"Aún no cumples 1 año de antigüedad efectiva conforme a la LFT (primer aniversario: {primerAniversario:dd/MM/yyyy}).");
        }
        else if (diasSolicitados > saldoEfectivoParaSolicitar)
        {
            resultado.Errores.Add($"Saldo insuficiente de vacaciones LFT. Disponibles: {diasDisponibles} día(s), en trámite: {diasEnTramite} día(s), solicitados: {diasSolicitados} día(s).");
        }

        // 6. Traslape consigo mismo en solicitudes activas
        var traslapePropio = listaSolicitudes.Any(s =>
            string.Equals(s.WindId, empleado.WindId, StringComparison.OrdinalIgnoreCase)
            && (s.Estatus == EstatusSolicitud.PendienteTL || s.Estatus == EstatusSolicitud.PreAprobada || s.Estatus == EstatusSolicitud.Aprobada)
            && TraslapanFechas(s.FechaInicio, s.FechaFin, fechaInicio, fechaFin));

        if (traslapePropio)
        {
            resultado.Errores.Add("Ya tienes una solicitud activa o aprobada que se traslapa con las fechas seleccionadas.");
        }

        // 7. Capacidad operativa del área (PreAprobada o Aprobada)
        if (HayTraslapeDeCapacidadEnArea(area, fechaInicio, fechaFin, listaEmpleados, listaSolicitudes))
        {
            resultado.Errores.Add($"Cupo de área lleno en {area.Nombre} para las fechas seleccionadas (máximo {area.MaxAusentesSimultaneos} ausente(s) simultáneo(s)).");
        }

        // 8. Priorización por incidencias (NUNCA bloquea, solo calcula puntaje y genera advertencia informativa)
        var prioridad = PriorityScoringService.EvaluarPrioridad(empleado.WindId, todasLasIncidencias, fechaActual);
        resultado.PuntajePrioridad = prioridad.PuntajePrioridad;
        if (!string.IsNullOrWhiteSpace(prioridad.AdvertenciaOperativa))
        {
            resultado.Advertencias.Add(prioridad.AdvertenciaOperativa);
        }

        return resultado;
    }

    /// <summary>
    /// Revalida todas las reglas de negocio al Pre-aprobar (TL) o Aprobar definitivamente (Supervisor).
    /// </summary>
    public static RuleValidationResult ValidarTransicionAprobacion(
        SolicitudVacaciones solicitud,
        Empleado empleado,
        Area area,
        EstatusSolicitud estatusDestino,
        DateOnly fechaActual,
        IEnumerable<Empleado> todosLosEmpleados,
        IEnumerable<SolicitudVacaciones> todasLasSolicitudes,
        IEnumerable<Incidencia> todasLasIncidencias)
    {
        var resultado = new RuleValidationResult
        {
            DiasCalculados = solicitud.DiasSolicitados,
            FechaLimiteUso = solicitud.FechaLimiteUso
        };

        var listaSolicitudes = todasLasSolicitudes.ToList();
        var listaEmpleados = todosLosEmpleados.ToList();

        if (empleado.Estatus != EstatusEmpleado.Activo)
        {
            resultado.Errores.Add("No se puede aprobar la solicitud porque el empleado ya no está Activo.");
        }

        if (estatusDestino == EstatusSolicitud.PreAprobada && solicitud.Estatus != EstatusSolicitud.PendienteTL)
        {
            resultado.Errores.Add("Solo se pueden pre-aprobar solicitudes en estatus Pendiente TL.");
        }
        else if (estatusDestino == EstatusSolicitud.Aprobada && solicitud.Estatus != EstatusSolicitud.PreAprobada)
        {
            resultado.Errores.Add("Solo se pueden aprobar definitivamente solicitudes en estatus Pre-Aprobada.");
        }

        if (EstaExpirada(solicitud, fechaActual))
        {
            resultado.Errores.Add($"La solicitud ha expirado (fecha límite de uso: {solicitud.FechaLimiteUso:dd/MM/yyyy}, inicio solicitado: {solicitud.FechaInicio:dd/MM/yyyy}).");
        }

        if (solicitud.DiasSolicitados < MinimoDiasContinuos || solicitud.DiasSolicitados > MaximoDiasContinuos)
        {
            resultado.Errores.Add($"La solicitud incumple el tope máximo de {MaximoDiasContinuos} días continuos.");
        }

        var diasPorLey = LftVacationCalculator.CalcularDiasPorLey(empleado.FechaIngresoEfectiva, fechaActual);
        var diasAprobados = CalcularDiasAprobadosCicloActual(empleado, listaSolicitudes, fechaActual);
        var diasDisponibles = LftVacationCalculator.CalcularDiasDisponibles(diasPorLey, diasAprobados);

        if (solicitud.DiasSolicitados > diasDisponibles)
        {
            resultado.Errores.Add($"El empleado no cuenta con días suficientes disponibles ({diasDisponibles} disponibles vs. {solicitud.DiasSolicitados} solicitados).");
        }

        if (HayTraslapeDeCapacidadEnArea(area, solicitud.FechaInicio, solicitud.FechaFin, listaEmpleados, listaSolicitudes, solicitud.SolicitudId))
        {
            resultado.Errores.Add($"Conflicto de capacidad operativa: el área {area.Nombre} ya alcanzó su cupo máximo ({area.MaxAusentesSimultaneos}) en una o más fechas de esta solicitud.");
        }

        var prioridad = PriorityScoringService.EvaluarPrioridad(empleado.WindId, todasLasIncidencias, fechaActual);
        resultado.PuntajePrioridad = prioridad.PuntajePrioridad;
        if (!string.IsNullOrWhiteSpace(prioridad.AdvertenciaOperativa))
        {
            resultado.Advertencias.Add(prioridad.AdvertenciaOperativa);
        }

        return resultado;
    }
}
