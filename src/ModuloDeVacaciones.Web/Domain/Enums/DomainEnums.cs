namespace ModuloDeVacaciones.Web.Domain.Enums;

public enum RolEmpleado
{
    Empleado = 1,
    TeamLeader = 2,
    Supervisor = 3
}

public enum EstatusEmpleado
{
    Activo = 1,
    Baja = 2
}

public enum TipoIncidencia
{
    Falta = 1,
    IncumplimientoProduccion = 2,
    Disciplinaria = 3
}

public enum EstatusSolicitud
{
    PendienteTL = 1,
    PreAprobada = 2,
    Aprobada = 3,
    Rechazada = 4,
    Expirada = 5
}

public enum NivelSemaforoIncidencias
{
    Verde = 1,
    Ambar = 2,
    Rojo = 3
}
