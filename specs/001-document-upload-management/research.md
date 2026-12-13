# Phase 0 Research

## 1. Framework and persistence

- **Decision**: Use the existing ASP.NET Core 10 Blazor Server + EF Core SQLite baseline.
- **Rationale**: It matches the constitution and repository conventions, requires no dependency migration, and supports offline operation.
- **Alternatives considered**: Adding an MVC-only API or a separate service project were rejected as unnecessary rewrites for this training application.

## 2. File storage

- **Decision**: Store files below `<content root>/AppData/uploads`, outside `wwwroot`, and expose them only through authorized endpoints.
- **Rationale**: This prevents direct web access and permits application-owned authorization checks. Relative, GUID-based paths keep database values portable.
- **Alternatives considered**: Static-file middleware was rejected because it bypasses resource authorization.

## 3. Upload transaction and replacement

- **Decision**: Scan a staged stream before final storage, save the final file, then insert/update metadata in the database; use a database transaction and compensate by deleting the newly stored file on failure. Replacement keeps the old file and metadata stable until a staged replacement is clean and the database update succeeds, then the old file is removed.
- **Rationale**: This prevents partial records and partial replacement exposure.
- **Alternatives considered**: Saving the file first and then metadata alone can leave orphan files/records; direct same-path overwrite can expose partial updates.

## 4. File validation

- **Decision**: Require both an allowlisted extension and a compatible allowlisted MIME/signature. The initial formats are PDF, DOC/DOCX, XLS/XLSX, PPT/PPTX, TXT, JPEG, and PNG. Legacy `.doc`, `.xls`, `.ppt` use documented OLE signature checks; OOXML formats use ZIP signature plus extension and Office content-type checks. A mismatch is rejected.
- **Rationale**: Extension-only validation is explicitly insufficient in the specification and stakeholder requirements.
- **Alternatives considered**: MIME metadata alone was rejected because browsers and clients can supply incorrect values.

## 5. Local malware scanning

- **Decision**: Introduce `IMalwareScanner` and a process-backed local implementation configured by `MalwareScanner:ExecutablePath` and timeout. `Clean`, `Threat`, and `Error/Unavailable` are distinct outcomes; upload/replacement proceeds only for `Clean`.
- **Rationale**: Fail-closed behavior satisfies FR-007 and the clarified unavailable-scanner rule. The interface makes the implementation replaceable without cloud code in business logic.
- **Alternatives considered**: A bundled scanner package or local “always clean” mock were rejected. No package is present, and a training mock that always succeeds would invalidate the fail-closed requirement.

## 6. Authorization

- **Decision**: Centralize checks in `DocumentService`:
  - Read/download/preview: owner, document project's manager/member, direct user/team share, team lead for same-department users, or administrator.
  - Edit/replace: owner only.
  - Delete: owner or project manager for project documents.
  - Share: owner only.
  - Upload: authenticated employee; project association requires project membership or project-manager authority.
- **Rationale**: The clarification explicitly separates team-lead view/download authority from team-lead management authority, and FR-011 requires service checks.
- **Alternatives considered**: Team-lead role alone was rejected because it could grant cross-department access; department plus existing team/project authority is more consistent with the existing team model.

## 7. Data relationships

- **Decision**: Use integer keys. `Document` has nullable `ProjectId` and `TaskId`, `UploadedByUserId`, relative `FilePath`, text `Category`, text tags through `DocumentTag`, and share rows through `DocumentShare`. `DocumentActivity` is append-only.
- **Rationale**: Integer keys match existing entities; nullable project/task associations cover personal and task documents; joins avoid comma-delimited tags.
- **Alternatives considered**: GUID document keys and JSON tag strings were rejected for inconsistency and weak relational validation.

## 8. Search and paging

- **Decision**: EF queries filter only authorized document IDs and then search title, description, tags, uploader display name, and project name. Results are ordered and paged, default page size 25, max 100.
- **Rationale**: Authorization filtering before/within the query prevents unauthorized search leakage and bounds result work.
- **Alternatives considered**: Loading all documents and filtering in memory was rejected because it can exceed 2-second targets and is more likely to leak implementation data.

## 9. Audit

- **Decision**: Add append-only `DocumentActivity` rows for upload/download/delete/share and failures, with actor, document ID, action, outcome, UTC timestamp, and a SHA-256 hash chain.
- **Rationale**: This gives a tamper-evident local training record and required actor/action/time fields without external services.
- **Alternatives considered**: A mutable ordinary table was rejected because it does not meet the tamper-resistant requirement.

## 10. Testing

- **Decision**: Add xUnit unit tests for authorization, validation, storage rollback, scanner outcomes, and hash-chain audit, and integration tests for EF relationships and authorized download/preview.
- **Rationale**: The project currently has no test project, but constitution V requires acceptance and denial/failure verification.
- **Alternatives considered**: UI-only testing was rejected because it would not verify service and storage boundaries.
