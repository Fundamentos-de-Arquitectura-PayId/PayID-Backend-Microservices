using PayId.Shared.Domain;

namespace PayId.Academic.Domain.Model;

public enum DegreeType { Bachelor, ProfessionalTitle, Master, Doctorate }

public enum CredentialStatus { Pending, Verified, Rejected }

/// <summary>Grado o título universitario verificado contra el registro de SUNEDU (propuesto).</summary>
public sealed class AcademicCredential : Entity
{
    private AcademicCredential() { }

    public Guid UserId { get; private set; }
    public string University { get; private set; } = string.Empty;
    public string DegreeName { get; private set; } = string.Empty;
    public DegreeType DegreeType { get; private set; }
    public string DiplomaCode { get; private set; } = string.Empty;
    public CredentialStatus Status { get; private set; }
    public string? StatusReason { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime? VerifiedAtUtc { get; private set; }

    public static AcademicCredential Request(Guid userId, string university, string degreeName, DegreeType degreeType, string diplomaCode, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(university) || string.IsNullOrWhiteSpace(degreeName))
            throw new DomainException("La universidad y el grado son obligatorios.", "required_fields");
        if (string.IsNullOrWhiteSpace(diplomaCode) || diplomaCode.Length > 30)
            throw new DomainException("El código de diploma es obligatorio (máximo 30 caracteres).", "invalid_diploma_code");
        return new AcademicCredential
        {
            UserId = userId,
            University = university.Trim(),
            DegreeName = degreeName.Trim(),
            DegreeType = degreeType,
            DiplomaCode = diplomaCode.Trim().ToUpperInvariant(),
            Status = CredentialStatus.Pending,
            RequestedAtUtc = nowUtc
        };
    }

    public void Verify(DateTime nowUtc) { Status = CredentialStatus.Verified; StatusReason = null; VerifiedAtUtc = nowUtc; }

    public void Reject(string reason) { Status = CredentialStatus.Rejected; StatusReason = reason; }

    public void KeepPending(string reason) => StatusReason = reason;

    public void EnsureOwnedBy(Guid userId)
    {
        if (UserId != userId) throw new ForbiddenException("La credencial pertenece a otro usuario.");
    }
}
