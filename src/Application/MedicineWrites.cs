using LanguageExt;
using Pharmacy.Domain;

namespace Pharmacy.Application;

internal sealed class MedicineWrites(
    IMedicineRepository medicines, ICategoryRepository categories, IUnitOfWork unitOfWork)
{
    public async Task<Either<MedicineError, Medicine>> ApplyAsync(
        MedicineInput input, MedicineId? excluding, Func<Medicine> change, CancellationToken ct)
    {
        var missing = await categories.FindMissingAsync(input.CategoryIds, ct);
        if (missing.Count > 0)
        {
            return new MedicineError.GroupsNotFound(missing);
        }

        if (await medicines.TitleExistsAsync(input.Title, excluding, ct))
        {
            return new MedicineError.AlreadyExists(input.Title);
        }

        var medicine = change();
        medicine.SyncCategories(input.CategoryIds);
        await unitOfWork.SaveAsync(ct);
        return medicine;
    }
}
