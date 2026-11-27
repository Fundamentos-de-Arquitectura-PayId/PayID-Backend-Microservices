namespace PayId.Shared.Domain;

/// <summary>Abstracción del reloj para poder probar reglas que dependen del tiempo.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
