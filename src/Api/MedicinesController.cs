using MediatR;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Application;
using Pharmacy.Domain;

namespace Pharmacy.Api;

[ApiController]
[Route("medicines")]
public sealed class MedicinesController(ISender sender, IMedicineQueries medicines, ILogger<MedicinesController> logger)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<MedicineResponse[]>(StatusCodes.Status200OK)]
    public async Task<MedicineResponse[]> List(CancellationToken ct) =>
        (await medicines.ListAsync(ct)).Select(MedicineResponse.FromDomain).ToArray();

    [HttpPost]
    [ProducesResponseType<MedicineDetailsResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateMedicineRequest request, CancellationToken ct)
    {
        var result = await sender.Send(request.ToCommand(), ct);
        return result.Match<IActionResult>(
            medicine => StatusCode(StatusCodes.Status201Created, MedicineDetailsResponse.FromDomain(medicine)),
            error => error.ToHttp(logger));
    }

    [HttpPut]
    [ProducesResponseType<MedicineDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(UpdateMedicineRequest request, CancellationToken ct)
    {
        var result = await sender.Send(request.ToCommand(), ct);
        return result.Match<IActionResult>(
            medicine => Ok(MedicineDetailsResponse.FromDomain(medicine)),
            error => error.ToHttp(logger));
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new DeleteMedicine(new MedicineId(id)), ct);
        return result.Match<IActionResult>(_ => NoContent(), error => error.ToHttp(logger));
    }

    [HttpPost("{id}/images")]
    [Consumes("multipart/form-data")]
    [RequestFormLimits(MultipartBodyLengthLimit = 12 * 1024 * 1024)]
    [ProducesResponseType<AttachmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Upload(Guid id, [FromForm] ImageUploadRequest request, CancellationToken ct)
    {
        var file = request.File!;
        await using var content = file.OpenReadStream();
        var result = await sender.Send(new UploadMedicineImage(new MedicineId(id), file.FileName, content, file.Length), ct);
        return result.Match<IActionResult>(
            attachment => StatusCode(StatusCodes.Status201Created, AttachmentResponse.FromDomain(attachment)),
            error => error.ToHttp(logger));
    }
}
