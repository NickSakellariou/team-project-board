# 0012. Project-level authorization in handlers, not policies

**Status:** Accepted
**Date:** 2026-11-29

## Context

[ADR-0009](0009-claim-based-authorization.md) put system permissions (`users:delete`) in
the JWT as claims, checked by policies before an endpoint runs. Projects add a second kind
of role, Owner or Member, and it differs per project: the same person can own one project
and be a plain member of another.

The question is where "may this caller rename project X?" gets answered.

## Options considered

**Project roles as token claims** (`project:{id}:owner`). Keeps the policy model. But the
token grows with every project a user joins, and it is stale for up to
`AccessTokenMinutes`. A demoted owner keeps owner powers for 15 minutes; a newly added
member gets a 404 until they refresh. For permissions that change as often as membership
does, that's the wrong trade.

**A custom `IAuthorizationHandler` with a resource requirement.** Idiomatic ASP.NET Core:
the policy reads `{projectId}` from the route and queries membership. It keeps endpoints
declarative, but splits each use case's rule between a policy and a handler. The handler
then loads the same project again to do its work, and the 404-for-outsiders rule has to be
coaxed out of a framework that only speaks 403.

**In the handler, through one shared check.** Every handler that names a project calls
`LoadForMemberAsync` or `LoadForOwnerAsync` (`Features/Shared/Authorization/ProjectAccess.cs`). It loads
the project with its members, decides, and returns `Result<ProjectAccess>`. The handler
gets back the project it was about to load anyway.

## Decision

In the handler, through `ProjectAccessQueries`. The endpoints only require a valid token.

- **Not a member, or no such project:** `Projects.NotFound` (404). One answer for both, so
  an outsider can't use the API to find out which project ids exist.
- **A member, but the action needs an owner:** `Projects.NotOwner` (403).
- **The system Admin role grants nothing here.** Admin administers users. Seeing every
  project would be a new permission (`projects:read-all`), added when something needs it.
- **Leaving is the one exception:** removing yourself needs membership, not ownership.

The rules about the membership itself live on the `Project` aggregate, not in handlers.
The main one is that a project always keeps at least one owner. They are unit-tested
without a database.

## Consequences

**Easier**

- A role change takes effect on the very next request; nothing waits for a token refresh.
- The tokens stay small, whatever the number of projects.
- Each use case's whole rule is readable in one handler, and the access check is one
  function that is easy to grep for.
- Outsiders get 404s without fighting the authorization middleware.

**Harder**

- **Every project request costs a membership query.** It's one indexed lookup, and the
  handler needed the project anyway, but it is a database read that ADR-0009 avoided.
- **Forgetting the check compiles.** A new handler that loads a project directly skips
  authorization silently, with no attribute missing to catch the eye. The mitigation is
  convention plus the integration tests: each use case's test class asserts its own 404s
  and 403s. An architecture test can't see this one.
- Two authorization models now coexist: claims for system permissions, handler checks for
  project roles. Each fits its kind of permission, but a reader has to know which is which.
- Concurrent role changes aren't guarded yet. Two owners demoting each other at the same
  moment could both pass the last-owner check. That is Sprint 7's concurrency work.

## Related

- [ADR-0009](0009-claim-based-authorization.md) — the system-permission half
- [ADR-0007](0007-schema-per-module.md) — why membership stores user ids without a foreign key
- [Projects module README](../../src/backend/Projects/README.md)
