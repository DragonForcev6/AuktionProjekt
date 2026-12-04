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

## Statisk kodanalys med CodeQL (2026-12-04)

Egen workflow-fil, `.github/workflows/codeql.yml`, med jobbet *Kodanalys (CodeQL)*. CodeQL bygger API:et, gör en databas av koden och söker efter kända säkerhetsmönster, t.ex. SQL-injektion, osäker deserialisering och lösenord i koden.

| Inställning | Värde | Varför |
| --- | --- | --- |
| När | PR och push mot `main`, plus varje måndag 06:00 UTC | Nya regler i CodeQL kan hitta fel i kod som inte har ändrats |
| Regler | `security-extended` | Fler säkerhetsregler än standarduppsättningen |
| Bygge | `build-mode: manual` med .NET 10 (`setup-dotnet`) | CodeQL läser koden medan den byggs; utan rätt .NET-version byggs inget (jfr AV-11) |
| Behörighet | `security-events: write` bara för det här jobbet | Minsta möjliga behörighet; övriga jobb kan bara läsa |

**Regel för vad som blockerar** (ruleset *Skydda main*, *Require code scanning results*):

| Fynd | Följd |
| --- | --- |
| Säkerhetsfynd **High** eller **Critical** | Merge till `main` stoppas |
| Fynd av typen **Error** | Merge till `main` stoppas |
| Lägre nivåer (Medium, Low, Warning, Note) | Visas i PR:en och under *Security → Code scanning*, men stoppar inte |

CodeQL-jobbet blir grönt även när det hittar något; det är regeln i rulesetet som stoppar merge.

**Första körningen (PR #28):** grön på 1 min 24 s, 0 fynd med 63 regler. Bygget lyckades inne i analysen, alltså lästes koden faktiskt in. Troligen inga fynd eftersom alla SQL-frågor i `Repositories/` skickar värden som parametrar.

**Begränsning:** 0 fynd betyder bara att inga *kända mönster* hittades. CodeQL ser inte t.ex. hemligheter i filer som aldrig committats, felaktig konfiguration (AV-06) eller att sessionskakan inte kräver HTTPS i *Development*. Därför behövs även granskning och tester.

**Granska resultat:** I pull requesten → *Details* vid `CI / build-and-test`, eller fliken *Actions* → körningen → *Artifacts* → `testresultat`.

## Resultat

| Datum | Händelse | Resultat |
| --- | --- | --- |
| 2026-11-30 | Första körningen, PR från `veronica-features` | ✅ Grön, men .NET installerades aldrig (AV-11) |
| 2026-12-01 | Rättning efter granskning: eget `setup-dotnet`-steg (`ecb2e01`) | ✅ Grön, .NET 10 installeras |
| 2026-12-02 | Integrationstester (Testcontainers) i CI, PR #5 | ✅ Grön |
| 2026-12-02 | Nytt jobb `api-postman`, PR #19 | ✅ Grön: 16 anrop, 24 kontroller, 0 fel (`build-and-test` 1 min, `api-postman` 1 min) |
| 2026-12-04 | Statisk kodanalys med CodeQL, PR #28 | ✅ Grön: 0 fynd med 63 regler (1 min 24 s) |

## Planerat

- [ ] Avsiktlig feländring som visar att pipelinen blir röd (t.ex. ändra `BidRules.MaxAmount`)
- [ ] Kräva grön pipeline för merge till `main` (Rulesets → *Require status checks to pass*)
- [x] Integrationstester med MySQL (Testcontainers) och känd, återställbar testdata: eget steg i `ci.yml` (`tests/SimpleAuctions.Tests.Integration`), grönt på PR #5.
- [x] API-test med Postman/Newman mot riktigt API och MySQL (jobbet `api-postman`, 2026-12-02)
- [x] Statisk kodanalys: CodeQL (`codeql.yml`), High/Critical stoppar merge (2026-12-04, PR #28)
- [ ] Dependency gate: stoppa vid sårbara NuGet-paket (`dotnet list package --vulnerable`), med uttalad regel för vilka fynd som blockerar
- [ ] Driftsättning till molntjänst efter godkända kontroller, secrets i GitHub Secrets
- [ ] Verifiering av driftsatt API: kör Postman-samlingen mot molnadressen (`--env-var baseUrl=...`), plus hälsokontroll som även testar databasen (se AV-06)
