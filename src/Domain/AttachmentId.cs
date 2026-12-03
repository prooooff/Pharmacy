namespace Pharmacy.Domain;

public sealed record AttachmentId(Guid Value)
{
    public static AttachmentId New() => new(Guid.NewGuid());
    public static AttachmentId Empty() => new(Guid.Empty);
}
