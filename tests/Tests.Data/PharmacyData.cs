using Pharmacy.Domain;

namespace Pharmacy.Tests.Data;

public static class PharmacyData
{
    public static Category Category(string name = "Pain relief") => Domain.Category.New(name);

    public static Medicine Medicine(string title = "Paracetamol", params Category[] categories)
    {
        var medicine = Domain.Medicine.New(title, "For temporary relief of mild pain.", Attributes());
        medicine.SyncCategories(categories.Select(category => category.Id));
        return medicine;
    }

    public static MedicineAttributes Attributes() =>
        MedicineAttributes.New("Tablet", "500 mg", "Example manufacturer");

    public static Attachment Attachment(Medicine medicine, string name = "package.png") =>
        Domain.Attachment.New(medicine.Id, name);
}
