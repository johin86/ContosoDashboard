using Microsoft.Extensions.Configuration;

namespace ContosoDashboard.Services;

public sealed class LocalFileStorageService(IConfiguration configuration) : IFileStorageService
{
    private string Root => configuration["DocumentStorage:Root"]
        ?? Path.Combine(AppContext.BaseDirectory, "AppData", "uploads");

    public async Task<string> SaveAsync(Stream content, string originalFileName, int ownerUserId, int? projectId, CancellationToken cancellationToken = default)
    {
        var segment = projectId.HasValue ? $"projects/{projectId}" : $"users/{ownerUserId}";
        var directory = Path.Combine(Root, segment);
        Directory.CreateDirectory(directory);
        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var relative = Path.Combine(segment, Guid.NewGuid().ToString("N") + extension).Replace('\\', '/');
        var fullPath = Resolve(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(output, cancellationToken);
        return relative;
    }

    public Task<Stream?> OpenAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var full = Resolve(relativePath);
        if (!File.Exists(full)) return Task.FromResult<Stream?>(null);
        Stream stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var full = Resolve(relativePath);
        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default)
        => Task.FromResult(File.Exists(Resolve(relativePath)));

    private string Resolve(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        var fullRoot = Path.GetFullPath(Root);
        var full = Path.GetFullPath(Path.Combine(fullRoot, normalized));
        if (!full.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new InvalidOperationException("Invalid storage path.");
        return full;
    }
}
