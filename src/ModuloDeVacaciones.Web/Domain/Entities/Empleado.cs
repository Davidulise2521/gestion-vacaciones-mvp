using ModuloDeVacaciones.Web.Domain.Enums;

namespace ModuloDeVacaciones.Web.Domain.Entities;

public class Empleado
{
    public string WindId { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public int AreaId { get; set; }
    public RolEmpleado Rol { get; set; } = RolEmpleado.Empleado;
    public string? TeamLeaderId { get; set; }
    public DateOnly FechaIngresoEfectiva { get; set; }
    public bool EsReingreso { get; set; }
    public DateOnly? FechaIngresoOriginal { get; set; }
    public EstatusEmpleado Estatus { get; set; } = EstatusEmpleado.Activo;
    public DateOnly? FechaBaja { get; set; }

    /// <summary>
    /// Áreas operativas bajo coordinación cuando el rol es TeamLeader.
    /// </summary>
    public List<int> AreasACargo { get; set; } = new();
}
