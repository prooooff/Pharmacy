namespace Pharmacy.Domain;

public sealed class MedicineCategory
{
    public MedicineId MedicineId { get; private set; } = null!;
    public CategoryId CategoryId { get; private set; } = null!;
    public Category Category { get; private set; } = null!;

    private MedicineCategory() { }

    public static MedicineCategory New(MedicineId medicineId, CategoryId categoryId) =>
        new() { MedicineId = medicineId, CategoryId = categoryId };
}
