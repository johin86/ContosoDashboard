# Data Model

## Document

| Field | Type | Rules |
|---|---|---|
| DocumentId | int | Key; generated |
| Title | string(255) | Required; trim; 1-255 characters |
| Description | string(2000)? | Optional |
| Category | string(50) | Required; one of the six specified categories |
| ProjectId | int? | Optional existing Project |
| TaskId | int? | Optional existing Task; must belong to `ProjectId` when both are set |
| UploadedByUserId | int | Required existing owner/uploader |
| UploadDateUtc | DateTime | Required; UTC |
| LastModifiedUtc | DateTime | Required; UTC |
| FileName | string(255) | Original name for display only; never used as storage path |
| FileType | string(255) | Required validated MIME type |
| FileSizeBytes | long | 1-26,214,400 inclusive |
| FilePath | string(1000) | Relative unique GUID-based storage key; unique |

Relationships: owner `User`; optional `Project`; optional `Task`; tags; shares; activities.

Deletion: owner/project-manager authorized; cascade delete tags/shares/task link/access records, delete file, and retain a deletion activity row.

## DocumentShare

| Field | Type | Rules |
|---|---|---|
| DocumentShareId | int | Key |
| DocumentId | int | Required |
| RecipientUserId | int? | Mutually exclusive with team recipient |
| RecipientTeamKey | string(100)? | Training team key; department name is the initial representation |
| SharedByUserId | int | Required owner |
| SharedUtc | DateTime | Required UTC |

Exactly one recipient must be set. A share is re-evaluated against current users/department/project membership. Duplicate user/document/team shares are prevented by unique indexes.

## DocumentTag

| Field | Type | Rules |
|---|---|---|
| DocumentTagId | int | Key |
| DocumentId | int | Required |
| Tag | string(100) | Trimmed; 1-100 characters |

Unique `(DocumentId, Tag)` index.

## DocumentActivity

| Field | Type | Rules |
|---|---|---|
| DocumentActivityId | long | Key |
| DocumentId | int? | Nullable for failed validation before a document exists |
| ActorUserId | int | Required |
| Action | string(50) | Upload, Download, Preview, Update, Replace, Delete, Share |
| Outcome | string(20) | Success or Failure |
| Details | string(1000)? | Safe diagnostic context; no file contents or paths |
| OccurredUtc | DateTime | Required UTC |
| PreviousHash | string(64)? | Previous SHA-256 chain hash |
| RecordHash | string(64) | SHA-256 of canonical record fields and previous hash |

No update/delete service operations. SQLite indexes `(DocumentId, OccurredUtc)` and `(ActorUserId, OccurredUtc)`.

## Document Task Relationship

The `Document.TaskId` is retained as a nullable direct relationship. It is set from task upload context and the project is inherited from the task. If a task is changed or deleted, the relationship is cleared or reject-deleted according to existing referential rules.

## Existing Entities Used

- `User`: owner/uploader, recipient, department, role, notification preferences.
- `Project`: project association and project manager.
- `ProjectMember`: project membership and team authority.
- `TaskItem`: task association and project inheritance.
- `Notification`: document share/project-add notifications. Add `DocumentShare`, `DocumentAdded`, and `DocumentActivity`-related notification types where needed.

## Validation and State Rules

- Required title and category are enforced by service and UI before submission.
- Category must be one of `Project Documents`, `Team Resources`, `Personal Files`, `Reports`, `Presentations`, `Other`.
- File size is <=25 MB.
- Extension and signature/MIME must match an allowlist.
- Scanner must return clean; otherwise no metadata record or downloadable file is exposed.
- Replacement is atomic at the logical-record level.
- Search/list access is bounded and paged.
