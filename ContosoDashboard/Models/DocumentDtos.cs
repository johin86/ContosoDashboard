namespace ContosoDashboard.Models;

public sealed record DocumentUploadRequest(string Title, string? Description, string Category, int? ProjectId, int? TaskId, IReadOnlyList<string> Tags);
public sealed record DocumentFileResult(string FileName, bool Success, string? Error, int? DocumentId);
public sealed record PagedDocuments(IReadOnlyList<Document> Items, int Page, int PageSize, int TotalCount);
public sealed record DocumentMetadataUpdate(string? Title, string? Description, string? Category, IReadOnlyList<string>? Tags);
public sealed record DocumentShareRequest(int? RecipientUserId, string? RecipientTeamKey);
public sealed record DocumentReport(IReadOnlyDictionary<string, int> UploadedTypes, IReadOnlyList<KeyValuePair<string, int>> ActiveUploaders, IReadOnlyList<DocumentActivity> AccessPatterns);
