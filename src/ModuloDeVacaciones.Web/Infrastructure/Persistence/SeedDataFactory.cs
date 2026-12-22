using ModuloDeVacaciones.Web.Domain.Entities;
using ModuloDeVacaciones.Web.Domain.Enums;
using ModuloDeVacaciones.Web.Domain.Services;
using ModuloDeVacaciones.Web.Infrastructure.Auth;

namespace ModuloDeVacaciones.Web.Infrastructure.Persistence;

public sealed class VacationStoreState
{
    public int SchemaVersion { get; set; } = 1;
    public List<Area> Areas { get; set; } = new();
    public List<Empleado> Empleados { get; set; } = new();
    public List<Incidencia> Incidencias { get; set; } = new();
    public List<SolicitudVacaciones> Solicitudes { get; set; } = new();
    public List<BitacoraAprobaciones> Bitacora { get; set; } = new();
    public Dictionary<string, string> CredencialesHash { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class SeedDataFactory
{
    public static VacationStoreState Create(DateOnly hoy, DateTime ahora)
    {
        var areas = new List<Area>
        {
            new() { AreaId = 1, Nombre = "Dictamen RV", MaxAusentesSimultaneos = 1 },
            new() { AreaId = 2, Nombre = "TC GMM", MaxAusentesSimultaneos = 1 },
            new() { AreaId = 3, Nombre = "PaP", MaxAusentesSimultaneos = 1 },
            new() { AreaId = 4, Nombre = "Mailroom", MaxAusentesSimultaneos = 1 },
            new() { AreaId = 5, Nombre = "RV Retiro", MaxAusentesSimultaneos = 1 },
            new() { AreaId = 6, Nombre = "Prod Ctrl", MaxAusentesSimultaneos = 1 },
            new() { AreaId = 7, Nombre = "Ops. Support", MaxAusentesSimultaneos = 1 }
        };

        var empleados = new List<Empleado>
        {
            // 1 Supervisor General
            new()
            {
                WindId = "W10001",
                NombreCompleto = "Roberto Carlos Mendoza Vega",
                Correo = "roberto.mendoza@conduent-demo.mx",
                AreaId = 7,
                Rol = RolEmpleado.Supervisor,
                TeamLeaderId = null,
                FechaIngresoEfectiva = hoy.AddYears(-8).AddMonths(-2),
                Estatus = EstatusEmpleado.Activo,
                AreasACargo = new List<int> { 1, 2, 3, 4, 5, 6, 7 }
            },

            // 3 Team Leaders
            new()
            {
                WindId = "W10002",
                NombreCompleto = "Mariana Guadalupe Torres Aguilar",
                Correo = "mariana.torres@conduent-demo.mx",
                AreaId = 1,
                Rol = RolEmpleado.TeamLeader,
                TeamLeaderId = "W10001",
                FechaIngresoEfectiva = hoy.AddYears(-6).AddMonths(-3),
                Estatus = EstatusEmpleado.Activo,
                AreasACargo = new List<int> { 1, 2 }
            },
            new()
            {
                WindId = "W10003",
                NombreCompleto = "Alejandro Ramírez Castillo",
                Correo = "alejandro.ramirez@conduent-demo.mx",
                AreaId = 3,
                Rol = RolEmpleado.TeamLeader,
                TeamLeaderId = "W10001",
                FechaIngresoEfectiva = hoy.AddYears(-5).AddMonths(-1),
                Estatus = EstatusEmpleado.Activo,
                AreasACargo = new List<int> { 3, 4, 5 }
            },
            new()
            {
                WindId = "W10004",
                NombreCompleto = "Sofía Elena Navarro Morales",
                Correo = "sofia.navarro@conduent-demo.mx",
                AreaId = 6,
                Rol = RolEmpleado.TeamLeader,
                TeamLeaderId = "W10001",
                FechaIngresoEfectiva = hoy.AddYears(-4).AddMonths(-5),
                Estatus = EstatusEmpleado.Activo,
                AreasACargo = new List<int> { 6, 7 }
            },

            // Área 1: Dictamen RV (TL W10002)
            new() { WindId = "W10005", NombreCompleto = "Carlos Eduardo Hernández López", Correo = "carlos.hernandez@conduent-demo.mx", AreaId = 1, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10002", FechaIngresoEfectiva = hoy.AddYears(-3).AddMonths(-4), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10006", NombreCompleto = "Valeria Patricia Cruz Domínguez", Correo = "valeria.cruz@conduent-demo.mx", AreaId = 1, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10002", FechaIngresoEfectiva = hoy.AddYears(-5).AddMonths(-2), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10007", NombreCompleto = "Diego Armando Flores Ortega", Correo = "diego.flores@conduent-demo.mx", AreaId = 1, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10002", FechaIngresoEfectiva = hoy.AddYears(-2).AddMonths(-6), Estatus = EstatusEmpleado.Activo },
            new()
            {
                WindId = "W10008",
                NombreCompleto = "Fernanda Isabel Soto Ríos",
                Correo = "fernanda.soto@conduent-demo.mx",
                AreaId = 1,
                Rol = RolEmpleado.Empleado,
                TeamLeaderId = "W10002",
                FechaIngresoEfectiva = hoy.AddYears(-1).AddMonths(-3),
                EsReingreso = true,
                FechaIngresoOriginal = hoy.AddYears(-6).AddMonths(-1),
                Estatus = EstatusEmpleado.Activo
            },

            // Área 2: TC GMM (TL W10002)
            new() { WindId = "W10009", NombreCompleto = "Luis Ángel Morales Herrera", Correo = "luis.morales@conduent-demo.mx", AreaId = 2, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10002", FechaIngresoEfectiva = hoy.AddYears(-4).AddMonths(-2), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10010", NombreCompleto = "Andrea Paola Vargas Medina", Correo = "andrea.vargas@conduent-demo.mx", AreaId = 2, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10002", FechaIngresoEfectiva = hoy.AddYears(-6).AddMonths(-4), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10011", NombreCompleto = "Jorge Alberto Salazar Peña", Correo = "jorge.salazar@conduent-demo.mx", AreaId = 2, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10002", FechaIngresoEfectiva = hoy.AddYears(-1).AddMonths(-4), Estatus = EstatusEmpleado.Activo },

            // Área 3: PaP (TL W10003)
            new() { WindId = "W10012", NombreCompleto = "Gabriela Monserrat Reyes Castro", Correo = "gabriela.reyes@conduent-demo.mx", AreaId = 3, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-7).AddMonths(-1), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10013", NombreCompleto = "Héctor Manuel Guerrero Silva", Correo = "hector.guerrero@conduent-demo.mx", AreaId = 3, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-3).AddMonths(-5), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10014", NombreCompleto = "Daniela Alejandra Jiménez Ponce", Correo = "daniela.jimenez@conduent-demo.mx", AreaId = 3, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-2).AddMonths(-2), Estatus = EstatusEmpleado.Activo },

            // Área 4: Mailroom (TL W10003)
            new() { WindId = "W10015", NombreCompleto = "Ricardo Iván Delgado Lozano", Correo = "ricardo.delgado@conduent-demo.mx", AreaId = 4, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-4).AddMonths(-7), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10016", NombreCompleto = "Paola Estefanía Méndez Chávez", Correo = "paola.mendez@conduent-demo.mx", AreaId = 4, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-1).AddMonths(-8), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10017", NombreCompleto = "Óscar Oswaldo Bautista Luna", Correo = "oscar.bautista@conduent-demo.mx", AreaId = 4, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-5).AddMonths(-4), Estatus = EstatusEmpleado.Activo },

            // Área 5: RV Retiro (TL W10003)
            new() { WindId = "W10018", NombreCompleto = "Ximena Carolina Paredes Rojas", Correo = "ximena.paredes@conduent-demo.mx", AreaId = 5, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-8).AddMonths(-1), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10019", NombreCompleto = "Miguel Ángel Vázquez Fuentes", Correo = "miguel.vazquez@conduent-demo.mx", AreaId = 5, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-2).AddMonths(-3), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10020", NombreCompleto = "Claudia Verónica Estrada Núñez", Correo = "claudia.estrada@conduent-demo.mx", AreaId = 5, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10003", FechaIngresoEfectiva = hoy.AddYears(-3).AddMonths(-2), Estatus = EstatusEmpleado.Activo },

            // Área 6: Prod Ctrl (TL W10004)
            new() { WindId = "W10021", NombreCompleto = "Eduardo Javier Campos Aguilar", Correo = "eduardo.campos@conduent-demo.mx", AreaId = 6, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10004", FechaIngresoEfectiva = hoy.AddYears(-6).AddMonths(-2), Estatus = EstatusEmpleado.Activo },
            new()
            {
                WindId = "W10022",
                NombreCompleto = "Mariana Lucía Ibarra Márquez",
                Correo = "mariana.ibarra@conduent-demo.mx",
                AreaId = 6,
                Rol = RolEmpleado.Empleado,
                TeamLeaderId = "W10004",
                FechaIngresoEfectiva = hoy.AddYears(-1).AddMonths(-5),
                EsReingreso = true,
                FechaIngresoOriginal = hoy.AddYears(-4).AddMonths(-3),
                Estatus = EstatusEmpleado.Activo
            },
            new() { WindId = "W10023", NombreCompleto = "Fernando Josué Medina Solís", Correo = "fernando.medina@conduent-demo.mx", AreaId = 6, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10004", FechaIngresoEfectiva = hoy.AddYears(-4).AddMonths(-1), Estatus = EstatusEmpleado.Activo },

            // Área 7: Ops. Support (TL W10004)
            new() { WindId = "W10024", NombreCompleto = "Ana Karen Carrillo Acosta", Correo = "ana.carrillo@conduent-demo.mx", AreaId = 7, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10004", FechaIngresoEfectiva = hoy.AddYears(-5).AddMonths(-6), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10025", NombreCompleto = "Raúl Sebastián Ochoa Romero", Correo = "raul.ochoa@conduent-demo.mx", AreaId = 7, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10004", FechaIngresoEfectiva = hoy.AddYears(-2).AddMonths(-4), Estatus = EstatusEmpleado.Activo },
            new() { WindId = "W10026", NombreCompleto = "Brenda Lizeth Domínguez Pineda", Correo = "brenda.dominguez@conduent-demo.mx", AreaId = 7, Rol = RolEmpleado.Empleado, TeamLeaderId = "W10004", FechaIngresoEfectiva = hoy.AddYears(-3).AddMonths(-6), Estatus = EstatusEmpleado.Activo },

            // Registro histórico en Baja (ejemplo de separación Estatus / FechaBaja)
            new()
            {
                WindId = "W10027",
                NombreCompleto = "Iván Arturo Cabrera Sandoval",
                Correo = "ivan.cabrera@conduent-demo.mx",
                AreaId = 4,
                Rol = RolEmpleado.Empleado,
                TeamLeaderId = "W10003",
                FechaIngresoEfectiva = hoy.AddYears(-2).AddMonths(-9),
                Estatus = EstatusEmpleado.Baja,
                FechaBaja = hoy.AddDays(-25)
            }
        };

        var incidencias = new List<Incidencia>
        {
            // W10007 (Dictamen RV) -> 3 incidencias (Rojo)
            new() { IncidenciaId = "INC-001", WindId = "W10007", Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = hoy.AddDays(-12), Observaciones = "Falta injustificada lunes turno matutino.", RegistradoPor = "W10002" },
            new() { IncidenciaId = "INC-002", WindId = "W10007", Tipo = TipoIncidencia.IncumplimientoProduccion, PesoPenalizacion = 10, FechaIncidencia = hoy.AddDays(-28), Observaciones = "Productividad por debajo del 85% semanal en dictámenes.", RegistradoPor = "W10002" },
            new() { IncidenciaId = "INC-003", WindId = "W10007", Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = hoy.AddDays(-54), Observaciones = "Ausencia sin aviso previo.", RegistradoPor = "W10002" },

            // W10009 (TC GMM) -> 1 incidencia (Ámbar)
            new() { IncidenciaId = "INC-004", WindId = "W10009", Tipo = TipoIncidencia.IncumplimientoProduccion, PesoPenalizacion = 10, FechaIncidencia = hoy.AddDays(-19), Observaciones = "Retraso en cierre de cola TC GMM.", RegistradoPor = "W10002" },

            // W10013 (PaP) -> 2 incidencias (Ámbar)
            new() { IncidenciaId = "INC-005", WindId = "W10013", Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = hoy.AddDays(-21), Observaciones = "Falta sin justificante médico.", RegistradoPor = "W10003" },
            new() { IncidenciaId = "INC-006", WindId = "W10013", Tipo = TipoIncidencia.IncumplimientoProduccion, PesoPenalizacion = 10, FechaIncidencia = hoy.AddDays(-47), Observaciones = "Incumplimiento de meta diaria de captura PaP.", RegistradoPor = "W10003" },

            // W10016 (Mailroom) -> 3 incidencias (Rojo)
            new() { IncidenciaId = "INC-007", WindId = "W10016", Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = hoy.AddDays(-9), Observaciones = "Falta injustificada.", RegistradoPor = "W10003" },
            new() { IncidenciaId = "INC-008", WindId = "W10016", Tipo = TipoIncidencia.IncumplimientoProduccion, PesoPenalizacion = 10, FechaIncidencia = hoy.AddDays(-33), Observaciones = "Desfase en escaneo y clasificación de valija.", RegistradoPor = "W10003" },
            new() { IncidenciaId = "INC-009", WindId = "W10016", Tipo = TipoIncidencia.Disciplinaria, PesoPenalizacion = 25, FechaIncidencia = hoy.AddDays(-62), Observaciones = "Acta administrativa por incumplimiento de protocolo de seguridad.", RegistradoPor = "W10003" },

            // W10022 (Prod Ctrl - Reingreso) -> 1 incidencia (Ámbar)
            new() { IncidenciaId = "INC-010", WindId = "W10022", Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = hoy.AddDays(-16), Observaciones = "Ausencia no programada.", RegistradoPor = "W10004" },

            // W10011 (TC GMM) -> 1 incidencia antigua (> 90 días, NO afecta puntaje actual)
            new() { IncidenciaId = "INC-011", WindId = "W10011", Tipo = TipoIncidencia.Falta, PesoPenalizacion = 15, FechaIncidencia = hoy.AddDays(-115), Observaciones = "Falta histórica fuera de ventana de 90 días.", RegistradoPor = "W10002" }
        };

        int Score(string windId) => PriorityScoringService.EvaluarPrioridad(windId, incidencias, hoy).PuntajePrioridad;

        var solicitudes = new List<SolicitudVacaciones>
        {
            // Dictamen RV: Aprobada futura (ocupa cupo en calendario de Dictamen RV)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-001",
                WindId = "W10006",
                FechaSolicitud = hoy.AddDays(-6),
                FechaInicio = hoy.AddDays(18),
                FechaFin = hoy.AddDays(22),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-6).AddMonths(2),
                Estatus = EstatusSolicitud.Aprobada,
                PuntajePrioridad = Score("W10006"),
                NotificadoTressAt = ahora.AddDays(-3),
                Comentarios = "Descanso familiar programado con anticipación."
            },
            // Dictamen RV: PendienteTL Verde (100 pts) — conflicto directo con W10007
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-002",
                WindId = "W10005",
                FechaSolicitud = hoy.AddDays(-3),
                FechaInicio = hoy.AddDays(28),
                FechaFin = hoy.AddDays(32),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-3).AddMonths(2),
                Estatus = EstatusSolicitud.PendienteTL,
                PuntajePrioridad = Score("W10005"),
                Comentarios = "Solicitud de 5 días continuos en Dictamen RV."
            },
            // Dictamen RV: PendienteTL Rojo (60 pts) — traslapa con W10005 para demostrar priorización TL
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-003",
                WindId = "W10007",
                FechaSolicitud = hoy.AddDays(-2),
                FechaInicio = hoy.AddDays(30),
                FechaFin = hoy.AddDays(34),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-2).AddMonths(2),
                Estatus = EstatusSolicitud.PendienteTL,
                PuntajePrioridad = Score("W10007"),
                Comentarios = "Viaje personal de una semana."
            },
            // Dictamen RV: Aprobada pasada en ciclo actual para W10005 (refleja días tomados)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-004",
                WindId = "W10005",
                FechaSolicitud = hoy.AddDays(-65),
                FechaInicio = hoy.AddDays(-45),
                FechaFin = hoy.AddDays(-41),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-65).AddMonths(2),
                Estatus = EstatusSolicitud.Aprobada,
                PuntajePrioridad = 100,
                NotificadoTressAt = ahora.AddDays(-58),
                Comentarios = "Primer bloque vacacional del ciclo actual."
            },
            // Dictamen RV: Rechazada histórica para W10008 (Reingreso)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-005",
                WindId = "W10008",
                FechaSolicitud = hoy.AddDays(-10),
                FechaInicio = hoy.AddDays(19),
                FechaFin = hoy.AddDays(23),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-10).AddMonths(2),
                Estatus = EstatusSolicitud.Rechazada,
                PuntajePrioridad = Score("W10008"),
                Comentarios = "Cupo de Dictamen RV ya cubierto en esa semana; se sugiere reprogramar para la quincena siguiente."
            },
            // TC GMM: PreAprobada lista en cola del Supervisor
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-006",
                WindId = "W10009",
                FechaSolicitud = hoy.AddDays(-5),
                FechaInicio = hoy.AddDays(21),
                FechaFin = hoy.AddDays(25),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-5).AddMonths(2),
                Estatus = EstatusSolicitud.PreAprobada,
                PuntajePrioridad = Score("W10009"),
                Comentarios = "Semana de descanso; cobertura validada con el área."
            },
            // TC GMM: Aprobada pasada para W10010
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-007",
                WindId = "W10010",
                FechaSolicitud = hoy.AddDays(-55),
                FechaInicio = hoy.AddDays(-35),
                FechaFin = hoy.AddDays(-31),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-55).AddMonths(2),
                Estatus = EstatusSolicitud.Aprobada,
                PuntajePrioridad = 100,
                NotificadoTressAt = ahora.AddDays(-49),
                Comentarios = "Vacaciones de ciclo laboral vigente."
            },
            // PaP: PreAprobada lista en cola del Supervisor (7 días continuos)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-008",
                WindId = "W10012",
                FechaSolicitud = hoy.AddDays(-4),
                FechaInicio = hoy.AddDays(19),
                FechaFin = hoy.AddDays(25),
                DiasSolicitados = 7,
                FechaLimiteUso = hoy.AddDays(-4).AddMonths(2),
                Estatus = EstatusSolicitud.PreAprobada,
                PuntajePrioridad = Score("W10012"),
                Comentarios = "Bloque completo de 7 días continuos; sin incidencias."
            },
            // PaP: PendienteTL (Ámbar 75 pts)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-009",
                WindId = "W10013",
                FechaSolicitud = hoy.AddDays(-2),
                FechaInicio = hoy.AddDays(33),
                FechaFin = hoy.AddDays(37),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-2).AddMonths(2),
                Estatus = EstatusSolicitud.PendienteTL,
                PuntajePrioridad = Score("W10013"),
                Comentarios = "Solicitud de 5 días para asuntos familiares."
            },
            // Mailroom: Aprobada EN CURSO HOY (para tablero de capacidad global del Supervisor)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-010",
                WindId = "W10015",
                FechaSolicitud = hoy.AddDays(-24),
                FechaInicio = hoy.AddDays(-1),
                FechaFin = hoy.AddDays(3),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-24).AddMonths(2),
                Estatus = EstatusSolicitud.Aprobada,
                PuntajePrioridad = 100,
                NotificadoTressAt = ahora.AddDays(-18),
                Comentarios = "Vacaciones en curso debidamente notificadas a Tress."
            },
            // Mailroom: PendienteTL (Rojo 50 pts)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-011",
                WindId = "W10016",
                FechaSolicitud = hoy.AddDays(-1),
                FechaInicio = hoy.AddDays(24),
                FechaFin = hoy.AddDays(28),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-1).AddMonths(2),
                Estatus = EstatusSolicitud.PendienteTL,
                PuntajePrioridad = Score("W10016"),
                Comentarios = "Bloque semanal solicitado en Mailroom."
            },
            // RV Retiro: Aprobada futura
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-012",
                WindId = "W10018",
                FechaSolicitud = hoy.AddDays(-7),
                FechaInicio = hoy.AddDays(25),
                FechaFin = hoy.AddDays(29),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-7).AddMonths(2),
                Estatus = EstatusSolicitud.Aprobada,
                PuntajePrioridad = 100,
                NotificadoTressAt = ahora.AddDays(-4),
                Comentarios = "Descanso programado con cobertura asegurada."
            },
            // Prod Ctrl: PreAprobada lista en cola del Supervisor
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-013",
                WindId = "W10021",
                FechaSolicitud = hoy.AddDays(-3),
                FechaInicio = hoy.AddDays(20),
                FechaFin = hoy.AddDays(24),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-3).AddMonths(2),
                Estatus = EstatusSolicitud.PreAprobada,
                PuntajePrioridad = Score("W10021"),
                Comentarios = "Semana hábil de vacaciones en Prod Ctrl."
            },
            // Prod Ctrl: PendienteTL (Reingreso, Ámbar 85 pts)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-014",
                WindId = "W10022",
                FechaSolicitud = hoy.AddDays(-1),
                FechaInicio = hoy.AddDays(35),
                FechaFin = hoy.AddDays(39),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-1).AddMonths(2),
                Estatus = EstatusSolicitud.PendienteTL,
                PuntajePrioridad = Score("W10022"),
                Comentarios = "Primer periodo vacacional tras aniversario de reingreso."
            },
            // Ops. Support: Aprobada EN CURSO HOY
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-015",
                WindId = "W10024",
                FechaSolicitud = hoy.AddDays(-26),
                FechaInicio = hoy.AddDays(-2),
                FechaFin = hoy.AddDays(2),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-26).AddMonths(2),
                Estatus = EstatusSolicitud.Aprobada,
                PuntajePrioridad = 100,
                NotificadoTressAt = ahora.AddDays(-20),
                Comentarios = "Vacaciones autorizadas y notificadas a Tress."
            },
            // Ops. Support: PendienteTL (Verde 100 pts)
            new()
            {
                SolicitudId = $"SOL-{hoy.Year}-016",
                WindId = "W10025",
                FechaSolicitud = hoy.AddDays(-2),
                FechaInicio = hoy.AddDays(26),
                FechaFin = hoy.AddDays(30),
                DiasSolicitados = 5,
                FechaLimiteUso = hoy.AddDays(-2).AddMonths(2),
                Estatus = EstatusSolicitud.PendienteTL,
                PuntajePrioridad = Score("W10025"),
                Comentarios = "Solicitud de 5 días continuos en Ops. Support."
            }
        };

        var bitacora = new List<BitacoraAprobaciones>
        {
            new() { LogId = "LOG-001", SolicitudId = $"SOL-{hoy.Year}-001", ActorWindId = "W10006", Accion = "Solicitada", Comentario = "Solicitud creada por el colaborador.", FechaHora = ahora.AddDays(-6) },
            new() { LogId = "LOG-002", SolicitudId = $"SOL-{hoy.Year}-001", ActorWindId = "W10002", Accion = "PreAprobada", Comentario = "Cobertura validada en Dictamen RV.", FechaHora = ahora.AddDays(-4) },
            new() { LogId = "LOG-003", SolicitudId = $"SOL-{hoy.Year}-001", ActorWindId = "W10001", Accion = "Aprobada y Notificada a Tress", Comentario = "Autorizada y enviada notificación a TressAdmin@conduent.com.", FechaHora = ahora.AddDays(-3) },

            new() { LogId = "LOG-004", SolicitudId = $"SOL-{hoy.Year}-002", ActorWindId = "W10005", Accion = "Solicitada", Comentario = "Solicitud registrada en espera de revisión TL.", FechaHora = ahora.AddDays(-3) },
            new() { LogId = "LOG-005", SolicitudId = $"SOL-{hoy.Year}-003", ActorWindId = "W10007", Accion = "Solicitada", Comentario = "Solicitud registrada en espera de revisión TL.", FechaHora = ahora.AddDays(-2) },

            new() { LogId = "LOG-006", SolicitudId = $"SOL-{hoy.Year}-005", ActorWindId = "W10008", Accion = "Solicitada", Comentario = "Solicitud de bloque semanal.", FechaHora = ahora.AddDays(-10) },
            new() { LogId = "LOG-007", SolicitudId = $"SOL-{hoy.Year}-005", ActorWindId = "W10002", Accion = "Rechazada", Comentario = "Cupo de Dictamen RV ya cubierto en esa semana; se sugiere reprogramar para la quincena siguiente.", FechaHora = ahora.AddDays(-8) },

            new() { LogId = "LOG-008", SolicitudId = $"SOL-{hoy.Year}-006", ActorWindId = "W10009", Accion = "Solicitada", Comentario = "Solicitud registrada.", FechaHora = ahora.AddDays(-5) },
            new() { LogId = "LOG-009", SolicitudId = $"SOL-{hoy.Year}-006", ActorWindId = "W10002", Accion = "PreAprobada", Comentario = "Pre-aprobada por TL; sin traslape en TC GMM.", FechaHora = ahora.AddDays(-2) },

            new() { LogId = "LOG-010", SolicitudId = $"SOL-{hoy.Year}-008", ActorWindId = "W10012", Accion = "Solicitada", Comentario = "Solicitud de 7 días continuos.", FechaHora = ahora.AddDays(-4) },
            new() { LogId = "LOG-011", SolicitudId = $"SOL-{hoy.Year}-008", ActorWindId = "W10003", Accion = "PreAprobada", Comentario = "Excelente historial sin incidencias; turnada a Supervisor.", FechaHora = ahora.AddDays(-1) },

            new() { LogId = "LOG-012", SolicitudId = $"SOL-{hoy.Year}-013", ActorWindId = "W10021", Accion = "Solicitada", Comentario = "Solicitud de bloque semanal en Prod Ctrl.", FechaHora = ahora.AddDays(-3) },
            new() { LogId = "LOG-013", SolicitudId = $"SOL-{hoy.Year}-013", ActorWindId = "W10004", Accion = "PreAprobada", Comentario = "Cobertura operativa confirmada en Prod Ctrl.", FechaHora = ahora.AddDays(-1) }
        };

        var hashSupervisor = PasswordHasher.Hash("SupVac2026!");
        var hashTeamLeader = PasswordHasher.Hash("TlVac2026!");
        var hashEmpleado = PasswordHasher.Hash("EmpVac2026!");

        var credenciales = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var emp in empleados)
        {
            credenciales[emp.WindId] = emp.Rol switch
            {
                RolEmpleado.Supervisor => hashSupervisor,
                RolEmpleado.TeamLeader => hashTeamLeader,
                _ => hashEmpleado
            };
        }

        return new VacationStoreState
        {
            SchemaVersion = 1,
            Areas = areas,
            Empleados = empleados,
            Incidencias = incidencias,
            Solicitudes = solicitudes,
            Bitacora = bitacora,
            CredencialesHash = credenciales
        };
    }
}
