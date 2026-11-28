# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues in **`aeleftheriadis/F1MauiApp`**. Use the `gh` CLI for all
operations.

> **Prerequisite: satisfied 2026-11-28.** `gh` **2.106.0** is installed at `C:\Program Files\GitHub CLI\gh.exe` and
> authenticated as `aeleftheriadis` with token scopes `gist`, `read:org`, `repo`, `workflow`.
>
> _Correction, 2026-11-28: this section previously stated that `gh` was not installed. It was true when the file was
> written and is no longer true; the original warning is kept in the correction log rather than deleted, because the
> failure it described is still the failure to expect if a future machine lacks the CLI._
>
> **One gotcha, measured:** a shell started before the install keeps the old `PATH`, so `gh: command not found` can
> persist in a running agent session even though the binary is there. Check with
> `ls "/c/Program Files/GitHub CLI/gh.exe"` before concluding it is missing; the install put it in `Program Files`, which
> a stale `PATH` does not include.
>
> First step of any such session:
>
> ```bash
> gh repo view --json nameWithOwner   # measured: prints aeleftheriadis/F1MauiApp
> ```
>
> Confirm the target before the first write of a session. In a fork, `gh` can default to the upstream parent.

## Conventions

- **Create an issue**: `gh issue create --title "..." --body "..."`. Use a heredoc for multi-line bodies.
- **Read an issue**: `gh issue view <number> --json number,title,body,labels,comments`.
- **List issues**: `gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` with appropriate `--label` and `--state` filters.
- **Make an issue a sub-issue of a parent**: `gh issue create --parent <parent> ...`, or `gh issue edit <parent> --add-sub-issue <child>` afterwards (`gh` 2.94+). Older `gh`: `gh api --method POST repos/<owner>/<repo>/issues/<parent>/sub_issues -F sub_issue_id=<child-db-id>`. Without sub-issues, put `Part of #<parent>` at the top of the child body.
- **Blocking**: GitHub's native issue dependencies. Add an edge with `gh issue create --blocked-by <n>,<n> ...` or `gh issue edit <child> --add-blocked-by <blocker>` (`gh` 2.94+). Older `gh`: `gh api --method POST repos/<owner>/<repo>/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`, where `<blocker-db-id>` is the blocker's numeric database id (`gh api repos/<owner>/<repo>/issues/<n> --jq .id`, not the `#number`). Where dependencies aren't available, fall back to a `Blocked by: #<n>` line at the top of the body.
- **Count open blockers**: `gh api repos/<owner>/<repo>/issues/<n> --jq .issue_dependencies_summary.blocked_by`.
- **Comment**: `gh issue comment <number> --body "..."`.
- **Labels**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`.
- **Close**: comment the explanation first, then `gh issue close <number>`.

Infer the repo from `git remote -v`; `gh` does this automatically inside a clone.

File issues only into the user's own repo. Never file into `mattpocock/skills` unless the user owns it.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads
this flag.)_

When set to `yes`, PRs run through the same labels and states as issues, using the `gh pr` equivalents:

- **Read a PR**: `gh pr view <number>`, `gh pr view <number> --comments`, `gh pr diff <number>`.
- **List external PRs for triage**: `gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`.
- **Comment / label / close**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

GitHub shares one number space across issues and PRs, so a bare `#42` may be either: resolve with `gh pr view 42` and
fall back to `gh issue view 42`.

## When a skill says "publish to the issue tracker"

Create a GitHub issue.

## When a skill says "fetch the relevant ticket"

Read it as in **Read an issue** above.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: one issue labelled `wayfinder:map`, holding the Notes / Decisions-so-far / Fog body.
- **Child ticket**: linked to the map as a GitHub sub-issue (see above), labelled `wayfinder:<type>`
  (`research`/`prototype`/`grilling`/`task`). Once claimed, assign it to the driving dev.
- **Blocking**: as under Conventions.
- **Frontier query**: list the map's open children, drop any with an open blocker or an assignee; first in map order wins.
- **Claim**: `gh issue edit <n> --add-assignee @me`.
- **Resolve**: comment the answer, close the issue, then append a context pointer to the map's Decisions-so-far.
