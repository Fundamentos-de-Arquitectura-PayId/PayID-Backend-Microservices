namespace PayId.Shared.Domain;

/// <summary>Entidad base con identificador GUID.</summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
