# Tasks: Document Upload and Management

**Input**: Design documents from `/specs/001-document-upload-management/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/openapi.yaml

**Organization**: Tasks are grouped by user story so that each increment is independently implementable and testable.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and test tooling

- [X] T001 Create the document feature test directory structure under `tests/ContosoDashboard.UnitTests/` and `tests/ContosoDashboard.IntegrationTests/`
- [X] T002 Add xUnit unit-test and integration-test projects with EF Core SQLite, `Microsoft.AspNetCore.Mvc.Testing`, and WebApplicationFactory dependencies as needed in `tests/`
- [X] T003 [P] Add the test projects to a solution or repository build entry in `ContosoDashboard.sln` and configure test package references
- [X] T004 [P] Configure app settings and fixture locations for local uploads and an optional scanner executable in `ContosoDashboard/appsettings.json` and `ContosoDashboard/appsettings.Development.json`
- [X] T005 [P] Document local training-storage and scanner configuration in `specs/001-document-upload-management/quickstart.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core data, infrastructure, authorization, and API prerequisites required by every user story

**⚠️ CRITICAL**: No user story implementation can begin until this phase is complete

- [X] T006 Add `Document` with the canonical `data-model.md Document.Title`, `Document.Description`, `Document.Category`, `Document.ProjectId`, `Document.TaskId`, `Document.UploadedByUserId`, `Document.UploadDateUtc`, `Document.LastModifiedUtc`, `Document.FileName`, `Document.FileType`, `Document.FileSizeBytes`, and `Document.FilePath` fields and relationships in `ContosoDashboard/Models/Document.cs`
- [X] T007 [P] Add `DocumentShare` with canonical `data-model.md DocumentShare.DocumentId`, `DocumentShare.RecipientUserId`, `DocumentShare.RecipientTeamKey`, `DocumentShare.SharedByUserId`, and `DocumentShare.SharedUtc` fields in `ContosoDashboard/Models/DocumentShare.cs`
- [X] T008 [P] Add `DocumentTag` with canonical `data-model.md DocumentTag.DocumentId` and `DocumentTag.Tag` fields in `ContosoDashboard/Models/DocumentTag.cs`
- [X] T009 [P] Add append-only `DocumentActivity` with canonical `data-model.md DocumentActivity.DocumentId`, `DocumentActivity.ActorUserId`, `DocumentActivity.Action`, `DocumentActivity.Outcome`, `DocumentActivity.Details`, `DocumentActivity.OccurredUtc`, `DocumentActivity.PreviousHash`, and `DocumentActivity.RecordHash` fields in `ContosoDashboard/Models/DocumentActivity.cs`
- [X] T010 Register `Documents`, `DocumentShares`, `DocumentTags`, and `DocumentActivities` DbSets and configure relationships, indexes, cascade/restrict behavior, and unique share/tag constraints in `ContosoDashboard/Data/ApplicationDbContext.cs`
- [X] T011 [P] Extend existing navigation and notification types for document relationships and in-app notifications in `ContosoDashboard/Models/User.cs`, `ContosoDashboard/Models/Notification.cs`, `ContosoDashboard/Models/Project.cs`, and `ContosoDashboard/Models/TaskItem.cs`
- [X] T012 [P] Define `IFileStorageService` operations for staged/final upload, open, delete, and existence plus a relative-path contract in `ContosoDashboard/Services/IFileStorageService.cs`
- [X] T013 [P] Implement local filesystem storage below `AppData/uploads` with GUID-relative keys and cleanup helpers in `ContosoDashboard/Services/LocalFileStorageService.cs`
- [X] T014 [P] Define `IMalwareScanner` and `ScanResult` outcomes (`Clean`, `Threat`, `Error/Unavailable`) in `ContosoDashboard/Services/IMalwareScanner.cs`
- [X] T015 [P] Implement fail-closed process-backed local scanning using `MalwareScanner:ExecutablePath` and timeout in `ContosoDashboard/Services/LocalMalwareScanner.cs`
- [X] T016 Create `IDocumentService` and `DocumentService` application contracts for authorized list/search, upload, metadata, replace, delete, share, access, reports, and activity operations in `ContosoDashboard/Services/DocumentService.cs`
- [X] T017 Implement central service authorization helpers for owner, project manager/member, direct/team share, same-department team-lead, and administrator access in `ContosoDashboard/Services/DocumentService.cs`
- [X] T018 Implement file type/signature validation and canonical category validation against `data-model.md Document.Category`, `Document.FileType`, `Document.FileName`, and `Document.FileSizeBytes` in `ContosoDashboard/Services/DocumentService.cs`
- [X] T019 Implement append-only SHA-256 activity-chain creation with no update/delete API in `ContosoDashboard/Services/DocumentService.cs`
- [X] T020 Register `IDocumentService`, `IFileStorageService`, and `IMalwareScanner` plus storage/scanner configuration in `ContosoDashboard/Program.cs`
- [X] T021 [P] Add shared document DTO/request/result types for upload, paging, metadata, shares, reports, and independent file results in `ContosoDashboard/Models/DocumentDtos.cs`
- [X] T022 [P] Add unit-test fixtures and in-memory/SQLite test infrastructure in `tests/ContosoDashboard.UnitTests/TestDbFactory.cs` and `tests/ContosoDashboard.IntegrationTests/TestDbFactory.cs`

