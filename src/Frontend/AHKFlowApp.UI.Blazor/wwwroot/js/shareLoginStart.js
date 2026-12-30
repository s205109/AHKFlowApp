// The login package can start more than once at the same time. Each start then handles the return from Microsoft,
// and only the first one finds the saved page to return to. So a logout stayed on its callback page, and a login
// went to Home. All callers share one start here.
// Remove this file when the package has the fix: https://github.com/dotnet/aspnetcore/issues/68136 (backlog 264).
(function () {
    const service = window.AuthenticationService;
    if (!service) {
        return;
    }

    const start = service.init;
    let started;
    service.init = function (...args) {
        started ??= start.apply(service, args).catch(error => {
            started = undefined;
            throw error;
        });
        return started;
    };
})();
