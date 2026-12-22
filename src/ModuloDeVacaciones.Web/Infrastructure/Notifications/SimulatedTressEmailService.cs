using System.Text;
using ModuloDeVacaciones.Web.Application.Interfaces;
using ModuloDeVacaciones.Web.Domain.Entities;

namespace ModuloDeVacaciones.Web.Infrastructure.Notifications;

public sealed class SimulatedTressEmailService : IEmailNotificationService
{
    private const string DestinatarioTress = "TressAdmin@conduent.com";
    private const string RemitenteSistema = "vacaciones.operaciones@conduent.com";

    public CorreoNotificacionTress GenerarCorreoAprobacionTress(
        SolicitudVacaciones solicitud,
        Empleado empleado,
        Area area,
        Empleado supervisor,
        Empleado? teamLeader)
    {
        var fechaEnvio = solicitud.NotificadoTressAt ?? DateTime.Now;
        var copias = new List<string> { empleado.Correo, supervisor.Correo };
        if (teamLeader is not null && !string.IsNullOrWhiteSpace(teamLeader.Correo))
        {
            copias.Add(teamLeader.Correo);
        }

        var ccHeader = string.Join("; ", copias.Distinct(StringComparer.OrdinalIgnoreCase));
        var asunto = $"[TRESS][VACACIONES APROBADAS] {solicitud.SolicitudId} | {empleado.WindId} - {empleado.NombreCompleto} ({area.Nombre})";

        var cuerpo = new StringBuilder();
        cuerpo.AppendLine("Estimado equipo de Administración Tress,");
        cuerpo.AppendLine();
        cuerpo.AppendLine("Por medio del presente se notifica la aprobación definitiva de solicitud de vacaciones conforme a la política interna y a la Ley Federal del Trabajo (Reforma Vacaciones Dignas), solicitando su registro oportuno en sistema Tress:");
        cuerpo.AppendLine();
        cuerpo.AppendLine("============================================================");
        cuerpo.AppendLine("  DETALLE DE VACACIONES AUTORIZADAS");
        cuerpo.AppendLine("============================================================");
        cuerpo.AppendLine($"  Folio de Solicitud : {solicitud.SolicitudId}");
        cuerpo.AppendLine($"  Wind ID            : {empleado.WindId}");
        cuerpo.AppendLine($"  Colaborador        : {empleado.NombreCompleto}");
        cuerpo.AppendLine($"  Correo Corporativo : {empleado.Correo}");
        cuerpo.AppendLine($"  Área Operativa     : {area.Nombre}");
        cuerpo.AppendLine($"  Fecha de Inicio    : {solicitud.FechaInicio:dd/MM/yyyy}");
        cuerpo.AppendLine($"  Fecha de Fin       : {solicitud.FechaFin:dd/MM/yyyy}");
        cuerpo.AppendLine($"  Días Autorizados   : {solicitud.DiasSolicitados} día(s) naturales");
        cuerpo.AppendLine($"  Fecha de Solicitud : {solicitud.FechaSolicitud:dd/MM/yyyy}");
        cuerpo.AppendLine($"  Vigencia Límite    : {solicitud.FechaLimiteUso:dd/MM/yyyy}");
        cuerpo.AppendLine("------------------------------------------------------------");
        cuerpo.AppendLine($"  Team Leader        : {teamLeader?.NombreCompleto ?? "N/A"} ({teamLeader?.WindId ?? "N/A"})");
        cuerpo.AppendLine($"  Autorizado por     : {supervisor.NombreCompleto} ({supervisor.WindId}) - Supervisor");
        cuerpo.AppendLine($"  Sello de Registro  : {fechaEnvio:yyyy-MM-dd HH:mm:ss}");
        cuerpo.AppendLine("============================================================");
        cuerpo.AppendLine();
        cuerpo.AppendLine("Este mensaje fue generado automáticamente por la Plataforma de Gestión de Vacaciones (MVP).");
        cuerpo.AppendLine("Para aclaraciones operativas, responder con copia a Supervisión y Team Leader del área.");

        var cuerpoTexto = cuerpo.ToString();
        var eml = new StringBuilder();
        eml.AppendLine($"From: Plataforma Vacaciones Operaciones <{RemitenteSistema}>");
        eml.AppendLine($"To: {DestinatarioTress}");
        eml.AppendLine($"Cc: {string.Join(", ", copias.Distinct(StringComparer.OrdinalIgnoreCase))}");
        eml.AppendLine($"Date: {fechaEnvio:ddd, dd MMM yyyy HH:mm:ss zzz}");
        eml.AppendLine($"Subject: {asunto}");
        eml.AppendLine("MIME-Version: 1.0");
        eml.AppendLine("Content-Type: text/plain; charset=UTF-8");
        eml.AppendLine("Content-Transfer-Encoding: 8bit");
        eml.AppendLine();
        eml.Append(cuerpoTexto);

        return new CorreoNotificacionTress
        {
            SolicitudId = solicitud.SolicitudId,
            De = RemitenteSistema,
            Para = DestinatarioTress,
            ConCopia = ccHeader,
            Asunto = asunto,
            CuerpoTexto = cuerpoTexto,
            FechaGeneracion = fechaEnvio,
            NombreArchivoEml = $"Notificacion_Tress_{solicitud.SolicitudId}_{empleado.WindId}.eml",
            ContenidoEml = eml.ToString()
        };
    }
}
