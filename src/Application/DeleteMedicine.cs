using FluentValidation;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;
using Pharmacy.Domain;

namespace Pharmacy.Application;

public sealed record DeleteMedicine(MedicineId Id) : IRequest<Either<MedicineError, Unit>>;

internal sealed class DeleteMedicineValidator : AbstractValidator<DeleteMedicine>
{
    public DeleteMedicineValidator() =>
        RuleFor(command => command.Id).NotNull().NotEqual(MedicineId.Empty());
}

internal sealed class DeleteMedicineHandler(IMedicineRepository medicines, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteMedicine, Either<MedicineError, Unit>>
{
    public async Task<Either<MedicineError, Unit>> Handle(DeleteMedicine request, CancellationToken ct)
    {
        try
        {
            var found = await medicines.FindAsync(request.Id, ct);
            return await found.Match(
                async medicine =>
                {
                    medicines.Remove(medicine);
                    await unitOfWork.SaveAsync(ct);
                    return (Either<MedicineError, Unit>)default(Unit);
                },
                () => Task.FromResult<Either<MedicineError, Unit>>(new MedicineError.NotFound(request.Id)));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new MedicineError.Unhandled(ex);
        }
    }
}
