using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api;
using Pharmacy.Domain;
using Pharmacy.Tests.Common;
using Pharmacy.Tests.Data;
using Shouldly;

namespace Pharmacy.Tests.Integration;

public sealed partial class MedicineTests(PharmacyFactory factory)
    : IntegrationTest(factory), IClassFixture<PharmacyFactory>
{
    private readonly Category _painRelief = PharmacyData.Category();
    private readonly Category _coldCare = PharmacyData.Category("Cold care");
    private readonly Category _children = PharmacyData.Category("Children");
    private Medicine _existing = null!;
    private Medicine _other = null!;

    protected override Task SeedAsync()
    {
        Db.Categories.AddRange(_painRelief, _coldCare, _children);
        _existing = PharmacyData.Medicine("Paracetamol", _painRelief, _coldCare);
        _other = PharmacyData.Medicine("Ibuprofen", _painRelief);
        Db.Medicines.AddRange(_existing, _other);
        Db.Attachments.Add(PharmacyData.Attachment(_existing));
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Lists_medicines_with_their_categories()
    {
        using var response = await Client.GetAsync("/medicines");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var items = (await response.Content.ReadFromJsonAsync<MedicineResponse[]>()).ShouldNotBeNull();
        items.Length.ShouldBe(2);
        var medicine = items.Single(item => item.Id == _existing.Id.Value);
        medicine.Title.ShouldBe(_existing.Title);
        medicine.Categories.Select(category => category.Name).Order().ShouldBe(new[] { "Cold care", "Pain relief" });
        medicine.Attributes.Dosage.ShouldBe("500 mg");
    }

    [Fact]
    public async Task Persists_medicine_links_and_json_attributes_and_notifies()
    {
        var request = NewRequest() with
        {
            CategoryIds = [_painRelief.Id.Value, _coldCare.Id.Value, _painRelief.Id.Value],
            Attributes = new AttributesDto("Capsule", null, "Example")
        };

        using var response = await Client.PostAsJsonAsync("/medicines", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = (await response.Content.ReadFromJsonAsync<MedicineDetailsResponse>()).ShouldNotBeNull();
        var saved = await ReloadAsync(created.Id);
        saved.Title.ShouldBe(request.Title);
        saved.Description.ShouldBe(request.Description);
        saved.CreatedAt.Kind.ShouldBe(DateTimeKind.Utc);
        saved.UpdatedAt.ShouldBeNull();
        AttributesDto.FromDomain(saved.Attributes).ShouldBe(request.Attributes);
        saved.CategoryLinks.Select(link => link.CategoryId.Value).Order()
            .ShouldBe(new[] { _painRelief.Id.Value, _coldCare.Id.Value }.Order());

        var type = await Db.Database.SqlQuery<string>(
            $"""SELECT pg_typeof(attributes)::text AS "Value" FROM medicines WHERE id = {created.Id}""").SingleAsync();
        type.ShouldBe("jsonb");

        var notification = Factory.Notifications.Sent.Single();
        notification.Id.ShouldBe(saved.Id);
        notification.Title.ShouldBe(saved.Title);
    }

    [Fact]
    public async Task Creates_medicine_without_optional_attributes()
    {
        using var response = await Client.PostAsJsonAsync("/medicines", NewRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = (await response.Content.ReadFromJsonAsync<MedicineDetailsResponse>()).ShouldNotBeNull();
        var saved = await ReloadAsync(created.Id);
        AttributesDto.FromDomain(saved.Attributes).ShouldBe(new AttributesDto(null, null, null));
    }

    [Fact]
    public async Task Reports_all_unknown_categories_without_creating_or_notifying()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var request = NewRequest() with { CategoryIds = [first, _painRelief.Id.Value, second, first] };

        using var response = await Client.PostAsJsonAsync("/medicines", request);

        await HttpAssertions.MissingCategoriesAsync(response, first, second);
        (await Db.Medicines.CountAsync()).ShouldBe(2);
        Factory.Notifications.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rejects_duplicate_title()
    {
        var request = NewRequest() with { Title = _existing.Title };

        using var response = await Client.PostAsJsonAsync("/medicines", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Db.Medicines.CountAsync()).ShouldBe(2);
        Factory.Notifications.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Invalid_medicine_returns_validation_problem()
    {
        var request = NewRequest() with { Title = "ab", Description = " ", CategoryIds = [] };

        using var response = await Client.PostAsJsonAsync("/medicines", request);

        await HttpAssertions.ValidationProblemAsync(response, "Input.Title");
        await HttpAssertions.ValidationProblemAsync(response, "Input.Description");
        await HttpAssertions.ValidationProblemAsync(response, "Input.CategoryIds");
        Factory.Notifications.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Empty_category_id_returns_validation_problem()
    {
        using var response = await Client.PostAsJsonAsync("/medicines", NewRequest() with { CategoryIds = [Guid.Empty] });

        await HttpAssertions.ValidationProblemAsync(response, "Input.CategoryIds[0]");
    }

    private CreateMedicineRequest NewRequest() =>
        new("Vitamin C", "Vitamin supplement.", [_painRelief.Id.Value], null);

    private Task<Medicine> ReloadAsync(Guid id) =>
        Db.Medicines.AsNoTracking().Include(medicine => medicine.CategoryLinks)
            .SingleAsync(medicine => medicine.Id == new MedicineId(id));
}
