using ContosoDashboard.Models;
using ContosoDashboard.Services;
using Microsoft.EntityFrameworkCore;

namespace ContosoDashboard.IntegrationTests;

public sealed class DocumentUploadTests
{
    [Fact]
    public async Task Scanner_threat_rejects_upload_and_creates_no_file_or_metadata()
    {
        var db = TestDbFactory.Create(Guid.NewGuid().ToString("N"));
        db.Users.Add(new User { UserId=20, Email="employee@test.local", DisplayName="Employee", Role=UserRole.Employee });
        await db.SaveChangesAsync();
        var storage = new TempStorage();
        var service = new DocumentService(db, storage, new ThreatScanner());
        var pdf = "%PDF-1.7\nx".Select(c => (byte)c).ToArray();
        await using var stream = new MemoryStream(pdf);
        var result = await service.UploadAsync(20, new("Report",null,"Reports",null,null,[]),
            [("report.pdf","application/pdf",stream)]);
        Assert.False(result[0].Success);
        Assert.Empty(await db.Documents.ToListAsync());
        Assert.Empty(storage.Paths);
    }

    private sealed class ThreatScanner : IMalwareScanner
    { public Task<ScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default) => Task.FromResult(ScanResult.Threat); }
    private sealed class TempStorage : IFileStorageService
    {
        public List<string> Paths {get;}=[];
        public Task<string> SaveAsync(Stream content, string originalFileName, int ownerUserId, int? projectId, CancellationToken cancellationToken = default)
        { var p=Guid.NewGuid().ToString("N")+Path.GetExtension(originalFileName); Paths.Add(p); return Task.FromResult(p); }
        public Task<Stream?> OpenAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult<Stream?>(new MemoryStream());
        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult(Paths.Contains(relativePath));
    }
}
