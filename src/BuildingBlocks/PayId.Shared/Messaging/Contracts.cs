namespace PayId.Shared.Messaging.Contracts;

// Contratos de eventos del capítulo IV. Se comparten entre productores y consumidores.

// --- Identidad
public sealed record UserRegistered(Guid UserId, string? Email, string? Phone, string FullName) : IntegrationEvent;
public sealed record LoginFailed(Guid UserId, int FailedAttempts) : IntegrationEvent;
public sealed record AccountLocked(Guid UserId, DateTime LockoutEndUtc) : IntegrationEvent;
public sealed record DniValidationRequested(Guid ValidationId, Guid UserId, string Dni, Guid? DocumentId) : IntegrationEvent;
public sealed record IdentityValidated(Guid ValidationId, Guid UserId, string Dni, Guid? DocumentId) : IntegrationEvent;
public sealed record IdentityValidationRejected(Guid ValidationId, Guid UserId, string Dni, Guid? DocumentId, string Reason) : IntegrationEvent;

// --- Documentos
public sealed record DocumentRegistered(Guid DocumentId, Guid OwnerUserId, Guid? ProfileId, string Type, string Number, DateOnly? ExpiryDate) : IntegrationEvent;
public sealed record DocumentExpiring(Guid DocumentId, Guid OwnerUserId, string Type, DateOnly ExpiryDate, int DaysLeft) : IntegrationEvent;
public sealed record DocumentExpired(Guid DocumentId, Guid OwnerUserId, string Type, DateOnly ExpiryDate) : IntegrationEvent;
public sealed record RenewalStatusChanged(Guid RenewalId, Guid DocumentId, Guid OwnerUserId, string Status) : IntegrationEvent;

// --- Pagos y Billetera
public sealed record PaymentRequested(Guid PaymentId, Guid UserId, string Type, decimal Amount) : IntegrationEvent;
public sealed record PaymentApproved(Guid PaymentId, Guid UserId, string Type, decimal Amount) : IntegrationEvent;
public sealed record PaymentRejected(Guid PaymentId, Guid UserId, string Type, decimal Amount, string Reason) : IntegrationEvent;
public sealed record PaymentCompleted(Guid PaymentId, Guid UserId, string Type, decimal Amount, string Reference) : IntegrationEvent;
public sealed record BalanceUpdated(Guid UserId, string Account, decimal NewBalance) : IntegrationEvent;

// --- Compliance y Académico
public sealed record ConsentUpdated(Guid UserId, string ConsentType, bool Granted, string Version) : IntegrationEvent;
public sealed record AcademicCredentialVerified(Guid CredentialId, Guid UserId, string University, string Status) : IntegrationEvent;