**Checkpoint**: Foundation ready—document entities, storage, scanning, authorization, and test infrastructure are available

---

## Phase 3: User Story 1 - Upload and Securely Store a Document (Priority: P1) 🎯 MVP

**Goal**: Authenticated employees can submit one or more validated files and receive independent, fail-safe upload results.

**Independent Test**: A permitted employee uploads supported complete metadata and finds the document in My Documents; oversize, unsupported, threat, or unavailable-scanner submissions are rejected without orphan records or files.

### Tests for User Story 1

- [X] T023 [P] [US1] Add unit tests for required title/category, category enum, 25 MB limit, extension/signature mismatch, and canonical `data-model.md Document` field constraints in `tests/ContosoDashboard.UnitTests/DocumentValidationTests.cs`
- [X] T024 [P] [US1] Add unit tests for clean, threat, error/unavailable scanner outcomes and staged upload rollback in `tests/ContosoDashboard.UnitTests/DocumentUploadTests.cs`
- [X] T025 [P] [US1] Add integration tests for successful multi-file upload, independent failures, task/project inheritance, and no orphan metadata/file in `tests/ContosoDashboard.IntegrationTests/DocumentUploadTests.cs`
- [X] T026 [P] [US1] Add integration tests for direct unauthorized upload and project/task association denial in `tests/ContosoDashboard.IntegrationTests/DocumentAuthorizationTests.cs`

### Implementation for User Story 1

- [X] T027 [US1] Implement authorized staged upload and compensation in `ContosoDashboard/Services/DocumentService.cs`, preserving canonical `data-model.md Document.DocumentId`, `Document.Title`, `Document.Category`, `Document.FileSizeBytes`, `Document.FileType`, `Document.FileName`, `Document.FilePath`, and UTC metadata rules
- [X] T028 [US1] Implement independent per-file upload processing, per-file success/error results, and DocumentActivity upload outcomes in `ContosoDashboard/Services/DocumentService.cs`
- [X] T029 [US1] Implement upload and progress UI with `InputFile`, `MemoryStream`, selected-file clearing, and required title/category validation in `ContosoDashboard/Pages/DocumentUpload.razor`
- [X] T030 [US1] Add authenticated `POST /api/documents` multipart handling and independent response results in `ContosoDashboard/Program.cs`
- [X] T031 [US1] Wire the upload page/component to project and task contexts and ensure task association inherits `ProjectId` in `ContosoDashboard/Pages/DocumentUpload.razor`
- [X] T032 [P] [US1] Add clear supported type/size/category and training-local scanner guidance to `ContosoDashboard/Pages/DocumentUpload.razor`

**Checkpoint**: US1 is complete—permitted users can securely upload supported files with independent feedback and fail-safe storage

---

## Phase 4: User Story 2 - Find and Access Authorized Documents (Priority: P1)

**Goal**: Authorized users can browse, filter, search, preview, and download documents without leaking unauthorized content.

