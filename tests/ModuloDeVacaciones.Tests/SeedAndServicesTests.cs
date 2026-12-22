using ModuloDeVacaciones.Web.Application.Services;
using ModuloDeVacaciones.Web.Domain.Enums;
using ModuloDeVacaciones.Web.Infrastructure.Auth;
using ModuloDeVacaciones.Web.Infrastructure.Notifications;
using ModuloDeVacaciones.Web.Infrastructure.Persistence;
using Xunit;

namespace ModuloDeVacaciones.Tests;

public class SeedAndServicesTests
{
    [Fact]
    public void SeedDataFactory_CumpleVolumenAreasRolesYReingresos()
    {
        var hoy = new DateOnly(2026, 12, 21);
        var seed = SeedDataFactory.Create(hoy, new DateTime(2026, 12, 21, 10, 0, 0));

        Assert.Equal(7, seed.Areas.Count);
        Assert.True(seed.Empleados.Count >= 25);
        Assert.Equal(1, seed.Empleados.Count(e => e.Rol == RolEmpleado.Supervisor));
        Assert.Equal(3, seed.Empleados.Count(e => e.Rol == RolEmpleado.TeamLeader));
        Assert.Contains(seed.Empleados, e => e.EsReingreso);
        Assert.Contains(seed.Empleados, e => e.Estatus == EstatusEmpleado.Baja && e.FechaBaja.HasValue);

        Assert.Contains(seed.Solicitudes, s => s.Estatus == EstatusSolicitud.PendienteTL);
        Assert.Contains(seed.Solicitudes, s => s.Estatus == EstatusSolicitud.PreAprobada);
        Assert.Contains(seed.Solicitudes, s => s.Estatus == EstatusSolicitud.Aprobada);
        Assert.NotEmpty(seed.Incidencias);
        Assert.NotEmpty(seed.Bitacora);
    }

    [Fact]
    public void SimulatedTressEmailService_GeneraCorreoOficialYEmlValido()
    {
        var hoy = new DateOnly(2026, 12, 21);
        var seed = SeedDataFactory.Create(hoy, new DateTime(2026, 12, 21, 10, 0, 0));
        var svc = new SimulatedTressEmailService();

        var sol = seed.Solicitudes.First(s => s.Estatus == EstatusSolicitud.Aprobada);
        var emp = seed.Empleados.First(e => e.WindId == sol.WindId);
        var area = seed.Areas.First(a => a.AreaId == emp.AreaId);
        var sup = seed.Empleados.First(e => e.Rol == RolEmpleado.Supervisor);
        var tl = seed.Empleados.FirstOrDefault(e => e.WindId == emp.TeamLeaderId);

        var correo = svc.GenerarCorreoAprobacionTress(sol, emp, area, sup, tl);

        Assert.Equal("TressAdmin@conduent.com", correo.Para);
        Assert.Contains(emp.WindId, correo.Asunto);
        Assert.Contains(area.Nombre, correo.CuerpoTexto);
        Assert.EndsWith(".eml", correo.NombreArchivoEml);
        Assert.Contains("MIME-Version: 1.0", correo.ContenidoEml);
    }

    [Fact]
    public void CsvExportService_ExportaSoloAprobadasConEncabezados()
    {
        var hoy = new DateOnly(2026, 12, 21);
        var seed = SeedDataFactory.Create(hoy, new DateTime(2026, 12, 21, 10, 0, 0));
        var csvSvc = new CsvExportService();

        var csv = csvSvc.GenerarCsvVacacionesAprobadas(seed.Solicitudes, seed.Empleados, seed.Areas);
        var lineas = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var aprobadasCount = seed.Solicitudes.Count(s => s.Estatus == EstatusSolicitud.Aprobada);

        Assert.StartsWith("Folio,WindId,Empleado,Correo,Area,", lineas[0]);
        Assert.Equal(aprobadasCount + 1, lineas.Length);
    }

    [Fact]
    public void PasswordHasher_ValidaHashCorrectoYRechazaIncorrecto()
    {
        var hash = PasswordHasher.Hash("SupVac2026!");
        Assert.True(PasswordHasher.Verify("SupVac2026!", hash));
        Assert.False(PasswordHasher.Verify("WrongPass!", hash));
    }
}
