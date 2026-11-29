---
name: opening-a-pull-request
description: Open a pull request in this repo, or write or edit a PR title or description.
---

# Opening a pull request

The body follows `.github/pull_request_template.md`. Fill all four sections and remove the
HTML comments.

Write it terse: short bullets, a sentence only where a bullet won't do. The diff carries
the detail; the description gives what the diff can't show: the reason, the risk, what was
verified.

- **What**: one bullet per change, biggest first.
- **Why**: the problem or sprint goal, in a line or two.
- **Tests run**: `y` with the suites and their result, or `n` with the reason. `y` only for
  runs you saw pass.
- **Documentation updated**: `y` with the files, or `n`.

Title: imperative, under 60 characters.

Base is `develop`. Add `--draft` when the work is unfinished or the user asks for a draft.

```bash
gh pr create --base develop --title "<title>" --body-file <body.md> [--draft]
```

Done when `gh` returns the PR URL.
