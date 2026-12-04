# Att göra

Uppgifter och beslut som väntar. Bockas av när de är klara; avvikelser följs upp i [BUGS.md](BUGS.md).

**AV-xx = Avvikelse nr xx**: ett fel eller oväntat beteende. Samma nummer används i BUGS.md, MANUAL_TESTS.md, testkod och commit-meddelanden.

## Beslutat, ska implementeras (TDD)

- [ ] **AV-05, minsta höjning (beslut 2026-12-03, R-06):** Varje bud måste vara minst 0,50 kr högre än nuvarande högsta bud. (Undre gränsen 0,50 för första budet är klar, se AV-09 under Klart.)
  - Gränsvärden med högsta bud 100: `100.00` (lika), `100.49` → nekas; `100.50` → godkänns.
  - Skriv testerna i `tests/SimpleAuctions.Tests.Unit/BidRulesTests.cs` först (rött), sedan regeln i `BidRules` (grönt). Regeln behöver veta nuvarande högsta bud, t.ex. `Validate(amount, highestBid)`.
  - Postman: anrop 12 (100) och 15 (`currentPrice` 100) fungerar fortfarande; lägg gärna till ett bud på 100,49 → 400.
- [ ] **AV-04, säljaren får inte buda på egen auktion (beslut 2026-12-01):** Svaret ska vara **403 Forbidden** (anropet är giltigt men användaren saknar rätt). Enhetstest med testdubbel för auktionens säljare + API-test.
- [ ] **AV-12, bud efter sluttiden ska nekas (beslut 2026-12-01, R-07):** Verifiera manuellt, sedan integrationstest (rött) och kontroll i `BidRepository` (grönt).
- [ ] **AV-13, `ended` ska vara `>` sluttiden, inte `>=` (beslut 2026-12-01, R-07):** Enhetstester med fejkad klocka för gränsfallet exakt vid sluttiden.

## Väntar på gruppbeslut

- [x] **Belopp som sträng (AV-03):** Beslut 2026-12-02: båda formaten godkänns (R-09). Ingen kodändring.
  - [ ] Lås beslutet med test: Postman-anrop med `{"amount": "150"}` → 201 och `{"amount": "10.555"}` → 400.
- [x] **Minsta höjning och första bud (AV-05):** Beslut 2026-12-03: startpris 0, minsta höjning 0,50 kr, första bud minst 0,50. Flyttad till "Beslutat, ska implementeras" ihop med AV-09.
- [x] **Auktionstyp: Engelsk auktion (stigande)** (beslut 2026-12-01). Budgivarna höjer öppet; högsta giltiga bud vinner när tiden går ut. Ingen köp nu eller förlängning (anti-sniping).
- [x] **Kravdokument:** [REQUIREMENTS.md](REQUIREMENTS.md) med auktionstyp, regler, gränsfall och beslutslogg (utkast 2026-12-01). Gruppen granskar.
- [x] **Produkter:** Beslut 2026-12-03: köksredskap (påhittade, mockdata).
  - [ ] Använd köksredskap som auktionsnamn i testdata och Postman (t.ex. "Gjutjärnsgryta 4 l" i stället för "Gammal synt").
- [x] **Gemensamt repo:** https://github.com/DragonForcev6/AuktionProjekt (grenarna `main`, `av-01-felhantering` och `av-02-budgranser` uppladdade 2026-11-30).
- [x] **Bjud in gruppmedlemmar:** Alla inbjudna (2026-11-30).
- [x] **Skydda `main` och granskningsregler:** Alla ska granska varandras ändringar. Förslag till regel för `main` (Settings → Rules → Rulesets, eller Branches):
  - Ingen pushar direkt till `main`; alla ändringar går via pull request från en egen gren.
  - Minst **1 godkännande** från någon annan än författaren. (2 godkännanden kan blockera arbetet när någon är borta.)
  - Nya commits efter godkännandet kräver nytt godkännande ("Dismiss stale approvals").
  - När CI finns: kräv att bygge och tester är gröna innan merge.
  - Obs: för **privata** repon kräver GitHub ett Pro-konto för grenskydd. Det ingår gratis i GitHub Student Developer Pack. Alternativt görs repot publikt.