**Independent Test**: An owner or eligible project/share/team-lead user can locate and access a document, while a direct URL or search query by an unauthorized user returns no content.

### Tests for User Story 2

- [X] T033 [P] [US2] Add unit tests for owner/project/share/team-lead read authorization and denial for team-lead management and removed membership in `tests/ContosoDashboard.UnitTests/DocumentAuthorizationTests.cs`
- [X] T034 [P] [US2] Add unit tests for authorized title/description/tag/uploader/project search and page bounds in `tests/ContosoDashboard.UnitTests/DocumentSearchTests.cs`
- [X] T035 [P] [US2] Add integration tests for paging/filter/sort behavior, direct download/preview denial, and preview fallback in `tests/ContosoDashboard.IntegrationTests/DocumentAccessTests.cs`

### Implementation for User Story 2

- [X] T036 [US2] Implement authorized My Documents, Shared with Me, project scope, filtering, sorting, bounded paging, and search in `ContosoDashboard/Services/DocumentService.cs`
- [X] T037 [US2] Implement the authenticated Documents page for My Documents, Shared with Me, project context, filters, sorting, paging, and actions in `ContosoDashboard/Pages/Documents.razor`
- [X] T038 [US2] Add project-document sections using authorized project document queries in `ContosoDashboard/Pages/ProjectDetails.razor`
- [X] T039 [US2] Implement authenticated `GET /api/documents` search/list handling and `GET /api/documents/{documentId}/download` authorization/content delivery in `ContosoDashboard/Program.cs`
- [X] T040 [US2] Implement authorized PDF/image preview plus download fallback behavior in `ContosoDashboard/Program.cs`
- [X] T041 [US2] Add safe `Content-Disposition` inline/attachment handling and prevent physical-path/user-derived filename exposure in `ContosoDashboard/Program.cs`
- [X] T042 [US2] Record successful and failed download/preview activity for canonical `data-model.md DocumentActivity` action/outcome fields in `ContosoDashboard/Services/DocumentService.cs`
- [X] T043 [P] [US2] Add navigation and training-only mock-authentication labels for the Documents page in `ContosoDashboard/Shared/NavMenu.razor` and `ContosoDashboard/Pages/Documents.razor`

**Checkpoint**: US2 is complete—authorized browsing/search/download/preview work and unauthorized direct access is denied

---

## Phase 5: User Story 3 - Maintain and Share Documents (Priority: P2)

**Goal**: Owners and project managers can maintain documents; sharing creates authorized recipients and notifications.

**Independent Test**: An owner updates or replaces metadata/file and shares with a recipient, while team leads without independent authority and unrelated users receive denial.

### Tests for User Story 3

- [X] T044 [P] [US3] Add unit tests for owner metadata/replacement/share checks and project-manager delete scope in `tests/ContosoDashboard.UnitTests/DocumentMaintenanceTests.cs`
- [X] T045 [P] [US3] Add unit tests for share recipient exclusivity, duplicate prevention, and team/member re-evaluation using canonical `data-model.md DocumentShare` constraints in `tests/ContosoDashboard.UnitTests/DocumentShareTests.cs`
- [X] T046 [P] [US3] Add integration tests for atomic replacement, deletion cleanup, share notifications, and team-lead management denial in `tests/ContosoDashboard.IntegrationTests/DocumentMaintenanceTests.cs`

### Implementation for User Story 3

- [X] T047 [US3] Implement owner-only metadata updates and tag replacement according to `data-model.md Document.Title`, `Document.Description`, `Document.Category`, and `DocumentTag.Tag` constraints in `ContosoDashboard/Services/DocumentService.cs`
- [X] T048 [US3] Implement staged owner-only replacement that keeps old file/metadata stable until clean storage and database commit, then removes the old file in `ContosoDashboard/Services/DocumentService.cs`
- [X] T049 [US3] Implement confirmed owner/project-manager deletion, cascade access cleanup, file removal, and retained deletion activity in `ContosoDashboard/Services/DocumentService.cs`
- [X] T050 [US3] Implement exactly-one-recipient owner sharing and duplicate-share prevention using canonical `data-model.md DocumentShare.RecipientUserId` and `DocumentShare.RecipientTeamKey` rules in `ContosoDashboard/Services/DocumentService.cs`
- [X] T051 [US3] Implement share/project-add in-app notifications and extend notification types in `ContosoDashboard/Services/NotificationService.cs` and `ContosoDashboard/Models/Notification.cs`
- [X] T052 [US3] Add metadata edit, replacement, confirmed delete, and share controls to `ContosoDashboard/Pages/Documents.razor`
- [X] T053 [US3] Implement `PATCH /api/documents/{documentId}`, delete, replace, and share endpoints in `ContosoDashboard/Program.cs` according to `specs/001-document-upload-management/contracts/openapi.yaml`

