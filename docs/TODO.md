# Att göra

Här samlar vi det som är kvar att göra och det som väntar på beslut. Bocka av när något är klart. Fel och avvikelser följs upp i [BUGS.md](BUGS.md).

**AV-xx betyder Avvikelse nummer xx**, alltså ett fel eller något som inte beter sig som det ska. Samma nummer används överallt: i BUGS.md, MANUAL_TESTS.md, testkoden och commit-meddelandena.

## Bestämt, ska byggas (med TDD)

- [ ] **AV-05, varje bud måste höja med minst 0,50 kr** (beslut 2026-12-03, R-06). Sandra.
  - Testa gränserna när högsta budet är 100: `100.00` (lika) och `100.49` ska nekas, `100.50` ska godkännas.
  - Skriv testerna i `tests/SimpleAuctions.Tests.Unit/BidRulesTests.cs` först (rött), sedan regeln i `BidRules` (grönt). Regeln behöver veta det högsta budet, t.ex. `Validate(amount, highestBid)`, så det måste hämtas i `BidRepository.Create`.
  - Postman: lägg gärna till bud på 100,49 (→ 400) och 100,50 (→ 201), men **efter** anrop 15, annars blir priskontrollen där röd.
- [ ] **AV-04, säljaren får inte buda på sin egen auktion** (beslut 2026-12-01, R-05). Peter.
  - Svaret ska vara **403 Forbidden**: anropet är rätt skrivet, men användaren har inte rätt att göra det.
  - Enhetstest med en testdubbel för auktionens säljare, plus ett API-test.
  - Prata ihop er med AV-05, eftersom båda behöver läsa auktionen innan budet sparas.

## Väntar på beslut, eller beslutat med något kvar

- [x] **Belopp som text (AV-03):** Beslut 2026-12-02: både `100` och `"100"` godkänns (R-09). Ingen kodändring.
  - [ ] Lås beslutet med ett test i Postman: `{"amount": "150"}` → 201 och `{"amount": "10.555"}` → 400.
- [x] **Minsta höjning och första bud:** Beslut 2026-12-03: startpris 0, varje bud minst 0,50 kr högre. Första delen är klar (AV-09), resten är AV-05 ovan.
- [x] **Auktionstyp:** Engelsk auktion med stigande bud (beslut 2026-12-01). Ingen "köp nu" och ingen förlängning i sista sekunden.
- [x] **Kravdokument:** [REQUIREMENTS.md](REQUIREMENTS.md) med auktionstyp, regler, gränsfall och beslutslogg.
- [x] **Produkter:** Beslut 2026-12-03: köksredskap, påhittade.
  - [ ] Använd köksredskap som auktionsnamn i testdata och Postman, t.ex. "Gjutjärnsgryta 4 l" i stället för "Gammal synt".
- [x] **AV-12, statuskod för bud efter sluttiden:** Beslut 2026-12-04: 409 Conflict, Peters lösning.
- [ ] **Molntjänst:** Vilken tjänst ska vi driftsätta till? Behöver bestämmas tillsammans.
- [x] **Gemensamt repo:** https://github.com/DragonForcev6/AuktionProjekt (2026-11-30). Alla är inbjudna.
- [x] **Regler för `main`:** Ingen pushar direkt till `main`, allt går via pull request. Det krävs minst ett godkännande från någon annan, och nya ändringar efter ett godkännande kräver ett nytt. Pipelinen måste vara grön.

## Kan göras utan att vänta på någon

