using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api;
using Shouldly;

namespace Pharmacy.Tests.Integration;

public sealed partial class MedicineTests
{
    [Fact]
    public async Task Updates_details_and_resynchronizes_categories()
    {
        var request = UpdateRequest();
        using var response = await Client.PutAsJsonAsync("/medicines", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<MedicineDetailsResponse>()).ShouldNotBeNull();
        body.Id.ShouldBe(_existing.Id.Value);
        var saved = await ReloadAsync(body.Id);
        saved.Title.ShouldBe(request.Title);
        saved.Description.ShouldBe(request.Description);
        saved.CreatedAt.ShouldBe(_existing.CreatedAt, TimeSpan.FromMilliseconds(1));
        var updated = saved.UpdatedAt.ShouldNotBeNull();
        updated.Kind.ShouldBe(DateTimeKind.Utc);
        updated.ShouldBeGreaterThanOrEqualTo(saved.CreatedAt);
        AttributesDto.FromDomain(saved.Attributes).ShouldBe(request.Attributes);

        var linkedIds = await Db.MedicineCategories.Where(link => link.MedicineId == _existing.Id)
            .Select(link => link.CategoryId).AsNoTracking().ToListAsync();
        linkedIds.Select(id => id.Value).Order().ShouldBe(new[] { _painRelief.Id.Value, _children.Id.Value }.Order());
        Factory.Notifications.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Updating_with_same_title_can_clear_attributes()
    {
        var request = UpdateRequest() with { Title = _existing.Title, Attributes = null };
        using var response = await Client.PutAsJsonAsync("/medicines", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var saved = await ReloadAsync(_existing.Id.Value);
        AttributesDto.FromDomain(saved.Attributes).ShouldBe(new AttributesDto(null, null, null));
    }

    [Fact]
    public async Task Updating_with_unknown_category_leaves_previous_state_intact()
    {
        var missing = Guid.NewGuid();
        var request = UpdateRequest() with { CategoryIds = [_children.Id.Value, missing] };
        using var response = await Client.PutAsJsonAsync("/medicines", request);

        await HttpAssertions.MissingCategoriesAsync(response, missing);
        var saved = await ReloadAsync(_existing.Id.Value);
        saved.Title.ShouldBe(_existing.Title);
        saved.Description.ShouldBe(_existing.Description);
        saved.UpdatedAt.ShouldBeNull();
        AttributesDto.FromDomain(saved.Attributes).ShouldBe(AttributesDto.FromDomain(_existing.Attributes));
        saved.CategoryLinks.Select(link => link.CategoryId.Value).Order()
            .ShouldBe(new[] { _painRelief.Id.Value, _coldCare.Id.Value }.Order());
    }

    [Fact]
    public async Task Updating_unknown_medicine_returns_not_found()
    {
        using var response = await Client.PutAsJsonAsync("/medicines", UpdateRequest() with { Id = Guid.NewGuid() });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Updating_to_another_medicines_title_returns_conflict()
    {
        using var response = await Client.PutAsJsonAsync("/medicines", UpdateRequest() with { Title = _other.Title });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReloadAsync(_existing.Id.Value)).Title.ShouldBe(_existing.Title);
    }

    [Fact]
    public async Task Updating_with_empty_id_returns_validation_problem()
    {
        using var response = await Client.PutAsJsonAsync("/medicines", UpdateRequest() with { Id = Guid.Empty });

        await HttpAssertions.ValidationProblemAsync(response, "Id");
    }

    [Fact]
    public async Task Deletes_medicine_and_cascades_links_and_attachments()
    {
        using var response = await Client.DeleteAsync($"/medicines/{_existing.Id.Value}");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await Db.Medicines.AnyAsync(medicine => medicine.Id == _existing.Id)).ShouldBeFalse();
        (await Db.MedicineCategories.AnyAsync(link => link.MedicineId == _existing.Id)).ShouldBeFalse();
        (await Db.Attachments.AnyAsync(attachment => attachment.MedicineId == _existing.Id)).ShouldBeFalse();
        (await Db.Categories.CountAsync()).ShouldBe(3);
    }

    [Fact]
    public async Task Deleting_unknown_medicine_returns_not_found()
    {
        using var response = await Client.DeleteAsync($"/medicines/{Guid.NewGuid()}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Deleting_with_empty_route_id_returns_validation_problem()
    {
        using var response = await Client.DeleteAsync($"/medicines/{Guid.Empty}");

        await HttpAssertions.ValidationProblemAsync(response, "Id");
    }

    private UpdateMedicineRequest UpdateRequest() =>
        new(_existing.Id.Value, "Paracetamol Forte", "Updated medicine details.",
            [_painRelief.Id.Value, _children.Id.Value], new AttributesDto("Syrup", "200 mg", null));
}
