# Projects Module

Owns projects, who belongs to them, and what each member may do. Depends on Users, through
`Modules.Users.PublicApi` only.

## What it owns

- Projects: a name and an optional description
- Membership: which users belong to which project
- Project roles: `Owner` and `Member`
- Project-level authorization: who may read or change a given project

## What it deliberately does not own

- **User accounts.** A member is a user id. Names and emails are fetched from the Users
  module, in one batched `IUserModuleApi.GetUsersAsync` call per member list.
- **System roles.** An Admin has no special access to projects; see
  [ADR-0012](../../../docs/adr/0012-project-level-authorization.md).
- **Boards and tasks.** Those belong to Boards, which will ask this module who may see a
  project through `IProjectModuleApi`.

## Projects

| Project | Contains |
|---|---|
| `Modules.Projects.Domain` | `Project`, `ProjectMember`, `ProjectRole`, `ProjectErrors`, `ProjectLogs` |
| `Modules.Projects.Infrastructure` | `ProjectsDbContext`, EF mappings, migrations |
| `Modules.Projects.Features` | The slices in `Features/<UseCase>/`, `ProjectAccessQueries`, `ProjectModuleApi`, `AddProjectsModule` |
| `Modules.Projects.PublicApi` | `IProjectModuleApi` and `ProjectMemberRole`, the only things other modules may use |
| `Modules.Projects.Tests.Unit` | Domain rules, validators, errors and log events |
| `Modules.Projects.Tests.Integration` | One test class per use case, over HTTP against a real Postgres |

Two slices have no endpoint. `GetMemberRole` sits behind `IProjectModuleApi`, and
`RemoveDeletedUser` reacts to the Users module's `UserDeletedEvent`.

## Endpoints

Every endpoint needs a valid token. The column says who else the caller has to be.

| Method | Route | Access |
|---|---|---|
| POST | `/api/projects` | anyone; the caller becomes owner |
| GET | `/api/projects` | anyone; lists only their own projects |
| GET | `/api/projects/{projectId}` | member |
| PUT | `/api/projects/{projectId}` | owner |
| DELETE | `/api/projects/{projectId}` | owner |
| GET | `/api/projects/{projectId}/members` | member |
| POST | `/api/projects/{projectId}/members` | owner |
| DELETE | `/api/projects/{projectId}/members/{userId}` | owner, or that member leaving |
| PUT | `/api/projects/{projectId}/members/{userId}/role` | owner |

A caller who isn't a member gets **404** for any project route, so the API never reveals
which project ids exist. A member trying an owner-only action gets **403**.

The check lives in the handlers (`Features/Shared/Authorization/ProjectAccess.cs`), not in policies,
because a project role varies per project and would go stale in a token. See
[ADR-0012](../../../docs/adr/0012-project-level-authorization.md).

## Rules

The membership rules live on the `Project` aggregate and are unit-tested in `ProjectTests`.

- The creator of a project is its first owner.
- **A project always has at least one owner.** Removing or demoting the last owner returns
  `409 Projects.LastOwner`; to get rid of a project, delete it.
- A project can have several owners. To hand a project over, promote someone, then leave.
- A user can be added only if they exist in the Users module (`404 Projects.UserNotFound`),
  and only once (`409 Projects.AlreadyMember`).

### When a user's account is deleted

The Users module publishes `UserDeletedEvent`, and `RemoveDeletedUserHandler` removes that
user from every project they belonged to, in one save. Two cases need a decision, because
the last-owner rule can't refuse a user who is already gone:

- **They were the last owner:** the longest-standing remaining member becomes owner
  (ties go to the lower user id), so the project stays manageable. Logged as 11104, a Warning,
  because ownership changed without anyone choosing it.
- **They were the only member:** the project is deleted, since nobody is left to see it.

## What other modules may use

```csharp
public interface IProjectModuleApi
{
    Task<ProjectMemberRole?> GetMemberRoleAsync(Guid projectId, string userId, CancellationToken ct);
}
```

`null` means the user may not see the project, whether or not it exists. That's the one
question Boards needs answered: "may this user see this board, and may they configure it?"

## Database

Schema `projects`, three tables, all snake_case.

```
projects.project          projects.project_member          projects.migration_history
```

`project_member` is keyed on `(project_id, user_id)`, so the database refuses a duplicate
membership on its own. It cascades from `project`, and has an index on `user_id` for "list
my projects". `role` is stored as its name (`Owner`) rather than a number, so reordering
the enum can't silently change anyone's role.

`user_id` has **no foreign key** to `users.user`: it's in another schema
([ADR-0007](../../../docs/adr/0007-schema-per-module.md)).

## Gotchas

- **The deletion cleanup isn't durable.** The event is published in process after the user
  row is gone. If the Projects handler fails, the delete returns a 500, the account stays
  deleted, and its memberships remain until cleaned up by hand. The member list skips users
  the Users module no longer knows, so a leftover never shows up as a blank row.
- **Concurrent membership changes aren't guarded.** Two owners demoting each other at the
  same instant can both pass the last-owner check, and adding the same user twice at once
  hits the primary key and returns a 500 rather than a 409. Both are Sprint 7 concurrency
  work.
- **Project names never reach the logs**, only ids. A name is user content.

## Further reading

- [ADR-0012](../../../docs/adr/0012-project-level-authorization.md) — why authorization is in the handlers
- [Modular monolith](../../../docs/concepts/modular-monolith.md) — how modules call each other
- [`api_requests/Projects/`](../TeamProjectBoard.Host/api_requests/Projects/) — one `.http` file per use case