## Kan göras utan gruppbeslut

- [x] **Avsiktlig feländring i CI:** `BidRules.MinAmount` ändrad till 0,40 i demo-PR #29. `build-and-test` blev röd (testet för `0.49` fångade felet) och Postman-jobbet hoppades över. Stängd utan merge, skärmdumpar sparade (2026-12-04).
- [x] **Kräv grön pipeline för merge:** *Require status checks to pass* med `build-and-test` och `API-test med Postman (Newman)` i rulesetet för `main` (2026-12-03).
- [x] **Dependency gate:** Steg i `build-and-test` som stoppar vid sårbara NuGet-paket (High/Critical). Verifierad med ett tillfälligt sårbart paket (2026-12-03).
- [ ] **Slå på CodeQL-regeln igen:** *Require code scanning results* (CodeQL, High or higher, Errors) i rulesetet för `main`, när PR #28 är ihopslagen. Tillfälligt avstängd eftersom den blockerade PR:er utan CodeQL (2026-12-04).
- [ ] **Driftsättning:** Till en gemensamt vald molntjänst, se [PIPELINE.md](PIPELINE.md). Ska vänta på att tester, CodeQL och dependency gate är godkända.
- [ ] **Gitleaks (förslag):** Söker efter lösenord och nycklar i hela git-historiken. GitHubs egen secret scanning hittar främst nycklar från kända tjänster, inte vanliga lösenord i anslutningssträngar.
- [x] **Postman-samling:** `postman/` med 16 anrop och 24 kontroller (registrering, inloggning, auktion, bud). Körs i CI med Newman, jobbet `api-postman` (2026-12-02).
- [ ] **Postman vid driftsättning:** Kör samma samling mot molnadressen som verifiering (`--env-var baseUrl=...`).
- [ ] **Postman när AV-04 är rättad:** Lägg till ett anrop där säljaren budar på egen auktion → 403.
- [x] **GitHub-issues:** Öppna avvikelser upplagda som issues #10–#17 (2026-12-02).

- [x] **Integrationstest för TC-23:** `BidRepositoryTests` sparar ett bud på `BidRules.MaxAmount` i MySQL (Testcontainers). Grönt; feländring till `DECIMAL(11,2)` gav rött (2026-12-01).
- [x] **Integrationstester i CI:** Eget steg i `ci.yml` (`ubuntu-latest` har Docker). Grönt på PR #5 (2026-12-02).
- [x] **AV-07:** Inloggning kontrolleras före bodyn (401 före 400). API-test, middleware i `Program.cs`, omtest (2026-12-03, issue #14).
- [ ] **Postman: läsning utan inloggning.** Lägg till anrop som visar att `GET /api/auctions` och `GET /api/auctions/{id}/bids` ger 200 utan inloggning (lucka från AV-07).

## Klart

- [x] **AV-01, felaktig JSON gav 500:** Rättad med API-test (2026-11-30).
- [x] **AV-02, maxbelopp:** Enhetstester i `BidRulesTests` och rättning i `BidRules` (2026-11-30).
- [x] **CI-pipeline version 1:** Bygg, enhetstester, API-tester och testresultat som artefakt. Första körningen grön (2026-11-30).
- [x] **AV-10, felmeddelandet berodde på språkinställningen:** Enhetstest med `sv-SE` (rött), rättning med `InvariantCulture` (grönt) (2026-12-02).
- [x] **AV-06, appen startade utan anslutningssträng:** API-test (rött), kontroll i `Program.cs` (grönt), feländring och omtest av TC-21 (2026-12-03, issue #13).
- [x] **Statisk kodanalys med CodeQL:** `codeql.yml`, regeln *Require code scanning results* i rulesetet (High/Critical stoppar merge). Första körningen: 0 fynd (2026-12-04, PR #28).
- [x] **AV-09, bud under 0,50 kr nekas (R-04):** Enhetstester med `0.49`, `0` och `-1` (rött), rättning med `BidRules.MinAmount` (grönt). Oanvänd `using` i `BidRulesTests.cs` borttagen (2026-12-03).
