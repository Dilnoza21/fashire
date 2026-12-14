using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Contracts.Services;
using Fashire.Modules.Jobs.Matching;
using Fashire.Modules.Jobs.Services;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fashire.Host.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
[Tags("3. Orders & Proposals")]
public sealed class OrdersController(OrderService orders, ProposalService proposals, DesignerMatchingService matching, ICurrentUser me) : ControllerBase
{
    /// <summary>AI: free text (+ optional base64 reference image) → structured TZ with a fashion tech pack draft
    /// (garment, silhouette, fabrics, sizes, quantity, construction details, required work, complexity, price estimate, missing info).</summary>
    [HttpPost("generate-tz"), Authorize(Roles = Roles.Client), RequestSizeLimit(8 * 1024 * 1024)]
    public async Task<ActionResult> GenerateTz(GenerateTzRequest req, CancellationToken ct) => (await orders.GenerateTzAsync(req, ct)).ToActionResult();

    /// <summary>Creates an order. makeUrgentTop=true pins it as SHOSHILINCH: 29 000 so'm / 7 days or 58 000 / 14 days (topDurationDays).</summary>
    [HttpPost, Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> Create(CreateOrderRequest req, CancellationToken ct) =>
        (await orders.CreateAsync(me.Id, req, ct)).ToActionResult(StatusCodes.Status201Created);

    /// <summary>Open orders feed: "SHOSHILINCH/Top" first, then newest.</summary>
    [HttpGet, AllowAnonymous]
    public Task<List<OrderDto>> Feed([FromQuery] string? search, [FromQuery] string? tag, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        orders.GetFeedAsync(me.Role == Roles.Designer ? me.Id : null, search, tag, page, Math.Clamp(pageSize, 1, 100), ct);

    [HttpGet("my"), Authorize(Roles = Roles.Client)]
    public Task<List<OrderDto>> Mine(CancellationToken ct) => orders.GetClientOrdersAsync(me.Id, ct);

    /// <summary>
    /// AI designer matching: the 3 designers best suited to this order, with a 0–100 score, an Uzbek reason, matched skills and up to
    /// 3 most relevant work images. Deterministic portfolio prefilter (top 10) + AI re-ranking (keyword fallback without an API key).
    /// </summary>
    [HttpGet("{id:guid}/matches"), Authorize(Roles = Roles.Client + "," + Roles.Admin)]
    public async Task<ActionResult> Matches(Guid id, CancellationToken ct) =>
        (await matching.GetMatchesAsync(id, me.Id, me.IsAdmin, ct)).ToActionResult();

    [HttpGet("{id:guid}"), AllowAnonymous]
    public async Task<ActionResult> Get(Guid id, CancellationToken ct) =>
        (await orders.GetAsync(id, me.Role == Roles.Designer ? me.Id : null, ct)).ToActionResult();

    [HttpPost("{id:guid}/boost-top"), Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> BoostTop(Guid id, BoostOrderRequest req, CancellationToken ct) =>
        (await orders.BoostTopAsync(me.Id, id, req.Provider, req.DurationDays, ct)).ToActionResult();

    [HttpPost("{id:guid}/cancel"), Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> Cancel(Guid id, CancellationToken ct) => (await orders.CancelAsync(me.Id, id, ct)).ToActionResult();

    /// <summary>Designer applies with price, days and a cover letter (free plan: 5 per month, PRO: unlimited).</summary>
    [HttpPost("{id:guid}/proposals"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> Propose(Guid id, SubmitProposalRequest req, CancellationToken ct) =>
        (await proposals.SubmitAsync(me.Id, id, req, ct)).ToActionResult(StatusCodes.Status201Created);

    /// <summary>Proposals for the client's order: PRO (starred) first.</summary>
    [HttpGet("{id:guid}/proposals"), Authorize(Roles = $"{Roles.Client},{Roles.Admin}")]
    public async Task<ActionResult> Proposals(Guid id, CancellationToken ct) =>
        (await proposals.GetForOrderAsync(me.Id, me.IsAdmin, id, ct)).ToActionResult();
}

[ApiController]
[Route("api/proposals")]
[Authorize]
[Tags("3. Orders & Proposals")]
public sealed class ProposalsController(ProposalService proposals, ContractService contracts, ICurrentUser me) : ControllerBase
{
    [HttpGet("my"), Authorize(Roles = Roles.Designer)]
    public Task<List<ProposalDto>> Mine(CancellationToken ct) => proposals.GetMineAsync(me.Id, ct);

    /// <summary>Client accepts a proposal → escrow contract is created (AwaitingFunding).</summary>
    [HttpPost("{id:guid}/accept"), Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> Accept(Guid id, CancellationToken ct) =>
        (await contracts.AcceptProposalAsync(me.Id, id, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPost("{id:guid}/reject"), Authorize(Roles = Roles.Client)]
    public async Task<ActionResult> Reject(Guid id, CancellationToken ct) => (await proposals.RejectAsync(me.Id, id, ct)).ToActionResult();
}