**Checkpoint**: US3 is complete—authorized maintenance and sharing work while prohibited management remains denied

---

## Phase 6: User Story 4 - Integrate Documents with Tasks and Dashboard (Priority: P2)

**Goal**: Documents appear in task/project context and dashboard activity with inherited associations.

**Independent Test**: A task member uploads or attaches a document and sees it in task/project/dashboard context while notifications reach eligible project/share recipients.

### Tests for User Story 4

- [X] T054 [P] [US4] Add integration tests for task upload, direct task-document inheritance, project visibility, and dashboard authorization in `tests/ContosoDashboard.IntegrationTests/DocumentIntegrationTests.cs`
- [X] T055 [P] [US4] Add unit/integration tests for project-add and share notification eligibility in `tests/ContosoDashboard.UnitTests/DocumentNotificationTests.cs`

### Implementation for User Story 4

- [X] T056 [US4] Add task-document attachment/upload context and project inheritance to `ContosoDashboard/Pages/Tasks.razor` and `ContosoDashboard/Pages/DocumentUpload.razor`
- [X] T057 [US4] Add authorized project document listing/upload controls to `ContosoDashboard/Pages/ProjectDetails.razor`
- [X] T058 [US4] Add up to five authorized recent documents and document count to `ContosoDashboard/Pages/Index.razor`, backed by `ContosoDashboard/Services/DocumentService.cs`
- [X] T059 [US4] Create project-add/share notifications for eligible project members and recipients in `ContosoDashboard/Services/DocumentService.cs`
- [X] T060 [US4] Update existing dashboard and notification navigation labels to include document activity in `ContosoDashboard/Shared/NavMenu.razor` and `ContosoDashboard/Pages/Notifications.razor`

**Checkpoint**: US4 is complete—task/project/dashboard integrations expose only authorized document activity

---

## Phase 7: User Story 5 - Audit Document Activity and Generate Reports (Priority: P3)

**Goal**: Administrators can inspect tamper-resistant document activity summaries without exposing report data to non-administrators.

**Independent Test**: An administrator receives upload-type, active-uploader, and access summaries with correct actor/action/document/time; non-administrators receive denial.

### Tests for User Story 5

- [X] T061 [P] [US5] Add unit tests for SHA-256 previous/record hash chaining and append-only audit behavior in `tests/ContosoDashboard.UnitTests/DocumentActivityTests.cs`
- [X] T062 [P] [US5] Add integration tests for administrator report data and non-administrator report denial in `tests/ContosoDashboard.IntegrationTests/DocumentReportTests.cs`
- [X] T063 [P] [US5] Add integration tests that upload/download/replace/delete/share success and failure produce correct canonical audit rows in `tests/ContosoDashboard.IntegrationTests/DocumentAuditTests.cs`

### Implementation for User Story 5

- [X] T064 [US5] Implement administrator-only report aggregates for uploaded types, active uploaders, and document access patterns in `ContosoDashboard/Services/DocumentService.cs`
- [X] T065 [US5] Implement `GET /api/documents/reports` with authentication and administrator policy enforcement in `ContosoDashboard/Program.cs`
- [X] T066 [US5] Add an administrator-only document activity/report page or report view in `ContosoDashboard/Pages/DocumentReports.razor`
- [X] T067 [US5] Ensure every upload/download/preview/update/replace/delete/share success and failure creates the canonical append-only audit row in `ContosoDashboard/Services/DocumentService.cs`

**Checkpoint**: US5 is complete—administrator reporting and tamper-evident audit coverage are available

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Repository-wide validation, consistency, documentation, and build gates

