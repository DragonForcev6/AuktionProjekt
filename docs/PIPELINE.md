# CI/CD-pipeline

Pipelinen finns i `.github/workflows/ci.yml` och körs med GitHub Actions.

## När den körs

| Händelse | Varför |
| --- | --- |
| Pull request mot `main` | Ändringar kontrolleras innan de granskas och slås ihop |
| Push till `main` | Bekräftar att `main` fungerar efter varje merge |

Push till andra grenar (t.ex. `veronica-features`) startar inte pipelinen. Öppna en pull request för att få den att köra.

## Kontroller (version 1, 2026-11-30)

| Steg | Vad det gör | Stoppar vid fel |
| --- | --- | --- |
| Bygg API | `dotnet build SimpleAuctions.csproj -c Release` | Ja |
| Enhetstester | `tests/SimpleAuctions.Tests.Unit` | Ja |
| API-tester | `tests/SimpleAuctions.Tests.Api` (ingen databas behövs) | Ja |
| Spara testresultat | `.trx`-filer laddas upp som artefakten `testresultat`, även när tester misslyckas (`if: always()`) | – |

Version 2 (2026-12-01/02) lade till integrationstester (Testcontainers) som eget steg i samma jobb.

### Dependency gate (version 4, 2026-12-03)

Steget **Dependency gate (sårbara NuGet-paket)** körs direkt efter bygget, före testerna. Det kör `dotnet list package --vulnerable --include-transitive` på API-projektet och jämför mot GitHubs databas över kända sårbarheter (via nuget.org).

**Regel för vad som blockerar:**

| Allvarlighet | Följd | Varför |
| --- | --- | --- |
| **High, Critical** | Pipelinen blir röd, merge stoppas | Kända, allvarliga hål som kan utnyttjas; ska rättas innan koden når `main` |
| Moderate, Low | Visas i loggen, stoppar inte | Bedöms från fall till fall; annars kan ett mindre fynd i ett indirekt paket stoppa allt arbete |

- `--include-transitive` tar med paket som våra paket i sin tur använder. Sårbarheter sitter ofta där.
- Bara API-projektet kontrolleras, eftersom det är det som driftsätts. Testprojekten följer inte med i driftsättningen.
- **Om gaten blir röd:** uppdatera paketet till en version utan sårbarheten (`dotnet add package <namn> --version <ny>`). Går det inte, skriv ett beslut i BUGS.md om varför risken accepteras.

**Verifiering (2026-12-03):** Lokalt med samma skript: utan ändring "Inga sårbarheter som blockerar" (exit 0). Med det tillfälligt tillagda paketet `System.Text.Json 8.0.4` (High, GHSA-8g4q-xg66-9fp4): "1 sårbarhet(er) med allvarlighet High/Critical" (exit 1). Paketet togs bort igen.

### Grön pipeline krävs för merge (2026-12-03)

Rulesetet **Skydda main** kräver nu att båda jobben är gröna (*Require status checks to pass*): `build-and-test` och `API-test med Postman (Newman)`. En PR kan alltså inte slås ihop med röda tester, även om den är godkänd. *Require branches to be up to date* är avstängt, så att varje PR inte måste uppdateras mot `main` varje gång någon annan slår ihop.

## Jobb 2: API-test med Postman (version 3, 2026-12-02)

Jobbet `api-postman` körs efter `build-and-test` (`needs:`), alltså bara när bygge och övriga tester är gröna. Det testar hela kedjan som en riktig klient: HTTP, sessionskaka/inloggning, validering och databas.

| Steg | Vad det gör | Stoppar vid fel |
| --- | --- | --- |
| MySQL 8.4 som service-container | Tom engångsdatabas som bara finns under körningen | Ja (health check) |
| Skapa tabeller | Kör `Database/script.sql` | Ja |
| Starta API | `dotnet run` i bakgrunden, väntar tills `GET /` svarar (högst 2 min), annars skrivs `api.log` ut | Ja |
| Kör Postman-samlingen | Newman kör `postman/SimpleAuctions.postman_collection.json` (16 anrop, 24 kontroller) | Ja |
| Spara Postman-resultat | `newman.xml` (JUnit) och `api.log` som artefakten `postman-resultat` | – |

**Varför `Development`?** I Production kräver sessionskakan HTTPS (`CookieSecurePolicy.Always`). API:et körs med http i CI, så inloggningen skulle inte följa med mellan anropen.
**Lösenorden i `ci.yml`** (`ci-root-only`, `ci-test-only`) gäller bara den tillfälliga databasen i körningen och är inga riktiga hemligheter.
**Samma samling lokalt:** `local`-environmentet pekar på `http://localhost:5000`; i CI sätts `baseUrl` med `--env-var`. Vid driftsättning kan samma samling köras mot molnadressen som verifiering.

**Säkerhet:** Jobben har bara läsbehörighet till repot (`permissions: contents: read`), enligt principen om minsta möjliga behörighet.

**Granska resultat:** I pull requesten → *Details* vid `CI / build-and-test`, eller fliken *Actions* → körningen → *Artifacts* → `testresultat`.

## Resultat

| Datum | Händelse | Resultat |
| --- | --- | --- |
| 2026-11-30 | Första körningen, PR från `veronica-features` | ✅ Grön, men .NET installerades aldrig (AV-11) |
| 2026-12-01 | Rättning efter granskning: eget `setup-dotnet`-steg (`ecb2e01`) | ✅ Grön, .NET 10 installeras |
| 2026-12-02 | Integrationstester (Testcontainers) i CI, PR #5 | ✅ Grön |
| 2026-12-02 | Nytt jobb `api-postman`, PR #19 | ✅ Grön: 16 anrop, 24 kontroller, 0 fel (`build-and-test` 1 min, `api-postman` 1 min) |

## Planerat

- [ ] Avsiktlig feländring som visar att pipelinen blir röd (t.ex. ändra `BidRules.MaxAmount`)
- [x] Kräva grön pipeline för merge till `main` (Rulesets → *Require status checks to pass*), båda jobben (2026-12-03)
- [x] Integrationstester med MySQL (Testcontainers) och känd, återställbar testdata: eget steg i `ci.yml` (`tests/SimpleAuctions.Tests.Integration`), grönt på PR #5.
- [x] API-test med Postman/Newman mot riktigt API och MySQL (jobbet `api-postman`, 2026-12-02)
- [ ] Statisk kodanalys (CodeQL eller .NET-analysatorer)
- [x] Dependency gate: stoppar vid sårbara NuGet-paket med allvarlighet High/Critical (2026-12-03, se ovan)
- [ ] Driftsättning till molntjänst efter godkända kontroller, secrets i GitHub Secrets
- [ ] Verifiering av driftsatt API: kör Postman-samlingen mot molnadressen (`--env-var baseUrl=...`), plus hälsokontroll som även testar databasen (se AV-06)
