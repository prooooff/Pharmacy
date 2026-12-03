using FluentValidation;
using LanguageExt;
using MediatR;
using Pharmacy.Domain;

namespace Pharmacy.Application;

public sealed record CreateMedicine(MedicineInput Input) : IRequest<Either<MedicineError, Medicine>>;

internal sealed class CreateMedicineValidator : AbstractValidator<CreateMedicine>
{
    public CreateMedicineValidator() =>
        RuleFor(command => command.Input).NotNull().SetValidator(new MedicineInputValidator());
}

internal sealed class CreateMedicineHandler(
    MedicineWrites writes, IMedicineRepository medicines, IMedicineNotification notification)
    : IRequestHandler<CreateMedicine, Either<MedicineError, Medicine>>
{
    public async Task<Either<MedicineError, Medicine>> Handle(CreateMedicine request, CancellationToken ct)
    {
        var input = request.Input;
        try
        {
            var result = await writes.ApplyAsync(input, null, () =>
            {
                var medicine = Medicine.New(input.Title, input.Description, input.Attributes);
                medicines.Add(medicine);
                return medicine;
            }, ct);

            return await result.Match(
                async medicine =>
                {
                    await notification.CreatedAsync(medicine.Id, medicine.Title, ct);
                    return (Either<MedicineError, Medicine>)medicine;
                },
                error => Task.FromResult<Either<MedicineError, Medicine>>(error));
        }
        catch (DuplicateValueException)
        {
            return new MedicineError.AlreadyExists(input.Title);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new MedicineError.Unhandled(ex);
        }
    }
}
