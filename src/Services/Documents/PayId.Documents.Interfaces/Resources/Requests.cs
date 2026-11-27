using System.ComponentModel.DataAnnotations;
using PayId.Documents.Domain.Model;

namespace PayId.Documents.Interfaces.Resources;

/// <summary>Registro de documento (US17). Para DNI se inicia la validación con RENIEC (US3).</summary>
public sealed class RegisterDocumentRequest
{
    /// <summary>Tipo: DNI, Passport, DriverLicense, ForeignerCard, StudentCard u Other.</summary>
    /// <example>DNI</example>
    [Required]
    public DocumentType Type { get; init; }

    /// <summary>Número del documento.</summary>
    /// <example>45678912</example>
    [Required, MaxLength(20)]
    public string Number { get; init; } = string.Empty;

    /// <summary>Perfil familiar al que pertenece (vacío = titular).</summary>
    /// <example>null</example>
    public Guid? ProfileId { get; init; }

    /// <summary>Fecha de emisión.</summary>
    /// <example>2021-03-15</example>
    public DateOnly? IssueDate { get; init; }

    /// <summary>Fecha de vencimiento.</summary>
    /// <example>2029-03-15</example>
    public DateOnly? ExpiryDate { get; init; }
}

/// <summary>Solicitud de renovación (US4).</summary>
public sealed class RequestRenewalRequest
{
    /// <summary>Observaciones para el trámite.</summary>
    /// <example>Renovación por vencimiento próximo</example>
    [MaxLength(500)]
    public string? Notes { get; init; }
}
