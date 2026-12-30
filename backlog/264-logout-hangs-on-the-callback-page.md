# 264 - Logout hangs on the callback page

## Metadata

- **Epic**: Frontend platform
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

On TEST, a logout comes back to the app and then stays on "Processing logout callback...". The user is logged out, but
never gets to Home and sees no "Signed out.". This item makes the login code of Microsoft start once, so that a logout
always ends on Home.

## User story

As an owner, I want a logout to end on Home on every environment, so that I know that I am logged out and can go on.

## Acceptance criteria

- [ ] In an app that does not run as Development, the logout callback goes to Home and shows "Signed out.".
- [ ] A browser test proves this with the login script of the package, not with its stand-in. It fails without the fix.
- [ ] The app calls the real `AuthenticationService.init` once, however many parts of the app ask for it at the same time.
- [ ] After a failed start, the next call tries again.
- [ ] `CHANGELOG.md` has a line about the fix, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- A logout callback that the user reloads by hand. Its state is used up by then, so the page stays. The menu works there.
- The registered addresses. `scripts/setup-entra-app.ps1` does that since backlog 262.

## Notes / dependencies

- Found on 2026-12-30, when the owner checked backlog 262 on TEST. On DEV the same logout worked.
- Cause: `Microsoft.Authentication.WebAssembly.Msal` 10.0.16. `init` in its `AuthenticationService.js` marks itself as
  done only after it has waited. So calls at the same time all run it, and each one handles the callback. The first takes
  the saved state out of the session storage. A later one finds none, answers "operation completed", and that answer
  wins. `RemoteAuthenticatorView` does nothing with that answer.
- Why DEV works: `RequireApiConnectivity.razor` waits for the API in Development only, so the first start is done before
  the logout page asks for the second.
- Proof: the app, published as the TEST deploy does it, with the real script of the package and a saved state. The logout
  callback stayed in 3 of 3 runs, with three calls of `init` that overlap. With one shared call it went to Home in 3 of 3.
- A login loses its saved state the same way. The user is then logged in, but goes to Home and not back to the page they
  were on. The fix covers that too. Here only a real login can show it.
- Microsoft knows the fault: `https://github.com/dotnet/aspnetcore/issues/68136`. It is in the package from 10.0.8. The
  fix, pull request 69726 there, is only in version 12 so far. An update for 10.0 is open. 10.0.16 is the newest 10.0
  version on 2026-12-30, and it has the fault. This item does the same as that fix, in a script of our own.
- The script can go when the package has the fix. The browser test of this item then passes without the script.
- The logout address of `AHKFlowApp-prod` is not registered yet. It must wait until PROD has this fix.
- Design: needs none. This corrects a fault, and nothing looks different.
- Spec: none — the cause is known.
- Plan: `docs/superpowers/plans/2026-12-30-logout-hangs-on-the-callback-page-plan-264.md`
