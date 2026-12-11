# An E2E page is opened only through the diagnosed helper

No test in `tests/AHKFlowApp.E2E.Tests` calls `NewPageAsync`. Every First page load goes through
`FirstPageLoad.OpenAsync`, which waits for the App shell, the Boot error screen, or the Startup
error screen, and throws a message carrying the whole diagnosis when none of them arrives.

A `[Fact]` in that same project reads the project's own source and fails a file that breaks the
rule. A class that must open a page without diagnosis carries an inert attribute,
`OpensPagesWithoutDiagnosis`, with a reason string. `BootFailureFlowTests` is the only class that
carries it today.

> **Amendment, 2026-12-10 (backlog 229):** A reload starts the app again, so the rule now covers it
> too. No test calls `GotoAsync` or `ReloadAsync` either. A test that must see a page again closes
> its browser context and opens the page through `FirstPageLoad.OpenAsync` in a new one. That is a
> First page load, so it gets the same budget and the same diagnosis.
>
> A reload had two costs. A failed start gave a bare timeout, as in the first paragraph. And a
> reload followed by an `Expect` assertion gave the app start only that assertion's 5 seconds.
> In CI run 48313602802, `VersionHistoryFlowTests` timed out on such an assertion. The log shows
> only the timeout. A slow start is the leading explanation, and backlog 227 measured that cause in
> a different test.
>
> The check now matches the call form: a dot, the name, and an opening parenthesis, such as
> `.GotoAsync(`. A comment that names a call without that form is not an offender. A comment or a
> string that writes the call form still matches. The exemption works as before.
>
> Two gaps are known. A test can still start the app again through `EvaluateAsync`, for example
> with `location.reload()`. The check reads source as text, so it cannot see that. And a method
> group, such as `page.GotoAsync` passed on without a call, has no opening parenthesis, so the check
> does not see it either. The old check matched the bare name `NewPageAsync`, so it did see a
> `NewPageAsync` method group. No test in the project writes a method group of these calls today.

The reason is that a bare Playwright timeout says nothing. Twice now a CI failure has cost a person
an afternoon of reading logs from a different process to learn that the app never started. The
helper that collects the evidence was written after the first time, and was used by 2 test methods
out of many when the second time happened.

## Considered options

**A base class that every test class inherits, reporting during disposal.** Rejected. The xUnit
version this repository uses tells a test class nothing about its own result, so the base class
would have to guess from the page state, and it could only write to test output. The reader then
meets the bare timeout first and the diagnosis second, which is the exact failure this decision is
about. It also touches every test class anyway, because each one needs an output helper in its
constructor, so it saves no work.

**Both, the helper and a base class.** Rejected. Two mechanisms producing one report, each able to
rot without the other noticing.

**Leaving the helper optional and documenting it.** Rejected. That is the state that produced the
second failure. The helper already existed and was already documented.

**A Pester suite for the check, in `tests/powershell-suites.json`.** Rejected, though it is where
every other convention check in this repository lives. `.githooks/pre-push.ps1` runs the Fast slice
and not the PowerShell suites, so the suite would stay silent until CI. The person who breaks this
rule is writing an E2E test and running the E2E slice, and that is the moment to tell them.

**Making it impossible instead of checked, by not handing tests a browser context.** Rejected. The
tests that break the boot on purpose need the raw context for fault injection, so an escape hatch
would exist anyway, and the escape hatch then needs the same check.

## Consequences

**The check reads source as text.** It is the only C# test in this repository that does. A rename
of `NewPageAsync` by Playwright would make the check pass while checking nothing, and only a
failing conversion would reveal it. The test that proves the check fails an offender is what keeps
this honest.

**The exemption is read per file.** Every file in the project holds exactly one test class today.
The check asserts that fact rather than assuming it, so a file that grows a second class fails
loudly instead of being exempted silently.

**The helper owns the window before navigation, so it has to sell it back.** A test that must watch
network traffic caused by the first page load cannot register the watch itself: the page does not
exist until inside the helper, and by the time the helper returns the response may already have
arrived. `OpenAsync` therefore takes the API paths to wait for and registers them between creating
the page and navigating.

The promise to a caller is the guarantee, not the placement: every response caused by the first
page load is observable, including one that finishes before `OpenAsync` returns. A regression test
proves that, by holding the App shell invisible until the response has completed. The placement
itself is not test-enforced and cannot be from outside — registering just after the navigation
would be early enough too, because the app cannot call the API until the runtime has started. It
sits before the navigation because that is the simplest place that is provably early enough,
needing no argument about when the app does what.

Any future need for a pre-navigation subscription — a console listener, a route, a dialog handler —
hits the same wall and needs the same treatment.

**Two waits, two budgets.** `OpenAsync` caps the App shell wait at its own budget, and the test's
own wait afterwards keeps Playwright's default. This is not new: a test that navigates and then
waits for a selector already has two budgets. It does mean the helper's budget is not a cap on the
whole test.

**The app gained two test markers.** `MudLayout` carries the App shell marker and `StartupError`
carries its own marker and reason. The E2E suite now depends on both, so removing either breaks
tests rather than silently weakening the diagnosis. That is the intended trade.

**A new failure screen must be added in three places.** The screen itself, the race inside
`OpenAsync`, and the sentence in the report. Nothing enforces this. A screen that is added and not
wired up is reported as "nothing reported a failure", which is the blind spot this decision closed
for the Startup error screen and can reopen for the next one.
