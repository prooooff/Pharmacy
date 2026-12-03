namespace Pharmacy.Domain;

public sealed class Category
{
    public CategoryId Id { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private Category() { }

    public static Category New(string name) =>
        new() { Id = CategoryId.New(), Name = name, CreatedAt = DateTime.UtcNow };
}
