namespace Pharmacy.Domain;

public sealed class MedicineAttributes
{
    public string? ReleaseForm { get; private set; }
    public string? Dosage { get; private set; }
    public string? Manufacturer { get; private set; }

    private MedicineAttributes() { }

    public static MedicineAttributes New(string? releaseForm, string? dosage, string? manufacturer) =>
        new() { ReleaseForm = releaseForm, Dosage = dosage, Manufacturer = manufacturer };

    public static MedicineAttributes Empty() => New(null, null, null);
}
