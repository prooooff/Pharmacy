using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Shouldly;

namespace Pharmacy.Tests.Integration;

internal static class HttpAssertions
{
    public static async Task ValidationProblemAsync(HttpResponseMessage response, params string[] fields)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>()).ShouldNotBeNull();
        problem.Status.ShouldBe(400);
        foreach (var field in fields)
        {
            problem.Errors.Keys.ShouldContain(key => key.Equals(field, StringComparison.OrdinalIgnoreCase));
        }
    }

    public static async Task MissingCategoriesAsync(HttpResponseMessage response, params Guid[] ids)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("missingCategoryIds").EnumerateArray()
            .Select(element => element.GetGuid()).Order().ShouldBe(ids.Order());
    }
}
