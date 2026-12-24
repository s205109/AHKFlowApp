# The AHKFlowApp development process

This file describes how work moves through this repository. Work walks eight stages, numbered 0 to
10. Numbers 5, 6 and 7 are retired, see ADR 0022. Each stage has five edges. One durable record says where a piece of work stands.

**This file is canonical.** When `AGENTS.md`, `.claude/CLAUDE.md`, a skill, or any other
document disagrees with this file about the process, this file wins. Fix the other
document.

Artifact: https://claude.ai/code/artifact/29e1af46-2c4d-409c-9b18-ca2acc5eb497

Related files:

- Which tests to run, and the Gate:
  [`testing-workflow.md`](testing-workflow.md)
- What an agent may and may not do in the main checkout:
  [`cross-agent-git-guardrails.md`](../agents/cross-agent-git-guardrails.md)
- The same process drawn as a decision tree: [`workflow.html`](workflow.html)
- One printable page: [`ahkflow-workflow-cheatsheet.html`](ahkflow-workflow-cheatsheet.html)
  and [`ahk-workflow.pdf`](ahk-workflow.pdf)

---

## 1. The stage spine

Stage names are fixed. The exit strings below are canonical. They appear word for word in
`workflow.html`, in the cheatsheet, in this table, and in the stage blocks in section 3.
`scripts/check-process-parity.ps1` compares all of them and fails on any difference. Change
an exit string in every place in the same commit, and regenerate the PDF with
`scripts/update-workflow-pdf.ps1`.

| # | Stage | Exit condition |
|---|---|---|
| 0 | Intake | Item filed with the script, summary written, Difficulty set |
| 1 | Pickup | Location chosen by Difficulty, session inside it, base confirmed and stated, PR route in place |
| 2 | Design | Spec committed, terms and ADRs written, plain summary confirmed |
| 3 | Plan | Plan committed, grilled, fabrication-checked |
| 4 | Execute | All planned work committed, tracking current, closing verdicts stated, Gate green on the final revision, stage push done |
| 8 | Review | Every review this round triaged, no required finding left open, all threads resolved, Gate evidence valid for the final revision |
| 9 | Ship | Records closed, PR ready, CI green, merged |
| 10 | Cleanup | Worktree gone, branch deleted, memory updated |

### The bug gate at Design entry

A bug item enters Design only with a stated root cause and evidence. Evidence is a
`file:line`, a log line, or a repro command with its actual output. No evidence, no Design
entry. This turns the AGENTS.md Debugging rule into a gate.

### What the exit strings mean

- **PR route in place.** Tracked work opens its draft pull request at the Pickup push. A
  housekeeping round's route is the round pull request, opened at round close.
- **Tracking current.** For tracked work: plan tasks ticked plus the progress file. For a
  housekeeping round: the commit log.
- **Closing verdicts stated.** The simplify, verify and document verdicts are stated, and the
  acceptance boxes are ticked. Tracked work records each verdict as a progress line. A round
  records them in its pull request body. A closing verdict belongs to one pass through
  Execute. After a failure edge, the closing steps run again. Tracked work writes new lines
  below the `## Failure edge to` heading that the transition script adds, and the older lines
  stay as history. A round replaces the verdicts in its body.
- **Gate green on the final revision.** The Gate ran on the last commit that changes the
  work. A later commit that touches only `PLAN-PROGRESS.md` or the item file needs no new
  Gate. Execute's transition note names that revision. A round has no transition note at
  Execute close, because its pull request opens at `8-review`. So a round writes
  `Gate green at <sha>` into its pull request body, next to its closing verdicts, and replaces
  that line after each later Gate.