- [ ] **Testplan** (`docs/TESTPLAN.md`): Vad vi testar, vilka risker som är viktigast, vilka testmetoder vi använder och varför, testdata och miljö. Den ska med i inlämningen och saknas helt än.
- [x] **Säkerhetsfynd:** [AV-14](BUGS.md#av-14): inloggningen har ingen spärr mot att gissa lösenord. Visat med TC-26 (30 felaktiga inloggningar, alla 401, inget 429). Åtgärd: krav på lösenordet och spärr i 5 minuter efter 5 felaktiga försök (2026-12-07, Veronica).
  - [x] **Lösenordskrav:** minst 12 tecken, stor och liten bokstav och siffra, annars 400. `UserRegistrationRulesTests` (2026-12-07).
  - [x] **Spärr:** 429 i 5 minuter efter 5 felaktiga inloggningar, per konto. `LoginAttemptTrackerTests` och `LoginBlockTests` (2026-12-07).
  - [ ] Spärr per IP-adress (förslag, inte bestämt): kräver `ForwardedHeaders` på Azure och en högre gräns. Se kända begränsningar i AV-14.
- [ ] **Driftsättning:** Till den molntjänst vi väljer, se [PIPELINE.md](PIPELINE.md). Den ska bara ske när tester, CodeQL och dependency gate är godkända, och lösenorden ska ligga i GitHub Secrets.
- [ ] **Postman efter driftsättning:** Kör samma samling mot molnadressen för att se att allt fungerar där (`--env-var baseUrl=...`).
- [ ] **Postman när AV-04 är klar:** Ett anrop där säljaren budar på sin egen auktion → 403.
- [ ] **Postman, läsa utan att vara inloggad:** Visa att `GET /api/auctions` och `GET /api/auctions/{id}/bids` ger 200 utan inloggning. Det här saknas sedan AV-07.
- [ ] **Gitleaks (förslag):** Letar efter lösenord och nycklar i hela git-historiken. GitHubs egen skanning hittar mest nycklar från kända tjänster, inte vanliga lösenord i anslutningssträngar.

## Klart

- [x] **AV-01, trasig JSON gav 500:** Rättad med API-test (2026-11-30).
- [x] **AV-02, för stort bud gav 500:** Enhetstester i `BidRulesTests` och en övre gräns i `BidRules` (2026-11-30).
- [x] **CI-pipeline, första versionen:** Bygge, enhetstester, API-tester och testresultat som artefakt (2026-11-30).
- [x] **Integrationstest för TC-23:** `BidRepositoryTests` sparar ett bud på maxbeloppet i en riktig MySQL. Med fel kolumnstorlek (`DECIMAL(11,2)`) blev det rött (2026-12-01).
- [x] **Integrationstester i CI:** Eget steg i `ci.yml` (2026-12-02).
- [x] **Postman-samling:** 16 anrop och 24 kontroller, körs i CI med Newman (2026-12-02).
- [x] **GitHub-issues:** Alla öppna avvikelser upplagda som issues #10–#17 (2026-12-02).
- [x] **AV-10, felmeddelandet berodde på datorns språk:** Enhetstest med svensk inställning (rött), rättat med `InvariantCulture` (grönt) (2026-12-02).
- [x] **Grön pipeline krävs för merge:** Båda CI-jobben måste vara gröna (2026-12-03).
- [x] **Dependency gate:** Stoppar vid sårbara NuGet-paket av nivå High eller Critical. Testad med ett sårbart paket (2026-12-03).
- [x] **AV-06, appen startade utan anslutningssträng:** API-test (rött), kontroll i `Program.cs` (grönt), feländring och omtest (2026-12-03, issue #13).
- [x] **AV-07, 401 före 400:** API-test med tre fall, inloggningskontroll i `Program.cs` innan bodyn läses (2026-12-03, issue #14).
- [x] **AV-09, bud under 0,50 kr nekas:** Enhetstester med `0.49`, `0` och `-1` (rött), `BidRules.MinAmount` (grönt) (2026-12-03, issue #15).
- [x] **Statisk kodanalys med CodeQL:** Merge stoppas vid fynd av nivå High eller Critical. Första körningen gav 0 fynd (2026-12-04, PR #28).
- [x] **CodeQL-regeln påslagen igen:** Den var tillfälligt avstängd och slogs på igen när PR #28 var ihopslagen (2026-12-04).
- [x] **Avsiktlig feländring i CI:** `MinAmount` ändrad till 0,40 i demo-PR #29. Pipelinen blev röd när testet för `0.49` fångade felet. Stängd utan merge, skärmdumpar sparade (2026-12-04).
- [x] **AV-12 och AV-13, sluttiden:** Bud efter sluttiden ger 409, och auktionen räknas som slut först efter sluttiden. `AuctionRules.IsEnded` med enhetstester för före, exakt vid och efter (2026-12-04, PR #30).
- [x] **Tester för användarnamn och e-post vid registrering (R-26):** Gränsvärden 50/51 och 254/255, tomt, mellanslag och fel format. Tre feländringar, där rätt test blev rött varje gång (2026-12-08, Veronica, PR #34).
- [x] **API-test: profil utan inloggning ger 401:** `UserProfileTests.GetUser_NotLoggedIn_Returns401`. Feländring: utan kontrollen blev svaret 403, och testet blev rött (2026-12-08, Veronica, PR #34).
