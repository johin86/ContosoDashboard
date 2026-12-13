# Implementation Plan: Document Upload and Management

**Branch**: `001-document-upload-management` | **Date**: 2026-12-13 | **Spec**: `/specs/001-document-upload-management/spec.md`
**Input**: Feature specification and stakeholder requirements

## Summary

Add a layered document repository to the existing ASP.NET Core 10 / Blazor Server application. The implementation will use EF Core SQLite for document metadata and shares, a replaceable local filesystem storage abstraction, a fail-closed local malware scanner abstraction, and service-level authorization for every document operation. Blazor pages will provide upload, browsing, search, task/project integration, sharing, and dashboard/report views. Authorized download and preview will be served through authenticated HTTP endpoints outside `wwwroot`.

## Technical Context

**Language/Version**: C# / ASP.NET Core 10  
**Primary Dependencies**: Blazor Server, Entity Framework Core 10 SQLite, Bootstrap 5.3, Bootstrap Icons  
**Storage**: SQLite metadata plus local filesystem under `AppData/uploads`; storage and scanner behind application interfaces  
**Testing**: No test project exists; add xUnit test projects for service and integration boundaries, plus a build gate  
**Target Platform**: Local/offline Blazor Server training application  
**Project Type**: Single web application  
**Performance Goals**: 25 MB upload in <=30 seconds; lists <=500 records in <=2 seconds; search <=2 seconds; preview <=3 seconds  
**Constraints**: Offline, mock authentication, SQLite, no cloud SDK/runtime dependency, files outside `wwwroot`, server-side authorization required  
**Scale/Scope**: Training-scale users and data; bounded lists/search pages; no storage quotas or external collaboration

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Gate | Status | Evidence |
|---|---|---|
| Training scope truthful | PASS | Plan preserves mock-cookie authentication and explicitly labels local storage/scanning as training behavior. |
| Server authorization | PASS | `DocumentService` and download/preview endpoints must authorize ownership, project, share, department/team, role, and administrator constraints. |
| Offline-first | PASS | SQLite, local filesystem, and a local process-backed scanner require no cloud runtime dependency. |
| Replaceable infrastructure | PASS | `IFileStorageService` and `IMalwareScanner` are application-owned abstractions registered through DI. |
| Layered design | PASS | Razor presentation -> document service -> EF Core/file infrastructure; authorization remains in the service. |
| Data integrity | PASS | Fail-closed scan, staged storage, database transaction, rollback, GUID filenames, and append-only activity chain. |
| Verification | PASS | Add unit tests for authorization/scanner/storage and integration tests for upload/download/database boundaries. |

### Post-Design Constitution Re-check

- PASS: The design remains in the existing fictional training application and documents mock authentication/local storage as training behavior.
- PASS: Protected HTTP and service operations have explicit authorization rules; team-lead management permissions are narrower than team-lead view/download permissions.
- PASS: No cloud runtime dependency or provider call is introduced. The storage and scanner interfaces isolate replaceable local implementations.
- PASS: Presentation, services, EF Core, and file infrastructure remain separated. Upload/replacement/deletion include compensation and no partial logical record exposure.
- PASS: Test artifacts are planned for success, denial, validation, scanner, rollback, paging, and download/preview boundaries.

## Project Structure

### Documentation (this feature)

```text
specs/001-document-upload-management/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── openapi.yaml
└── tasks.md                 # Created later by /speckit.tasks
```

### Source Code (repository root)