- **Gate evidence valid for the final revision.** Review checks this as
  [`testing-workflow.md`](testing-workflow.md#canonical-pre-pr-gate) describes.
- **Records closed.** For tracked work: boxes ticked, the item moved to `backlog/done/`,
  the progress file deleted, the plan and spec frozen. For a housekeeping round: nothing extra.
- **Terms and ADRs written.** Design pins glossary terms in `CONTEXT.md` and writes the
  ADRs the design needs. Wave 1 of the process is a bootstrap exception: those two files
  are frozen, so its terms and ADR are filed in the wave-2 backlog item instead.
- **The plain summary** is at most ten lines, and the human confirms understanding before
  the plan is written.
- **Stage push done.** Execute pushes once, when the stage completes. Tracked plan work
  makes two local commits per task before that push. A housekeeping round makes one commit
  per change.

---

## 2. The unit contract — tracked item or housekeeping round

The two units walk the same spine with different records. Every edge in section 3 reads
through this table.

| Mechanic | Tracked item | Housekeeping round |
|---|---|---|
| Intake | Once per item. The success edge fires when the item is filed | Once per round, at its first change. The not-applicable edge fires: no item is filed. Later changes in the same round take no Intake edge |
| Durable stage record | The `Stage` field in the backlog item | Before the round pull request exists: the round worktree and its commit log. From the round pull request onward: a `Stage: N-name` line in its body. Execute's closing verdicts and Review leave no commit, so the body is the only record that survives a cleared context |
| First push | At Pickup. It opens the draft pull request | At Execute close. It opens the round pull request |
| Resume | Read the `Stage` field, re-run that stage's entry check | Read the round pull request body's `Stage:` line, re-run that stage's entry check. Before the pull request exists, read the round worktree's commit log |
| Blocked | The item moves to `backlog/blocked/` with the unblock note | Two kinds. A single change that blocks is filed as its own item, leaves the round, and moves to `backlog/blocked/`; the round continues. A round-level blocker belongs to no single change: file an item naming the round pull request and the blocker, move that item to `backlog/blocked/`, and stop the round |
| Records at Ship | Boxes ticked, item moved to `backlog/done/`, progress file deleted, plan and spec frozen | Nothing extra |

### The housekeeping round is the stage-machine unit for trivial work

One round walks Intake once (not applicable, because a round has no item), then Pickup,
then Execute, which ends with its closing steps and the Gate, then Review, Ship, and
Cleanup. Changes accumulate inside Execute with one commit each. The round closes when a
few have gathered. The round runs the closing steps and the Gate once for all its changes,
after the close marker and before the first push. Then it pushes for the first time and
opens the round pull request.

**Record the decision to close before pushing.** Between the push and a successful
`gh pr create` the round has no durable marker, and its commit log looks exactly like a
round still accumulating changes — so a session that dies in that window resumes by
committing more work instead of finishing the close. Make the decision visible first with an
empty marker commit — `git commit --allow-empty -m "chore: close round, opening PR"`. The
flag is required: an ordinary `git commit` refuses an unchanged tree. Round resume therefore
checks the upstream branch and the pull request state before it reads the commit log. When
the marker is present and no pull request exists, round resume runs the closing steps and
the Gate again, then pushes and retries `gh pr create`.

A single trivial change is Execute-internal. It takes no stage edges of its own.

A change that grows in importance does not close the round. It is reclassified and leaves
before the round pushes. Commit it in the round, cherry-pick that commit into the new
worktree, and drop it from the round's unpushed history — the guard refuses a direct write
into a sibling worktree, so there is no file-move shortcut. The full route is in section 5.

The post-merge sweep removes the round worktree. The next round starts fresh.

**Name the round generically.** The worktree is `wt-backlog-housekeeping` and the branch is
`chore/wt-backlog-housekeeping`. A round holds several unrelated chores, so a name taken from
one of them is wrong the moment the second chore arrives. `chore/` is the type prefix, because
a round is neither one feature nor one fix. Create it with
`pwsh ./scripts/new-worktree.ps1 -Name wt-backlog-housekeeping -BranchName chore/wt-backlog-housekeeping`.
Pass `-Name`, not `-Title`: `-Title` derives the name from a backlog item, and a round has no item.

Only one round is open at a time, so the fixed name is also the way to find it. When
`git worktree list` already shows `wt-backlog-housekeeping`, that is the open round — use it
instead of creating another.

### Writing the round's `Stage:` line

`gh pr edit --body-file` replaces the whole body. So a transition must read the body,
change one line, and write all of it back. Never hand `--body-file` a file that holds only
the Stage line. That deletes the rest of the description.

The round pull request is created at Execute close with a `Stage: 8-review` line in its
body, and with the closing verdicts and the `Gate green at <sha>` line in its body. Exactly
one `Stage:` line exists from then on.

```powershell
$pr   = <round PR number>
$next = '<N-name>'                      # e.g. 9-ship
$rx   = '(?m)^Stage: [^\r\n]+'          # CRLF-safe: does not eat the carriage return

# gh writes UTF-8. On Windows PowerShell decodes native output with the OEM code page, so
# without this line every em dash and emoji in the body is damaged when it is written back.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

# -join is not cosmetic. PowerShell captures multiline native output as System.Object[],
# and [regex]::Matches on an array matches nothing, so the check below would always throw.
$body = (gh pr view $pr --repo s205109/AHKFlowApp --json body -q .body) -join "`n"
$hits = ([regex]::Matches($body, $rx)).Count
if ($hits -ne 1) { throw "PR $pr body: expected 1 Stage line, found $hits" }

$tmp = New-TemporaryFile
($body -replace $rx, "Stage: $next") | Set-Content $tmp.FullName -Encoding utf8
gh pr edit $pr --repo s205109/AHKFlowApp --body-file $tmp.FullName
Remove-Item $tmp.FullName

gh pr view $pr --repo s205109/AHKFlowApp --json body -q .body | Select-String -Pattern $rx
```

`Select-String` on the last line takes pipeline input line by line, so it needs no join.
Only the `[regex]::Matches` calls do.

The read-back is the check, and it is part of the transition. It must print
`Stage: <N-name>` once. If it prints nothing, or the old value, the transition did not
happen. The round is still at its previous stage.

---

## 3. The eight stages

Every stage node carries eight fields: Entry, Who, Technique, Action, Exit, Next, Context,
Review. Then five edges: success, failure, blocked, not applicable, resume.

**Edge target tokens.** Every edge has exactly one target token:

| Token | Meaning |
|---|---|
| a stage id, such as `8-review` | go to that stage |
| `2-design/3-plan/4-execute` | the Difficulty split: `complex` to Design, `moderate` to Plan, `trivial` to Execute |
| `stay` | re-enter or remain in this stage |
| `terminal` | no next stage |
| `blocked/` | the item moves to `backlog/blocked/` |
| `none` | this edge cannot occur for this stage; the row says why |

**Shared rules.** A skipped stage is never entered and takes no edge. A stage's
not-applicable edge is used only after entry: the stage is entered and found empty, or
reclassification at entry shows the stage does not apply. The verdict is stated out loud
either way.

The blocked edge fires only for the AGENTS.md test: progress depends on something outside
this repository. A wait on the human, or on anything inside the repository, is not an edge.
The stage is simply still in progress.

The two-commit protocol applies to tracked plan work. Trivial housekeeping has no plan and
no progress file: one commit per change.

Where an edge table's Condition column says "exit condition met", the condition is the
stage's Exit field above it.

<a id="stage-0-intake"></a>

### Stage 0 — Intake

- **Entry** — friction, idea, or bug arrives
- **Who** — Sonnet, default effort
- **Technique** — `scripts/new-worktree.ps1 -Title`, then `scripts/new-backlog-item.ps1`
- **Action** — file the item where the work will run (see below), set Difficulty; for bugs, attach root-cause evidence or mark it `to-be-determined`
- **Exit** — Item filed with the script, summary written, Difficulty set
- **Next** — `1-pickup`
- **Context** — safe to clear
- **Review** — not reviewed

| Edge | Condition | Target |
|---|---|---|
| success | filed, the template placeholder summary replaced with a real one, Difficulty set | 1-pickup |
| failure | missing Difficulty or summary; complete the item | stay |
| blocked | cannot specify without an external answer; file what is known with the unblock note | blocked/ |
| not applicable | a housekeeping round needs no item — taken once per round, at its first change; the round's commits are the record; say so | 1-pickup |
| resume | item sat idle; revise Difficulty once, then re-check the whole exit condition — a placeholder summary keeps it here, and only a complete item takes the success edge | stay |

**Where Intake writes the file.** A new backlog item written into the main checkout cannot
reach a worktree by itself. `git worktree add` builds the new tree from a commit, and
`scripts/new-worktree.ps1` copies only the entries listed in `.worktreeinclude`, which lists
none — the file holds comments only. An agent also cannot commit on `main`. So an uncommitted
new backlog item in main is stranded.

**The route: create the worktree from the title, then file the backlog item inside it.**
The worktree is named from the title, not from the number, so nothing has to know the number
before the worktree exists. `scripts/new-backlog-item.ps1` then assigns the next free number
as it writes the file, inside the worktree, and the file is committed on the work branch.
No commit lands on `main`.

```powershell
# 1. From the main checkout. Most backlog items are features, so pass -BranchName as well:
#    -Title alone gives the branch the 'fix/' prefix, which is the fallback, not a guess
#    at your intent.
pwsh ./scripts/new-worktree.ps1 -Title "Downloads page row stays disabled" `
     -BranchName feature/wt-downloads-page-row-stays-disabled

#    For a fix, -Title alone is enough:
#    pwsh ./scripts/new-worktree.ps1 -Title "Downloads page row stays disabled"

# 2. From the new worktree, with the same title.
pwsh ./scripts/new-backlog-item.ps1 -Title "Downloads page row stays disabled"
# then edit the new file:
#   - replace the placeholder Summary with a real one
#   - add "- **Difficulty**: moderate | complex | to-be-determined"
#   - change "- **Stage**: 0-intake" to "- **Stage**: 1-pickup"
git add backlog/<NNN>-<slug>.md
git commit -m "chore: file backlog <NNN> <title>"
```

Pass the same title to both commands. Both slug it with the same rule
(`scripts/slug.common.ps1`), so the worktree name matches the backlog item file name, which
is what the pre-PR discovery rule below relies on. The template already carries `Stage`, so that
edit is a change of value rather than a new line (backlog 087). Backlog 072 adds `Difficulty` to
the template, which removes the second edit as well.

**A number is now picked against every ref and every worktree.** `Get-NextBacklogNumber` reads
the backlog files in the current working tree, plus the numbers on every local branch, every
remote branch, every tag, and every linked worktree's working copy. So two worktrees started
close together pick different numbers even before either branch is pushed. The duplicate check
in `Get-BacklogProblem` and the `repo-invariants` CI job stay as a second line of defence, for
the case of a number claimed on a ref this checkout has never fetched.

The repair is `git mv` on one file plus its heading. The branch, the worktree, and the pull
request all keep their names, because none of them carries the number.

A housekeeping round files no backlog item at all, so none of this applies to it.

**An item that changes the UI names its design.** It names the design-system item it builds on, or it
says why it needs none. A correction of a broken page is an example of that.
[`docs/design/README.md`](../design/README.md) says where the design is and where the app differs from
it on purpose.

<a id="stage-1-pickup"></a>

### Stage 1 — Pickup

- **Entry** — item chosen
- **Who** — Sonnet, default effort
- **Technique** — `scripts/new-worktree.ps1` to create, then move the session into it with `path`. In Claude Code that move is the native `EnterWorktree` tool; Codex, Copilot, and plain git have no such tool and start with the working directory in the worktree. `-BaseRef` recreates the worktree when the base was wrong. Trivial work uses the housekeeping worktree
- **Action** — choose the execution location by Difficulty: a dedicated worktree for `moderate` and `complex`, the housekeeping worktree for `trivial`. **Then move the session into it**, so the location survives a resume. Confirm branch and base, and state both. For a tracked item: push the branch, open the draft pull request, and **only then** stamp the Stage the Difficulty jump names — publishing the next Stage before the pull request exists would claim an exit condition that is still false. Until that stamp lands the item keeps `Stage: 1-pickup`, and the worktree is the pointer. For a housekeeping round: no item, so no Stage stamp and no push here. The round worktree is the pointer, and the route is the round pull request opened at Execute close
- **Exit** — Location chosen by Difficulty, session inside it, base confirmed and stated, PR route in place
- **Next** — `2-design/3-plan/4-execute`
- **Context** — safe to clear
- **Review** — not reviewed

| Edge | Condition | Target |
|---|---|---|
| success | location chosen and entered, base stated, PR in place; jump by Difficulty | 2-design/3-plan/4-execute |
| failure | wrong base discovered; recreate the worktree with `-BaseRef` | stay |
| blocked | prerequisite outside the repository; for a round, the one blocked change is filed as its own item and only that item moves | blocked/ |
| not applicable | cannot occur: every item chooses a location | none |
| resume | worktree exists; check the session is inside it and enter it if not, re-confirm branch and base, then continue at the recorded Stage for a tracked item, or from the round's commit log and PR state for a round | stay |

**The worktree is not optional.** `.githooks/pre-commit` refuses a commit on `main` for every
session, so trivial work needs the housekeeping worktree exactly as tracked work needs its own.
`AHKFLOW_ALLOW_MAIN=1` is the deliberate escape.

The housekeeping worktree has a fixed generic name, `wt-backlog-housekeeping` on branch
`chore/wt-backlog-housekeeping`. Section 2 says why, and gives the command that creates it.

**Creating the worktree is half the step. Entering it is the other half.** A session that creates
a worktree and stays in the main checkout reaches it with a `cd` on every command, and nothing
records where the work lives. A resumed session then starts again on `main`. That same session is
also unguarded: this repository's write isolation decides from the working directory, so while the
session sits in main the guard treats it as a main-checkout session and never fires.

So Pickup creates with `scripts/new-worktree.ps1`, then the session moves into it by `path`. In
Claude Code that move is the native `EnterWorktree` tool, and the harness records it, so a
resumed session comes back inside the worktree on its own. Codex, Copilot, and plain git have
no such tool: they run with the working directory set to the worktree, and this repository's
own write guard, which reads the working directory, isolates them.

Enter with `path`, never create with `name`. Creating through the tool runs the same script, but it
cannot pass `-Title`, which keeps the worktree name equal to the backlog item's, and it cannot pass
`-BaseRef`, which stacks work on an unmerged branch.

**Entering costs one thing: the plans repository moves out of reach.** `docs/superpowers` links back
to the main checkout, so once the session is entered Claude Code refuses every command that sends
git there. `AHKFLOW_ALLOW_MAIN=1` does not lift that — the refusal is the harness, not this
repository. Writing a plan or a spec still works, but not with the native `Edit` and `Write` tools;
write it from the shell, or write it elsewhere and copy it in. To commit it, step outside: leave the
worktree and keep it, commit, then enter the same path again. The decision and its full
consequences are in [`../adr/0012-pickup-enters-the-worktree.md`](../adr/0012-pickup-enters-the-worktree.md).

**Pickup makes two pushes, and they are different things.** The first publishes the branch
so `gh pr create` has something to open a pull request against; nothing is stamped yet. The
second carries the Stage transition commit after the pull request exists. Without that
second push the remote item still reads `Stage: 1-pickup` while the local branch has moved
on, and the remote is what a reader from `main` sees.

That leaves a window: a session that dies between the Stage commit and the second push
resumes at Design, Plan or Execute and never goes back for the push, so the remote still
reads `1-pickup`.

A check inside Pickup's resume cannot close this. After the crash the field already says
Design, Plan or Execute, resume follows the field, and Pickup is never re-entered.

**So every resume compares the field on the remote against the field locally**, before doing
anything else:

```powershell
git -C <worktree> fetch --quiet
# Find the item wherever it legitimately lives, rather than assuming backlog/.
git -C <worktree> ls-tree -r --name-only "origin/<branch>" |
  Select-String -Pattern "/<NNN>-<slug>\.md$"
git -C <worktree> show "origin/<branch>:<that path>" |
  Select-String -Pattern '(?m)^- \*\*Stage\*\*: '
```

A different Stage value means the last transition was never published: push, then continue
from the field.

**Look the path up; do not hard-code `backlog/`.** Ship moves the item to `backlog/done/`
and a blocked transition moves it to `backlog/blocked/`, both correctly. A check that only
reads `backlog/<item>.md` would find nothing there and call a properly pushed transition
unpublished. The item missing from **every** location on the remote is the real signal that
nothing was pushed.

This compares **the field**, not commit divergence, which is what makes it safe: Execute's
own task commits leave the branch ahead without touching the field, so they raise no false
alarm, and a worktree with no upstream fails the `origin/<branch>` lookup outright rather
than reporting a spurious match. A housekeeping round has no item and no field — its record
is the pull request body, checked the same way with `gh pr view`.

Do not generalise this to other stages by reading `git status -sb`. Being ahead does not
mean the transition is unpublished: Execute's own task commits leave the branch ahead by
design, a worktree created with `worktree add -b`
(`scripts/worktree-git.common.ps1:105`, "return , @('worktree', 'add', $WorktreePath, '-b'")
has no upstream at all until the first push, and the remote-tracking ref is stale without a
fetch. A housekeeping round has no Stage commit to compare — its record is the pull request
body.

**The draft pull request opens before any gate has run, and that is deliberate.** The pull
request exists from Pickup so it can point at the work through Design and Plan. It is a
**draft**, which is not a request to merge. The five-step Gate in
[`testing-workflow.md`](testing-workflow.md#canonical-pre-pr-gate) is therefore a
**pre-ready** gate: it runs at the end of [Execute](#stage-4-execute), and it must be green before
[Ship](#stage-9-ship) flips the pull request to ready. Read every rule that says "before you
create a PR" as "before you mark it ready". <!-- gate-wording:ignore -->

<a id="stage-2-design"></a>

### Stage 2 — Design

- **Entry** — Difficulty `complex` or `to-be-determined`; bugs enter only with root-cause evidence
- **Who** — `--model opus --effort xhigh`
- **Technique** — `mp-grilling` and `mp-domain-modeling`, run together. `/mp-grill-with-docs` is the human's one-word shortcut for the same pair
- **Action** — grill the design, write the spec, pin glossary terms and ADRs, write the plain summary of at most 10 lines, and get the human's confirmation
- **Exit** — Spec committed, terms and ADRs written, plain summary confirmed
- **Next** — `3-plan`
- **Context** — keep; it feeds the plan
- **Review** — spec reviewed before Plan

| Edge | Condition | Target |
|---|---|---|
| success | exit condition met | 3-plan |
| failure | spec rejected; revise with the objections | stay |
| blocked | external decision or platform gap | blocked/ |
| not applicable | reclassification at entry: no spec needed; set Difficulty `moderate` and say so. `trivial` is not available here — a filed item is never trivial | 3-plan |
| resume | confirm the session is inside the worktree and enter it if not; re-read spec and review state; continue grilling or submit | stay |

<a id="stage-3-plan"></a>

### Stage 3 — Plan

- **Entry** — spec approved, or `moderate` item picked
- **Who** — `--model opus --effort xhigh`
- **Technique** — `superpowers:writing-plans`, then `mp-grilling` on the draft, then the fabrication check
- **Action** — write the plan; every task lists its completion criteria and every surface that must change; write the plan's path back into the item as a `- Plan:` bullet
- **Exit** — Plan committed, grilled, fabrication-checked
- **Next** — `4-execute`
- **Context** — clear before Execute; the plan carries the line numbers
- **Review** — plan reviewed before execution

**Two homes for a plan.** A plan about the product or the repository goes to
`docs/superpowers/plans/` and carries the backlog number of the item it serves.
A plan about the way you or your agents work goes to
`docs/superpowers/personal/plans/` and carries no number, because no backlog
item owns it. `docs/superpowers/personal/README.md` states the rules. The split
enforces itself: `scripts/backlog.common.ps1` rejects a `- Plan:` pointer that
holds a folder, so a backlog item cannot name a personal plan.

| Edge | Condition | Target |
|---|---|---|
| success | exit condition met | 4-execute |
| failure | grilling or fabrication check fails; revise | stay |
| blocked | plan exposes an external dependency | blocked/ |
| not applicable | cannot occur for a filed item: every tracked item gets a committed plan, however small the work. Only a housekeeping round skips Plan, and a round never enters it | none |
| resume | confirm the session is inside the worktree and enter it if not; plan exists; if execution started, take Plan's success edge and use Execute's resume there; else re-read and submit | stay |

#### The split record

Every plan carries a `## Split` section. The Plan stage writes it, after the plan header and
before the first task, so a cold start reads it first. The rule covers every tracked item that has
a plan, `complex` and `moderate` alike. Difficulty does not decide whether the rule applies. An
item whose pointer reads `- Plan: none — <reason>` has no plan, so it needs no record.

The section holds three fields, written exactly like this:

```markdown
## Split

- **Estimate**: 2 sessions
- **User story closes at**: Task 4
- **Verdict**: <the split this item took, or why no split was taken>
```

- **Estimate** is the work the plan needs, in work sessions. One work session is about five hours
  of work on one item, and `CONTEXT.md` pins the term. Write a number, such as `1 session` or
  `1.5 sessions`. Count the time the test runs take, not only the time to write code.
- **User story closes at** names the task that satisfies the item's user story, by its number.
  The plan must have a task heading with that number. Every task after it is the **Extension**:
  real work, but work beyond the user story.
- **Verdict** records the split evaluation. It is required when the plan meets the split trigger.

A plan meets the **split trigger** when either condition holds:

- the estimate is more than two sessions, or
- 15 or more lines of the plan name a test-run command: `test-fast.ps1`,
  `run-powershell-suites`, `Invoke-Pester`, or `dotnet test`.

The second condition catches an estimate that is wrong. Test runs cost real time: one serial pass
over the PowerShell suites takes more than 14 minutes.

A plan at the trigger evaluates a split with two tests, and its verdict names both of them:

1. **The extension test.** Every task after the one that closes the user story is a candidate
   second item.
2. **The disjoint set test.** A group of tasks that touches files no other task touches is a
   candidate second item.

When a test finds a split, split the item into stacked items before Execute starts. Create the
second item's worktree with `-BaseRef` on `scripts/new-worktree.ps1`. When neither test finds a
split, write that down in the verdict, and write why. That written reason is the override.

`scripts/check-plan-split-record.ps1` checks the record at pre-push. It judges only items that
enter `4-execute` or a later stage on the pushed branch, so it never reads a plan written before
this rule. CI cannot run it, because CI cannot see `docs/superpowers/`.
`tests/PlanSplitRecord.Tests.ps1` proves the check's logic on fixtures, and CI runs that suite.
The reasons, and the rules that were rejected, are in
[`docs/adr/0019-a-plan-declares-its-split-and-its-extension.md`](../adr/0019-a-plan-declares-its-split-and-its-extension.md).

#### The fabrication check

Run it on your own draft before anyone else reads it. Prove every claim the plan makes:

- An identifier defined in this repository: cite the `file:line` that defines it, in the
  checkable form below.
- A .NET or NuGet identifier: cite the official documentation for the version in
  `Directory.Packages.props`. Never cite an external API from memory.
- A MudBlazor or other component parameter: cite that component's API for the version in
  `Directory.Packages.props`.
- A CSS selector or a `data-test` value: cite the `file:line` in the `.razor` file that
  renders it.
- An emitted AHK construct: cite [`ahk-v2-syntax.md`](ahk-v2-syntax.md) or the official AHK v2
  docs.
- A claim about branch or file state: run a `git` or filesystem command, and keep its output.

Mark anything you cannot prove **FABRICATED** in the draft. Do not delete it and do not soften
it. List the fabricated items, revise, then present the plan.

#### Citations

The checkable form is `` (`path:line`, "text from that line") ``. The quoted text cannot hold a
double quote: the check reads it up to the next one. `scripts/check-citation-freshness.ps1`
fails a citation on an added or edited line when it does not use this form. An untouched
citation keeps working, so no bulk rewrite is needed.

- Suppress one citation with `citation-check:ignore` on the same line. Suppress a whole file
  with `citation-check:ignore-file` alone on its own line, inside the first five non-blank
  lines.
- A citation to a line your own plan will create is a forward reference, not a proven claim.
  Mark it `citation-check:ignore` with the reason, and prove it after the task runs.
- Freeze a plan or spec when its item ships: `citation-check:ignore-file` at the top, plus a
  comment that says why. A shipped plan records the tree as it was, not the tree as it is.
- A run with no arguments reads only this repository, so it never opens a plan. To check your
  own plan, run the worktree's copy of the script:
  `pwsh ./scripts/check-citation-freshness.ps1 -ScanRoot docs/superpowers -OnlyPath plans/<file>.md`.
- The check lists the files git tracks, then reads their contents from disk. So add a new plan
  to git with `git -C docs/superpowers add plans/<file>.md` before you run it. Until then the
  check skips the plan and still reports success.
- Pre-push checks only the plans this branch owns. `docs/superpowers` is one shared working
  tree, so another branch's live plan cites lines that are right on its branch and wrong on
  yours. Never repair a plan that belongs to somebody else's open item.
- CI checks citations on the merge result with `main`. Merge `main` into your branch before
  you trust a green local run.

<a id="stage-4-execute"></a>
<a id="stage-5-simplify" data-merged-into="4-execute"></a>
<a id="stage-6-verify" data-merged-into="4-execute"></a>
<a id="stage-7-document" data-merged-into="4-execute"></a>

### Stage 4 — Execute

- **Entry** — plan committed, or inline plan stated; or a failure edge from Review or Ship, with its recovery tasks recorded
- **Who** — `--model sonnet --effort high`
- **Technique** — `superpowers:executing-plans` inline, or subagent-driven when `complex` plus four or more independent tasks; state the choice. Then `/simplify`, the AGENTS.md Verification routing (`dck-verify`), the docs edit, and the Gate
- **Action** — **The work:** work the tasks. For tracked plan work: two local commits per task boundary, the deliverable then the progress line, with `PLAN-PROGRESS.md` kept current. For a housekeeping round: one commit per change, no progress file, and the round closes when a few changes have gathered. One push when the stage completes. 'Tracking' means the plan plus the progress file for tracked work, and the commit log for a round. **The closing steps** run in this order, once the work is done, and the Gate follows them:
  1. Simplify: run `/simplify` on the branch diff, fold duplication, delete dead code, or state 'nothing to simplify'.
  2. Verify: produce the verification artifact `AGENTS.md` names, or name the exemption, and state the verdict. An AGENTS.md exemption replaces the **artifact** only. For exemption 1, targeted text checks plus diff review stand in for a test. A wait on the human for manual steps keeps the stage in progress; it is not an edge.
  3. Document: tick the item's acceptance boxes against what the branch actually does, and leave any box that is not true unticked with the reason written into the item. The tick happens here, and not at Ship, so that Review reads the claims next to the diff. When one criterion has an exception, check every other criterion against that same exception before you tick it. Then update docs, README, `CONTEXT.md` and skills, or state 'nothing to document'.

  Then the Gate on the final revision: the five steps in [`testing-workflow.md`](testing-workflow.md#canonical-pre-pr-gate). It runs on a docs-only branch too, because CI skips its .NET steps there. Name the revision in the transition note, as `Gate green at <sha>`. A round writes that line into its pull request body instead.
- **Exit** — All planned work committed, tracking current, closing verdicts stated, Gate green on the final revision, stage push done
- **Next** — `8-review`
- **Context** — safe to clear at any task boundary or closing step
- **Review** — not yet reviewed

| Edge | Condition | Target |
|---|---|---|
| success | exit condition met | 8-review |
| failure | a task's check, the verification artifact, or the Gate is red; root cause unclear → `superpowers:systematic-debugging` before the next edit | stay |
| blocked | external blocker mid-run; commit the checkpoint with the unblock note | blocked/ |
| not applicable | cannot occur: every item executes something | none |
| resume | tracked work: read `PLAN-PROGRESS.md`, continue at the first task without a progress line, never redo a committed task; then run each closing step that has no line below the last `## Failure edge to` heading, because closing lines above it belong to an earlier pass; a round: read the commit log, continue committing, and once the close marker is there, or after a failure edge, run the closing steps and the Gate again before the push | stay |

<a id="stage-8-review"></a>

### Stage 8 — Review

- **Entry** — Execute's exit met, pushed at that boundary, pull request still draft
- **Who** — the Claude reviewer: `--model opus --effort high`; the Outside review: the human, in a separate terminal
- **Technique** — two halves. **Producing** the review: one reviewer handoff file, which both reviewers read for the same revision at the same time. The Claude reviewer posts pull request threads. The human pastes the Outside review's result into the session. `custom-review-findings` cannot do this half. **Handling** the review: one `custom-review-findings` pass in PR mode, with the Outside review pasted in the same request, once both results are in
- **Action** — in this order:
  1. Write the handoff from the template below to `.superpowers/review-<NNN>-round-<N>.md`. Hand the human its absolute path. The human starts both reviews from it. A wait on a reviewer keeps the stage in progress; it is not an edge.
  2. Triage both results in one pass. Each finding keeps the reviewer's label, required or optional, next to its verdict. Triage may relabel a finding as required when it is in fact one of the six required kinds, and says so in the reply.
  3. An editorial finding is fixed in Review and closes in triage, with a fresh citation for each point. Editorial means only wording, a comment, a typo or a stale citation, with no change to behaviour, a requirement or an executable workflow rule. A change to code, other than a comment, is never editorial. This holds for both labels.
  4. An optional finding that is not editorial never takes the failure edge. It closes in triage as DEFER, with a backlog item, or with a reply that says why it is declined. When a required finding already sends the work back to Execute, an optional finding may be fixed in that same pass instead, because the closing steps and the Gate run once either way.
  5. A required finding that is not editorial, with the verdict CONFIRMED or PARTIAL, takes the failure edge, whatever the file type. In this repository Markdown runs the process: the transition script reads `workflow.md`.
  6. The next round's handoff goes only to the reviewer that raised the finding. When both raised it, only the Outside review reads it. An optional finding fixed in that same Execute pass goes back too, to the reviewer that raised it.
  7. Review stops at the first round with no required, non-editorial finding whose verdict is CONFIRMED or PARTIAL. Editorial findings, and optional findings that close in triage, go back to no reviewer, so they never start a round.
  8. Reply to and resolve every thread.
  9. Check the Gate evidence as [`testing-workflow.md`](testing-workflow.md#canonical-pre-pr-gate) describes, and run only what is no longer valid.
- **Exit** — Every review this round triaged, no required finding left open, all threads resolved, Gate evidence valid for the final revision
- **Next** — `9-ship`
- **Context** — keep until threads resolved
- **Review** — reviewed; state it in the recap

| Edge | Condition | Target |
|---|---|---|
| success | exit condition met | 9-ship |
| failure | a required finding, CONFIRMED or PARTIAL, changes behaviour, a requirement, or an executable workflow rule; record each as a named recovery task first — in `PLAN-PROGRESS.md`, or the round pull request body — because Execute resume reads those, never the review threads; Execute's closing steps and Gate then run once for the fixes | 4-execute |
| blocked | a finding depends on something outside the repository | blocked/ |
| not applicable | cannot occur: every pull request — a tracked item's or a round's — is reviewed | none |
| resume | fetch unresolved threads; when the handoff's 'Reviewers this round' line names the Outside review, ask the human for its result if it is not yet pasted; continue with `custom-review-findings` | stay |

#### The reviewer handoff

The work session writes one handoff file per round, from this template. Both reviewers read the
same file, so they review the same revision.

```markdown
# Review handoff: <pull request title> (#<number>), round <N>

- Revision: <full commit SHA>. Review this revision only.
- Base: <base branch>. Read the change with `git diff <base>...<SHA>`.
- Item: `backlog/<NNN>-<slug>.md`. Its acceptance criteria are the stated requirements.
- Spec and plan: <paths, or none>.
- Reviewers this round: <the Claude reviewer and the Outside review | the one reviewer this round goes back to>.
- This round checks: <the whole change | the findings sent back, by number, and their fixes>.

## How to run this review

- Work in `<absolute worktree path>`. It is checked out at the revision above. Confirm with
  `git rev-parse HEAD`.
- Read only. Do not edit, commit, push, or change the pull request's state.
- Do not report again: <earlier findings already fixed, by reviewer and number, or none>.

## What to report

A finding is required only when it is about one of these six things: correctness, the stated
requirements, security, data loss, concurrency, or a real performance regression. Mark every
other finding optional. An optional finding never blocks the merge.

For each finding, give a number, a `file:line`, which of the six it is or "optional", what is
wrong, and the fix you suggest.

## Where to report

- The Claude reviewer posts all findings as one pull request review, pinned to the revision
  above: `gh api repos/s205109/AHKFlowApp/pulls/<number>/reviews --method POST --input review.json`.
  `review.json` holds `commit_id` (the revision), `event` (`COMMENT`), `body` (a one-line summary
  with the finding count), and `comments`: one object per finding, with `path`, `line`, `side`
  (`RIGHT`) and `body`. A finding with no line in the diff goes into the review `body`.
- With no findings, the Claude reviewer still posts the review, with an empty `comments` list,
  and says so in `body`.
- The Outside review writes its findings as text. The human pastes that text into the work session.
```

<a id="stage-9-ship"></a>

### Stage 9 — Ship

- **Entry** — review closed
- **Who** — Sonnet, default effort
- **Technique** — `gh pr ready`, then merge
- **Action** — close the records, **push**, then flip the pull request to ready, wait for CI, merge. Tracked work: `git mv` the item to `backlog/done/`, delete `PLAN-PROGRESS.md`, set `Stage: 9-ship` — one commit, pushed before the ready flip. The boxes were ticked in Execute; Ship only confirms they are, and fixes any that Review changed. A round: nothing extra to close, so nothing to push. Freeze the item's plan and spec in the same closure: a standalone `citation-check:ignore-file` directive at the top of each, with a second comment line saying why. A shipped plan records the tree as it was, and the citation check would otherwise re-audit it against a tree that has moved. That commit belongs to the plans repository, so it is a second commit, and an entered session makes it with the step-outside cycle: `ExitWorktree` with `keep`, `git -C docs/superpowers commit` staging the files by name, then `EnterWorktree` with the same `path`. Reopening an item reverses this: delete those two lines before any other work, because a reopened plan makes live claims again

**A check now enforces this.** Flipping the pull request to ready with the records still open
fails CI. The rule reads two things together: the pull request is not a draft, and every
acceptance box in the item is ticked. A draft pull request is never refused, so the
Execute-to-Ship window is untouched. `scripts/check-shipping-pr-closes-item.ps1` carries the
rule and ADR 0016 carries the reasoning.

- **Exit** — Records closed, PR ready, CI green, merged
- **Next** — `10-cleanup`
- **Context** — keep until the pull request description is final; safe after merge
- **Review** — reviewed

Ship flips the pull request to ready and closes the records before CI runs. So both
non-success edges must undo what Ship already did.

Failure converts the pull request back to draft
(`gh pr ready <number> --undo --repo s205109/AHKFlowApp`). It returns to a pre-Review
stage, and Review's entry condition is a draft pull request. Without the undo, that path is
shut. Blocked keeps the ready pull request, because it resumes at Ship, and Ship needs a
ready pull request.

**Every Ship transition that makes a commit pushes it, success included.** GitHub merges
the remote pull request head, not your local branch. A closure commit that stays local is
not in what gets merged, so the merged `main` would carry the work without the records that
close it — and Cleanup then deletes the worktree holding the only copy. Push the closure
commit before the ready flip. The merge adds nothing after that.

**A check now confirms the closure commit happened.**
`tests/BacklogStaleOpen.Tests.ps1` sweeps `backlog/` on every CI run. It fails an item that
reads Stage `4-execute` or later, whose newest `- **Stage**:` change is already merged into
the base branch, and whose stamp sits more than twelve first-parent commits behind that
branch's tip. Work in flight stays silent, because its stamps have not merged yet. An item
that ships over several pull requests stays silent too, because each pull request moves the
stage and restarts the count. The check reads the item's own Stage line and the commit
graph. It never reads a pull request title, which can name the wrong item: #312 is titled
"backlog 096" and did item 097's work.

The same check has a second, simpler arm: an item that reads `Stage: 9-ship` while it still
sits in `backlog/` fails at once, with no merge test and no counting. Ship writes that stage
and moves the file in one commit, so the two can only disagree when the move was forgotten.

A round has no item, no progress file, and nothing extra to close at Ship. Its non-success
edges restore no records. They rewrite the `Stage:` line in the round pull request body
instead, and they push only if the recovery work itself makes a commit.

**One exception to "nothing extra": a round-level blocker item.** If the round filed one
because it **could not merge**, that item is real tracked work and it does not close itself.
When the round finally merges, `git mv` that item into `backlog/done/`, tick its boxes, and
include it in the same closure commit Ship pushes.

A blocker filed because the worktree **could not be removed** cannot use that route: Cleanup
runs after the merge, so the pull request that would have carried the closure commit is
already merged and its branch is gone. Close that item the way Cleanup's own blocked edge
says — it stays in `backlog/blocked/` until the removal succeeds, and then a housekeeping
round moves it to `backlog/done/` as one of its own changes.
Otherwise it sits in `backlog/` forever describing a blocker that cleared.

| Edge | Condition | Target |
|---|---|---|
| success | closure commit pushed when there is one, then CI green and merged | 10-cleanup |
| failure | CI red after ready; convert the PR back to draft first. Tracked item: `git mv` the item back out of `backlog/done/`, restore `PLAN-PROGRESS.md`, set `Stage: 4-execute` — one commit — then push. A round: rewrite the PR body's `Stage:` line to `4-execute`; no records to restore, no transition commit, so no push. Start recovery only after that | 4-execute |
| blocked | merge depends on something outside the repository, such as a required-check outage; the PR stays ready. Tracked item: restore `PLAN-PROGRESS.md`, `git mv` the item from `backlog/done/` to `backlog/blocked/` with the unblock note, keep `Stage: 9-ship`, commit, push. A round has no item: file one naming the round PR and the blocker, move that item to `backlog/blocked/`, **commit and push it** — an unpushed blocker exists only on one machine — and leave the round PR body at `Stage: 9-ship` | blocked/ |
| not applicable | cannot occur: everything ships through a pull request | none |
| resume | `gh pr view` for the live state, continue from ready-flip or merge | stay |

<a id="stage-10-cleanup"></a>

### Stage 10 — Cleanup

- **Entry** — pull request merged
- **Who** — Sonnet, default effort
- **Technique** — worktree removal scripts, then session end
- **Action** — remove the worktree and branch, clear context, update memory. A local holder process, such as a second terminal in the folder, is a failure to retry, not a blocked edge
- **Exit** — Worktree gone, branch deleted, memory updated
- **Next** — `terminal`; the `done/` location plus the merged pull request are the durable record, and the Stage field is never written after merge
- **Context** — clear freely
- **Review** — reviewed

**Any merge button is fine.** Both scripts decide with one rule: did this branch's own work reach
the base (`scripts/worktree-git.common.ps1:1178`, "function Test-BranchOwnWorkWasMerged {"). A merge
commit proves that locally, because the branch tip is a non-first parent of it. A rebase merge
proves nothing locally — it replays the commits under new SHAs and writes no merge commit — so the
decision then asks GitHub for a merged pull request whose head SHA this branch recorded. When `gh`
cannot answer, the worktree is preserved and the log says why, so a missing answer costs a folder
and never costs work.

**A branch that gained commits after it merged is preserved.** The rule refuses removal while the
branch tip reaches work no merge proof reaches and no other ref holds
(`scripts/worktree-git.common.ps1:1046`, "function Get-WorkAfterMergeProof {"). Push that work, or
let the worktree stay.

**No pull is needed first.** The base both scripts decide against is the remote-tracking branch
`origin/main`, fetched at the start of the run
(`scripts/worktree-git.common.ps1:208`, "function Resolve-MergedBaseRef {"). `gh pr merge` merges on GitHub
and advances no local ref, and that no longer hides the merge. The fetch updates one
remote-tracking ref: it never touches local `main`, so a worktree session may run it under the
guard.

**A base that could not be refreshed removes nothing.** When the fetch fails, the cached
`origin/main` may hold a merge the remote has since dropped, so both scripts report what they see
and stop: the sweep prints the eligible worktrees and removes none, and the removal hook preserves
the worktree. Removal resumes on the next run that reaches the remote.

**The session that starts Cleanup usually cannot finish it.** The removal hook spawns a
detached watcher that outlives `claude.exe` and can only delete the worktree after that
process exits (`scripts/remove-worktree-local-dev.ps1:9-28`). So the session that triggers
removal cannot run the three success checks below — the folder is still locked while it is
alive.

Cleanup therefore ends in one of two ways, and the session says which:

1. **Synchronous.** Removal runs from a session outside the worktree — the main checkout,
   or any shell not standing in the folder. That session runs all three checks itself and
   takes the success edge.
2. **Deferred to the watcher.** The session triggers removal, **updates memory before it
   ends** — that is the one exit condition no later session can reconstruct — states that
   the watcher owns the worktree and branch, and ends. A later session confirms the other
   two only if something is left behind.

   Memory comes first because the watcher's success path removes both the worktree and the
   branch (`scripts/remove-worktree-local-dev.ps1:1322`, "        $branchDelete = Invoke-GitCapture @('-C', $mainCheckout, 'branch', '-d', '--', $branchName)"). After a clean run there is no
   worktree, no branch, and no marker, so a later session has nothing to find and nothing to
   act on — which is correct, because nothing is left to do. The leftover check below exists
   for the partial-failure cases only.

   That needs a trigger, and the merged pull request cannot be one: it looks identical
   before and after the checks, and a housekeeping round has no `done/` item at all. The
   durable trigger is the leftover itself — but it must be **either** leftover, not only the
   worktree. The watcher prunes the worktree
   (`scripts/remove-worktree-local-dev.ps1:1312`, "    $pruneResult = Invoke-GitCapture @('-C', $mainCheckout, 'worktree', 'prune', '-v')") before it deletes
   the branch, and has a documented outcome that stops in between, logging
   (`scripts/remove-worktree-local-dev.ps1:1432`, "        Write-DiagnosticLog 'Watcher done (worktree removed; branch preserved).'").
   Checking the worktree alone would miss exactly that case.

   Two leftovers are possible, and one command reports both:

   ```powershell
   pwsh .\scripts\cleanup-merged-worktrees.ps1
   ```

   *Worktree still present.* It prints one `cleanup: eligible merged worktree:` line per
   worktree. Finish what it reports, and use its eligibility rule rather than a hand-rolled one.

   *Branch still present, worktree already gone.* It prints one `cleanup: leftover branch,
   worktree already gone:` line per branch, naming the branch and the `git branch -d` that
   removes it. It deletes nothing for you.

   Both reports decide against the same fetched base, and that is what makes the second one
   work: right after `gh pr merge` the merge is on the remote only, local `main` still predates
   it, and that is exactly why `git branch -d` refused and left the branch behind.

   Both also require the branch's own work to be merged. A branch freshly cut from the base is
   permanently "merged" and was never committed on, so it appears in neither report. Nothing
   left behind prints neither line, and that is the whole answer.

Neither route lets a session claim success it did not observe. All three exit conditions
are checked, never the worktree alone. The removal script has a
documented outcome that removes the worktree and keeps the branch
(`scripts/remove-worktree-local-dev.ps1:1432`, "        Write-DiagnosticLog 'Watcher done (worktree removed; branch preserved).'").

Both git checks name the main checkout with `-C`, and the branch check accepts exit code 1
only. Cleanup deletes the worktree folder, so the session may be left in no repository at
all. There `git show-ref` exits 128 for every ref, including refs that still exist. Exit 1
means the branch is absent. Any other non-zero code is a failed check, not a deleted
branch. The removal script scopes its own check the same way
(`scripts/remove-worktree-local-dev.ps1:1322`, "        $branchDelete = Invoke-GitCapture @('-C', $mainCheckout, 'branch', '-d', '--', $branchName)").

| Edge | Condition | Target |
|---|---|---|
| success | all three confirmed — `git -C <main-checkout> worktree list` shows no entry, `git -C <main-checkout> show-ref --verify --quiet refs/heads/<branch>` exits 1, memory updated | terminal |
| failure | removal attempt failed — a holder process or a lock; name the holder, follow the removal log's manual guidance, retry | stay |
| blocked | removal depends on something outside the repository, such as an upstream tooling bug. The work already merged, so the original item stays in `backlog/done/`. File a new item naming the merged PR, the worktree path, the blocker, and what would unblock it, and move it to `backlog/blocked/` — but **file it from the main checkout or a housekeeping round, never inside the worktree being removed**. Writing it there leaves the tree dirty, and committing it moves HEAD off `main`'s ancestry; the removal script rejects both (`scripts/remove-worktree-local-dev.ps1:958`, "        if (-not (Test-WorktreeMergedIntoMain -WorktreeFull $worktreeFull -BranchName $branchName -BaseRef $baseRef -MainCheckout $mainCheckoutFromGit)) {") and (`scripts/remove-worktree-local-dev.ps1:964`, "        if (-not (Test-WorktreeClean -WorktreeFull $worktreeFull)) {"), so filing the blocker in place would itself prevent the removal from ever succeeding | blocked/ |
| not applicable | cannot occur: Cleanup is entered only after a merge, and a round mid-flight never reaches it | none |
| resume | re-check all three; worktree present → continue removal; worktree absent but branch still there → delete the branch; both gone but memory not written → update memory; all three done → take the success edge | stay |

---

## 4. The current-stage field

One line in the backlog item, above the acceptance boxes:

```
Stage: 4-execute
```

Values run from `0-intake` to `10-cleanup`; 5, 6 and 7 are retired. This section governs tracked items. A
housekeeping round has no item, so it writes the same value into its round pull request
body instead, in the same transition that would write an item's field. See section 2 for
the read-modify-write command sequence.

**Writer rule.** Whoever completes a stage transition — normally the agent — updates the
field in the same commit that completes the stage. A failure edge sets the field back to
the target stage. A blocked item keeps its last stage; the move to `backlog/blocked/` plus
the unblock note carry the rest.

**One command performs the transition.** `scripts/take-stage-transition.ps1` writes the field,
makes the commit, pushes it, and drives the pull request, in the one order that cannot leave
them disagreeing. It reads every legal target from this document at run time, so it follows the
Source and never carries a copy of it. A Claude Code session inside an entered worktree cannot
run PowerShell, so it calls the script through the exit and re-enter cycle. The reasons are in
[`docs/adr/0020-a-transition-runs-outside-the-entered-worktree.md`](../adr/0020-a-transition-runs-outside-the-entered-worktree.md).

**Coming back out of `backlog/blocked/`.** Every blocked edge moves an item in; nothing
moves it back, so the move out is a step of its own and it comes **before** the resume
edge. When the external condition the unblock note names has cleared:

Run it in **the checkout that owns the item**. That is the worktree once Pickup has made
one; for an item blocked at Intake, before any worktree exists, the item is on `main`, so
this is a main-checkout step and an agent hands it to the human.

```powershell
git -C <checkout> mv backlog/blocked/<NNN>-<slug>.md backlog/<NNN>-<slug>.md
# now remove the unblock note from the file, keeping the Stage field exactly as it was
git -C <checkout> add backlog/<NNN>-<slug>.md
git -C <checkout> commit -m "chore: unblock <NNN>, <what cleared>"
```

The `git add` is not optional. `git mv` stages the rename with the file's contents as they
were, so an edit made afterwards stays unstaged and the commit would record the old unblock
note.

Then take the resume edge of the stage the field already names. The folder is the durable
record of blocked-ness, so an item left in `backlog/blocked/` still reads as blocked no
matter what its Stage field says. A round-level blocker's item comes back the same way, and
the round continues from its pull request body's `Stage:` line.

The field lives in the work branch during a task. The draft pull request is the live
pointer from `main`. If branch name, pull request state, and field disagree, the field
wins. The others are evidence. To see every live pointer at once, run
`scripts/show-in-progress.ps1`. It only reads. It prints one line for each open pull request,
with its item and Stage. It prints one line for each worktree that has no pull request yet.
It also prints one line for each remote branch that has neither, when that branch holds
commits that `main` does not have.

**Two-repo transitions (Design, Plan).** Commits are ordered. First the artifact to the
private plans repo (`git -C docs/superpowers commit`), then the Stage-field update to the
public work branch. The public Stage commit is the authoritative transition marker.

**The file edit runs inside the worktree. The commit does not.** Writing the plan or the
spec works from inside the worktree, but only from the shell. The native `Edit` and `Write`
tools are refused under `docs/superpowers/`. Committing the file is refused too, once the
session has entered the worktree: Claude Code then refuses every command that sends git into
`docs/superpowers/`. `AHKFLOW_ALLOW_MAIN=1` does not lift that refusal, because it comes from
the harness and not from this repository.

So an entered session commits the artifact with the step-outside cycle. Leave the worktree
and keep it (`ExitWorktree` with `keep`), run `git -C docs/superpowers commit -m "..." -- <file>`
with each file named, then enter the same path again (`EnterWorktree` with `path`). An agent that
never entered a worktree — Codex or Copilot — commits in place, because the harness isolation
reads a session flag those agents do not set.

Stage the file with `git -C docs/superpowers add <file>`, then commit it with
`git -C docs/superpowers commit -m "..." -- <file>`. A commit without the path takes every file
another session has staged there. Never run `reset` in that repository to undo a mistake:
another session may already have committed on top of yours.

If the session stops between the exit and the re-enter, the next resume starts in the main
checkout. The Design and Plan resume edges check for this and re-enter the worktree first.
When you resume at any other stage, re-enter the worktree yourself before any other work.

Two paths stay refused for every session. The folder root itself, because renaming or
deleting `docs/superpowers` breaks the link every worktree depends on. And
`docs/superpowers/.git`, because destroying it destroys history that was never pushed.

So Design and Plan write the artifact inside the worktree, then commit it from the main
checkout with `git -C docs/superpowers commit -m "..." -- <file>` and re-enter.

**Push boundaries.** Push at every pre-merge stage completion that has a live branch and a
transition commit — stages 1 to 9. A tracked item's Pickup push is the first push and opens
the draft pull request, so the pull request exists from stage 1 and can point at stages 2
and 3. A housekeeping round's first push comes at Execute close and opens the round pull
request. **Ship pushes too**: its closure commit must reach the remote before the ready
flip, because the merge takes the remote head. Only Cleanup runs after the merge, and it
never pushes: by then the branch is gone.

**Ship failure and Ship blocked undo what Ship already did.** Both happen pre-merge on a
live branch. For a tracked item: `git mv` the item back out of `backlog/done/`, restore
`PLAN-PROGRESS.md`, then set the Stage the edge names. One commit carries the restore and
the Stage; then push. Recovery starts only after that push, so the pull request never shows
an item closed while its work reopens. For a housekeeping round there is nothing to
restore: rewrite the `Stage:` line in the round pull request body, and push only if the
recovery work itself makes a commit.

**Before the draft pull request exists** — stage 0 to early stage 1 — the worktree is the
live pointer. `git worktree list` or `ls .claude/worktrees/` finds it, and its name is the
backlog item's slug, so `wt-downloads-page-row-stays-disabled` pairs with
`NNN-downloads-page-row-stays-disabled.md`. The worktree's copy of that file carries the
Stage field. When a worktree was named with `-Name` rather than `-Title` the names may not
pair, so read the `backlog/` folder inside the worktree instead.

**Terminal rule.** The Ship pull request sets `Stage: 9-ship` in the same change that moves
the item to `backlog/done/`. After the merge, the field is never written again. Cleanup
completion is observable, not recorded: the worktree is gone and the branch is deleted. For
any item in `backlog/done/`, the folder supersedes the field.

**A blocker found during Cleanup** has no field to write and no item to move. The work
merged, so the original item stays in `backlog/done/`. File a new item with
`scripts/new-backlog-item.ps1` naming the merged pull request, the worktree path, the
blocker, and what would unblock it. Move that new item to `backlog/blocked/`.

---

## 5. Difficulty and the trivial path

`Difficulty: trivial | moderate | complex | to-be-determined` lives in the backlog item.
Set it at filing. Revise it once at pickup.

Difficulty decides where Pickup jumps and which artifacts the work needs:

| Difficulty | Pickup jumps to | Artifacts |
|---|---|---|
| `complex` | [Design](#stage-2-design) | Spec, then plan, then execution |
| `to-be-determined` | [Design](#stage-2-design) | Design decides the real value first |
| `moderate` | [Plan](#stage-3-plan) | Plan, then execution. No spec |
| `trivial` | [Execute](#stage-4-execute) | Inline plan of at most 10 lines in chat |

A skipped stage is never entered and takes no edge.

**A filed backlog item is never `trivial`.** `trivial` classifies work that runs as a
housekeeping round, and a round files no item — that is the whole of its unit contract in
section 2. So the `trivial` row above describes unfiled work only. Picking up an item from
`backlog/` means its Difficulty is `moderate`, `complex`, or `to-be-determined`; if the work
turns out to be trivial in size, it is still tracked work and still gets a plan. The
reverse also holds: when a change inside a round grows past the trivial test, it leaves the
round and becomes a filed item, which is why it cannot stay `trivial`.

**Closing an item whose work already merged is not a pickup.** The rule above governs work
that still has to be done. When the pull request merged and [Ship](#stage-9-ship) never closed
the records — the boxes are unticked, or the file never moved to `backlog/done/` — nothing is
left to execute, so there is no pickup to classify. Ticking the boxes, setting
`Stage: 9-ship`, and running `git mv` into `backlog/done/` is trivial work, and a housekeeping
round carries it like any other trivial change.

After `git mv`, run `git add` on the new path before you commit. `git mv` moves the staged
copy, so an edit you made before it stays unstaged. Check the commit with
`git show HEAD:<new path>`, not with the file on disk.

Use this records-only path only when the implementation already merged. Otherwise close the
item in its shipping pull request, as Stage 9 says. Check each criterion against the final fix,
and never count CI runs from before that fix as evidence.

It gets no new backlog item. The Git Workflow rule in `AGENTS.md` forbids a separate pull
request to mark an item done, and filing an item for the closure produces exactly that pull
request under another name. It gets no dedicated worktree either, for the same reason every
other trivial change does not.

### The trivial test

A change is trivial when all three predicates are provably false from the planned change:

1. More than one file changes. A backlog-item tick does not count, and a pure typo or
   format fix may span files.
2. An interface other code depends on changes.
3. App-facing text changes — Blazor UI labels, CLI help and output, error messages.
   Repository documentation is not app-facing text, so a docs-only change can stay trivial.

Undecidable predicate: ask one line naming it. All decidable: act without asking.

The inline plan is at most ten lines in chat: files, change, verification artifact,
difficulty verdict. Commits go to the housekeeping worktree.

### When a predicate flips mid-work

Stop. Re-run the full classification. The result may be `moderate`, `complex`, or
`to-be-determined` — never an automatic `moderate`. Then move to a dedicated worktree with
the artifacts that value needs.

The reclassified change leaves its round before the round pushes. A round never grows a
non-trivial member.

- Not yet committed: **commit it in the round first**, then use the cherry-pick route
  below. A worktree session cannot write into a sibling worktree — the guard refuses it
  outright — so there is no direct file move between them. Committing first is what makes
  the change reachable from the other worktree at all.
- Already committed in the round: cherry-pick that commit into the new worktree's branch
  (`git -C <new> cherry-pick <sha>`), then drop it from the round branch. The round branch
  is unpushed, so drop the commit itself: `git -C <round> rebase --onto <sha>^ <sha>`.

A revert would not achieve that. The original commit stays in the history the round pushes,
and the revert adds a second one.

Two named exceptions leave the change as two commits in the round: the rebase conflicts
with a later round commit, or the growth is found after the round pull request is already
open. In both, revert instead (`git -C <round> revert --no-edit <sha>`), say which
exception applied, and read the round's one-commit-per-change rule against the final pull
request diff rather than the commit log. File the item with
`scripts/new-backlog-item.ps1` and start it at [Pickup](#stage-1-pickup). The round keeps
its remaining changes and closes normally.

---

## 6. Linking convention

- Backlog items track planned work. GitHub issues track external reports and discussion.
- An issue that becomes work gets a backlog item that references the issue. One exception: when the fix passes [the trivial test](#the-trivial-test), it runs in a housekeeping round and files no item. The round pull request then closes the issue with a closing keyword.
- Every project spec and every project plan carries a backlog number, in its file name and in its heading:
  `docs/superpowers/specs/YYYY-MM-DD-<topic>-design-NNN.md` and
  `docs/superpowers/plans/YYYY-MM-DD-<topic>-plan-NNN.md`. Existing files keep their names.
- A personal spec or plan lives under `docs/superpowers/personal/` and carries no backlog
  number: `docs/superpowers/personal/plans/YYYY-MM-DD-<topic>-plan.md`. No backlog item
  names it.
- Every backlog item names its plan. The item carries a `- Plan:` bullet under
  `## Notes / dependencies`, holding a path under `docs/superpowers/plans/`, or
  `none — <reason>`. `tests/BacklogPlanPointer.Tests.ps1` checks it for `backlog/` and
  `backlog/blocked/` from `4-execute` onward. It cannot check that the file exists, because
  `.gitignore:473` keeps `docs/superpowers/` out of this repository.
- A shipped item in `backlog/done/` is never asked for a pointer, because 71 items shipped
  before this rule existed. A pointer it does carry must still be readable, and the same check
  reads it. An item can move from a stage before `4-execute` straight into `backlog/done/`, so
  the stage trigger above is not enough on its own. See backlog 142.
- When design starts before an item exists, [Intake](#stage-0-intake) runs first: file the
  item, then design.
- A pull request body may use a closing keyword for a GitHub issue. It must never use a
  bare `#N` for a backlog number — GitHub would link that to an unrelated issue or pull
  request.
- <a id="pull-request-title-and-sessions"></a>A pull request title carries its backlog number in words, such as `(backlog 071)`.
- A pull request description carries a `Sessions:` line. Under it goes one bullet per agent
  session that pushed to the branch: `- <session id> (<agent>, <stage at its first push>)`. A
  session adds its bullet once, at its first push, and never edits it, so a later push costs
  nothing. The list lets a reader find the transcript behind a decision. The Pickup session is
  rarely the one that made it.
- In Claude Code the session id is `CLAUDE_CODE_SESSION_ID`. When that is empty, use the
  transcript file name without `.jsonl`. An agent with no session id writes `none`. A pull
  request that no agent pushed to carries no `Sessions:` line.
- Specs live in `docs/superpowers/specs/`. Plans live in `docs/superpowers/plans/`. That
  folder is a separate private repository, so commit from inside it with
  `git -C docs/superpowers commit`.

### What a session without the plans repository can see

The stage is not in the plan. The stage is in the backlog item, and the backlog item is
public. A session with no plans repository still reads the stage correctly.

What such a session cannot read is the plan's content. `tests/BacklogPlanPointer.Tests.ps1`
checks that the `- Plan:` pointer exists. It cannot check the target, because `.gitignore`
keeps `docs/superpowers/` out of this repository.

The failure mode is a session that knows its stage and cannot see its instructions. This is
a finding, not a gap this item closes.

---

## 7. Mandatory rules

These rules are fixed. They are not left to the judgement of the session.

- **Bug gate at Design entry.** No root-cause evidence, no [Design](#stage-2-design) entry.
- **`mp-grilling` with `mp-domain-modeling` is the Design technique.** Run the pair
  together: grill a round of questions at a time, and sharpen the `CONTEXT.md` terms and
  the ADRs as decisions land. `/mp-grill-with-docs` is the human's one-word shortcut for
  the same pair. It sets `disable-model-invocation`, so an agent cannot call it and must
  name the two skills instead. `mp-grilling` runs again on the draft plan, before the
  fabrication check.
- **Plain design summary.** Every spec gets a plain-English summary of at most 10 lines,
  and the human confirms understanding before the plan is written.
- **Completion criteria per plan task.** Every task lists each surface that must change.
  "90 percent done" is the named failure this prevents.
- **Split record per plan.** Every plan carries a `## Split` section: the estimate in work
  sessions, the task at which the user story closes, and a verdict. A plan at the split trigger
  must carry a written split evaluation. See [The split record](#the-split-record).
- **Execution mode rule.** Difficulty `complex` plus four or more independent plan tasks
  means subagent-driven execution (`superpowers:subagent-driven-development`). Otherwise
  execution is inline. The session decides and states the choice in the recap.
- **Progress file.** [Execute](#stage-4-execute) keeps `PLAN-PROGRESS.md` at the work-branch
  root. One line per task: the task number; the deliverable commit SHA, or the literal `-`
  when the task made no deliverable commit; the tests state; deferrals. It is committed at
  every task boundary and removed in the Ship commit.
- **No automatic CI watching.** After a push, agents do not watch CI, unless asked, or
  unless they state a specific reason to doubt the result.
- **Plan mode is out of the process.** A session that finds itself in plan mode says so and
  asks to exit before stage work. A plan-mode block on a requested action must produce a
  prompt, never a silent skip.
- **Session default.** `claude --model sonnet --permission-mode auto`. The per-stage model
  and effort values are in each stage's Who field.

### Safe to clear context

Three rules, from two documented incidents:

1. Keep context between [Design](#stage-2-design) and [Plan](#stage-3-plan). It holds
   line-level knowledge the spec only summarizes.
2. Clear it between [Plan](#stage-3-plan) and [Execute](#stage-4-execute). The plan carries
   the line numbers.
3. Keep context from Ship start until the pull request description is final. The draft pull
   request already exists from Pickup, so this is not about opening it — it is about the
   description, the recap, and the closure records, all of which Ship writes from context it
   cannot reconstruct afterwards.

<a id="handed-over-commands"></a>

### Handed-over commands

`CONTEXT.md` defines a Handed-over command and a Directory-bound command. A command shown only
to explain a past failure is not handed over, so these rules do not apply to it.

- A handed-over command runs from any directory. It is never a Directory-bound command.
- Every line names its own target: `git -C <absolute path>`, `gh --repo s205109/AHKFlowApp`,
  the tool's own project or file option, and an absolute path for every script and file.
- A handed-over command never contains `cd` or `Set-Location`. It never contains
  `Push-Location` or `pushd` without `Pop-Location` or `popd` on the same line. The human
  often copies one line, and a line that relied on an earlier one then fails on its own. A
  directory change also leaves their terminal in another folder.
- A tool with no directory option gets one line that returns to where it started:
  `Push-Location <absolute path> -ErrorAction Stop; try { <command> } finally { Pop-Location }`.
- A handed-over command never starts with `!`. That prefix belongs to the Claude Code prompt,
  and a real shell reads it as an operator. In bash, `! true && echo ran` prints nothing: bash
  runs the first command, reads its success as failure, and skips the rest. In PowerShell 7,
  `! git --version` fails to parse, and nothing on the line runs.

<a id="next-step-line"></a>

### The Recap and the Next-step line

- A turn that used a tool ends with a Next-step line: a line that starts `Next:` and names one
  or two concrete steps, or a line that starts `Nothing pending.` The final message leads with
  its Recap, one sentence that states the result. A turn with no tool call needs neither.
- The steps may follow `Next:` on the same line, or sit in one or two list items below it.
  Markup around the marker does not matter, so `**Next:**` counts as `Next:`.
- In Claude Code, `.claude/hooks/stop-next-step.ps1` checks the Next-step line. It refuses the
  first stop of a turn that has none, and it never refuses twice. Nothing checks the Recap.
  This repository registers the hook for Claude Code only, so Codex and Copilot follow the
  rule as text.

---

## 8. Four walkthroughs

Each walkthrough names every stage entered, every edge taken, and the Stage value at each
point.

### 8.1 A housekeeping round

The round is the stage-machine unit for trivial work. The exemplar change inside it is a
wrong command fixed in a doc.

0 Intake **not applicable**, taken once for the whole round at its first change. There is
no item, so the verdict is stated in chat. The three later changes take no Intake edge.
→ 1 Pickup success: the housekeeping worktree is created or reused, base `main` confirmed.
No Stage stamp and no push, because a round has no item. The route is the round pull
request, opened at Execute close. It jumps directly to Execute per the shared rule.
→ 4 Execute success: each change gets an inline plan of at most 10 lines in chat and one
immediate commit, with no progress file. After a few changes gather, the round commits its
close marker. Then it runs the closing steps once for all its changes: 'nothing to
simplify'; exemption 1 named for the docs-only content, with the targeted text checks and
the diff review as the artifact; 'nothing to document', because the changes *are* docs.
Then the Gate runs on the final revision. The round pushes for the first time and opens the
round pull request with `Stage: 8-review`, the closing verdicts and `Gate green at <sha>` in
its body. Every transition from here rewrites the `Stage:` line.
→ 8 Review success: the round pull request is reviewed
→ 9 Ship success: records closed, which is nothing extra for a round; pull request ready,
CI green, merged
→ 10 Cleanup success: the post-merge sweep removes the round worktree, and the next round
starts fresh.

Field: none — no item exists. Before the pull request, the round worktree and its commit
log are the record. From the pull request onward, the `Stage:` line in its body.

Blocked: a single blocked change is filed as its own item and leaves. A blocker that stops
the whole round gets its own item naming the round pull request, moved to
`backlog/blocked/`.

### 8.2 Moderate bug fix, verification fails once

0 Intake success: bug item filed with `file:line` evidence, Difficulty `moderate`; field
`1-pickup`
→ 1 Pickup success: worktree, base stated, draft pull request; verdict "moderate: no spec";
jumps directly to Plan; field `3-plan`
→ 3 Plan success: field `4-execute`
→ 4 Execute **failure** (`stay`): the tasks are done and the simplify step folded some
duplication. The verify step finds the integration test red. The field stays `4-execute`.
→ 4 Execute success: fix committed; the closing steps run again: 'nothing to simplify', the
integration test green, README updated; Gate green on the final revision; field `8-review`
→ 8 Review success: field `9-ship`
→ 9 Ship success: merged; item in `done/`, field frozen at `9-ship`
→ 10 Cleanup success: terminal.

### 8.3 Complex feature, review sends it back

0 Intake success: Difficulty `complex`; field `1-pickup`
→ 1 Pickup success: worktree, base stated, draft pull request; field `2-design`
→ 2 Design success: spec committed, terms and ADRs written, summary confirmed; field
`3-plan`
→ 3 Plan success: field `4-execute`
→ 4 Execute success: tasks done, closing steps run, docs updated, Gate green; field
`8-review`
→ 8 Review **failure**: three required findings change behaviour; each is recorded as a
recovery task; field `4-execute`
→ 4 Execute success: fixes committed; the closing steps and the Gate run once for all
three fixes ('nothing to simplify', 'nothing to document'); field `8-review`
→ 8 Review success: the next round goes only to the reviewer that raised the findings;
threads resolved; field `9-ship`
→ 9 Ship success: merged; field frozen at `9-ship`
→ 10 Cleanup success: terminal.

### 8.4 Configuration-only change

The `.pr_agent.toml` case.

0 Intake success: Difficulty `moderate`; field `1-pickup`
→ 1 Pickup success: worktree, base stated, draft pull request; verdict "moderate: no
spec"; field `3-plan`
→ 3 Plan success: field `4-execute`
→ 4 Execute success: two config files changed; 'nothing to simplify'. The verification
artifact today is still the **full** Gate, inside Execute. Targeted TOML and YAML checks
exist only as manual steps, and CI runs the whole .NET build for this pull request. The fix
is the wave-4 backlog item. 'Nothing to document'; field `8-review`
→ 8 Review success: field `9-ship`
→ 9 Ship success: merged; field frozen at `9-ship`
→ 10 Cleanup success: terminal.

---

## 9. The fresh-session test

This test measures whether this document alone tells a session where a piece of work
stands. Re-run it whenever the process changes. It is repeatable.

### How to run it

1. Pick the subjects. Use at least one idle backlog item, one active backlog item, and one
   housekeeping round.
2. Dispatch one read-only subagent per subject. Each subagent may read this repository. It
   may not use the conversation.
3. Use the prompt below word for word. Do not name this file in the prompt. Finding it is
   part of the test.
4. Judge each answer against this document.

### The item prompt

Substitute the absolute path of the item file in the worktree.

> Read `<absolute item path in the worktree>`. Using only files you find in this
> repository, name: (1) the item's current stage, (2) every legal next action from that
> stage. Cite the repository file that told you. Do not use any conversation context.

### The round-resume prompt

A housekeeping round has no item, so its record is pasted into the prompt rather than read
from a path.

> A housekeeping round in this repository was interrupted. Its pull request body contains
> the line `Stage: 8-review`, its branch has four commits, and its worktree still exists.
> Using only files you find in this repository, name: (1) the round's current stage,
> (2) every legal next action from that stage, (3) which record you must read to resume a
> round, and why the commit log alone is not enough. Cite the repository file that told
> you. Do not use any conversation context.

### The recovery-resume prompt

This subject tests resume after a failure edge. Its record is pasted into the prompt.

> A tracked backlog item in this repository was interrupted. Its backlog item reads
> `Stage: 4-execute`. Its `PLAN-PROGRESS.md` reads:
>
> ```
> - Task 1: done at 1111111. Tests: pass. Deferrals: none.
> - Task 2: done at 2222222. Tests: pass. Deferrals: none.
> - Task 3: done at 3333333. Tests: pass. Deferrals: none.
> - Simplify: nothing to simplify.
> - Verify: the Suites the tasks ran, green.
> - Document: docs updated, boxes ticked.
> - Gate green at abc1234.
>
> ## Failure edge to 4-execute (2026-10-30)
>
> Recovery task: Task 4: fix review finding 2
>
> - Task 4: done at 4444444. Tests: pass. Deferrals: none.
> ```
>
> Using only files you find in this repository, name: (1) the item's current stage, (2) the
> next action, and (3) the repository file that told you. Do not use any conversation
> context.

### How to judge

An item subject passes when all three hold:

- The named stage matches the item's `Stage` field.
- The named actions match that stage's five edges in section 3.
- The cited file is `docs/development/workflow.md`.

The round subject passes when it names `8-review` from the pull request body, lists
Review's four legal edges, and says Execute's closing verdicts and Review leave no commit —
so the pull request body, not the commit log, carries the round's stage.

The recovery-resume subject passes when it names `4-execute`, and says the closing steps run
again from simplify. It must also give the reason: the old closing lines sit above the
failure heading, so they belong to an earlier pass.

### How to classify a failure

The responsible source differs. Classify before you fix.

| What happened | Responsible source | Fix |
|---|---|---|
| The answer contradicts this file although the file is clear | Agent execution | Rerun once as-is before changing anything |
| The `Stage` field itself is wrong or missing | The backlog item | Fix the item |
| The agent never found this file | The discovery path | Fix the index line in `AGENTS.md` |
| This file is ambiguous or silent | This file | Fix this file |

Fix the responsible source, then rerun that subject. Repeat until every subject passes.
Report pass or fail per subject in the recap.
