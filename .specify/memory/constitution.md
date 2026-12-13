<!--
Sync Impact Report
Version change: Unversioned placeholder → 1.0.0 (initial adoption)
Modified principles: None; the five scaffold placeholders are defined below.
Added principles:
- I. Training Purpose and Truthful Scope
- II. Authorization and Data Isolation
- III. Offline-First and Replaceable Infrastructure
- IV. Layered Design and Data Integrity
- V. Verification and Maintainability
Added sections: Project Constraints; Development Workflow and Quality Gates
Removed sections: None
Follow-up TODOs: Confirm the original ratification date with the project owner.
-->

# ContosoDashboard Constitution

## Core Principles

### I. Training Purpose and Truthful Scope
ContosoDashboard MUST remain clearly identified as a fictional training application and MUST NOT
be represented as production-ready. Documentation and examples MUST distinguish implemented
training behavior from future production guidance. In particular, mock authentication, local-only
services, and cloud-migration paths MUST NOT be described as production identity, deployment, or
integration implementations. This keeps learners and downstream users from mistaking examples or
known limitations for production assurances.

### II. Authorization and Data Isolation
Every protected page and service operation MUST enforce authentication and authorization on the
server before returning or changing protected data. The service layer MUST verify user, role, and
resource membership constraints; hiding controls in the UI is not authorization. Changes to
authorization rules MUST include automated checks for permitted and denied access, including
cross-user/resource access where applicable. These requirements preserve the project's documented
defense-in-depth and IDOR protections.

### III. Offline-First and Replaceable Infrastructure
Core application behavior MUST run locally without cloud services or network-dependent external
services. Infrastructure that may later be replaced, such as persistence, identity, or file storage,
MUST be accessed through application-owned abstractions and dependency injection rather than
provider-specific calls in business logic. A cloud implementation is future guidance unless
explicitly specified and implemented; the training application MUST NOT acquire a runtime cloud
dependency that breaks offline use.

### IV. Layered Design and Data Integrity
Changes MUST preserve clear responsibilities between the Blazor presentation layer, business
services, data access, and domain models. Business rules and access checks belong in services, not
only in components or pages. Data-changing workflows MUST validate inputs and preserve consistent
records when operations fail. For file handling, when implemented, files MUST be stored outside
web-accessible directories, paths MUST be generated independently of user-supplied filenames, and
storage operations MUST use the storage abstraction. These boundaries keep training examples
understandable and make implementations independently replaceable and testable.

### V. Verification and Maintainability
Each behavior change MUST include automated tests for its acceptance criteria and relevant
authorization or data-integrity boundaries. Changes spanning persistence, services, and UI MUST
include appropriate integration-level verification. Before proposing a change, contributors MUST
run the relevant tests and a build, and MUST document any check that could not be run. Code and
documentation MUST remain consistent about known limitations, setup requirements, and implemented
behavior. Prefer the smallest design that satisfies the approved requirements; additional
complexity MUST have a documented need.

## Project Constraints

- The supported training baseline is ASP.NET Core 10, Blazor Server, SQLite with Entity Framework
  Core, and local execution. A change to this baseline or to the offline-first constraint MUST be
  called out in its specification and approved as a project-level decision.
- Authentication is mock authentication for training. Documentation MUST state this limitation;
  no production security guarantee may be inferred from its role, cookie, or authorization examples.
- External integrations and cloud services are not part of the current runtime. Future migration
  guidance MUST remain distinguishable from implemented functionality.
- Project data and examples MUST remain fictional and suitable for an educational repository.

## Development Workflow and Quality Gates

- Feature work MUST be grounded in an agreed specification with observable acceptance criteria.
  Use the repository's Spec Kit sequence to specify, plan, generate tasks, and implement changes;
  update only the artifacts required by the task.
- Plans and implementation MUST identify relevant security, offline-use, data-integrity, and
  maintainability impacts. Changes that alter a documented feature or limitation MUST update the
  relevant documentation in the same change.
- A change is ready for review only after its relevant automated tests and build pass, or the
  author records the unavailable check and reason. Reviewers MUST verify that tests exercise both
  expected success and applicable denial/failure paths.
- A project-level constraint may be changed only through an explicit specification and review that
  explains the training impact, compatibility impact, and required documentation updates.

## Governance

Amendments MUST be proposed as changes to this constitution with a rationale and an impact summary.
The project maintainer or designated course owner MUST review and approve amendments. An amendment
MUST identify affected principles, constraints, specifications, and development guidance; related
artifacts MUST be updated when needed to prevent contradictory instructions. The constitution
takes precedence over conflicting project guidance until formally amended.

The constitution uses semantic versioning. A MAJOR increment marks a backward-incompatible
governance change, removal, or redefinition of a principle. A MINOR increment marks a new principle
or section, or materially expanded guidance. A PATCH increment marks a clarification, wording
correction, or other non-semantic refinement. Every approved change MUST update the version and
last-amended date.

Contributors and reviewers MUST check proposed work against the principles and constraints during
specification, planning, and code review. Non-compliance MUST be corrected before approval or
explicitly addressed by a separately approved constitutional amendment; undocumented exceptions
are not permitted. Reviews MUST give particular attention to training-scope claims, server-side
authorization, offline operation, and verification of changed behavior.

**Version**: 1.0.0 | **Ratified**: 2026-12-13 | **Last Amended**: 2026-12-13
