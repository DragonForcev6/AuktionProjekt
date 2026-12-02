# Att göra

Uppgifter och beslut som väntar. Bockas av när de är klara; avvikelser följs upp i [BUGS.md](BUGS.md).

## Väntar på gruppbeslut

- [ ] **Bud på noll eller negativt belopp (AV-09, bekräftad 2026-11-30 i TC-24/TC-25):** API:et sparar bud på `0` och `-50`. Bestäm regeln (förslag: ett bud måste vara större än 0) och skriv sedan testet `Validate_AmountZeroOrNegative_ReturnsError` i `tests/SimpleAuctions.Tests.Unit/BidRulesTests.cs` med `0`, `-0.01` och `-50` innan regeln implementeras (TDD).
- [ ] **Belopp som sträng (AV-03):** Acceptera `"100"` eller kräva JSON-tal?
- [ ] **Bud på egen auktion (AV-04):** Förslag: säljaren får inte buda → 403 eller 400.
- [ ] **Minsta höjning och första bud (AV-05):** Startpris, minsta höjning (belopp eller procent), lika bud.
- [ ] **Domän och auktionstyp:** Vilka produkter, och vilken auktionstyp (t.ex. engelsk med anti-sniping)?
- [x] **Gemensamt repo:** https://github.com/DragonForcev6/AuktionProjekt (grenarna `main`, `av-01-felhantering` och `av-02-budgranser` uppladdade 2026-11-30).
- [x] **Bjud in gruppmedlemmar:** Alla inbjudna (2026-11-30).
- [x] **Skydda `main` och granskningsregler:** Alla ska granska varandras ändringar. Förslag till regel för `main` (Settings → Rules → Rulesets, eller Branches):
  - Ingen pushar direkt till `main`; alla ändringar går via pull request från en egen gren.
  - Minst **1 godkännande** från någon annan än författaren. (2 godkännanden kan blockera arbetet när någon är borta.)
  - Nya commits efter godkännandet kräver nytt godkännande ("Dismiss stale approvals").
  - När CI finns: kräv att bygge och tester är gröna innan merge.
  - Obs: för **privata** repon kräver GitHub ett Pro-konto för grenskydd. Det ingår gratis i GitHub Student Developer Pack. Alternativt görs repot publikt.

## Kan göras utan gruppbeslut

- [ ] **Avsiktlig feländring i CI:** Ändra t.ex. `BidRules.MaxAmount`, visa att pipelinen blir röd, ändra tillbaka. Spara skärmdump.
- [ ] **Kräv grön pipeline för merge:** Lägg till *Require status checks to pass* (`build-and-test`) i rulesetet för `main`.
- [ ] **Nästa steg i pipelinen:** Statisk analys, dependency gate och driftsättning, se [PIPELINE.md](PIPELINE.md).

- [ ] **Integrationstest för TC-23:** Spara ett bud på `BidRules.MaxAmount` mot en riktig testdatabas (gränsen finns både i C# och i `DECIMAL(12,2)`).
- [ ] **AV-06:** Appen ska vägra starta utan anslutningssträng (fail fast).
- [ ] **AV-07:** Inloggning ska kontrolleras före validering av body (401 före 400).

## Klart

- [x] **AV-01, felaktig JSON gav 500:** Rättad med API-test (2026-11-30).
- [x] **AV-02, maxbelopp:** Enhetstester i `BidRulesTests` och rättning i `BidRules` (2026-11-30).
- [x] **CI-pipeline version 1:** Bygg, enhetstester, API-tester och testresultat som artefakt. Första körningen grön (2026-11-30).
- [x] **AV-10, felmeddelandet berodde på språkinställningen:** Enhetstest med `sv-SE` (rött), rättning med `InvariantCulture` (grönt) (2026-12-02).
