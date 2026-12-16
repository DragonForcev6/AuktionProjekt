# Testplan

Här beskriver vi **vad** vi testar, **varför** vi testar just det och **hur**. Testplanen är en översikt: detaljerna står i de andra dokumenten, och här länkar vi till dem.

Planen uppdateras under hela projektet. Senast uppdaterad: 2026-12-11 (Sandra).

| Dokument | Vad som står där |
| --- | --- |
| [REQUIREMENTS.md](REQUIREMENTS.md) | Reglerna (R-01, R-02 …) och gruppens beslut |
| [MANUAL_TESTS.md](MANUAL_TESTS.md) | De manuella testfallen (TC-01, TC-02 …) och vilka som har blivit automatiska |
| [BUGS.md](BUGS.md) | Alla avvikelser (AV-01, AV-02 …): vad som var fel, hur det rättades och vilket test som skyddar mot att felet kommer tillbaka |
| [PIPELINE.md](PIPELINE.md) | CI-pipelinen: vilka kontroller som körs och när |

## 1. Vad vi testar och vilka risker vi prioriterar

Vi har inte tid att testa allt lika noga. Därför har vi gått igenom vad som kan gå fel i en auktionstjänst och bedömt varje risk efter **hur troligt** det är och **hur illa** det blir. De risker som är både troliga och allvarliga testar vi först och på flest nivåer.

