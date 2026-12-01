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

**Säkerhet:** Jobbet har bara läsbehörighet till repot (`permissions: contents: read`), enligt principen om minsta möjliga behörighet.

**Granska resultat:** I pull requesten → *Details* vid `CI / build-and-test`, eller fliken *Actions* → körningen → *Artifacts* → `testresultat`.

## Resultat

| Datum | Händelse | Resultat |
| --- | --- | --- |
| 2026-11-30 | Första körningen, PR från `veronica-features` | ✅ Grön, men .NET installerades aldrig (AV-11) |
| 2026-12-01 | Rättning efter granskning: eget `setup-dotnet`-steg (`ecb2e01`) | ✅ Grön, .NET 10 installeras |

## Planerat

- [ ] Avsiktlig feländring som visar att pipelinen blir röd (t.ex. ändra `BidRules.MaxAmount`)
- [ ] Kräva grön pipeline för merge till `main` (Rulesets → *Require status checks to pass*)
- [ ] Integrationstester med MySQL (Testcontainers) och känd, återställbar testdata. Testprojektet finns (`tests/SimpleAuctions.Tests.Integration`); steget i `ci.yml` återstår.
- [ ] Statisk kodanalys (CodeQL eller .NET-analysatorer)
- [ ] Dependency gate: stoppa vid sårbara NuGet-paket (`dotnet list package --vulnerable`), med uttalad regel för vilka fynd som blockerar
- [ ] Driftsättning till molntjänst efter godkända kontroller, secrets i GitHub Secrets
- [ ] Verifiering av driftsatt API (hälsokontroll som även testar databasen, se AV-06)
