using System.Security.Cryptography;
using System.Text;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using Microsoft.EntityFrameworkCore;

namespace ContosoDashboard.Services;

public interface IDocumentService
{
    Task<PagedDocuments> SearchAsync(int requestingUserId, string scope, int? projectId, string? category, string? query, string? sort, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentFileResult>> UploadAsync(int requestingUserId, DocumentUploadRequest request, IReadOnlyList<(string FileName, string ContentType, Stream Content)> files, CancellationToken ct = default);
    Task<bool> CanAccessAsync(int userId, int documentId, CancellationToken ct = default);
    Task<bool> CanManageAsync(int userId, int documentId, CancellationToken ct = default);
    Task<bool> CanDeleteAsync(int userId, int documentId, CancellationToken ct = default);
    Task<Document?> GetAsync(int requestingUserId, int documentId, CancellationToken ct = default);
    Task<(bool Success, string? Error)> UpdateAsync(int userId, int documentId, DocumentMetadataUpdate update, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ReplaceAsync(int userId, int documentId, string fileName, string contentType, Stream content, CancellationToken ct = default);
    Task<(bool Success, string? Error)> DeleteAsync(int userId, int documentId, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ShareAsync(int userId, int documentId, DocumentShareRequest share, CancellationToken ct = default);
    Task<DocumentReport?> ReportAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<Document>> RecentAsync(int userId, CancellationToken ct = default);
    Task RecordActivityAsync(int userId, int? documentId, string action, string outcome, string? details = null, CancellationToken ct = default);
}

public sealed class DocumentService(ApplicationDbContext db, IFileStorageService storage, IMalwareScanner scanner) : IDocumentService
{
    private static readonly HashSet<string> Categories = new(StringComparer.OrdinalIgnoreCase)
        { "Project Documents", "Team Resources", "Personal Files", "Reports", "Presentations", "Other" };

    private static readonly Dictionary<string, string[]> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pdf"] = ["application/pdf"],
        ["txt"] = ["text/plain"],
        ["jpg"] = ["image/jpeg"], ["jpeg"] = ["image/jpeg"], ["png"] = ["image/png"],
        ["doc"] = ["application/msword"],
        ["docx"] = ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
        ["xls"] = ["application/vnd.ms-excel"],
        ["xlsx"] = ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"],
        ["ppt"] = ["application/vnd.ms-powerpoint"],
        ["pptx"] = ["application/vnd.openxmlformats-officedocument.presentationml.presentation"]
    };

    public async Task<PagedDocuments> SearchAsync(int requestingUserId, string scope, int? projectId, string? category, string? query, string? sort, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var baseQuery = db.Documents.Include(d => d.UploadedBy).Include(d => d.Project).Include(d => d.Tags).AsQueryable();
        var ids = await AuthorizedDocumentIdsAsync(requestingUserId, ct);
        var q = baseQuery.Where(d => ids.Contains(d.DocumentId));
        if (scope.Equals("mine", StringComparison.OrdinalIgnoreCase))
            q = q.Where(d => d.UploadedByUserId == requestingUserId);
        if (scope.Equals("shared", StringComparison.OrdinalIgnoreCase))
            q = q.Where(d => d.Shares.Any(s => s.RecipientUserId == requestingUserId));
        if (projectId.HasValue) q = q.Where(d => d.ProjectId == projectId);
        if (!string.IsNullOrWhiteSpace(category)) q = q.Where(d => d.Category == category);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(d => d.Title.ToLower().Contains(term) || (d.Description != null && d.Description.ToLower().Contains(term))
                || d.Tags.Any(t => t.Tag.ToLower().Contains(term)) || d.UploadedBy.DisplayName.ToLower().Contains(term)
                || (d.Project != null && d.Project.Name.ToLower().Contains(term)));
        }
        q = sort?.ToLowerInvariant() switch
        {
            "title" => q.OrderBy(d => d.Title),
            "category" => q.OrderBy(d => d.Category),
            "size" => q.OrderByDescending(d => d.FileSizeBytes),
            _ => q.OrderByDescending(d => d.UploadDateUtc)
        };
        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedDocuments(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<DocumentFileResult>> UploadAsync(int requestingUserId, DocumentUploadRequest request, IReadOnlyList<(string FileName, string ContentType, Stream Content)> files, CancellationToken ct = default)
    {
        var results = new List<DocumentFileResult>();
        foreach (var file in files)
        {
            string? error = null; int? id = null;
            await using var copy = new MemoryStream();
            try
            {
                await file.Content.CopyToAsync(copy, ct); copy.Position = 0;
                error = Validate(request.Title, request.Category, file.FileName, file.ContentType, copy.Length);
                if (error is null) { copy.Position = 0; error = ValidateSignature(file.FileName, file.ContentType, copy); }
                if (error is null) error = await ValidateAssociationAsync(requestingUserId, request.ProjectId, request.TaskId, ct);
                if (error is null)
                {
                    copy.Position = 0;
                    var scan = await scanner.ScanAsync(copy, ct);
                    if (scan != ScanResult.Clean) error = scan == ScanResult.Threat ? "The file was rejected as malicious." : "Malware scanner unavailable.";
                }
                if (error is not null) { await AddActivityAsync(requestingUserId, null, "Upload", "Failure", error, ct); results.Add(new(file.FileName, false, error, null)); continue; }

                copy.Position = 0;
                var relative = await storage.SaveAsync(copy, file.FileName, requestingUserId, request.ProjectId, ct);
                try
                {
                    await using var tx = await db.Database.BeginTransactionAsync(ct);
                    var now = DateTime.UtcNow;
                    var document = new Document
                    {
                        Title = request.Title.Trim(), Description = request.Description?.Trim(), Category = request.Category.Trim(),
                        ProjectId = request.ProjectId, TaskId = request.TaskId, UploadedByUserId = requestingUserId,
                        UploadDateUtc = now, LastModifiedUtc = now, FileName = file.FileName, FileType = file.ContentType,
                        FileSizeBytes = copy.Length, FilePath = relative
                    };
                    db.Documents.Add(document); await db.SaveChangesAsync(ct);
                    foreach (var tag in request.Tags.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(20))
                        db.DocumentTags.Add(new DocumentTag { DocumentId = document.DocumentId, Tag = tag[..Math.Min(tag.Length, 100)] });
                    await db.SaveChangesAsync(ct);
                    await AddActivityAsync(requestingUserId, document.DocumentId, "Upload", "Success", null, ct);
                    await tx.CommitAsync(ct); id = document.DocumentId;
                }
                catch
                {
                    await storage.DeleteAsync(relative, ct);
                    throw;
                }
                results.Add(new(file.FileName, true, null, id));
            }
            catch (Exception ex) { await AddActivityAsync(requestingUserId, null, "Upload", "Failure", ex.GetType().Name, ct); results.Add(new(file.FileName, false, "Upload could not be completed.", null)); }
        }
        return results;
    }

    public async Task<bool> CanAccessAsync(int userId, int documentId, CancellationToken ct = default)
        => (await AuthorizedDocumentIdsAsync(userId, ct)).Contains(documentId);

    public async Task<bool> CanManageAsync(int userId, int documentId, CancellationToken ct = default)
    {
        var document = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.DocumentId == documentId, ct);
        return document?.UploadedByUserId == userId;
    }

    public async Task<bool> CanDeleteAsync(int userId, int documentId, CancellationToken ct = default)
    {
        var document = await db.Documents.AsNoTracking().Include(d => d.Project).FirstOrDefaultAsync(d => d.DocumentId == documentId, ct);
        if (document is null) return false;
        if (document.UploadedByUserId == userId) return true;
        return document.ProjectId.HasValue && await IsProjectManagerAsync(userId, document.ProjectId.Value, ct);
    }

    public async Task<Document?> GetAsync(int requestingUserId, int documentId, CancellationToken ct = default)
    {
        if (!await CanAccessAsync(requestingUserId, documentId, ct)) return null;
        return await db.Documents.Include(d => d.Tags).Include(d => d.UploadedBy).FirstOrDefaultAsync(d => d.DocumentId == documentId, ct);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(int userId, int documentId, DocumentMetadataUpdate update, CancellationToken ct = default)
    {
        if (!await CanManageAsync(userId, documentId, ct)) return (false, "Not authorized.");
        var d = await db.Documents.Include(d => d.Tags).FirstOrDefaultAsync(d => d.DocumentId == documentId, ct);
        if (d is null) return (false, "Document not found.");
        if (update.Title is not null) { var title = update.Title.Trim(); if (title.Length is < 1 or > 255) return (false, "Invalid title."); d.Title = title; }
        if (update.Description is not null) { if (update.Description.Length > 2000) return (false, "Invalid description."); d.Description = update.Description.Trim(); }
        if (update.Category is not null) { if (!Categories.Contains(update.Category)) return (false, "Invalid category."); d.Category = update.Category; }
        if (update.Tags is not null)
        {
            db.DocumentTags.RemoveRange(d.Tags);
            foreach (var tag in update.Tags.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(20))
                if (tag.Length <= 100) db.DocumentTags.Add(new DocumentTag { DocumentId = d.DocumentId, Tag = tag });
        }
        d.LastModifiedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); await AddActivityAsync(userId, documentId, "Update", "Success", null, ct);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ReplaceAsync(int userId, int documentId, string fileName, string contentType, Stream content, CancellationToken ct = default)
    {
        if (!await CanManageAsync(userId, documentId, ct)) return (false, "Not authorized.");
        var d = await db.Documents.FirstOrDefaultAsync(x => x.DocumentId == documentId, ct); if (d is null) return (false, "Document not found.");
        await using var copy = new MemoryStream(); await content.CopyToAsync(copy, ct); copy.Position = 0;
        var error = Validate(d.Title, d.Category, fileName, contentType, copy.Length);
        if (error is null) { copy.Position = 0; error = ValidateSignature(fileName, contentType, copy); }
        if (error is null) { copy.Position = 0; var scan = await scanner.ScanAsync(copy, ct); if (scan != ScanResult.Clean) error = "File rejected or scanner unavailable."; }
        if (error is not null) { await AddActivityAsync(userId, documentId, "Replace", "Failure", error, ct); return (false, error); }
        copy.Position = 0; var oldPath = d.FilePath;
        var newPath = await storage.SaveAsync(copy, fileName, userId, d.ProjectId, ct);
        try
        {
            d.FileName = fileName; d.FileType = contentType; d.FileSizeBytes = copy.Length; d.FilePath = newPath; d.LastModifiedUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct); await AddActivityAsync(userId, documentId, "Replace", "Success", null, ct);
            await storage.DeleteAsync(oldPath, ct); return (true, null);
        }
        catch { await storage.DeleteAsync(newPath, ct); await AddActivityAsync(userId, documentId, "Replace", "Failure", "Database failure", ct); return (false, "Replacement could not be committed."); }
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int userId, int documentId, CancellationToken ct = default)
    {
        if (!await CanDeleteAsync(userId, documentId, ct)) { await AddActivityAsync(userId, documentId, "Delete", "Failure", "Not authorized", ct); return (false, "Not authorized."); }
        var d = await db.Documents.Include(x => x.Shares).Include(x => x.Tags).FirstOrDefaultAsync(x => x.DocumentId == documentId, ct);
        if (d is null) return (false, "Document not found.");
        var path = d.FilePath;
        db.DocumentShares.RemoveRange(d.Shares); db.DocumentTags.RemoveRange(d.Tags); db.Documents.Remove(d);
        await db.SaveChangesAsync(ct); await storage.DeleteAsync(path, ct); await AddActivityAsync(userId, documentId, "Delete", "Success", null, ct);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ShareAsync(int userId, int documentId, DocumentShareRequest share, CancellationToken ct = default)
    {
        if (!await CanManageAsync(userId, documentId, ct)) return (false, "Not authorized.");
        var hasUser = share.RecipientUserId.HasValue;
        var hasTeam = !string.IsNullOrWhiteSpace(share.RecipientTeamKey);
        if (hasUser == hasTeam) return (false, "Exactly one recipient is required.");
        if (share.RecipientUserId is int recipient)
        {
            if (!await db.Users.AnyAsync(u => u.UserId == recipient, ct)) return (false, "Recipient not found.");
            if (await db.DocumentShares.AnyAsync(s => s.DocumentId == documentId && s.RecipientUserId == recipient, ct)) return (true, null);
            db.DocumentShares.Add(new DocumentShare { DocumentId = documentId, RecipientUserId = recipient, SharedByUserId = userId });
        }
        else
        {
            var key = share.RecipientTeamKey!.Trim();
            if (await db.DocumentShares.AnyAsync(s => s.DocumentId == documentId && s.RecipientTeamKey == key, ct)) return (true, null);
            db.DocumentShares.Add(new DocumentShare { DocumentId = documentId, RecipientTeamKey = key, SharedByUserId = userId });
        }
        await db.SaveChangesAsync(ct); await AddActivityAsync(userId, documentId, "Share", "Success", null, ct);
        return (true, null);
    }

    public async Task<DocumentReport?> ReportAsync(int userId, CancellationToken ct = default)
    {
        var actor = await db.Users.FindAsync([userId], ct); if (actor?.Role != UserRole.Administrator) return null;
        var docs = await db.Documents.Include(d => d.UploadedBy).ToListAsync(ct);
        var types = docs.GroupBy(d => d.FileType).ToDictionary(g => g.Key, g => g.Count());
        var uploaders = docs.GroupBy(d => d.UploadedBy.DisplayName).ToDictionary(g => g.Key, g => g.Count()).OrderByDescending(x => x.Value).Take(10).ToList();
        var access = await db.DocumentActivities.Include(a => a.Actor).Where(a => a.Action == "Download" || a.Action == "Preview").OrderByDescending(a => a.OccurredUtc).Take(100).ToListAsync(ct);
        return new DocumentReport(types, uploaders.Select(x => new KeyValuePair<string, int>(x.Key, x.Value)).ToList(), access);
    }

    public async Task<IReadOnlyList<Document>> RecentAsync(int userId, CancellationToken ct = default)
    {
        var ids = await AuthorizedDocumentIdsAsync(userId, ct);
        return await db.Documents.Include(d => d.UploadedBy).Where(d => ids.Contains(d.DocumentId)).OrderByDescending(d => d.UploadDateUtc).Take(5).ToListAsync(ct);
    }

    public Task RecordActivityAsync(int userId, int? documentId, string action, string outcome, string? details = null, CancellationToken ct = default)
        => AddActivityAsync(userId, documentId, action, outcome, details, ct);

    private string? Validate(string title, string category, string fileName, string contentType, long size)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 255) return "A valid title is required.";
        if (!Categories.Contains(category)) return "A valid category is required.";
        if (size is < 1 or > 25 * 1024 * 1024) return "File size must be between 1 byte and 25 MB.";
        var ext = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
        if (!Types.TryGetValue(ext, out var mimes) || !mimes.Contains(contentType, StringComparer.OrdinalIgnoreCase)) return "Unsupported file type.";
        return null;
    }

    private static string? ValidateSignature(string fileName, string contentType, MemoryStream content)
    {
        var ext = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
        var bytes = content.ToArray();
        var hasPrefix = (params byte[][] prefixes) => prefixes.Any(p => bytes.Length >= p.Length && p.SequenceEqual(bytes.Take(p.Length)));
        if (ext == "pdf") return bytes.Length >= 5 && Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-" ? null : "File signature does not match PDF.";
        if (ext is "jpg" or "jpeg") return bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF ? null : "File signature does not match JPEG.";
        if (ext == "png") return bytes.Length >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 }) ? null : "File signature does not match PNG.";
        if (ext is "doc" or "xls" or "ppt") return bytes.Length >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 0xD0,0xCF,0x11,0xE0,0xA1,0xB1,0x1A,0xE1 }) ? null : "File signature does not match legacy Office format.";
        if (ext is "docx" or "xlsx" or "pptx") return bytes.Length >= 4 && bytes.Take(4).SequenceEqual(new byte[] { 0x50,0x4B,0x03,0x04 }) ? null : "File signature does not match Office Open XML.";
        if (ext == "txt") return Encoding.UTF8.GetString(bytes).All(c => c == '\0' || !char.IsControl(c) || c is '\r' or '\n' or '\t') ? null : "File signature does not match text.";
        return "Unsupported file type.";
    }

    private async Task<string?> ValidateAssociationAsync(int userId, int? projectId, int? taskId, CancellationToken ct)
    {
        if (taskId.HasValue)
        {
            var task = await db.Tasks.FirstOrDefaultAsync(t => t.TaskId == taskId, ct);
            if (task is null) return "Task not found.";
            if (projectId.HasValue && task.ProjectId != projectId) return "Task does not belong to project.";
            projectId = task.ProjectId;
        }
        if (projectId.HasValue && !await CanUploadToProjectAsync(userId, projectId.Value, ct)) return "Project upload not authorized.";
        return null;
    }

    private async Task<bool> IsProjectManagerAsync(int userId, int projectId, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([userId], ct);
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.ProjectId == projectId, ct);
        return user?.Role == UserRole.Administrator || project?.ProjectManagerId == userId;
    }

    private async Task<bool> CanUploadToProjectAsync(int userId, int projectId, CancellationToken ct)
    {
        if (await IsProjectManagerAsync(userId, projectId, ct)) return true;
        return await db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
    }

    private async Task<HashSet<int>> AuthorizedDocumentIdsAsync(int userId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId, ct);
        if (user is null) return [];
        if (user.Role == UserRole.Administrator) return await db.Documents.Select(d => d.DocumentId).ToHashSetAsync(ct);
        var projectIds = await db.ProjectMembers.Where(m => m.UserId == userId).Select(m => m.ProjectId).ToHashSetAsync(ct);
        var managedIds = await db.Projects.Where(p => p.ProjectManagerId == userId).Select(p => p.ProjectId).ToHashSetAsync(ct);
        projectIds.UnionWith(managedIds);
        var directIds = await db.DocumentShares.Where(s => s.RecipientUserId == userId).Select(s => s.DocumentId).ToHashSetAsync(ct);
        var teamIds = await db.DocumentShares.Where(s => s.RecipientTeamKey != null).Select(s => s.RecipientTeamKey!).ToHashSetAsync(ct);
        foreach (var key in teamIds)
            if (string.Equals(key, user.Department, StringComparison.OrdinalIgnoreCase))
                directIds.UnionWith(await db.DocumentShares.Where(s => s.RecipientTeamKey == key).Select(s => s.DocumentId).ToHashSetAsync(ct));
        var ids = await db.Documents.Where(d => d.UploadedByUserId == userId || (d.ProjectId != null && projectIds.Contains(d.ProjectId.Value))
            || directIds.Contains(d.DocumentId)).Select(d => d.DocumentId).ToHashSetAsync(ct);
        if (user.Role == UserRole.TeamLead)
        {
            var teamDocumentIds = await db.Documents.Where(d => d.UploadedBy.Department == user.Department).Select(d => d.DocumentId).ToHashSetAsync(ct);
            ids.UnionWith(teamDocumentIds);
        }
        return ids;
    }

    private async Task AddActivityAsync(int actorId, int? documentId, string action, string outcome, string? details, CancellationToken ct)
    {
        var previous = await db.DocumentActivities.OrderByDescending(a => a.DocumentActivityId).Select(a => a.RecordHash).FirstOrDefaultAsync(ct);
        var now = DateTime.UtcNow;
        var canonical = $"{documentId}|{actorId}|{action}|{outcome}|{details}|{now:O}|{previous}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
        db.DocumentActivities.Add(new DocumentActivity
        {
            DocumentId = documentId, ActorUserId = actorId, Action = action, Outcome = outcome,
            Details = details?.Length > 1000 ? details[..1000] : details,
            OccurredUtc = now, PreviousHash = previous, RecordHash = hash
        });
        await db.SaveChangesAsync(ct);
    }
}
