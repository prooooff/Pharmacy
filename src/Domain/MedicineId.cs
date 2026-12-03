namespace Pharmacy.Domain;

public sealed record MedicineId(Guid Value)
{
    public static MedicineId New() => new(Guid.NewGuid());
    public static MedicineId Empty() => new(Guid.Empty);
}
