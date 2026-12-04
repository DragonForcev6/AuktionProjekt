# Bidrag: Veronica

Logg över mitt arbete i projektet, som underlag för individuell rapport och redovisning. Arbetet finns på grenarna `av-01-felhantering`, `av-02-budgranser`, `veronica-features`, `integrationstester` och `veronica-feature/postman`. Nya grenar namnges `veronica-feature/<ämne>`.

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

## 2026-12-02: Granskningar, issues och Postman

**Granskning och samarbete**
- Sandras granskning av min PR #5 hittade fyra dokumentationsfel (en mening flyttad till fel avvikelse, PIPELINE.md och TODO.md som motsade PR:en). Rättade och PR:en slogs ihop.
- Granskade Sandras PR #7 (AV-10): godkänd. Rättningen och TDD-ordningen (test i egen commit före rättning) var rätt; en oanvänd `using` noterades till senare.
- Granskade Peters PR #6 och #8 (registrering). Första versionerna saknade kolumnen `username` i `script.sql`, vilket gav 500 för alla utom honom. Verifierade den slutliga versionen med ett tillfälligt integrationstest mot riktig MySQL: registreringen fungerar och dubbletter stoppas av `UNIQUE`. Kvar: `GET /api/users/{id}` visar `username: null`.
- Gruppen önskade att granskningskommentarer skrivs med egna ord; AI används för att hitta fynden, inte för att skriva kommentaren.
- Lade upp de åtta öppna avvikelserna som GitHub-issues (#10–#17) med etiketterna `bug` och `beslut behövs`.

**Postman-samling och CI**
- Byggde en Postman-samling med 16 anrop: registrering (201, 409, 400), inloggning (401, 200), auktion (201, 400 för passerad sluttid), utloggning (204 och kontroll att sessionen är borta, 401), bud (401 utan inloggning, 201, 400 över maxbelopp, 400 med tre decimaler) och kontroll av auktionens pris och status.
- Två konton, en säljare och en köpare, så att samlingen fortsätter fungera när AV-04 rättas. Unika e-postadresser och användarnamn med `Date.now()` så att samlingen kan köras flera gånger.
- AV-04 syntes i praktiken: säljarens bud på egen auktion gav 201.
- Lade in samlingen i CI som eget jobb (`api-postman`): MySQL som service-container, API:et startas i bakgrunden och Newman kör samlingen.

**Felsökning av Postman-testerna**

| Fel | Följd | Lärdom |
| --- | --- | --- |
| Fel environment valt (`{{baseUrl}}` hittades inte) | "getaddrinfo ENOTFOUND" | Kontrollera att rätt environment är aktivt |
| `/bids` saknades i URL:en | 405 Method Not Allowed | 405 betyder att adressen finns men inte med den metoden |
| Kommatecken saknades i bodyn (anrop 04) | 400, men för trasig JSON, inte ogiltig e-post. Testet var grönt av fel anledning | Ett grönt test bevisar inget om det kan bli grönt av fel orsak; kontrollera även felmeddelandet |
| Tester låg under *Pre-request* i stället för *Post-response* (02, 06, 11) | Testerna kördes aldrig mot svaret | Kontrollera att varje test faktiskt syns i Test Results |
| Syntaxfel i ett skript (anrop 12) | Hela skriptet stoppades, även statustestet | Ett skrivfel kan tysta flera tester |

Efter rättning: 16 anrop och 24 kontroller, alla gröna med Newman (före rättning kördes bara 18 kontroller).

**Miljö:** Datorn kraschade; Docker Desktop startade inte av sig själv, så MySQL-containern var nere. Efter Peters ändring behövde den lokala databasen `ALTER TABLE users ADD COLUMN username ...`, eftersom `CREATE TABLE IF NOT EXISTS` inte ändrar en befintlig tabell.

## 2026-12-04: Statisk kodanalys med CodeQL

Statisk kodanalys är ett krav i uppgiften och saknades fortfarande, så jag tog den. Jag lade CodeQL i en egen workflow-fil (`codeql.yml`) i stället för i `ci.yml`, eftersom min PR med dependency gaten redan ändrar `ci.yml` och jag ville slippa en konflikt till.

CodeQL körs vid varje PR och push till `main`, och dessutom varje måndag. Den veckovisa körningen finns för att CodeQL får nya regler, och då kan fel hittas i kod som ingen har rört. Jag gav bara det här jobbet rätt att spara fynd; resten av pipelinen kan fortfarande bara läsa.

Första körningen (PR #28) gav 0 fynd. Innan jag litade på det kontrollerade jag i loggen att bygget faktiskt kördes inne i analysen, för ett grönt resultat kan också betyda att verktyget aldrig läste någon kod. Jag tror att nollan beror på att alla SQL-frågor använder parametrar. Men jag noterade också vad CodeQL *inte* ser: lösenordet i de lokala skriptkopiorna, AV-06 och sessionskakan utan HTTPS i Development hade den inte hittat. Verktyget ersätter alltså inte granskning.

Jobbet blir grönt även när CodeQL hittar något, så det stoppar ingenting av sig självt. Därför lade jag till regeln *Require code scanning results* i rulesetet för `main`: säkerhetsfynd av nivå High eller Critical stoppar merge. Det blir vår uttalade regel, på samma sätt som för dependency gaten.

**Strul på vägen:** När jag skulle lägga till regeln fick jag meddelandet "This ruleset does not target any resources". Jag hade råkat börja skapa ett nytt, tomt ruleset i stället för att ändra det befintliga "Skydda main". En commit hängde sig också: VS Code väntade på ett meddelande i fliken `COMMIT_EDITMSG`, och den committen hade fått med filer som inte skulle med (`api.http`). Jag avbröt den genom att stänga fliken utan meddelande. Lärdom: välj filerna och skriv meddelandet innan jag klickar *Commit*.

**Nästa idé:** Gitleaks i CI. GitHubs egen secret scanning är påslagen, men den letar främst efter nycklar från kända tjänster och inte efter vanliga lösenord i anslutningssträngar, alltså precis den sortens misstag vi nästan gjorde i början.

## AI-stöd och kontroll

- AI (Claude Code) användes för förslag på testupplägg, felsökning och dokumentation. Testerna skrev jag själv utifrån instruktioner.
- Kontroll av AI-förslag: varje förslag kördes och verifierades. AV-08 är ett konkret exempel där ett AI-förslag var ofullständigt och upptäcktes först när bygget kördes.
- Underlag som hålls samstämmiga: avvikelser har samma ID (`AV-xx`) i [BUGS.md](../BUGS.md), [MANUAL_TESTS.md](../MANUAL_TESTS.md), testnamn/kommentarer och commit-meddelanden. Exempel: rättningen av AV-02 uppdaterade kod, enhetstester, BUGS.md, MANUAL_TESTS.md och TODO.md i samma commit.
