using System.Globalization;
using PayId.Notifications.Domain.Model;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Notifications.Application;

public sealed record NotificationContent(Guid UserId, NotificationCategory Category, string Title, string Message);

/// <summary>Traduce eventos de integración a mensajes para el usuario (en español).</summary>
public static class NotificationTemplates
{
    private static readonly CultureInfo Peru = CultureInfo.GetCultureInfo("es-PE");

    private static string Soles(decimal amount) => "S/ " + amount.ToString("0.00", CultureInfo.InvariantCulture);

    private static string DocumentName(string type) => type switch
    {
        "DNI" => "DNI",
        "Passport" => "pasaporte",
        "DriverLicense" => "licencia de conducir",
        "ForeignerCard" => "carné de extranjería",
        "StudentCard" => "carné universitario",
        _ => "documento"
    };

    public static NotificationContent? From(IntegrationEvent @event) => @event switch
    {
        DocumentExpiring e => new(e.OwnerUserId, NotificationCategory.Document, "Documento por vencer",
            $"Tu {DocumentName(e.Type)} vence en {e.DaysLeft} días ({e.ExpiryDate.ToString("dd/MM/yyyy", Peru)}). Inicia la renovación desde PayID."),
        DocumentExpired e => new(e.OwnerUserId, NotificationCategory.Document, "Documento vencido",
            $"Tu {DocumentName(e.Type)} venció el {e.ExpiryDate.ToString("dd/MM/yyyy", Peru)}."),
        RenewalStatusChanged e => new(e.OwnerUserId, NotificationCategory.Procedure, "Actualización de trámite",
            $"Tu trámite de renovación cambió a estado: {RenewalStatus(e.Status)}."),
        PaymentCompleted e => new(e.UserId, NotificationCategory.Payment, "Pago realizado",
            $"Tu pago de {Soles(e.Amount)} se completó. Código: {e.Reference}."),
        PaymentRejected e => new(e.UserId, NotificationCategory.Payment, "Pago no realizado",
            $"Tu pago de {Soles(e.Amount)} fue rechazado: {e.Reason}"),
        IdentityValidated e => new(e.UserId, NotificationCategory.Identity, "Identidad validada",
            "RENIEC confirmó tu identidad. Tu DNI digital ya está activo."),
        IdentityValidationRejected e => new(e.UserId, NotificationCategory.Identity, "Validación de identidad rechazada",
            $"No pudimos validar tu DNI: {e.Reason}"),
        AccountLocked e => new(e.UserId, NotificationCategory.Security, "Cuenta bloqueada temporalmente",
            "Detectamos 5 intentos fallidos de inicio de sesión. Tu cuenta se bloqueó por 15 minutos."),
        _ => null
    };

    private static string RenewalStatus(string status) => status switch
    {
        "Requested" => "solicitado",
        "InProgress" => "en proceso",
        "Completed" => "completado",
        "Cancelled" => "cancelado",
        _ => status
    };
}
