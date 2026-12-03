using FluentValidation;
using LanguageExt;
using MediatR;
using Pharmacy.Domain;

namespace Pharmacy.Application;

public sealed record CreateCategory(string Name) : IRequest<Either<CategoryError, Category>>;

internal sealed class CreateCategoryValidator : AbstractValidator<CreateCategory>
{
    public CreateCategoryValidator() =>
        RuleFor(command => command.Name).NotEmpty().MaximumLength(255);
}

internal sealed class CreateCategoryHandler(ICategoryRepository categories, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCategory, Either<CategoryError, Category>>
{
    public async Task<Either<CategoryError, Category>> Handle(CreateCategory request, CancellationToken ct)
    {
        try
        {
            if (await categories.NameExistsAsync(request.Name, ct))
            {
                return new CategoryError.AlreadyExists(request.Name);
            }

            var category = Category.New(request.Name);
            categories.Add(category);
            await unitOfWork.SaveAsync(ct);
            return category;
        }
        catch (DuplicateValueException)
        {
            return new CategoryError.AlreadyExists(request.Name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new CategoryError.Unhandled(ex);
        }
    }
}
