using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application;
using Pharmacy.Domain;
using static LanguageExt.Prelude;

namespace Pharmacy.Infrastructure;

internal sealed class CategoryRepository(PharmacyDbContext db) : ICategoryRepository
{
    public Task<bool> NameExistsAsync(string name, CancellationToken ct) =>
        db.Categories.AnyAsync(category => category.Name == name, ct);

    public async Task<IReadOnlyList<CategoryId>> FindMissingAsync(IReadOnlyList<CategoryId> ids, CancellationToken ct)
    {
        var found = await db.Categories.Where(category => ids.Contains(category.Id))
            .Select(category => category.Id)
            .ToListAsync(ct);
        return ids.Except(found).ToArray();
    }

    public void Add(Category category) => db.Categories.Add(category);
}

internal sealed class MedicineRepository(PharmacyDbContext db) : IMedicineRepository
{
    public async Task<Option<Medicine>> FindAsync(MedicineId id, CancellationToken ct) =>
        Optional(await db.Medicines.Include(medicine => medicine.CategoryLinks)
            .SingleOrDefaultAsync(medicine => medicine.Id == id, ct));

    public Task<bool> TitleExistsAsync(string title, MedicineId? excluding, CancellationToken ct)
    {
        var candidates = db.Medicines.Where(medicine => medicine.Title == title);
        if (excluding is not null)
        {
            candidates = candidates.Where(medicine => medicine.Id != excluding);
        }

        return candidates.AnyAsync(ct);
    }

    public void Add(Medicine medicine) => db.Medicines.Add(medicine);

    public void Remove(Medicine medicine) => db.Medicines.Remove(medicine);
}

internal sealed class AttachmentRepository(PharmacyDbContext db) : IAttachmentRepository
{
    public void Add(Attachment attachment) => db.Attachments.Add(attachment);
}
