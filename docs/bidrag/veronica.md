# Bidrag: Veronica

Logg över mitt arbete i projektet, som underlag för individuell rapport och redovisning. Arbetet finns på grenarna `av-01-felhantering`, `av-02-budgranser`, `veronica-features` och `integrationstester`. Nya grenar namnges `veronica-feature/<ämne>`.

## 2026-11-29: Uppstart och utforskande testning

- Satte upp lokal miljö: MySQL-databas via `Database/script.sql`, eget databaskonto, anslutningssträng i user-secrets.
- Utforskande testning av startkoden (session 1 i [MANUAL_TESTS.md](../MANUAL_TESTS.md)): 19 testfall med ekvivalensklasser och gränsvärden.
- Hittade AV-01 till AV-05: felaktig JSON gav 500, för stora bud gav 500, belopp som sträng accepteras, säljaren kan buda på egen auktion, inget krav på höjning.

## 2026-11-30: TDD-rättningar, repo och CI

**AV-01, felaktig JSON gav 500 (API-nivå)**
- Skapade API-testprojektet och skrev `Register_WithMalformedJson_Returns400`.
- Rött först (`Expected: BadRequest, Actual: InternalServerError`), sedan rättning i `Program.cs` (`StatusCodeSelector` i undantagshanteraren), sedan grönt.
- Omtest manuellt (session 2) hittade två nya avvikelser: AV-06 (appen startar utan anslutningssträng) och AV-07 (400 före 401).

**AV-02, för stort bud gav 500 (enhetsnivå)**
- Skapade enhetstestprojektet och skrev gränsvärdestester i `BidRulesTests` (`9999999999.99`, `10000000000.00`, `0.01`, `99999999999999`).
- Rött (2 av 4), rättning med `BidRules.MaxAmount`, grönt (4 av 4).
- Omtest via API (session 3): max + 0,01 → 400, exakt max → 201. Bekräftade samtidigt AV-09 (bud på 0 och −50 sparas).

**Felsökning: var låg felet?**
- *Miljö/konfiguration (AV-08):* Testprojektets filer följde med i API-bygget. AI-förslaget `Compile Remove` räckte inte; rättat med `DefaultItemExcludes`.
- *Test:* `SystemColors.Globalization` i stället för `System.Globalization`, felaktig autokomplettering i editorn. Felet låg i testet, inte i koden.
- *Miljö:* En omtest gav 500 vid inloggning eftersom API:et oavsiktligt startades i *Production*, där user-secrets inte läses. Ledde till fyndet AV-06.

**Repo och samarbete**
- Skapade det gemensamma repot `DragonForcev6/AuktionProjekt`, bjöd in gruppen och flyttade upp historiken från lärarens repo (kvar som `upstream`).
- Skyddade `main` med ett ruleset: pull request och minst ett godkännande från någon annan krävs.
- Öppnade PR för AV-01 (ihopslagen) och AV-02.

**CI**
- Skapade `.github/workflows/ci.yml`: bygge, enhetstester, API-tester och testresultat som artefakt. Första körningen grön. Se [PIPELINE.md](../PIPELINE.md).

**Säkerhet**
- Två lokala kopior av databasskriptet innehöll `CREATE USER` med ett riktigt lösenord. De committades aldrig och raderades. Lärdom: lösenord hör hemma i user-secrets/miljövariabler, aldrig i filer i repot.

## 2026-12-01: Granskning och rättningar

- PR #2 (AV-02): Sandras godkännanden avfärdades automatiskt ("The merge-base changed after approval") eftersom grenen låg efter `main` efter att PR #1 slagits ihop. Löst genom att uppdatera grenen mot `main`; därefter godkänd och ihopslagen. Lärdom: uppdatera grenen mot `main` innan granskning begärs.
- Sandras granskning hittade två fel som testerna missat: AV-10 (felmeddelandet beror på serverns kultur) och AV-11 (CI installerade aldrig .NET 10). AV-11 rättat i PR #3 och verifierat i Actions-loggen.
- Testade REST Client och Postman i VS Code för manuella API-anrop (`api.http`).
- Skrev kravdokumentet [REQUIREMENTS.md](../REQUIREMENTS.md) utifrån gruppens beslut. Jämförelsen mot koden gav två nya avvikelser: AV-12 (bud efter sluttiden tas emot) och AV-13 (`ended` räknar sluttiden som avslutad).
- Byggde integrationstestprojektet med Testcontainers (MySQL 8.4) och skrev testet för TC-23. Feländring av kolumnen till `DECIMAL(11,2)` gav rött test; återställd gav grönt. Det visar att testet faktiskt fångar en avvikelse mellan C#-gränsen och databasen.
- Granskade Peters PR #4 (registrering med användarnamn): `INSERT` använder kolumnen `username` som inte finns i `script.sql`, och valideringsregeln anropas inte. CI var ändå grön eftersom inget test berör det nya. Peter stängde PR:en för att göra om den.

**Felsökning av integrationstesterna: vem upptäckte felet?**

| Fel | Typ | Upptäcktes av | Lärdom |
| --- | --- | --- | --- |
| Bygget kunde inte skriva `SimpleAuctions.exe` ("file is locked by SimpleAuctions") | Miljö | Bygget | API:et körde fortfarande i bakgrunden och låste filen. Stäng `dotnet run` (Ctrl+C) innan testerna byggs. |
| Ofullständig rad `Path.Combine(AppContext.))` i `MySqlFixture` | Test | Kompilatorn (CS1001) | Syntaxfel stoppas direkt. |
| `DisposeAsynk` i stället för `DisposeAsync` | Test | Kompilatorn | Gränssnittet `IAsyncLifetime` kräver exakt metodnamn, så stavfel upptäcks. |
| Nyckeln `"ConnectionString:AuctionDatabase"` (saknade **s**) | Test | Granskning innan körning | Text inom citattecken kontrolleras inte av kompilatorn. Testet hade kraschat först vid körning ("Missing ConnectionStrings:AuctionDatabase"). Egenskapen `db.ConnectionString` heter däremot rätt utan s. |
| `RestAsynk` i stället för `ResetAsync` | Test (läsbarhet) | Granskning | Kompilerade eftersom det var felstavat likadant på båda ställena. Bytt namn med F2 (byter alla förekomster). |
| `new MySqlBuilder()` utan image | Test | Kompilatorvarning (CS0618) | Föråldrat API i Testcontainers; ändrat till `new MySqlBuilder("mysql:8.4")`. |
| CI-steget för integrationstester låg efter "Spara testresultat" | CI | Granskning av `ci.yml` | Pipelinen hade gått, men resultatfilen hade inte kommit med i artefakten. Ordningen på stegen spelar roll. |

Slutsats: kompilatorn fångar syntax och metodnamn, men fel i text (konfigurationsnycklar, SQL) syns först när koden körs. Därför behövs både tester som faktiskt körs och granskning.

## AI-stöd och kontroll

- AI (Claude Code) användes för förslag på testupplägg, felsökning och dokumentation. Testerna skrev jag själv utifrån instruktioner.
- Kontroll av AI-förslag: varje förslag kördes och verifierades. AV-08 är ett konkret exempel där ett AI-förslag var ofullständigt och upptäcktes först när bygget kördes.
- Underlag som hålls samstämmiga: avvikelser har samma ID (`AV-xx`) i [BUGS.md](../BUGS.md), [MANUAL_TESTS.md](../MANUAL_TESTS.md), testnamn/kommentarer och commit-meddelanden. Exempel: rättningen av AV-02 uppdaterade kod, enhetstester, BUGS.md, MANUAL_TESTS.md och TODO.md i samma commit.
