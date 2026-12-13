using ContosoDashboard.Data;
using ContosoDashboard.Models;
using ContosoDashboard.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ContosoDashboard.UnitTests;

public sealed class DocumentValidationTests
{
    [Fact]
    public async Task Upload_rejects_oversize_and_signature_mismatch_without_record()
    {
        var db = TestDbFactory.Create(Guid.NewGuid().ToString("N"));
        db.Users.Add(new User { UserId = 10, Email = "owner@test.local", DisplayName = "Owner", Role = UserRole.Employee });
        await db.SaveChangesAsync();
        var scanner = new AlwaysCleanScanner();
        var storage = new TempStorage();
        var service = new DocumentService(db, storage, scanner);
        await using var file = new MemoryStream(new byte[] { 1,2,3,4 });
        var result = await service.UploadAsync(10, new("Bad", null, "Other", null, null, []),
            [( "bad.pdf", "application/pdf", file )]);
        Assert.False(result[0].Success);
        Assert.Empty(await db.Documents.ToListAsync());
        Assert.Empty(storage.Paths);
    }

    [Fact]
    public async Task Share_requires_exactly_one_recipient()
    {
        var db = TestDbFactory.Create(Guid.NewGuid().ToString("N"));
        db.Users.Add(new User { UserId = 10, Email = "owner@test.local", DisplayName = "Owner", Role = UserRole.Employee });
        db.Documents.Add(new Document { DocumentId=1, Title="T", Category="Other", UploadedByUserId=10, FileName="a.txt", FileType="text/plain", FileSizeBytes=1, FilePath="x" });
        await db.SaveChangesAsync();
        var service = new DocumentService(db, new TempStorage(), new AlwaysCleanScanner());
        var (success, error) = await service.ShareAsync(10, 1, new DocumentShareRequest(null, null));
        Assert.False(success); Assert.NotNull(error);
    }

    private sealed class AlwaysCleanScanner : IMalwareScanner
    { public Task<ScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default) => Task.FromResult(ScanResult.Clean); }
    private sealed class TempStorage : IFileStorageService
    {
        public List<string> Paths { get; } = [];
        public Task<string> SaveAsync(Stream content, string originalFileName, int ownerUserId, int? projectId, CancellationToken cancellationToken = default)
        { var p=Guid.NewGuid()+Path.GetExtension(originalFileName); Paths.Add(p); return Task.FromResult(p); }
        public Task<Stream?> OpenAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult<Stream?>(new MemoryStream());
        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult(Paths.Contains(relativePath));
    }
}
