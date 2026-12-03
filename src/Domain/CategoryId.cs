namespace Pharmacy.Domain;

public sealed record CategoryId(Guid Value)
{
    public static CategoryId New() => new(Guid.NewGuid());
    public static CategoryId Empty() => new(Guid.Empty);
}
