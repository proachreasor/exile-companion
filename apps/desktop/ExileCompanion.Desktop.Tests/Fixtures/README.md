# Test fixtures

Recorded API responses used by tests so they never depend on live Path of Exile authentication.

Rules for adding a fixture:

- Name files `<game>-<endpoint>.json`, for example `poe2-characters.json`.
- Scrub account names, tokens, cookies and any other identifying or secret values before committing.
- Never commit raw responses that include `Authorization` headers or refresh tokens.

Files in this folder are copied to the test output directory, so tests can read them from `AppContext.BaseDirectory\Fixtures`.
