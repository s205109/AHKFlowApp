# AHKFlowApp

Where a user defines the text expansions and keyboard shortcuts they want on Windows, organizes them into profiles, and generates the AutoHotkey scripts that run them. The app authors scripts; it never runs them.

## Language

### Short forms

Some places in the UI are too narrow for a full term. A chip or a dense grid cell is an example.

In those places you may shorten a canonical term, but only by removing words from it. Never swap in
a different word. "All profiles" is allowed, because it is "Apply to all profiles" with two words
removed. "Any" is not allowed, because it is a different word — that is why it appears under
_Avoid_.

Use the full term everywhere there is room, such as a dialog or a form label.

| Canonical term | Short form |
|---|---|
| Apply to all profiles | All profiles |
| Applies to no profile | No profile |

### Definitions

**Hotstring**:
An AutoHotkey rule that fires when typed characters match its Trigger. Its Kind decides what firing does — inserting text, a formatted date or time, a Macro sequence, or whatever a Raw definition says.
_Avoid_: abbreviation, snippet, expansion, shortcut

**Hotkey**:
A key plus any of Ctrl/Alt/Shift/Win that runs one Action.
_Avoid_: shortcut, binding, keybinding, accelerator

**Item**:
A Hotstring or a Hotkey, when it does not matter which of the two it is. Use it where both are
meant, such as the Recycle Bin or an entry's history.
_Avoid_: type, entity, record, object

**Trigger**:
The characters a user types to fire a Hotstring. Hotkeys have no trigger — they have a key and modifiers.
_Avoid_: abbreviation, alias, shortcut

**Replacement**:
The Kind-specific content of a Hotstring: literal text for Text, a token sequence for Macro, the entire normalized definition for Raw. Date & time hotstrings have no Replacement — they carry a format and optional offset instead.
_Avoid_: expansion, output, body, value

**Kind**:
Which flavour of Hotstring a definition is — Text, Date & time, Macro, or Raw. Decides how that Hotstring's Replacement is read.
_Avoid_: type, mode

**Action**:
What a Hotkey does when it fires — one of Send text, Send keys, Run, Window, Remap, Disable, or Raw. Code spells the first two `SendText` and `SendKeys`, the same way it spells the Kind Date & time `DateTime`; text an owner reads uses the spaced form. Decides which fields that Hotkey carries and how its line is generated; it is to a Hotkey what Kind is to a Hotstring.
_Avoid_: type, command, operation

**Macro**:
A Kind whose Replacement is a sequence of literal text, Enter and Tab key presses, and an optional cursor marker rather than one run of text.
_Avoid_: template, placeholder snippet

**Raw**:
A Kind holding one complete AutoHotkey hotstring definition instead of structured fields. The app normalizes its layout, lifts leading comments into the description, and derives its Trigger from the definition text, which stays the single source of truth (see ADR-0002).
Also an Action, holding a verbatim body a Hotkey runs instead of structured fields. Only its shape is checked; the app writes it into the Profile script unchanged, so a mistake in one can stop the whole script from loading (see ADR-0004).
_Avoid_: Script (a retired name for this Kind), custom, advanced

**Remap**:
The Action that makes a Hotkey's key behave as another key. It names one destination key and nothing else — no modifiers, no further action.
_Avoid_: rebind, swap, alias

**Run target**:
The application, URL, or folder a Run Action launches. It is a command line rather than a path, so arguments are allowed; which of the three it is labelled as only changes how the app presents it, never what is generated.
_Avoid_: path, executable, program

