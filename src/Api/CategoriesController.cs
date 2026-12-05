using MediatR;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Application;
using Pharmacy.Domain;

namespace Pharmacy.Api;

[ApiController]
[Route("categories")]
public sealed class CategoriesController(ISender sender, ICategoryQueries categories, ILogger<CategoriesController> logger)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCategoryRequest request, CancellationToken ct)
    {
        var result = await sender.Send(request.ToCommand(), ct);
        return result.Match<IActionResult>(
            category => CreatedAtAction(nameof(Get), new { id = category.Id.Value }, CategoryResponse.FromDomain(category)),
            error => error.ToHttp(logger));
    }

    [HttpGet("{id}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty)
        {
            ModelState.AddModelError(nameof(id), "Id must be a non-empty GUID.");
            return ValidationProblem(ModelState);
        }

        var categoryId = new CategoryId(id);
        var result = await categories.FindAsync(categoryId, ct);
        return result.Match<IActionResult>(
            category => Ok(CategoryResponse.FromDomain(category)),
            () => new CategoryError.NotFound(categoryId).ToHttp(logger));
    }
}
