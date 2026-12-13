using Microsoft.EntityFrameworkCore;
using ContosoDashboard.Data;
using ContosoDashboard.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using ContosoDashboard.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Add authentication state provider for Blazor
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();

// Configure Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure Mock Authentication (Cookie-based for training purposes)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/logout";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// Add authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Employee", policy => policy.RequireRole("Employee", "TeamLead", "ProjectManager", "Administrator"));
    options.AddPolicy("TeamLead", policy => policy.RequireRole("TeamLead", "ProjectManager", "Administrator"));
    options.AddPolicy("ProjectManager", policy => policy.RequireRole("ProjectManager", "Administrator"));
    options.AddPolicy("Administrator", policy => policy.RequireRole("Administrator"));
});

// Register application services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddSingleton<IFileStorageService, LocalFileStorageService>();
builder.Services.AddSingleton<IMalwareScanner, LocalMalwareScanner>();

// Add HttpContextAccessor for accessing user claims
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Initialize database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        context.Database.EnsureCreated(); // For development - use migrations in production
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred creating the database.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    // Use HSTS even in development for training purposes
    app.UseHsts();
}

// Add security headers
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    
    // Content Security Policy for Blazor Server
    context.Response.Headers["Content-Security-Policy"] = 
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://cdn.jsdelivr.net; " +
        "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; " +
        "font-src 'self' https://cdn.jsdelivr.net; " +
        "img-src 'self' data: https:; " +
        "connect-src 'self' wss: ws:;";
    
    await next();
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Enable authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

static int? CurrentUserId(HttpContext context)
{
    var value = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    return int.TryParse(value, out var id) ? id : null;
}

app.MapGet("/api/documents/reports", async (HttpContext context, IDocumentService documents, CancellationToken ct) =>
{
    var userId = CurrentUserId(context);
    if (userId is null) return Results.Unauthorized();
    var report = await documents.ReportAsync(userId.Value, ct);
    return report is null ? Results.Forbid() : Results.Ok(report);
}).RequireAuthorization();

app.MapGet("/api/documents", async (HttpContext context, IDocumentService documents, string? scope, int? projectId, string? category, string? query, string? sort, int page = 1, int pageSize = 25, CancellationToken ct = default) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    var result = await documents.SearchAsync(userId.Value, scope ?? "mine", projectId, category, query, sort, page, pageSize, ct);
    return Results.Ok(result);
}).RequireAuthorization();

app.MapPost("/api/documents", async (HttpContext context, IDocumentService documents, CancellationToken ct) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    var form = await context.Request.ReadFormAsync(ct);
    var title = form["title"].ToString(); var category = form["category"].ToString();
    int? projectId = int.TryParse(form["projectId"], out var pid) ? pid : null;
    int? taskId = int.TryParse(form["taskId"], out var tid) ? tid : null;
    var tags = form["tags"].Select(x => x!).ToList();
    var files = new List<(string, string, Stream)>();
    foreach (var uploaded in form.Files)
    {
        var memory = new MemoryStream(); await uploaded.CopyToAsync(memory, ct); memory.Position = 0;
        files.Add((uploaded.FileName, uploaded.ContentType ?? "application/octet-stream", memory));
    }
    var request = new ContosoDashboard.Models.DocumentUploadRequest(title, form["description"].ToString(), category, projectId, taskId, tags);
    var result = await documents.UploadAsync(userId.Value, request, files, ct);
    return Results.Ok(result);
}).DisableAntiforgery().RequireAuthorization();

app.MapGet("/api/documents/{documentId:int}/download", async (int documentId, HttpContext context, IDocumentService documents, IFileStorageService storage, ApplicationDbContext db, CancellationToken ct) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    if (!await documents.CanAccessAsync(userId.Value, documentId, ct)) { await documents.RecordActivityAsync(userId.Value, documentId, "Download", "Failure", "Not authorized", ct); return Results.Forbid(); }
    var document = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.DocumentId == documentId, ct);
    if (document is null) return Results.NotFound();
    var stream = await storage.OpenAsync(document.FilePath, ct); if (stream is null) return Results.NotFound();
    await documents.RecordActivityAsync(userId.Value, documentId, "Download", "Success", null, ct);
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Content-Disposition"] = $"attachment; filename*=UTF-8''{Uri.EscapeDataString(document.FileName)}";
    return Results.Stream(stream, document.FileType);
}).RequireAuthorization();

app.MapGet("/api/documents/{documentId:int}/preview", async (int documentId, HttpContext context, IDocumentService documents, IFileStorageService storage, ApplicationDbContext db, CancellationToken ct) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    if (!await documents.CanAccessAsync(userId.Value, documentId, ct)) { await documents.RecordActivityAsync(userId.Value, documentId, "Preview", "Failure", "Not authorized", ct); return Results.Forbid(); }
    var document = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.DocumentId == documentId, ct);
    if (document is null) return Results.NotFound();
    if (document.FileType != "application/pdf" && document.FileType != "image/jpeg" && document.FileType != "image/png") return Results.NotFound();
    var stream = await storage.OpenAsync(document.FilePath, ct); if (stream is null) return Results.NotFound();
    await documents.RecordActivityAsync(userId.Value, documentId, "Preview", "Success", null, ct);
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Content-Disposition"] = "inline";
    return Results.Stream(stream, document.FileType);
}).RequireAuthorization();

app.MapPatch("/api/documents/{documentId:int}", async (int documentId, HttpContext context, DocumentMetadataUpdate update, IDocumentService documents, CancellationToken ct) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    var result = await documents.UpdateAsync(userId.Value, documentId, update, ct);
    return result.Success ? Results.NoContent() : Results.Json(new { error = result.Error }, statusCode: result.Error == "Not authorized." ? 403 : 400);
}).RequireAuthorization();

app.MapPost("/api/documents/{documentId:int}/replace", async (int documentId, HttpContext context, IDocumentService documents, CancellationToken ct) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    var form = await context.Request.ReadFormAsync(ct); var file = form.Files.GetFile("file");
    if (file is null) return Results.BadRequest();
    await using var memory = new MemoryStream(); await file.CopyToAsync(memory, ct); memory.Position = 0;
    var result = await documents.ReplaceAsync(userId.Value, documentId, file.FileName, file.ContentType ?? "application/octet-stream", memory, ct);
    return result.Success ? Results.NoContent() : Results.Json(new { error = result.Error }, statusCode: result.Error == "Not authorized." ? 403 : 400);
}).DisableAntiforgery().RequireAuthorization();

app.MapPost("/api/documents/{documentId:int}/shares", async (int documentId, HttpContext context, DocumentShareRequest share, IDocumentService documents, CancellationToken ct) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    var result = await documents.ShareAsync(userId.Value, documentId, share, ct);
    return result.Success ? Results.Created($"/api/documents/{documentId}", null) : Results.Json(new { error = result.Error }, statusCode: result.Error == "Not authorized." ? 403 : 400);
}).RequireAuthorization();

app.MapDelete("/api/documents/{documentId:int}", async (int documentId, HttpContext context, IDocumentService documents, CancellationToken ct) =>
{
    var userId = CurrentUserId(context); if (userId is null) return Results.Unauthorized();
    var result = await documents.DeleteAsync(userId.Value, documentId, ct);
    return result.Success ? Results.NoContent() : Results.Json(new { error = result.Error }, statusCode: result.Error == "Not authorized." ? 403 : 404);
}).RequireAuthorization();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
