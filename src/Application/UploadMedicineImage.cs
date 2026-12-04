using FluentValidation;
using LanguageExt;
using MediatR;
using Pharmacy.Domain;

namespace Pharmacy.Application;

public sealed record UploadMedicineImage(MedicineId Id, string OriginalName, Stream Content, long Length)
    : IRequest<Either<MedicineError, Attachment>>
{
    public const long MaximumFileSize = 10 * 1024 * 1024;
}

internal sealed class UploadMedicineImageValidator : AbstractValidator<UploadMedicineImage>
{
    public UploadMedicineImageValidator()
    {
        RuleFor(command => command.Id).NotNull().NotEqual(MedicineId.Empty());
        RuleFor(command => command.OriginalName).Cascade(CascadeMode.Stop)
            .NotEmpty().MaximumLength(255)
            .Must(name => !name.Contains('/') && !name.Contains('\\') && !name.Any(char.IsControl))
            .WithMessage("The file name must not contain path separators or control characters.");
        RuleFor(command => command.OriginalName).Must(HasSafeExtension)
            .WithMessage("The extension can contain up to 16 ASCII letters or digits.");
        RuleFor(command => command.Length).InclusiveBetween(1, UploadMedicineImage.MaximumFileSize);
    }

    private static bool HasSafeExtension(string? name)
    {
        var extension = Path.GetExtension(name);
        return string.IsNullOrEmpty(extension) ||
            (extension.Length <= 17 && extension.Skip(1).All(char.IsAsciiLetterOrDigit));
    }
}

internal sealed class UploadMedicineImageHandler(
    IMedicineRepository medicines, IAttachmentRepository attachments, IFileStorage files, IUnitOfWork unitOfWork)
    : IRequestHandler<UploadMedicineImage, Either<MedicineError, Attachment>>
{
    public async Task<Either<MedicineError, Attachment>> Handle(UploadMedicineImage request, CancellationToken ct)
    {
        string? storedPath = null;

        try
        {
            return await unitOfWork.InTransactionAsync(async () =>
            {
                var found = await medicines.FindAsync(request.Id, ct);
                return await found.Match(
                    async medicine =>
                    {
                        var attachment = Attachment.New(medicine.Id, request.OriginalName);
                        attachments.Add(attachment);
                        await unitOfWork.SaveAsync(ct);

                        var path = $"{medicine.Id.Value}/{attachment.Id.Value}{Path.GetExtension(attachment.OriginalName)}";
                        await files.StoreAsync(path, request.Content, ct);
                        storedPath = path;

                        return (Either<MedicineError, Attachment>)attachment;
                    },
                    () => Task.FromResult<Either<MedicineError, Attachment>>(new MedicineError.NotFound(request.Id)));
            }, ct);
        }
        catch (Exception ex)
        {
            if (storedPath is not null)
            {
                try
                {
                    await files.DeleteAsync(storedPath, CancellationToken.None);
                }
                catch (Exception cleanupError)
                {
                    return new MedicineError.Unhandled(new AggregateException(ex, cleanupError));
                }
            }

            if (ex is OperationCanceledException)
            {
                throw;
            }

            return new MedicineError.Unhandled(ex);
        }
    }
}