| Risk | Varför den är viktig | Sannolikhet | Konsekvens | Prioritet | Hur vi testar | Läge |
| --- | --- | --- | --- | --- | --- | --- |
| **Fel vinnare eller fel pris** (bud efter sluttiden, för låga bud, lika bud, säljaren budar på egen auktion) | Det är kärnan i tjänsten. Ett fel här gör hela auktionen orättvis. | Hög | Hög | **Hög** | Enhetstester med gränsvärden, integrationstester mot MySQL, Postman | AV-05, AV-09, AV-12, AV-13 klara. AV-04 öppen. |
| **Obehörig åtkomst** (bud utan inloggning, andras profiler, admin-åtgärder) | Någon kan göra saker i någon annans namn. | Medel | Hög | **Hög** | API-tester för 401 och 403, Postman | 401 testat. 403 för andras profil och admin saknas. |
| **Lösenordsgissning** | Ett konto kan tas över. | Medel | Hög | **Hög** | Enhetstester med fejkad klocka, API-test för 429, manuellt test med 30 försök | AV-14 klar. |
| **Ogiltig indata** ger 500 eller sparas (trasig JSON, för stora belopp, för många decimaler, minusbelopp) | Ger krascher eller felaktig data i databasen. | Hög | Medel | **Medel** | Ekvivalensklasser och gränsvärden i enhetstester, API-tester, Postman | AV-01, AV-02, AV-09 klara. |
| **Koden och databasen stämmer inte** (kolumnstorlek, tabellnamn) | Felet syns först när något sparas på riktigt. | Medel | Medel | **Medel** | Integrationstester mot riktig MySQL | TC-23 och AV-05 testade. Testerna var gröna även efter att tabellerna fick svenska namn (PR #41, 2026-12-09). |
| **Fungerar lokalt men inte i CI eller molnet** (språkinställning, saknade inställningar, fel .NET-version, databasen hos en annan tjänst än API:et) | "Det funkar hos mig" räcker inte för en leverans. Driftsättning är nytt för oss, och API:et och databasen ligger hos två olika tjänster. | Hög | Medel | **Hög** | CI i en ren miljö, API-tester i miljön *Testing* utan lokala inställningar, Postman-samlingen mot molnet efter driftsättning | AV-06, AV-08, AV-10, AV-11 klara. Driftsatt på Render 2026-12-10, och Postman var grön mot molnet. |
| **Sårbara beroenden och osäker kod** | Kända säkerhetshål följer med i leveransen. | Låg | Hög | **Medel** | Dependency gate och CodeQL i CI | Båda körs vid varje PR. |
| **Lösenord läcker via repot** | Ett lösenord i git-historiken finns kvar även om filen ändras senare. | Låg | Hög | **Medel** | Gitleaks i CI söker igenom hela historiken. Lokalt ligger anslutningssträngen i user-secrets, och hemligheten för driftsättningen i GitHub-miljön *production*. | Gitleaks i PR #44. |
| **Samtidiga bud** | Två bud kan godkännas fast bara ett borde. | Låg | Hög | **Medel** | Inte testat än | Kvarvarande risk, se avsnitt 4. |

## 2. Testmetoder och varför vi använder dem

Ingen metod hittar alla fel. Vi använder flera, och varje metod har en egen uppgift.

| Metod | Vad den är bäst på | Exempel från projektet |
| --- | --- | --- |
| **Manuell, utforskande testning** | Hitta det ingen har tänkt på. Man provar, observerar och följer det som verkar konstigt. | Session 1 hittade AV-01 till AV-05. Session 4 visade att inloggningen saknade spärr (AV-14). |
| **Enhetstester** | Testa en regel isolerat, snabbt och med många gränsvärden. Bra för TDD. | `BidRulesTests` (gränser för belopp), `AuctionRulesTests` och `LoginAttemptTrackerTests` med en **fejkad klocka** (testdubbel), så att "exakt vid sluttiden" kan testas utan att vänta. |
| **Integrationstester** | Visa att koden och en riktig databas fungerar ihop. | `BidRepositoryTests` mot MySQL i Docker: bud på maxbeloppet sparas (TC-23), och för låga bud nekas när högsta budet hämtas ur databasen (AV-05). |
| **API-tester** (`WebApplicationFactory`) | Testa hela vägen genom API:et: statuskoder, felhantering och inloggning. | AV-01 (trasig JSON ger 400), AV-06 (appen vägrar starta utan anslutningssträng), AV-07 (401 före 400), AV-14 (429). |
| **Postman/Newman** | Testa API:et som en riktig klient, med riktig databas och sessionskaka. Körs i CI och kan köras mot molnet. | 24 anrop och 38 kontroller: registrering, in- och utloggning, auktioner, bud och mina auktioner. |
| **Kodgranskning** | Hitta fel som inga tester letar efter. | AV-10 (språkinställning), AV-11 (CI installerade aldrig .NET), AV-13 (fel jämförelse vid sluttiden). |
| **Statisk analys och dependency gate** | Hitta kända säkerhetsproblem i koden och i paketen. | CodeQL och kontroll av NuGet-paket. Merge stoppas vid fynd av nivå High eller Critical. |
| **Avsiktlig feländring** | Visa att ett test faktiskt fångar felet det ska fånga. | `DECIMAL(11,2)` gjorde TC-23 rött. `MinAmount` 0,40 gjorde pipelinen röd. `<` till `<=` gjorde gränstestet för AV-05 rött. |

**Hur vi väljer testnivå:** Vi testar på den **lägsta nivå** som kan hitta felet, eftersom den är snabbast och pekar ut felet tydligast. Vi går upp en nivå när det är **samspelet** som kan gå fel. AV-05 är ett exempel: regeln testades med enhetstester, men det var integrationstestet som visade att `BidRepository` aldrig skickade det högsta budet till regeln.

**TDD:** Ny funktionalitet och rättningar görs testdrivet. Testet skrivs först och ska bli rött av rätt anledning, sedan kommer rättningen. Test och rättning läggs i separata commits, så att ordningen syns i historiken.

**Testtekniker:** Vi använder **ekvivalensklasser** (giltig och ogiltig JSON, inloggad och inte inloggad) och **gränsvärden** (0,49 / 0,50, 9 999 999 999,99 / 10 000 000 000,00, 11 / 12 tecken i lösenordet).

## 3. Testdata och testmiljöer

**Testdatan** i testerna är påhittad: användare med adresser på `@example.test`, lösenord som bara används i test och auktioner med påhittade namn. Undantag: tabellen `Köksredskap` i `Database/Insert_Data.sql` innehåller riktiga produktnamn från en lista på nätet. Tabellen används inte av API:et eller av testerna, så gruppen beslutade att behålla den (se beslutsloggen i REQUIREMENTS.md). Riktiga lösenord ligger aldrig i repot. Lokalt ligger anslutningssträngen i user-secrets. CI använder bara påhittade lösenord (`ci-root-only`, `ci-test-only`) till en tillfällig databas, så de kan stå direkt i `ci.yml`. Hemligheten för driftsättningen ligger i GitHub-miljön *production*.

| Miljö | Databas | Testdata | Används till |
| --- | --- | --- | --- |
| **Lokal utveckling** | Egen MySQL (t.ex. i Docker) | Det man själv lägger in | Manuell testning med Postman och `.http`-filer |
| **Integrationstester** | MySQL 8.4 i Docker (Testcontainers), en ny för varje körning. Tabellerna skapas med `Database/Database.sql` | Känd data som återställs före **varje** test: en säljare, en köpare och en pågående auktion som slutar 2030 | `BidRepositoryTests` |
| **Enhets- och API-tester** | Ingen | Värden direkt i testerna. API-testerna körs i miljön *Testing*, utan lokala inställningar, precis som i CI | Regler, statuskoder, inloggningsordning |
| **CI, jobb 1** | MySQL i Docker (för integrationstesterna) | Som ovan | Bygge, dependency gate, alla tre testprojekten |
| **CI, jobb 2** | MySQL som tjänst i GitHub Actions (databasen `auktioner`) | Tabellerna skapas med `Database/Database.sql`, Postman lägger in resten | Postman-samlingen mot ett riktigt körande API |
| **Molnet** | API:et på **Render**, databasen på **Aiven** (MySQL 8.4, Frankfurt, kräver SSL) | Tabellerna skapade med `Database/Database.sql`. Postman lägger in resten | Postman-samlingen mot https://auktioner-api.onrender.com efter driftsättning |

**Skillnader mellan miljöerna som kan ge fel:** Databasen i molnet kör samma MySQL-version som testerna (8.4), men den ligger hos en annan tjänst än API:et och kräver SSL. Renders gratisnivå somnar när ingen använder API:et, och då nollställs inloggningsspärren (AV-14). API:et körs i *Development* i CI-jobb 2, eftersom sessionskakan kräver HTTPS i *Production*.

## 4. Resultat, avvikelser och begränsningar

**Läget 2026-12-16** (på `main`):

| Testnivå | Antal | Resultat |
| --- | --- | --- |
| Enhetstester | 41 | Alla gröna |
| API-tester | 8 | Alla gröna |
| Integrationstester | 30 | Alla gröna |
| Postman i CI | 24 anrop, 38 kontroller | Alla gröna |
| CodeQL | – | 0 fynd |

**Avvikelser:** 14 loggade i [BUGS.md](BUGS.md). 12 är åtgärdade, 1 är accepterad (AV-03) och 1 är öppen (AV-04).

| Felet låg i | Antal | Avvikelser |
| --- | --- | --- |
| Koden | 7 | AV-01, AV-02, AV-06, AV-07, AV-10, AV-12, AV-13 |
| Krav saknades | 5 | AV-03, AV-04, AV-05, AV-09, AV-14 |
| Miljö eller konfiguration | 2 | AV-08, AV-11 |

**Vad resultaten säger:** Många av de allvarligaste felen berodde på att **krav saknades**, inte på att koden var fel. Ingen hade bestämt vad som skulle hända, så ingen hade skrivit något test. De hittades med utforskande testning. Flera fel hittades också vid **granskning** och inte av tester, till exempel AV-11, där pipelinen var grön fast den var fel konfigurerad.

**Kvarvarande begränsningar och risker:**

- **Samtidiga bud** är inte hanterade. Två bud som kommer exakt samtidigt kan båda läsa samma högsta bud och båda godkännas. En lösning är att låsa auktionen medan budet kontrolleras.
- **AV-04** (säljaren kan buda på sin egen auktion) är inte rättad.
- **Nya funktioner** som är beslutade men inte byggda, och därför inte testade: starttid och kategorier (R-30, R-31).
- **403** är inte testat för andras profiler eller admin-åtgärder.
- **Exakt vid sluttiden** testas med enhetstester, men att endpointen svarar 409 är bara testat för hand.
- **Inloggningsspärren** har kända begränsningar, se AV-14.
- **I molnet** testas bara det som Postman-samlingen täcker. Enhets- och integrationstesterna körs i CI, inte mot molnet.

## Ändringar i testplanen

| Datum | Ändring | Vem |
| --- | --- | --- |
| 2026-12-10 | Första versionen | Sandra |
| 2026-12-11 | Rättade testdatan för integrationstesterna och hur lösenorden hanteras i CI. Molnet är nu Render och Aiven. Höjde risken för molnet till Hög och lade till risken för läckta lösenord (efter Veronicas granskning) | Sandra |
| 2026-12-16 | Nya antal tester, Postman 22 anrop och 34 kontroller, eget startpris och AV-05 i Postman borttagna från begränsningarna | Sandra |
| 2026-12-16 | Mina auktioner (R-34) testas: `MyAuctionsTests`, `MyAuctionsEndpointTests` och Postman-anrop 20 och 21 (24 anrop, 38 kontroller). R-34 borttagen från begränsningarna | Veronica |