**Delivery**:
How a Text Hotstring's Replacement reaches the target window — typed keystroke by keystroke, or pasted through the clipboard. Auto picks between the two by Replacement length.
_Avoid_: send mode (AutoHotkey's own SI/SP/SE setting, which a Profile script sets once globally), output function, paste mode, method, Hotstring (the current UI label for typed delivery)

**Window context**:
The restriction that limits a Hotstring or a Hotkey to windows matching a given executable, window class, or title substring. A Hotstring or Hotkey without one fires in every window.
_Avoid_: scope, filter, condition

**Options**:
The settings that shape how a Hotstring fires: case sensitivity, triggering inside words, and Ending character behavior. Structured Kinds expose them as individual toggles; a Raw definition instead carries them as flag letters inside its definition text, which alone governs how it fires.
_Avoid_: flags (for the toggles), settings, modifiers

**Ending character**:
The character — a space, period, enter, or similar — typed after a Trigger to fire its Hotstring. A Hotstring can waive it (firing the moment the Trigger completes) or omit it from what the Replacement produces; omitting is meaningful only when one is required.
_Avoid_: terminator, delimiter, end char

**Description**:
A user's note on a hotstring or hotkey, carried into its Profile script as a comment above the definition. For a Raw Hotstring it is lifted from the leading comments of the pasted definition.
_Avoid_: comment, note, label

**Known shortcut**:
A key and modifiers that something outside AHKFlow uses. It is a record of a use, not a problem — a problem only exists once a Hotkey matches one. Not the same as two AHKFlow hotkeys sharing a combination, which the app refuses outright.
_Avoid_: conflict, clash, collision, duplicate, reserved, blacklist

**Used by**:
What uses a Known shortcut — Windows, a named application, or a label the Owner types. An Owner who records a Visual Studio shortcut has not become the user of it; Visual Studio is still what uses it.
_Avoid_: source, provider, origin, owner

**Shortcut warning**:
The notice shown when a Hotkey matches a Known shortcut. It describes what else uses those keys. It never blocks saving, and it never promises what will happen when the keys are pressed.
_Avoid_: error, conflict, alert

**User folder path**:
A path through one person's Windows user folder, such as `C:\Users\jane\Documents`. That folder can have a different name on another computer, so the path may not work there. `C:\Users\Public` is not one, because every Windows computer has it.
_Avoid_: hard-coded path, absolute path, home folder

**Path warning**:
The notice shown when a Run target, a Raw hotstring or hotkey, or a Header/Footer template holds a User folder path. It never blocks saving.
_Avoid_: error, conflict, alert

### Organizing

**Profile**:
A named set of hotstrings and hotkeys that generates exactly one Profile script (see ADR-0001).
_Avoid_: group, set, collection, workspace

**Apply to all profiles**:
Said of a hotstring or hotkey that belongs to every Profile, including profiles created later, instead of being listed in particular ones.
Short form in narrow places: "All profiles". See **Short forms** above.
_Avoid_: Any, global, shared, all-profiles

**Applies to no profile**:
Said of a hotstring or hotkey that belongs to no Profile at all, so no Profile script contains it. The Owner still sees it, edits it, and deletes it. The mirror of **Apply to all profiles**.
The Owner never chooses this state: a save needs **Apply to all profiles** or at least one Profile. It happens only as a side effect, in four ways. A Profile delete removes an item's last Profile. A Restore brings back a Snapshot that fails the rules a new save must pass (see ADR-0021). A Restore or a Revert brings back a Snapshot whose Profiles were all deleted since.
Short form in narrow places: "No profile". See **Short forms** above.
_Avoid_: disabled, inactive, orphaned, quarantined, unscoped

**Category**:
A user's label for finding and filtering hotstrings and hotkeys; a default set is seeded for each new Owner. Carries no meaning in a generated Profile script.
_Avoid_: tag, group, folder

**Owner**:
The signed-in user a hotstring, hotkey, profile, or category belongs to. Every one of them has exactly one, and nothing is shared between owners.
_Avoid_: user, account, tenant

**Local install**:
The app without a Microsoft sign-in, for one person on their own computer. That person is always signed in as the same Owner, so there is nothing to log in to or log out of.
_Avoid_: no-auth mode, test mode, demo mode, offline mode

**Profile script**:
The complete AutoHotkey file generated for one Profile — header, footer, and every definition that applies — which the user downloads and runs themselves.
_Avoid_: script (unqualified), file, output, ahk

**Emitter**:
The code that turns one Hotstring or one Hotkey into its AutoHotkey definition line. There is one emitter per kind of Item. It is not the generator, which assembles a whole Profile script around the lines the emitters produce.
_Avoid_: writer, serializer, renderer, formatter, generator

**Runtime helper**:
An AutoHotkey function that the app writes once into a Profile script, because some generated definitions call it. The clipboard paste function that clipboard Delivery uses is one. A Runtime helper is not an Emitter: an Emitter writes one definition, and a Runtime helper serves many.
_Avoid_: library, snippet, prelude, shared function

**Header/Footer template**:
The user-editable text a Profile places before and after the definitions in its Profile script. Tokens such as the profile's name or the generation time are substituted when the script is generated; unknown tokens are left as typed.
_Avoid_: preamble, banner, boilerplate, prologue/epilogue

**Header preset**:
A ready-made block of AutoHotkey the app can append to a Profile's header template. The app ships a fixed list; an owner picks one, and from then on the text is an ordinary part of their header. Presets carry settings that apply to a whole Profile, which no Hotstring or Hotkey can express.
_Avoid_: snippet, template, macro, boilerplate

### History

**Snapshot**:
A recorded state in one item's history. Edit and Delete Snapshots capture the state being replaced; a Restore Snapshot captures the state brought back.
_Avoid_: revision, backup, before-image, audit record

**Version**:
A Snapshot's number within one item's timeline. Numbers count up from the item's first change and are never reused, so the oldest Snapshot still kept is not necessarily number one.
_Avoid_: revision number, generation

**Tombstone**:
The Delete Snapshot that preserves a deleted item's last state; the Recycle Bin reads from it.
_Avoid_: soft delete, deletion marker

**Revert**:
Returning a hotstring or hotkey that still exists to one of its earlier Versions.
_Avoid_: rollback, undo, restore

**Restore**:
Bringing back a deleted hotstring or hotkey. Distinct from Revert, which acts on an item that was never deleted.
_Avoid_: undelete, recover, revert

**Broken rule**:
A rule a new save must pass that a stored hotstring or hotkey fails. A failing Restore can bring one back, and the item then Applies to no profile until the Owner fixes it (see ADR-0021).
_Avoid_: warning, restore warning, violation, validation error

**Purge**:
Permanently discarding every Snapshot of a deleted hotstring or hotkey, making recovery impossible.
_Avoid_: hard delete, destroy, wipe

**Recycle Bin**:
Where deleted hotstrings and hotkeys wait to be Restored or Purged.
_Avoid_: trash, bin, archive

### Look

**Design system**:
The separate record of how the app looks: its colors, type, layout and interaction patterns. It decides how a feature is presented. This repository decides which features exist, how they flow, and what they say. When a design rule would prevent a feature the app has, the feature stays and the rule changes.
_Avoid_: style guide, theme, mockup, brand guide

**Sign-in gate**:
What a signed-out user sees in place of the content of a page that holds account data. It says that the user is not signed in, why the page needs an account, and offers "Log in". The page keeps its title.
_Avoid_: login wall, login prompt, auth guard

**Expired session**:
The state in which the app still knows who the user is, but the login can no longer be renewed without the user. So the API refuses every request for account data until the user logs in again. A user who never logged in, or who logged out, is signed out and has no expired session.
_Avoid_: timeout, logged out, invalid token

### Process

These terms name how work moves through this repository, not what the app does. The process
itself is written in [`docs/development/workflow.md`](docs/development/workflow.md).

**Source**:
The one document that decides a process question: [`docs/development/workflow.md`](docs/development/workflow.md). Every other place the process appears — `AGENTS.md`, `.claude/CLAUDE.md`, the two HTML views, a plan's Appendix A — repeats it and loses to it. The adjective is "canonical", spelled out: "`workflow.md` is the canonical source". Never write the clipped noun "canon" (see ADR-0006).
_Avoid_: canon, master, truth, authority, spec

**Stage**:
One of the eight named steps that work passes through, from Intake to Cleanup. Their numbers run from 0 to 10, because 5, 6 and 7 were retired (ADR 0022). A Backlog item records the one it stands on now.
_Avoid_: phase, step, status, state

**Edge**:
One of the five ways work leaves a Stage: success, failure, blocked, not applicable, or resume. Every Edge names exactly one target.
_Avoid_: transition, path, branch, arrow

**Closing steps**:
The three steps that end Execute after the planned work: simplify, verify and document. Each states a verdict, and the Gate runs after them.
_Avoid_: verdict stages, Simplify stage, Verify stage, Document stage

**Transition**:
The act of taking an Edge and recording the result. A Transition writes the target Stage into the Backlog item, commits that edit, and pushes it. A Housekeeping round has no item, so its Transition rewrites the `Stage:` line in the round pull request body instead. The Edge is the route. The Transition is the act of travelling it, and it is what a reader of `main` sees.
_Avoid_: move, update, bump, promote

**Backlog item**:
A numbered file under `backlog/` that describes one piece of tracked work, and carries its own Stage and Difficulty. Process documents shorten it to "item", because the Item defined above cannot be meant there.
_Avoid_: ticket, issue, task, story, card

**Difficulty**:
The value — trivial, moderate, complex, or to-be-determined — that decides which Stage Pickup jumps to, and which artifacts the work needs. A filed Backlog item never carries trivial, because trivial work runs as a Housekeeping round and a round files no item.
_Avoid_: complexity, size, effort, priority, points

**Split record**:
The `## Split` section a Plan carries near its top. It holds three fields: the estimate in work sessions, the task at which the user story closes, and a verdict, required once the Plan meets the split trigger. A Plan that reaches Execute without a complete record is refused at the push.
_Avoid_: size record, budget, sizing, plan header

**Work session**:
The unit the Split record's estimate is written in. One work session is about five hours of work
on one item. Count the time the test runs take, not only the time to write code. The Split trigger
compares against this unit, so a plan that names hours or days instead cannot be judged.
_Avoid_: session, sitting, day, sprint, story point

**Split trigger**:
The condition that makes a split evaluation mandatory: an estimate of more than two sessions, or a Plan with fifteen or more lines that name a test-run command. Meeting it never forces a split. It forces a written verdict, which may be that no split is possible.
_Avoid_: limit, cap, gate, quota, budget

**Extension**:
The Plan tasks that come after the task which closes the user story. An Extension is real work, but it is work beyond the user story, and the Split record makes it visible before Execute starts.
_Avoid_: tail, overflow, extra tasks, scope creep

**Wave**:
One numbered slice of the work that builds the development process itself. The Waves run in order. Most are tracked by a Backlog item, but the final Wave covers personal configuration outside this repository and gets none.
_Avoid_: phase, milestone, iteration, sprint

**Housekeeping round**:
A group of trivial changes that walk the Stages together as one unit. A round files no Backlog item, so its record is its own pull request.
_Avoid_: batch, sweep, chore run

**Housekeeping worktree**:
The shared worktree where a Housekeeping round makes its changes. Tracked work gets a worktree of its own instead.
_Avoid_: scratch worktree, temp worktree, misc worktree

**Guard**:
The code that refuses an agent action reaching outside its own worktree, such as a write into the main checkout. There is one, so "the guard" always means it.
_Avoid_: check, gate, hook, protection

**Reading**:
One interpretation of a command string under one shell's quoting rules. Every command has a bash Reading and a PowerShell Reading, and the Guard keeps the worst decision either one produces.
_Avoid_: shell mode, parse, pass, interpretation

**Ambiguous Reading**:
A Reading that ended with a quote or an escape left open, or with a heredoc or here-string left incomplete, so no part of the command can be trusted. The Guard refuses the whole command.
_Avoid_: ambiguous parse, unparseable command, bad quoting

**Policy layer**:
One of the Guard's three decision stages, consulted in this order: safety, location, write. The Guard stops early when a layer answers `Deny`. Otherwise all three answer, and the strongest answer decides the command.
_Avoid_: rule, stage, tier, pass

**Check**:
A script that compares two records which must agree, and fails a run when they do not. Each Check reports one kind of disagreement.
_Avoid_: guard, gate, validator, linter

**Gate**:
The five steps that must all pass before a pull request is marked ready: build, format, PowerShell suites, coverage, and `git diff --check`.
_Avoid_: check, guard, pipeline, CI

**Code change**:
A changed file that `.github/code-paths-filter.yml` does not exclude. A branch with no Code change
skips the .NET build and tests in CI, and before a push. The local checks still run when the branch
changes a script they use.
_Avoid_: config-only change, short route, short gate, local gate

**Gate input**:
A file whose content can change the result of one Gate step or one Suite. A Suite's Gate inputs
are its own file, every script it loads, and every path it declares. A Suite with no list of Gate
inputs counts every file as one.
_Avoid_: dependency, affected file, watch list

**Gate evidence**:
The stored record that one Gate step or one Suite passed for one exact set of Gate inputs. A later
Gate run reuses it, instead of running that step or Suite again, while those inputs stay unchanged.
_Avoid_: cache, gate cache, result cache, green stamp

**Outside review**:
A review the human starts in a separate terminal, with a model family other than the one doing the
work, such as OpenCode with an OpenAI model. It reads the same revision as the Claude reviewer, and
the human pastes its result back into the session.
_Avoid_: Codex review, second review, external review

**Reviewer handoff**:
The one file that tells the reviewers of a round what to review: the revision, the change, the requirements, and what to report. The work session writes it in `.superpowers/` at Review entry and for each later round.
_Avoid_: review brief, review prompt

**Optional finding**:
A review finding that is not about correctness, the stated requirements, security, data loss, concurrency, or a real performance regression. It never blocks the merge and never starts a review round.
_Avoid_: minor finding, suggestion

**Editorial finding**:
A review finding whose fix changes no behaviour, no requirement and no executable workflow rule. Only wording, a comment, a typo or a stale citation qualify. A change to code, other than a comment, is never editorial. It is fixed and closed in triage, and goes back to no reviewer.
_Avoid_: nit, cosmetic finding

**Suite**:
One `tests/*.Tests.ps1` file. The runner starts each Suite as its own process and runs several at
once, so one Suite's failure cannot stop another. `tests/powershell-suites.json` lists every Suite.
_Avoid_: test file, test script, spec, run

**Suite time**:
The seconds one Suite takes when it runs alone on a machine that is doing nothing else. The same
Suite takes longer inside a Gate, because there it shares the machine with other Suites.
_Avoid_: runtime, duration, Gate time

**Slice**:
One .NET test project plus the trait filter the runner applies to it. `AHKFlowApp.CLI.Tests` with
`Category!=Integration` is one Slice, and the same project with `Category=Integration` is a
different one. A Suite is the PowerShell equivalent, and neither word ever means the other.
_Avoid_: suite, project, run, pass

**Candidate group**:
The tests inside one .NET test project that one auditor reviews in one run of the `test-audit`
workflow. It holds the audit candidates of one area of that project, such as one test class or a
few related classes.
_Avoid_: group, set, Collection

**Mode**:
One named list of Slices that `scripts/test-fast.ps1` runs: Fast, Integration, E2E, Coverage, or
PowerShell.
_Avoid_: profile, preset, group, tier

**Lane**:
Room for one unit of test work, such as one Suite. A Lane belongs to one user on one machine, not
to a run, so runs from every checkout of that user take their Lanes from the same Lane pool.
_Avoid_: slot, token, share, worker

**Lane pool**:
The set of Lanes that every test run of one user on one machine takes from. Two runs at the same
time share it, so together they never do more work at once than the pool allows. Its size changes
only while no Lane is taken.
_Avoid_: budget, semaphore, machine lock

**Lane share**:
How many Lanes one test run holds: one Lane for each Suite while it runs, half the Lane pool
rounded up, or the whole Lane pool.
_Avoid_: quota, allotment, reservation

**Nested run**:
A test run started inside another test run. It takes no Lanes, because the run outside it already
holds them.
_Avoid_: child run, inner run

**Worker**:
One of the places inside a single run of the Suite runner where a Suite can run. The worker count
belongs to that run alone. A Worker still needs a free Lane before its Suite starts.
_Avoid_: lane, thread, runspace, job

**Suite shard**:
One part of the Suites that a single CI job runs, when CI splits those Suites over several jobs on
separate machines. Each Suite belongs to exactly one Suite shard, and each Suite shard has its own
Workers.
_Avoid_: partition, chunk, batch, matrix leg

**Collection**:
The xUnit grouping that decides what may run at the same time. Two tests in one Collection never
run at the same time. Sharing one fixture instance across test classes requires putting those
classes in one Collection, which is why some Slices run one test at a time.
_Avoid_: group, bucket, batch

**Stack**:
Everything one E2E Collection owns for itself: its own database, API host, SPA host and browser.
Four Stacks run at the same time, and no two of them share mutable state.
_Avoid_: environment, instance, rig, harness

**Reused test server**:
The SQL Server container that one checkout keeps between test runs, instead of building a new one
for each run. A run that uses it normally stops it again when the run ends. While stopped, it uses
no memory. One checkout has at most one, and two checkouts never share one.
_Avoid_: shared container, warm container, persistent database

**Run-independent test**:
Said of a test whose preconditions still hold, and whose assertions still mean what its name says,
whatever an earlier run left in the database. Two questions decide it: does the test still start
from the state it needs, and does it still exercise its own subject? Passing is not enough. A test
that passes because a warm database let it skip its subject is broken quietly, not run-independent.
Dropping the database before building, and reading only rows the test can prove it created, are the
two common ways to earn the property, not the only ways. A test that needs only a database that
exists, and creates one when it does not, is run-independent without doing either. Every SQL-backed
test needs this property, because the Reused test server outlives the run that filled it.
_Avoid_: idempotent test, repeatable test, clean test

**Warm run**:
A timed run on a checkout that already holds a Reused test server, a published app folder and an
installed browser. A cold run pays for all three, so a warm figure and a cold figure are never
compared with each other.
_Avoid_: hot run, cached run, second run

**Counted run**:
A timed run whose seconds go into a measurement's median. The warm-up runs before it are timed the
same way, and then thrown away.
_Avoid_: sample, measured run, timed run

**Soak**:
One piece of test work run many times in a row, to count how many of the runs pass. A run passes
only when it exits without a failure and its results count at least one test.
_Avoid_: stress test, burn-in, flake hunt, loop

**Harness overhead**:
The part of a Mode's wall clock that no test duration and no named setup step accounts for. It is
what is left after subtraction, so it only shrinks when a step is named, never on its own.
_Avoid_: unexplained time, framework time, fixture cost

**Merge proof**:
The evidence that a branch's own work reached the base, which is what lets a worktree be removed. Local git proves it when the branch SHA is a non-first parent of a merge commit on the base. A rebase merge leaves no such commit, so the proof then comes from a merged pull request whose head SHA the branch really pointed at.
_Avoid_: merged check, merge test, ancestry

**Removal attempt**:
One decision about one worktree, from the moment something asks for its removal to the moment the outcome is known. Each Removal attempt writes exactly one line to the removal log, whether the worktree went away or stayed.
_Avoid_: removal run, cleanup event, removal job

**Holder process**:
A process that stops a worktree folder from being renamed, which is what a removal must do first. There are two kinds, and finding one kind never finds the other: a process with the folder as its current directory, and a process with a file open below the folder.
_Avoid_: locking process, blocker, owner

**Locked worktree**:
A worktree a human marked with `git worktree lock`. Every removal path leaves it alone, and no environment variable clears it. This is not the folder lock a Holder process causes; that one is nobody's decision.
_Avoid_: pinned worktree, protected worktree, held worktree

**Task output file**:
The file the agent harness writes for one background command. The harness chooses the path and tells the agent when the command starts. It is the log a human tails while a long run is going.
_Avoid_: log file, output log, task log

**Acceptance box**:
One `- [ ]` or `- [x]` line inside a Backlog item's `## Acceptance criteria` section. A checkbox anywhere else in the item is not one, so a check that counts them reads that section only.
_Avoid_: checkbox, criterion box, tickbox

**Records closed**:
The state a Backlog item reaches at Ship: every Acceptance box ticked, the file moved into `backlog/done/`, `Stage` reading `9-ship`, the progress file deleted, and the plan and spec frozen. The Stage exit condition names it in two words, so the term keeps all five parts together.
_Avoid_: item done, item finished, wrapped up

**Shipping pull request**:
The one pull request that finishes a Backlog item's work and closes its Records. An item may take several pull requests, and only the last one is this.
_Avoid_: final PR, closing PR, the merge

**Handed-over command**:
A command an agent asks the human to run in their own shell. A command shown only to explain a past failure is not handed over, so it may stay broken on purpose.
_Avoid_: suggested command, user command, copy-paste command

**Directory-bound command**:
A Handed-over command whose result depends on the directory the human's shell is in. A bare `git status` is one. `git -C C:\Dev\segocom-github\AHKFlowApp status` is not, even though it names a directory.
_Avoid_: relative command, local command, path command

**Recap**:
The first sentence of an agent's final message in a turn that used a tool. It states the result of the turn. A Next-step line closes the same message.
_Avoid_: summary, wrap-up, status update

**Next-step line**:
The end of an agent's final message in a turn that used a tool: a line that starts `Next:` and names one or two concrete steps, or a line that starts `Nothing pending.` It tells the human what to do next without being asked.
_Avoid_: next steps section, suggestions, follow-ups

**First page load**:
A fresh browser context opening a page for the first time. The whole WebAssembly app downloads and starts inside it, so it is the slowest wait an E2E test makes. Two other navigations are not First page loads. In-app navigation keeps the current document. A full navigation in the same context loads a new document and restarts the app.
_Avoid_: initial load, cold load, page open

**App shell**:
The layout frame the app renders once it is running and a route has matched. Its presence is the proof that the app started. It says nothing about whether the page's own data arrived.
_Avoid_: app ready, app loaded, layout, chrome

**Boot error screen**:
What `wwwroot/js/bootBlazor.js` renders when the .NET runtime could not download its files. It is terminal: nothing follows it, so waiting longer after it appears can never help.
_Avoid_: boot failure page, load error, error screen

**Startup error screen**:
What the app renders when it started but cannot run — bad configuration, an unreachable API, or an unexpected error. Terminal for a test, because it recovers only on a click or on a configuration change that a test never makes. Different from the Boot error screen, which means the app never started at all.
_Avoid_: startup failure page, config error page, error screen
