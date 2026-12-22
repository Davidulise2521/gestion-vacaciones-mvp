using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;
using ModuloDeVacaciones.Web.Domain.Services;
using Xunit;

namespace ModuloDeVacaciones.Tests;

public class VacationRulesEngineTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 21);

    private static Area CrearArea(int id = 1, string nombre = "Dictamen RV", int max = 1) => new()
    {
        AreaId = id,
        Nombre = nombre,
        MaxAusentesSimultaneos = max
    };

    private static Empleado CrearEmpleado(string windId = "W10010", int areaId = 1, int aniosAntiguedad = 3) => new()
    {
        WindId = windId,
        NombreCompleto = "Empleado Prueba",
        Correo = $"{windId.ToLowerInvariant()}@empresa.mx",
        AreaId = areaId,
        Rol = RolEmpleado.Empleado,
        FechaIngresoEfectiva = Hoy.AddYears(-aniosAntiguedad).AddDays(-10),
        Estatus = EstatusEmpleado.Activo
    };

    [Fact]
    public void ValidarNuevaSolicitud_BloqueValido5Dias_EsValido()
    {
        var area = CrearArea();
        var empleado = CrearEmpleado();
        var inicio = Hoy.AddDays(15);
        var fin = inicio.AddDays(4); // 5 días naturales

        var res = VacationRulesEngine.ValidarNuevaSolicitud(
            empleado, area, inicio, fin, Hoy,
            new[] { empleado }, Array.Empty<SolicitudVacaciones>(), Array.Empty<Incidencia>());

        Assert.True(res.EsValido);
        Assert.Equal(5, res.DiasCalculados);
        Assert.Equal(Hoy.AddMonths(2), res.FechaLimiteUso);
        Assert.Equal(100, res.PuntajePrioridad);
    }

    [Fact]
    public void ValidarNuevaSolicitud_MenosDe15DiasAnticipacion_Rechaza()
    {
        var area = CrearArea();
        var empleado = CrearEmpleado();
        var inicio = Hoy.AddDays(14);
        var fin = inicio.AddDays(4);

        var res = VacationRulesEngine.ValidarNuevaSolicitud(
            empleado, area, inicio, fin, Hoy,
            new[] { empleado }, Array.Empty<SolicitudVacaciones>(), Array.Empty<Incidencia>());

        Assert.False(res.EsValido);
        Assert.Contains(res.Errores, e => e.Contains("15 días naturales de anticipación"));
    }

    [Fact]
    public void ValidarNuevaSolicitud_ExcedeVigenciaDe2Meses_Rechaza()
    {
        var area = CrearArea();
        var empleado = CrearEmpleado();
        var inicio = Hoy.AddMonths(2).AddDays(-2);
        var fin = Hoy.AddMonths(2).AddDays(2); // termina después de 2 meses

        var res = VacationRulesEngine.ValidarNuevaSolicitud(
            empleado, area, inicio, fin, Hoy,
            new[] { empleado }, Array.Empty<SolicitudVacaciones>(), Array.Empty<Incidencia>());

        Assert.False(res.EsValido);
        Assert.Contains(res.Errores, e => e.Contains("vigencia máxima de 2 meses"));
    }

    [Fact]
    public void ValidarNuevaSolicitud_MasDe7DiasContinuos_Rechaza()
    {
        var area = CrearArea();
        var empleado = CrearEmpleado();
        var inicio = Hoy.AddDays(20);
        var fin = inicio.AddDays(7); // 8 días continuos

        var res = VacationRulesEngine.ValidarNuevaSolicitud(
            empleado, area, inicio, fin, Hoy,
            new[] { empleado }, Array.Empty<SolicitudVacaciones>(), Array.Empty<Incidencia>());

        Assert.False(res.EsValido);
        Assert.Contains(res.Errores, e => e.Contains("7 días naturales máximo"));
    }

    [Fact]
    public void ValidarNuevaSolicitud_TraslapeEnMismaAreaPreAprobada_Rechaza()
    {
        var area = CrearArea(1, "TC GMM", 1);
        var emp1 = CrearEmpleado("W10010", 1);
        var emp2 = CrearEmpleado("W10011", 1);

        var inicio = Hoy.AddDays(20);
        var fin = inicio.AddDays(4);

        var solicitudExistente = new SolicitudVacaciones
        {
            SolicitudId = "SOL-001",
            WindId = emp1.WindId,
            FechaSolicitud = Hoy.AddDays(-2),
            FechaInicio = inicio.AddDays(2),
            FechaFin = fin.AddDays(2),
            DiasSolicitados = 5,
            FechaLimiteUso = Hoy.AddDays(-2).AddMonths(2),
            Estatus = EstatusSolicitud.PreAprobada
        };

        var res = VacationRulesEngine.ValidarNuevaSolicitud(
            emp2, area, inicio, fin, Hoy,
            new[] { emp1, emp2 }, new[] { solicitudExistente }, Array.Empty<Incidencia>());

        Assert.False(res.EsValido);
        Assert.Contains(res.Errores, e => e.Contains("Cupo de área lleno"));
    }

    [Fact]
    public void ValidarNuevaSolicitud_TraslapeEnOtraArea_Permite()
    {
        var area1 = CrearArea(1, "TC GMM", 1);
        var empArea1 = CrearEmpleado("W10010", 1);
        var empArea2 = CrearEmpleado("W10011", 2);

        var inicio = Hoy.AddDays(20);
        var fin = inicio.AddDays(4);

        var solicitudOtraArea = new SolicitudVacaciones
        {
            SolicitudId = "SOL-001",
            WindId = empArea2.WindId,
            FechaSolicitud = Hoy.AddDays(-2),
            FechaInicio = inicio,
            FechaFin = fin,
            DiasSolicitados = 5,
            FechaLimiteUso = Hoy.AddDays(-2).AddMonths(2),
            Estatus = EstatusSolicitud.Aprobada
        };

        var res = VacationRulesEngine.ValidarNuevaSolicitud(
            empArea1, area1, inicio, fin, Hoy,
            new[] { empArea1, empArea2 }, new[] { solicitudOtraArea }, Array.Empty<Incidencia>());

        Assert.True(res.EsValido);
    }

    [Fact]
    public void ValidarNuevaSolicitud_IncidenciasRecientesNoBloquean_SoloPriorizanYAdvierten()
    {
        var area = CrearArea();
        var empleado = CrearEmpleado("W10015", 1, aniosAntiguedad: 4);
        var inicio = Hoy.AddDays(18);
        var fin = inicio.AddDays(4);

        var incidencias = new[]
        {
            new Incidencia { WindId = empleado.WindId, Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = Hoy.AddDays(-10) },
            new Incidencia { WindId = empleado.WindId, Tipo = TipoIncidencia.IncumplimientoProduccion, PesoPenalizacion = 10, FechaIncidencia = Hoy.AddDays(-30) },
            new Incidencia { WindId = empleado.WindId, Tipo = TipoIncidencia.Disciplinaria, PesoPenalizacion = 25, FechaIncidencia = Hoy.AddDays(-50) },
            // Esta tiene > 90 días y NO debe contar
            new Incidencia { WindId = empleado.WindId, Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = Hoy.AddDays(-120) }
        };

        var res = VacationRulesEngine.ValidarNuevaSolicitud(
            empleado, area, inicio, fin, Hoy,
            new[] { empleado }, Array.Empty<SolicitudVacaciones>(), incidencias);

        Assert.True(res.EsValido);
        Assert.Equal(50, res.PuntajePrioridad); // 100 - (15 + 10 + 25)
        Assert.NotEmpty(res.Advertencias);

        var eval = PriorityScoringService.EvaluarPrioridad(empleado.WindId, incidencias, Hoy);
        Assert.Equal(3, eval.TotalIncidencias90Dias);
        Assert.Equal(NivelSemaforoIncidencias.Rojo, eval.Semaforo);
    }

    [Fact]
    public void ValidarTransicionAprobacion_ConflictoAlAprobarSegundaSolicitud_Bloquea()
    {
        var area = CrearArea(1, "PaP", 1);
        var emp1 = CrearEmpleado("W10020", 1);
        var emp2 = CrearEmpleado("W10021", 1);

        var inicio = Hoy.AddDays(22);
        var fin = inicio.AddDays(4);

        var sol1PreAprobada = new SolicitudVacaciones
        {
            SolicitudId = "SOL-101",
            WindId = emp1.WindId,
            FechaSolicitud = Hoy.AddDays(-1),
            FechaInicio = inicio,
            FechaFin = fin,
            DiasSolicitados = 5,
            FechaLimiteUso = Hoy.AddDays(-1).AddMonths(2),
            Estatus = EstatusSolicitud.PreAprobada
        };

        var sol2Pendiente = new SolicitudVacaciones
        {
            SolicitudId = "SOL-102",
            WindId = emp2.WindId,
            FechaSolicitud = Hoy.AddDays(-1),
            FechaInicio = inicio.AddDays(1),
            FechaFin = fin.AddDays(1),
            DiasSolicitados = 5,
            FechaLimiteUso = Hoy.AddDays(-1).AddMonths(2),
            Estatus = EstatusSolicitud.PendienteTL
        };

        var res = VacationRulesEngine.ValidarTransicionAprobacion(
            sol2Pendiente, emp2, area, EstatusSolicitud.PreAprobada, Hoy,
            new[] { emp1, emp2 }, new[] { sol1PreAprobada, sol2Pendiente }, Array.Empty<Incidencia>());

        Assert.False(res.EsValido);
        Assert.Contains(res.Errores, e => e.Contains("Conflicto de capacidad operativa"));
    }
}
