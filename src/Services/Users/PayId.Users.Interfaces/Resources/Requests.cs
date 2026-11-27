using System.ComponentModel.DataAnnotations;
using PayId.Users.Domain.Model;

namespace PayId.Users.Interfaces.Resources;

/// <summary>Datos personales del titular.</summary>
public sealed class UpdateProfileRequest
{
    /// <summary>Nombre completo.</summary>
    /// <example>Ana Torres Quispe</example>
    [Required, MaxLength(160)]
    public string FullName { get; init; } = string.Empty;

    /// <summary>Celular de contacto.</summary>
    /// <example>+51987654321</example>
    [MaxLength(20)]
    public string? Phone { get; init; }

    /// <summary>Dirección.</summary>
    /// <example>Av. Primavera 2390, Santiago de Surco</example>
    [MaxLength(250)]
    public string? Address { get; init; }

    /// <summary>Fecha de nacimiento.</summary>
    /// <example>1998-07-21</example>
    public DateOnly? BirthDate { get; init; }
}

/// <summary>Cambio de PIN transaccional.</summary>
public sealed class ChangePinRequest
{
    /// <summary>PIN actual (obligatorio si ya existe uno).</summary>
    /// <example>4826</example>
    public string? CurrentPin { get; init; }

    /// <summary>Nuevo PIN de 4 a 6 dígitos.</summary>
    /// <example>7391</example>
    [Required]
    public string NewPin { get; init; } = string.Empty;
}

/// <summary>Perfil familiar (US2).</summary>
public sealed class FamilyProfileRequest
{
    /// <summary>Nombre completo del familiar.</summary>
    /// <example>Lucía Torres Ramos</example>
    [Required, MaxLength(160)]
    public string FullName { get; init; } = string.Empty;

    /// <summary>Parentesco: Child, Spouse, Parent, Sibling u Other.</summary>
    /// <example>Child</example>
    [Required]
    public Relationship Relationship { get; init; }

    /// <summary>Fecha de nacimiento.</summary>
    /// <example>2015-04-02</example>
    [Required]
    public DateOnly BirthDate { get; init; }

    /// <summary>DNI del familiar (opcional).</summary>
    /// <example>78901234</example>
    [RegularExpression(@"^\d{8}$")]
    public string? Dni { get; init; }
}
