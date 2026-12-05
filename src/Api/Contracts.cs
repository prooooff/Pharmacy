using System.ComponentModel.DataAnnotations;
using Pharmacy.Application;
using Pharmacy.Domain;

namespace Pharmacy.Api;

public sealed record CreateCategoryRequest(string? Name)
{
    public CreateCategory ToCommand() => new(Name ?? "");
}

public sealed record CategoryResponse(Guid Id, string Name, DateTime CreatedAt)
{
    public static CategoryResponse FromDomain(Category category) =>
        new(category.Id.Value, category.Name, category.CreatedAt);
}

public sealed record AttributesDto(string? ReleaseForm, string? Dosage, string? Manufacturer)
{
    public MedicineAttributes ToDomain() => MedicineAttributes.New(ReleaseForm, Dosage, Manufacturer);

    public static AttributesDto FromDomain(MedicineAttributes attributes) =>
        new(attributes.ReleaseForm, attributes.Dosage, attributes.Manufacturer);
}

public sealed record CreateMedicineRequest(
    string? Title, string? Description, Guid[]? CategoryIds, AttributesDto? Attributes)
{
    public CreateMedicine ToCommand() => new(ToInput());

    internal MedicineInput ToInput() => new(Title ?? "", Description ?? "",
        (CategoryIds ?? []).Select(id => new CategoryId(id)).ToArray(),
        Attributes?.ToDomain() ?? MedicineAttributes.Empty());
}

public sealed record UpdateMedicineRequest(
    Guid Id, string? Title, string? Description, Guid[]? CategoryIds, AttributesDto? Attributes)
{
    public UpdateMedicine ToCommand() =>
        new(new MedicineId(Id), new CreateMedicineRequest(Title, Description, CategoryIds, Attributes).ToInput());
}

public sealed record MedicineDetailsResponse(
    Guid Id, string Title, string Description, DateTime CreatedAt, DateTime? UpdatedAt,
    AttributesDto Attributes, Guid[] CategoryIds)
{
    public static MedicineDetailsResponse FromDomain(Medicine medicine) =>
        new(medicine.Id.Value, medicine.Title, medicine.Description, medicine.CreatedAt, medicine.UpdatedAt,
            AttributesDto.FromDomain(medicine.Attributes),
            medicine.CategoryLinks.Select(link => link.CategoryId.Value).Order().ToArray());
}

public sealed record MedicineResponse(
    Guid Id, string Title, string Description, DateTime CreatedAt, DateTime? UpdatedAt,
    AttributesDto Attributes, CategoryResponse[] Categories)
{
    public static MedicineResponse FromDomain(Medicine medicine) =>
        new(medicine.Id.Value, medicine.Title, medicine.Description, medicine.CreatedAt, medicine.UpdatedAt,
            AttributesDto.FromDomain(medicine.Attributes), medicine.CategoryLinks
                .OrderBy(link => link.Category.Name)
                .Select(link => CategoryResponse.FromDomain(link.Category)).ToArray());
}

public sealed record ImageUploadRequest([Required] IFormFile? File);

public sealed record AttachmentResponse(Guid Id, Guid MedicineId, string OriginalName)
{
    public static AttachmentResponse FromDomain(Attachment attachment) =>
        new(attachment.Id.Value, attachment.MedicineId.Value, attachment.OriginalName);
}
