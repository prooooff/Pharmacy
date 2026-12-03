using FluentValidation;
using LanguageExt;
using MediatR;
using Pharmacy.Domain;

namespace Pharmacy.Application;

public sealed record UpdateMedicine(MedicineId Id, MedicineInput Input)
    : IRequest<Either<MedicineError, Medicine>>;

internal sealed class UpdateMedicineValidator : AbstractValidator<UpdateMedicine>
{
    public UpdateMedicineValidator()
    {
        RuleFor(command => command.Id).NotNull().NotEqual(MedicineId.Empty());
        RuleFor(command => command.Input).NotNull().SetValidator(new MedicineInputValidator());
    }
}

internal sealed class UpdateMedicineHandler(
    MedicineWrites writes, IMedicineRepository medicines, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateMedicine, Either<MedicineError, Medicine>>
{
    public async Task<Either<MedicineError, Medicine>> Handle(UpdateMedicine request, CancellationToken ct)
    {
        try
        {
            return await unitOfWork.InTransactionAsync(async () =>
            {
                var found = await medicines.FindAsync(request.Id, ct);
                return await found.Match(
                    medicine => writes.ApplyAsync(request.Input, request.Id, () =>
                    {
                        medicine.UpdateDetails(request.Input.Title, request.Input.Description, request.Input.Attributes);
                        return medicine;
                    }, ct),
                    () => Task.FromResult<Either<MedicineError, Medicine>>(new MedicineError.NotFound(request.Id)));
            }, ct);
        }
        catch (DuplicateValueException)
        {
            return new MedicineError.AlreadyExists(request.Input.Title);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new MedicineError.Unhandled(ex);
        }
    }
}
