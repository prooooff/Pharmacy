using FluentValidation;
using Pharmacy.Domain;

namespace Pharmacy.Application;

public sealed record MedicineInput(
    string Title, string Description, IReadOnlyList<CategoryId> CategoryIds, MedicineAttributes Attributes);

internal sealed class MedicineInputValidator : AbstractValidator<MedicineInput>
{
    public MedicineInputValidator()
    {
        RuleFor(input => input.Title).NotEmpty().Length(3, 255);
        RuleFor(input => input.Description).NotEmpty().Length(3, 500);
        RuleFor(input => input.CategoryIds).NotEmpty();
        RuleForEach(input => input.CategoryIds)
            .Must(id => id is not null && id != CategoryId.Empty())
            .WithMessage("Category ids must be non-empty GUIDs.");
    }
}
