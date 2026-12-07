using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api;
using Pharmacy.Domain;
using Pharmacy.Tests.Common;
using Pharmacy.Tests.Data;
using Shouldly;

namespace Pharmacy.Tests.Integration;

public sealed class CategoryTests(PharmacyFactory factory) : IntegrationTest(factory), IClassFixture<PharmacyFactory>
{
    private readonly Category _existing = PharmacyData.Category();

    protected override Task SeedAsync()
    {
        Db.Categories.Add(_existing);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Creates_category_and_persists_it()
    {
        using var response = await Client.PostAsJsonAsync("/categories", new CreateCategoryRequest("Vitamins"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var category = (await response.Content.ReadFromJsonAsync<CategoryResponse>()).ShouldNotBeNull();
        response.Headers.Location!.AbsolutePath.ShouldBe($"/categories/{category.Id}");
        var row = await Db.Categories.AsNoTracking().SingleAsync(item => item.Id == new CategoryId(category.Id));
        row.Name.ShouldBe("Vitamins");
        row.CreatedAt.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Rejects_duplicate_name()
    {
        using var response = await Client.PostAsJsonAsync("/categories", new CreateCategoryRequest(_existing.Name));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Db.Categories.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Invalid_name_returns_validation_problem()
    {
        using var response = await Client.PostAsJsonAsync("/categories", new CreateCategoryRequest(" "));

        await HttpAssertions.ValidationProblemAsync(response, "Name");
    }

    [Fact]
    public async Task Gets_existing_category()
    {
        using var response = await Client.GetAsync($"/categories/{_existing.Id.Value}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var category = (await response.Content.ReadFromJsonAsync<CategoryResponse>()).ShouldNotBeNull();
        category.Id.ShouldBe(_existing.Id.Value);
        category.Name.ShouldBe(_existing.Name);
        category.CreatedAt.ShouldBe(_existing.CreatedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Returns_not_found_for_unknown_category()
    {
        using var response = await Client.GetAsync($"/categories/{Guid.NewGuid()}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("invalid")]
    public async Task Invalid_route_id_returns_validation_problem(string id)
    {
        using var response = await Client.GetAsync($"/categories/{id}");

        await HttpAssertions.ValidationProblemAsync(response, "id");
    }
}
