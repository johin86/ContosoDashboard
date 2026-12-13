using ContosoDashboard.Models;
using ContosoDashboard.Services;

namespace ContosoDashboard.IntegrationTests;

public sealed class DocumentPerformanceTests
{
    [Fact]
    public async Task Authorized_search_is_bounded_at_100_results()
    {
        var db = TestDbFactory.Create(Guid.NewGuid().ToString("N"));
        db.Users.Add(new User { UserId=30, Email="perf@test.local", DisplayName="Performance User", Role=UserRole.Employee });
        for (var i=1;i<=500;i++)
            db.Documents.Add(new Document { DocumentId=i, Title=$"Document {i}", Category="Other", UploadedByUserId=30,
                FileName=$"{i}.txt", FileType="text/plain", FileSizeBytes=10, FilePath=$"users/30/{i}.txt" });
        await db.SaveChangesAsync();
        var service = new DocumentService(db, new TempStorage(), new CleanScanner());
        var result = await service.SearchAsync(30, "mine", null, null, "Document", "title", 1, 100);
        Assert.Equal(500, result.TotalCount);
        Assert.Equal(100, result.Items.Count);
    }

    private sealed class CleanScanner : IMalwareScanner
    { public Task<ScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default) => Task.FromResult(ScanResult.Clean); }
    private sealed class TempStorage : IFileStorageService
    {
        public Task<string> SaveAsync(Stream content, string originalFileName, int ownerUserId, int? projectId, CancellationToken cancellationToken = default) => Task.FromResult("x");
        public Task<Stream?> OpenAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult<Stream?>(new MemoryStream());
        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
