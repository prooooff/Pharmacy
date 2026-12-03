namespace Pharmacy.Domain;

public sealed class Attachment
{
    public AttachmentId Id { get; private set; } = null!;
    public MedicineId MedicineId { get; private set; } = null!;
    public string OriginalName { get; private set; } = null!;

    private Attachment() { }

    public static Attachment New(MedicineId medicineId, string originalName) =>
        new() { Id = AttachmentId.New(), MedicineId = medicineId, OriginalName = originalName };
}
