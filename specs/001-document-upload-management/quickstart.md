# Quickstart Validation

## Primitives

- .NET 10 SDK
- SQLite via existing EF Core setup
- Optional local malware executable for scanner validation

```bash
cd /home/ubuntu/projects/sdd-course/ContosoDashboard/ContosoDashboard
dotnet restore
dotnet build
dotnet run
```

Open `http://localhost:5000` and sign in with the mock login. This is training behavior only.

## Validation Scenarios

### Upload

1. Sign in as Ni Kang.
2. Open Documents and select one PDF under 25 MB.
3. Enter a title and `Project Documents`, optionally select the Contoso project.
4. Submit.
5. Verify progress and success, then find the document in My Documents.
6. Repeat with multiple files and verify independent success/failure entries.
7. Upload over-size and unsupported extension fixtures; verify clear per-file rejection.

### Scanner

1. Configure a known local scanner executable.
2. Upload a benign fixture and verify success.
3. Upload a scanner-detected threat fixture or stop/misconfigure the executable.
4. Verify rejection in both cases and confirm no document or downloadable file is exposed.

### Access

1. Sign in as Ni Kang and open his document.
2. Sign in as Floris Kregel and verify same-department team documents are view/download accessible.
3. Verify Floris cannot edit, replace, delete, or share Ni's document without owner/project-manager authority.
4. Sign in as Camille Nicole and verify project-manager access for project documents.
5. Sign in as another department user and call a document download URL directly; verify denial/no content.

### Search and Listing

1. Search title, description, tag, uploader, and project name.
2. Verify unauthorized matches are absent.
3. Apply category/project/date filters and sort in My Documents.
4. Verify a 500+ fixture set remains paged and loads within the target.

### Share

1. As owner, share a document with another employee or team.
2. Verify the recipient sees the notification and the Shared with Me entry.
3. Directly open an unshared document URL as the recipient; verify denial.

### Task and Project Integration

1. Open an authorized task and upload/attach a document.
2. Verify the document's task and project associations.
3. Open the project details and verify the document is visible to project members.

### Dashboard

1. Upload or share documents.
2. Reload Dashboard.
3. Verify at most five most-recent authorized documents and the document count.

### Delete and Replace

1. Owner updates metadata and replaces the file.
2. Verify old metadata and file remain unchanged until the replacement is complete.
3. Delete as owner; verify confirmation, file removal, share removal, and audit event.
4. As project manager, delete a project document; verify denial for unrelated project documents.

### Audit Report

1. Perform upload/download/delete/share actions.
2. Sign in as administrator and open report data.
3. Verify upload types, active uploaders, access patterns, actor, document, action, and time.
4. Verify non-administrators cannot access report endpoints.

## Automated Validation

The implementation is not complete until relevant tests pass:

```bash
dotnet test ContosoDashboard.UnitTests/ContosoDashboard.UnitTests.csproj
dotnet test ContosoDashboard.IntegrationTests/ContosoDashboard.IntegrationTests.csproj
dotnet build ContosoDashboard/ContosoDashboard.csproj
```

## Implementation Validation Status

- Automated unit and integration suites pass in the repository.
- The performance fixture validates a 500-document authorized list/search result with a 100-item page bound.
- Interactive browser scenarios require starting the application and selecting the mock users; scanner
  scenarios also require a configured local executable. These environment-dependent manual checks
  remain the operator's responsibility and must not be interpreted as production validation.
