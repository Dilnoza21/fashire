using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Contracts.Services;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fashire.Host.Api.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
[Tags("4. Escrow contracts")]
public sealed class ContractsController(ContractService contracts, ICurrentUser me) : ControllerBase
{
    public sealed class SubmitWorkForm { public IFormFile File { get; set; } = default!; }

    [HttpGet("my")]
    public Task<List<ContractDto>> Mine(CancellationToken ct) => contracts.GetMineAsync(me.Id, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult> Get(Guid id, CancellationToken ct) => (await contracts.GetAsync(id, me.Id, me.IsAdmin, ct)).ToActionResult();

    /// <summary>Client pays the escrow via Payme/Click (sandbox: confirmed instantly) → Funded.</summary>
    [HttpPost("{id:guid}/fund"), Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> Fund(Guid id, FundContractRequest req, CancellationToken ct) =>
        (await contracts.FundAsync(me.Id, id, req.Provider, ct)).ToActionResult();

    /// <summary>Designer uploads the result → Submitted. Original → private bucket; a Hangfire job then builds the watermarked low-res preview (previewStatus Processing → Ready, "ContractUpdated" event).</summary>
    [HttpPost("{id:guid}/submit"), Authorize(Roles = Roles.Designer), Consumes("multipart/form-data")]
    [RequestSizeLimit(ContractService.MaxDeliverableBytes + 1_000_000)]
    public async Task<ActionResult> Submit(Guid id, [FromForm] SubmitWorkForm form, CancellationToken ct)
    {
        await using var stream = form.File.OpenReadStream();
        var file = new DeliverableFile(stream, form.File.FileName, form.File.ContentType ?? "application/octet-stream", form.File.Length);
        return (await contracts.SubmitAsync(me.Id, id, file, ct)).ToActionResult();
    }

    /// <summary>Client accepts the work (preview must be Ready): 5% (PRO) / 10% commission is kept, the rest goes to the designer balance, Verified Work is added.</summary>
    [HttpPost("{id:guid}/approve"), Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> Approve(Guid id, CancellationToken ct) => (await contracts.ApproveAsync(me.Id, id, ct)).ToActionResult();

    /// <summary>Client rates the designer (1–5) once the contract is Approved.</summary>
    [HttpPost("{id:guid}/review"), Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> Review(Guid id, AddReviewRequest req, CancellationToken ct) =>
        (await contracts.AddReviewAsync(me.Id, id, req, ct)).ToActionResult(StatusCodes.Status201Created);

    /// <summary>Client or designer opens a dispute (from Funded or Submitted).</summary>
    [HttpPost("{id:guid}/dispute")]
    public async Task<ActionResult> Dispute(Guid id, OpenDisputeRequest req, CancellationToken ct) =>
        (await contracts.OpenDisputeAsync(me.Id, id, req, ct)).ToActionResult(StatusCodes.Status201Created);

    /// <summary>Presigned (15 min) link to the original file – only after approval (designer and admin always).</summary>
    [HttpGet("{id:guid}/deliverable")]
    public async Task<ActionResult> Deliverable(Guid id, CancellationToken ct) =>
        (await contracts.GetDeliverableLinkAsync(me.Id, me.IsAdmin, id, ct)).ToActionResult();
}
