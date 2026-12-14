using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Contracts.Services;
using Fashire.Modules.Portfolio.Services;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fashire.Host.Api.Controllers;

[ApiController]
[Route("api/designers")]
[Tags("2. Designers & Portfolio")]
public sealed class DesignersController(DesignerCatalogService catalog, ContractService contracts, ICurrentUser me) : ControllerBase
{
    /// <summary>Catalog: promoted (boost) designers first, then PRO, then by skill score.</summary>
    [HttpGet, AllowAnonymous]
    public Task<List<DesignerCardDto>> Catalog([FromQuery] string? search, [FromQuery] string? city, [FromQuery] string? tag,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        catalog.GetCatalogAsync(search, city, tag, page, Math.Clamp(pageSize, 1, 100), ct);

    /// <summary>Public practical portfolio (verified works first) and skill rating.</summary>
    [HttpGet("{id:guid}"), AllowAnonymous]
    public async Task<ActionResult> Profile(Guid id, CancellationToken ct) => (await catalog.GetProfileAsync(id, ct)).ToActionResult();

    /// <summary>Client reviews (ratings) of the designer.</summary>
    [HttpGet("{id:guid}/reviews"), AllowAnonymous]
    public Task<List<ReviewDto>> Reviews(Guid id, CancellationToken ct) => contracts.GetDesignerReviewsAsync(id, ct);

    [HttpPut("me"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> UpdateMe(UpdateDesignerProfileRequest req, CancellationToken ct) =>
        (await catalog.UpdateMyProfileAsync(me.Id, req, ct)).ToActionResult();
}

[ApiController]
[Route("api/portfolio")]
[Tags("2. Designers & Portfolio")]
public sealed class PortfolioController(PortfolioService portfolio, ICurrentUser me) : ControllerBase
{
    public sealed class UploadPortfolioForm
    {
        public IFormFile File { get; set; } = default!;
        public string Title { get; set; } = "";
        public string? Description { get; set; }
    }

    /// <summary>Uploads a portfolio image (aiStatus=Pending); a background Vision AI job adds tags (#eskiz, #lekala, #3d…) and sends "PortfolioItemUpdated".</summary>
    [HttpPost, Authorize(Roles = Roles.Designer), Consumes("multipart/form-data")]
    [RequestSizeLimit(PortfolioService.MaxImageBytes + 1_000_000)]
    public async Task<ActionResult> Upload([FromForm] UploadPortfolioForm form, CancellationToken ct)
    {
        await using var stream = form.File.OpenReadStream();
        var file = new UploadFile(stream, form.File.FileName, form.File.ContentType, form.File.Length);
        return (await portfolio.UploadAsync(me.Id, file, form.Title, form.Description, ct)).ToActionResult(StatusCodes.Status201Created);
    }

    [HttpGet("designer/{designerId:guid}"), AllowAnonymous]
    public Task<List<PortfolioItemDto>> ByDesigner(Guid designerId, CancellationToken ct) => portfolio.GetByDesignerAsync(designerId, ct);

    [HttpGet("my"), Authorize(Roles = Roles.Designer)]
    public Task<List<PortfolioItemDto>> Mine(CancellationToken ct) => portfolio.GetByDesignerAsync(me.Id, ct);

    [HttpDelete("{id:guid}"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken ct) => (await portfolio.DeleteAsync(me.Id, id, ct)).ToActionResult();
}
