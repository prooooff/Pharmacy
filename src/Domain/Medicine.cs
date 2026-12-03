namespace Pharmacy.Domain;

public sealed class Medicine
{
    private readonly List<MedicineCategory> _categoryLinks = [];

    public MedicineId Id { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public MedicineAttributes Attributes { get; private set; } = null!;
    public IReadOnlyCollection<MedicineCategory> CategoryLinks => _categoryLinks.AsReadOnly();

    private Medicine() { }

    public static Medicine New(string title, string description, MedicineAttributes attributes) =>
        new()
        {
            Id = MedicineId.New(),
            Title = title,
            Description = description,
            Attributes = attributes,
            CreatedAt = DateTime.UtcNow
        };

    public void UpdateDetails(string title, string description, MedicineAttributes attributes)
    {
        Title = title;
        Description = description;
        Attributes = attributes;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SyncCategories(IEnumerable<CategoryId> categoryIds)
    {
        var desired = categoryIds.ToHashSet();
        _categoryLinks.RemoveAll(link => !desired.Contains(link.CategoryId));

        var existing = _categoryLinks.Select(link => link.CategoryId).ToHashSet();
        foreach (var id in desired.Except(existing))
        {
            _categoryLinks.Add(MedicineCategory.New(Id, id));
        }
    }
}
