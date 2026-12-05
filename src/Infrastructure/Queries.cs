using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application;
using Pharmacy.Domain;
using static LanguageExt.Prelude;

namespace Pharmacy.Infrastructure;

internal sealed class CategoryQueries(PharmacyDbContext db) : ICategoryQueries
{
    public async Task<Option<Category>> FindAsync(CategoryId id, CancellationToken ct) =>
        Optional(await db.Categories.AsNoTracking().SingleOrDefaultAsync(category => category.Id == id, ct));
}

internal sealed class MedicineQueries(PharmacyDbContext db) : IMedicineQueries
{
    public async Task<IReadOnlyList<Medicine>> ListAsync(CancellationToken ct) =>
        await db.Medicines.AsNoTracking()
            .Include(medicine => medicine.CategoryLinks).ThenInclude(link => link.Category)
            .OrderBy(medicine => medicine.Title)
            .ToListAsync(ct);
}
