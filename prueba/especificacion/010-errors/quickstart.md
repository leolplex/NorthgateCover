# Quickstart: Errors (NFR2)

Prerequisites as in the README. Run everything from `prueba/`.

## Automated

```powershell
dotnet test --project tests/backend/Northgate.Api.Tests --filter-trait "Spec=010:FR-001"
dotnet test --project tests/backend/Northgate.Api.Tests --filter-trait "Spec=010:FR-003"
cd src/frontend; npm test -- --watch=false
./scripts/preflight.ps1 -Stage pre-push   # includes acceptance coverage for 010
```

Expected: all pass. The acceptance-coverage check lists `010-errors` with every ID covered once
the spec's status leaves Draft.

## Manual

Start the API and the frontend (README, "How to run").

1. **Same shape everywhere** (US1). Send each of these and check the body has `type`, `title`,
   `status` and `errors[{code, field, message}]`, with content type `application/problem+json`:

   ```powershell
   $api = 'http://localhost:5080/api'
   # validation, 400
   Invoke-WebRequest "$api/quotes" -Method Post -ContentType 'application/json' -Body '{}' -SkipHttpErrorCheck
   # unknown quote, 404
   Invoke-WebRequest "$api/quotes/Q-999999" -SkipHttpErrorCheck
   # invalid search, 400
   Invoke-WebRequest "$api/policies?page=0" -SkipHttpErrorCheck
   # unknown address, 404 NOT_FOUND
   Invoke-WebRequest "$api/nowhere" -SkipHttpErrorCheck
   # unreadable body, 400 REQUEST_MALFORMED
   Invoke-WebRequest "$api/quotes" -Method Post -ContentType 'application/json' -Body '{' -SkipHttpErrorCheck
   ```

   (`-SkipHttpErrorCheck` needs PowerShell 7. In 5.1, read `$_.ErrorDetails.Message` in a
   `catch` instead.)

2. **Every message shown** (US2). On the quote page, submit with the business name empty and a
   start date outside the window. Each field shows its own message. Then stop the API and submit
   again: the page says the quote could not be created and to check the connection. It never
   shows a blank page or a status number.
3. **README** (US3). The "Errors (NFR2)" section names the format, the catalogues and the tests.