- [X] T068 [P] Add storage-root, scanner timeout/executable, and training limitation documentation to `README.md`
- [X] T069 [P] Add document feature navigation, icons, responsive Bootstrap layout, and labels in `ContosoDashboard/Shared/NavMenu.razor`
- [X] T070 [P] Add security headers or endpoint response checks for no-store on previews/downloads and no filename/path leakage in `ContosoDashboard/Program.cs`
- [X] T071 Add performance fixtures and validation for 500-document paging/list and authorized search in `tests/ContosoDashboard.IntegrationTests/DocumentPerformanceTests.cs`
- [X] T072 Run unit tests with `dotnet test tests/ContosoDashboard.UnitTests/ContosoDashboard.UnitTests.csproj`
- [X] T073 Run integration tests with `dotnet test tests/ContosoDashboard.IntegrationTests/ContosoDashboard.IntegrationTests.csproj`
- [X] T074 Run the application build gate with `dotnet build ContosoDashboard/ContosoDashboard.csproj`
- [X] T075 Execute the manual scenarios in `specs/001-document-upload-management/quickstart.md` and record pass/fail limitations
- [X] T076 Review `specs/001-document-upload-management/tasks.md` and implementation for every FR and SC, updating any required feature documentation in `README.md` and `specs/001-document-upload-management/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; start immediately
- **Foundational (Phase 2)**: Depends on Phase 1; BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Phase 2
  - P1 US1 and US2 are the MVP delivery pair
  - US3 and US4 follow P1 work
  - US5 is final P3 audit/reporting work
- **Polish (Phase 8)**: Depends on all implemented user stories

### User Story Dependencies

- **US1 (P1)**: Independent after Foundation
- **US2 (P1)**: Independent after Foundation; uses entities and storage created by Foundation
- **US3 (P2)**: Depends on US1 entity/upload behavior and US2 access behavior
- **US4 (P2)**: Depends on US1 upload behavior and existing task/project models
- **US5 (P3)**: Depends on audit activity generation from US1-US3

### Within Each User Story

- Tests are written and run first to demonstrate failures
- Models and services before UI/endpoints
- Storage and scanner behavior before upload orchestration
- Authorization before exposing list/download/preview/search
- Core implementation before integration with task/dashboard/report views

---

## Parallel Execution Examples

### User Story 1

```text
T023, T024, T025, and T026: parallel test work
T027/T028 and T029: service orchestration and upload UI can proceed independently after Foundation
T030 and T032: endpoint and upload guidance can proceed in parallel
```

### User Story 2

```text
T033, T034, and T035: parallel authorization/search/access test work
T036 and T037: service query work and Documents UI can proceed in parallel
T039, T040, and T041: download/preview endpoint implementation tasks can proceed together
```

### User Story 3

```text
T044, T045, and T046: parallel maintenance/share test work
T047, T048, T049, and T050: independent maintenance/share service workflows
T051 and T052: notification and UI integration can proceed in parallel
```

---

## Implementation Strategy

### MVP First (US1 + US2)

1. Complete Phase 1 setup
2. Complete Phase 2 foundational entities, storage, scanner, authorization, and test infrastructure
3. Complete US1 upload and secure storage
4. Stop and validate US1 independently
5. Complete US2 authorized retrieval
6. Stop and validate US1 + US2 before P2/P3 work

### Incremental Delivery

1. Foundation
2. US1 → upload MVP
3. US2 → retrieval MVP
4. US3 → maintenance/sharing
5. US4 → task/dashboard integration
6. US5 → audit/reporting
7. Polish and full validation

### Parallel Team Strategy

- Developer A: Foundation and US1 storage/upload
- Developer B: US2 list/search/download/preview
- Developer C: US3 maintenance/share
- Developer D: US4 integration/dashboard and US5 reports

---

## Notes

- `[P]` means a task touches a different file or independent work with no dependency on incomplete tasks.
- `[US1]` through `[US5]` labels are used only in user-story phases.
- Setup, Foundational, and Polish tasks have no story label.
- Every constrained field in `data-model.md` is cited explicitly in implementing tasks.
- Tests cover success and applicable denial/failure paths per the constitution.