```text
ContosoDashboard/
├── Data/
│   └── ApplicationDbContext.cs
├── Models/
│   ├── Document.cs
│   ├── DocumentShare.cs
│   ├── DocumentTag.cs
│   ├── DocumentActivity.cs
│   └── DocumentTask.cs
├── Services/
│   ├── DocumentService.cs
│   ├── IFileStorageService.cs
│   ├── LocalFileStorageService.cs
│   ├── IMalwareScanner.cs
│   └── LocalMalwareScanner.cs
├── Pages/
│   ├── Documents.razor
│   ├── DocumentUpload.razor
│   ├── ProjectDetails.razor       # add project document section
│   ├── TaskDetails.razor          # add document attachment section
│   └── Index.razor                # add recent documents/count
└── Program.cs                     # DI and authorized file endpoints

tests/
├── ContosoDashboard.UnitTests/
└── ContosoDashboard.IntegrationTests/
```

## Architecture

### Presentation

- Add an authenticated Documents page for My Documents, Shared with Me, search, filters, sorting, paging, preview/download actions, metadata editing, replacement, sharing, and deletion.
- Add a dedicated upload component/page reachable from Documents, project details, and task details.
- Update `Index.razor` with up to five recent authorized documents and a document count.
- Update project/task views to show authorized attachments and inherit task/project associations.
- Use `InputFile`, copy `IBrowserFile` streams to `MemoryStream`, clear selected file references, and render independent per-file results.

### Application Services

- `DocumentService` owns validation, authorization, orchestration, notifications, audit recording, search, reporting, and replacement/deletion workflows.
- Every protected operation receives `requestingUserId` and resolves the current user/role and resource membership from EF Core.
- Administrators have audit/report access but normal document access remains ownership/project/share/team-authorized rather than implicit for all content.
- Project managers may upload/delete documents for managed projects. Owners may edit/replace/delete/share own documents.
- Team leads may view/download documents of team members in their existing department authority, but may not edit, replace, delete, or share without owner/project-manager authority.

### Storage

- `IFileStorageService` provides upload, open/download, delete, and existence operations.
- `LocalFileStorageService` writes only below `AppData/uploads`, with runtime configuration for the root.
- Paths are relative and derived from an integer owner ID plus project/personal segment plus a random GUID and validated extension. User names and original filenames are never used in paths.
- A staging file is scanned before it is committed to final storage. Upload and replacement fail closed if scanning is unavailable or unsuccessful.
- Database metadata is saved only after storage commit; storage failure rolls back metadata. Deletion removes access/share records and file in a consistent workflow.

### Malware Scanning

- `IMalwareScanner.ScanAsync(Stream)` returns `Clean`, `Threat`, or `Unavailable/Error`.
- The local implementation invokes a configured executable (for example ClamAV `clamscan`) and rejects if the executable exits for an operational error or does not complete successfully.
- The local implementation is fail closed: detected malware and any unavailable/incomplete/error result reject the file.
- Cloud scanning is not implemented or required.

### Audit and Reporting

- `DocumentActivity` is append-only and stores action, actor, document ID, outcome, timestamp, and details.
- Rows are chained using a SHA-256 record hash with the previous record hash; no update/delete API is exposed for audit rows.
- The reporting endpoint/page returns admin-only aggregate types, uploaders, and access patterns.

### HTTP Contracts

- Minimal API endpoints serve download and preview; every endpoint verifies `DocumentService.CanAccessAsync` before opening bytes.
- No file route uses a user-supplied filename or exposes physical storage paths.
- PDF/image preview responses use safe `Content-Disposition: inline` or `attachment` behavior; preview failures return download fallback.

## Implementation Phases

### Phase 0 - Research

Resolve file/magic validation, local scanner integration, authorization matrix, EF data relationships, replacement transaction strategy, and test conventions in `research.md`.

### Phase 1 - Design

- Add `Document`, `DocumentShare`, `DocumentTag`, `DocumentActivity`, and optional task/document relationship entities.
- Generate `data-model.md`.
- Generate `contracts/openapi.yaml` for document operations.
- Generate `quickstart.md` with setup and validation scenarios.
- Re-evaluate the constitution gate after design.

## Complexity Tracking

No constitution violations are planned. A scanner process abstraction and append-only hash chain are required by explicit fail-closed malware and audit requirements.
