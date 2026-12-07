using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api;
using Pharmacy.Tests.Common;
using Pharmacy.Tests.Data;
using Shouldly;

namespace Pharmacy.Tests.Integration;

public sealed class AttachmentTests(PharmacyFactory factory) : IntegrationTest(factory), IClassFixture<PharmacyFactory>
{
    // A one-pixel PNG.
    private static readonly byte[] Image = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a1n0AAAAASUVORK5CYII=");
    private readonly Domain.Medicine _medicine = PharmacyData.Medicine();

    protected override Task SeedAsync()
    {
        Db.Medicines.Add(_medicine);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Upload_persists_attachment_and_stores_the_bytes()
    {
        using var form = FileForm(Image);
        using var response = await Client.PostAsync($"/medicines/{_medicine.Id.Value}/images", form);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var uploaded = (await response.Content.ReadFromJsonAsync<AttachmentResponse>()).ShouldNotBeNull();
        var saved = await Db.Attachments.AsNoTracking().SingleAsync(attachment => attachment.MedicineId == _medicine.Id);
        saved.Id.Value.ShouldBe(uploaded.Id);
        saved.OriginalName.ShouldBe("package.png");
        uploaded.OriginalName.ShouldBe(saved.OriginalName);
        uploaded.MedicineId.ShouldBe(_medicine.Id.Value);

        var path = Path.Combine(Factory.StorageRoot, $"{_medicine.Id.Value}", $"{saved.Id.Value}.png");
        (await File.ReadAllBytesAsync(path)).ShouldBe(Image);
    }

    [Fact]
    public async Task Upload_to_unknown_medicine_returns_not_found()
    {
        using var form = FileForm(Image);
        using var response = await Client.PostAsync($"/medicines/{Guid.NewGuid()}/images", form);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await Db.Attachments.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Empty_file_returns_validation_problem()
    {
        using var form = FileForm([]);
        using var response = await Client.PostAsync($"/medicines/{_medicine.Id.Value}/images", form);

        await HttpAssertions.ValidationProblemAsync(response, "Length");
        (await Db.Attachments.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Missing_form_file_returns_validation_problem()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("none"), "otherField");
        using var response = await Client.PostAsync($"/medicines/{_medicine.Id.Value}/images", form);

        await HttpAssertions.ValidationProblemAsync(response, "File");
    }

    private static MultipartFormDataContent FileForm(byte[] image)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(image);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "package.png");
        return form;
    }
}
