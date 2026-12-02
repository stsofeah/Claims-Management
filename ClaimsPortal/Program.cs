using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(new ClaimStore(builder.Environment.ContentRootPath));
builder.Services.AddCors(options => options.AddPolicy("AngularDevelopment", policy =>
    policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
if (app.Environment.IsDevelopment()) app.UseCors("AngularDevelopment");
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/claims", async (string? status, string? market, string? search, ClaimStore store) =>
{
    var claims = await store.GetAll();
    if (!string.IsNullOrWhiteSpace(status)) claims = claims.Where(c => c.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
    if (!string.IsNullOrWhiteSpace(market)) claims = claims.Where(c => c.Market.Equals(market, StringComparison.OrdinalIgnoreCase)).ToList();
    if (!string.IsNullOrWhiteSpace(search)) claims = claims.Where(c => $"{c.Reference} {c.ClaimantName} {c.PolicyNumber}".Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
    return Results.Ok(claims.OrderByDescending(c => c.CreatedAt));
});
app.MapGet("/api/claims/{id:guid}", async (Guid id, ClaimStore store) =>
{
    var claim = await store.Get(id);
    return claim is null ? Results.NotFound(new { error = "Claim not found." }) : Results.Ok(claim);
});
app.MapGet("/api/track", async (string reference, string email, ClaimStore store) =>
{
    var claim = (await store.GetAll()).FirstOrDefault(c => c.Reference.Equals(reference.Trim(), StringComparison.OrdinalIgnoreCase) && c.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));
    return claim is null ? Results.NotFound(new { error = "We could not find a claim with that reference and email." }) : Results.Ok(claim);
});
app.MapPost("/api/claims", async (CreateClaim request, ClaimStore store) =>
{
    var errors = Validate(request);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var claim = await store.Create(request);
    return Results.Created($"/api/claims/{claim.Id}", claim);
});
app.MapPost("/api/claims/{id:guid}/assign", async (Guid id, AssignClaim request, ClaimStore store) =>
{
    if (string.IsNullOrWhiteSpace(request.Officer)) return Results.BadRequest(new { error = "Officer is required." });
    var result = await store.Transition(id, c =>
    {
        if (c.Status is "Approved" or "Rejected") return "Cannot assign a closed claim; approved and rejected claims are terminal.";
        if (c.Status is not ("Submitted" or "Under review" or "Information required")) return $"Cannot assign a claim with status '{c.Status}'.";
        c.AssignedTo = request.Officer.Trim();
        if (c.Status == "Submitted") c.Status = "Under review";
        c.AddEvent("Assigned", $"Assigned to {c.AssignedTo}.");
        return null;
    });
    if (result.Claim is null) return Results.NotFound(new { error = "Claim not found." });
    return result.Error is not null ? Results.Conflict(new { error = result.Error }) : Results.Ok(result.Claim);
});
app.MapPost("/api/claims/{id:guid}/request-information", async (Guid id, RequestInformation request, ClaimStore store) =>
{
    if (string.IsNullOrWhiteSpace(request.Message)) return Results.BadRequest(new { error = "A message is required." });
    var result = await store.Transition(id, c =>
    {
        if (c.Status != "Under review") return $"Cannot request information while the claim is '{c.Status}'. Only claims under review can be moved to information required.";
        c.Status = "Information required";
        c.InformationRequest = request.Message.Trim();
        c.AddEvent("Information requested", request.Message.Trim());
        return null;
    });
    if (result.Claim is null) return Results.NotFound(new { error = "Claim not found." });
    return result.Error is not null ? Results.Conflict(new { error = result.Error }) : Results.Ok(result.Claim);
});
app.MapPost("/api/claims/{id:guid}/information", async (Guid id, SubmitInformation request, ClaimStore store) =>
{
    if (string.IsNullOrWhiteSpace(request.Message)) return Results.BadRequest(new { error = "Please provide the requested information." });
    var result = await store.Transition(id, c =>
    {
        if (c.Status != "Information required") return $"Cannot submit additional information while the claim is '{c.Status}'.";
        c.Status = c.AssignedTo is null ? "Submitted" : "Under review";
        c.InformationRequest = null;
        c.AddEvent("Information received", request.Message.Trim());
        return null;
    });
    if (result.Claim is null) return Results.NotFound(new { error = "Claim not found." });
    return result.Error is not null ? Results.Conflict(new { error = result.Error }) : Results.Ok(result.Claim);
});
app.MapPost("/api/claims/{id:guid}/decision", async (Guid id, MakeDecision request, ClaimStore store) =>
{
    if (request.Outcome is not ("Approved" or "Rejected")) return Results.BadRequest(new { error = "Outcome must be Approved or Rejected." });
    if (request.Outcome == "Approved" && request.SettlementAmount is null or < 0) return Results.BadRequest(new { error = "Approved claims need a non-negative settlement amount." });
    if (string.IsNullOrWhiteSpace(request.Rationale)) return Results.BadRequest(new { error = "Decision rationale is required." });
    var result = await store.Transition(id, c =>
    {
        if (c.Status != "Under review") return $"Cannot decide a claim while its status is '{c.Status}'. Only claims under review can be approved or rejected.";
        c.Status = request.Outcome;
        c.SettlementAmount = request.Outcome == "Approved" ? request.SettlementAmount : null;
        c.DecisionRationale = request.Rationale.Trim();
        c.AddEvent(request.Outcome, request.Rationale.Trim());
        return null;
    });
    if (result.Claim is null) return Results.NotFound(new { error = "Claim not found." });
    return result.Error is not null ? Results.Conflict(new { error = result.Error }) : Results.Ok(result.Claim);
});
app.MapGet("/api/dashboard", async (ClaimStore store) =>
{
    var all = await store.GetAll();
    var active = all.Where(c => c.Status is not ("Approved" or "Rejected")).ToList();
    var byOfficer = all
        .Where(c => !string.IsNullOrWhiteSpace(c.AssignedTo))
        .GroupBy(c => c.AssignedTo!)
        .Select(g => new
        {
            officer = g.Key,
            openAssigned = g.Count(c => c.Status is not ("Approved" or "Rejected")),
            approved = g.Count(c => c.Status == "Approved"),
            rejected = g.Count(c => c.Status == "Rejected")
        })
        .OrderBy(g => g.officer, StringComparer.Ordinal);
    return Results.Ok(new { total = all.Count, open = active.Count, awaitingInformation = all.Count(c => c.Status == "Information required"), unassigned = active.Count(c => c.AssignedTo is null), estimatedExposure = active.Sum(c => c.EstimatedLoss), approvedThisMonth = all.Count(c => c.Status == "Approved" && c.UpdatedAt >= DateTimeOffset.UtcNow.AddDays(-30)), byStatus = all.GroupBy(c => c.Status).Select(g => new { status = g.Key, count = g.Count() }), byMarket = active.GroupBy(c => c.Market).Select(g => new { market = g.Key, count = g.Count(), exposure = g.Sum(c => c.EstimatedLoss) }), byOfficer });
});
app.Run();

static Dictionary<string, string[]> Validate(CreateClaim r)
{
    var errors = new Dictionary<string, string[]>();
    void Need(string key, string? value) { if (string.IsNullOrWhiteSpace(value)) errors[key] = new[] { "This field is required." }; }
    Need(nameof(r.ClaimantName), r.ClaimantName); Need(nameof(r.Email), r.Email); Need(nameof(r.Market), r.Market); Need(nameof(r.PolicyNumber), r.PolicyNumber); Need(nameof(r.IncidentType), r.IncidentType); Need(nameof(r.Description), r.Description);
    if (!string.IsNullOrWhiteSpace(r.Email) && !System.Net.Mail.MailAddress.TryCreate(r.Email, out _)) errors[nameof(r.Email)] = new[] { "Enter a valid email address." };
    if (!string.IsNullOrWhiteSpace(r.Market) && !new[] { "SG", "MY", "TH", "HK", "AU", "TW" }.Contains(r.Market.Trim().ToUpperInvariant())) errors[nameof(r.Market)] = new[] { "Market must be SG, MY, TH, HK, AU, or TW." };
    if (!string.IsNullOrWhiteSpace(r.IncidentType) && r.IncidentType is not ("Auto" or "Property")) errors[nameof(r.IncidentType)] = new[] { "Incident type must be Auto or Property." };
    if (r.EstimatedLoss < 0) errors[nameof(r.EstimatedLoss)] = new[] { "Estimated loss cannot be negative." };
    if (r.IncidentDate == default) errors[nameof(r.IncidentDate)] = new[] { "Incident date is required." };
    if (r.IncidentDate > DateOnly.FromDateTime(DateTime.UtcNow)) errors[nameof(r.IncidentDate)] = new[] { "Incident date cannot be in the future." };
    return errors;
}

record CreateClaim(string ClaimantName, string Email, string Market, string PolicyNumber, string IncidentType, DateOnly IncidentDate, string Description, decimal EstimatedLoss);
record AssignClaim(string Officer);
record RequestInformation(string Message);
record SubmitInformation(string Message);
record MakeDecision(string Outcome, decimal? SettlementAmount, string Rationale);

sealed class Claim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Reference { get; set; } = "";
    public string ClaimantName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Market { get; set; } = "";
    public string PolicyNumber { get; set; } = "";
    public string IncidentType { get; set; } = "";
    public DateOnly IncidentDate { get; set; }
    public string Description { get; set; } = "";
    public decimal EstimatedLoss { get; set; }
    public decimal? SettlementAmount { get; set; }
    public string Status { get; set; } = "Submitted";
    public string? AssignedTo { get; set; }
    public string? InformationRequest { get; set; }
    public string? DecisionRationale { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ClaimEvent> Timeline { get; set; } = new();
    public void AddEvent(string title, string detail) { UpdatedAt = DateTimeOffset.UtcNow; Timeline.Add(new(title, detail, UpdatedAt)); }
}
record ClaimEvent(string Title, string Detail, DateTimeOffset At);

sealed class ClaimStore
{
    readonly SemaphoreSlim gate = new(1, 1);
    readonly string path;
    List<Claim>? cache;
    static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public ClaimStore(string contentRoot) => path = Path.Combine(contentRoot, "data", "claims.json");
    async Task<List<Claim>> Load() => cache ??= File.Exists(path) ? JsonSerializer.Deserialize<List<Claim>>(await File.ReadAllTextAsync(path), json) ?? new() : Seed();
    async Task Save(List<Claim> claims) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); await File.WriteAllTextAsync(path, JsonSerializer.Serialize(claims, json)); }
    public async Task<List<Claim>> GetAll() { await gate.WaitAsync(); try { return (await Load()).Select(c => JsonSerializer.Deserialize<Claim>(JsonSerializer.Serialize(c, json), json)!).ToList(); } finally { gate.Release(); } }
    public async Task<Claim?> Get(Guid id) => (await GetAll()).FirstOrDefault(c => c.Id == id);
    public async Task<Claim> Create(CreateClaim r)
    {
        await gate.WaitAsync(); try { var all = await Load(); var c = new Claim { Reference = $"CL-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}", ClaimantName = r.ClaimantName.Trim(), Email = r.Email.Trim(), Market = r.Market.Trim().ToUpperInvariant(), PolicyNumber = r.PolicyNumber.Trim(), IncidentType = r.IncidentType, IncidentDate = r.IncidentDate, Description = r.Description.Trim(), EstimatedLoss = r.EstimatedLoss }; c.AddEvent("Claim submitted", "Your claim has been received and is awaiting review."); all.Add(c); await Save(all); return c; } finally { gate.Release(); }
    }
    public async Task<(Claim? Claim, string? Error)> Transition(Guid id, Func<Claim, string?> transition)
    {
        await gate.WaitAsync();
        try
        {
            var claim = (await Load()).FirstOrDefault(c => c.Id == id);
            if (claim is null) return (null, null);
            var error = transition(claim);
            if (error is not null) return (claim, error);
            await Save(cache!);
            return (claim, null);
        }
        finally { gate.Release(); }
    }
    static List<Claim> Seed()
    {
        var now = DateTimeOffset.UtcNow;
        var rows = new[] { ("CL-261101-1042", "Maya Tan", "SG", "Auto", "Under review", "A. Rahman", 12500m), ("CL-261102-2088", "Daniel Lim", "MY", "Property", "Information required", "S. Wong", 28000m), ("CL-261103-3107", "Priya Nair", "TH", "Auto", "Submitted", (string?)null, 8400m), ("CL-261104-4511", "Ethan Lee", "HK", "Property", "Approved", "A. Rahman", 15600m), ("CL-261105-5992", "Noor Aziz", "MY", "Auto", "Under review", "S. Wong", 6100m) };
        return rows.Select((r, i) => { var c = new Claim { Reference = r.Item1, ClaimantName = r.Item2, Email = $"{r.Item2.ToLowerInvariant().Replace(' ', '.')}@example.test", Market = r.Item3, PolicyNumber = $"POL-{4100+i}", IncidentType = r.Item4, IncidentDate = DateOnly.FromDateTime(now.AddDays(-i-2).UtcDateTime), Description = "Sample claim for local assessment walkthrough.", Status = r.Item5, AssignedTo = r.Item6, EstimatedLoss = r.Item7, SettlementAmount = r.Item5 == "Approved" ? 14200m : null, CreatedAt = now.AddDays(-i-1), UpdatedAt = now.AddDays(-i) }; c.Timeline.Add(new("Claim submitted", "Claim received.", c.CreatedAt)); return c; }).ToList();
    }
}
