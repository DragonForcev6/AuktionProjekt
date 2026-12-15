# CI/CD-pipeline

Pipelinen körs med GitHub Actions och består av två filer:

- `.github/workflows/ci.yml` bygger API:et, kör alla tester och letar efter lösenord i historiken (Gitleaks).
- `.github/workflows/codeql.yml` söker efter säkerhetsproblem i koden.

Tanken är enkel: ingen kod ska kunna hamna i `main` utan att den byggs, testas och granskas först.

## När körs den?

| När | Varför |
| --- | --- |
| Någon öppnar eller uppdaterar en pull request mot `main` | Vi ser direkt om ändringen fungerar, innan någon lägger tid på att granska den |
| Någon slår ihop en ändring med `main` (push) | Vi får bekräftat att `main` fortfarande fungerar |
| Varje måndag kl. 06 (UTC), bara CodeQL | CodeQL får nya regler ibland, och då kan den hitta problem i kod som ingen har rört |

Pushar du bara till din egen gren händer ingenting. Öppna en pull request så startar pipelinen.

## Jobb 1: Bygge och tester (`build-and-test`)

| Steg | Vad det gör | Stoppar vid fel? |
| --- | --- | --- |
| Bygg API | `dotnet build SimpleAuctions.csproj -c Release` | Ja |
| Dependency gate | Kollar om något NuGet-paket har en känd säkerhetsbrist (se nedan) | Ja, vid High eller Critical |
| Enhetstester | `tests/SimpleAuctions.Tests.Unit` | Ja |
| API-tester | `tests/SimpleAuctions.Tests.Api`, behöver ingen databas | Ja |
| Integrationstester | `tests/SimpleAuctions.Tests.Integration`, startar MySQL i Docker med Testcontainers | Ja |
| Spara testresultat | Laddar upp `.trx`-filerna som artefakten `testresultat`, även när något test har misslyckats (`if: always()`), eftersom det är då man behöver dem mest | – |

![Alla kontroller gröna på en pull request](bidrag/Images/veronica/01-ci-gron-pr28.png)

![Testresultaten sparas som artefakter som kan laddas ner](bidrag/Images/veronica/02-artefakter-testresultat.png)

### Dependency gate

Vårt API använder färdiga paket som andra har skrivit, till exempel `MySqlConnector`, och de paketen använder i sin tur andra paket. Hittar någon en säkerhetsbrist i något av dem har vårt API samma brist, även om vår egen kod är felfri.

Steget kör `dotnet list package --vulnerable --include-transitive` och jämför alla paket med GitHubs lista över kända säkerhetsbrister. `--include-transitive` betyder att även de indirekta paketen kontrolleras, och det är ofta där bristerna finns.

**Vår regel för vad som stoppar:**

| Allvarlighet | Vad som händer | Varför |
| --- | --- | --- |
| **High, Critical** | Pipelinen blir röd och koden kan inte slås ihop | Det är kända, allvarliga hål som går att utnyttja. De ska rättas innan koden når `main`. |
| Moderate, Low | Syns i loggen men stoppar inte | Vi bedömer dem från fall till fall. Annars kan en liten brist i ett indirekt paket stoppa allt arbete. |

- Bara API-projektet kontrolleras, eftersom det är det som ska driftsättas. Testprojekten följer inte med ut.
- **Om gaten blir röd:** uppdatera paketet till en version utan bristen (`dotnet add package <namn> --version <ny>`). Går det inte skriver vi i BUGS.md varför vi accepterar risken.

**Så vet vi att den fungerar (2026-12-03):** Vi provade åt båda hållen. Utan ändringar: "Inga sårbarheter som blockerar". Med paketet `System.Text.Json 8.0.4` tillfälligt tillagt (har en känd High-brist): "1 sårbarhet(er) med allvarlighet High/Critical" och rött. Paketet togs bort igen efteråt.

## Jobb 2: API-test med Postman (`api-postman`)

Det här jobbet körs bara om jobb 1 blev grönt. Det testar API:et på samma sätt som en riktig användare: HTTP-anrop, inloggning med sessionskaka, validering och databas, hela vägen.

| Steg | Vad det gör | Stoppar vid fel? |
| --- | --- | --- |
| MySQL 8.4 | En tom databas som bara finns medan jobbet körs | Ja |
| Skapa tabeller | Kör `Database/Database.sql` | Ja |
| Starta API:et | `dotnet run` i bakgrunden. Väntar upp till 2 minuter på att API:et svarar, annars skrivs loggen ut | Ja |
| Kör Postman-samlingen | Newman kör `postman/SimpleAuctions.postman_collection.json` (20 anrop, 30 kontroller) | Ja |
| Spara Postman-resultat | `newman.xml` och API:ets logg sparas som artefakten `postman-resultat` | – |

![Newman: 20 anrop och 30 kontroller, 0 fel](bidrag/Images/veronica/03-newman-postman-ci.png)

**Varför körs API:et i Development här?** I Production kräver sessionskakan HTTPS. I CI körs API:et med vanlig http, så inloggningen skulle annars inte följa med mellan anropen.

**Lösenorden i `ci.yml`** (`ci-root-only` och `ci-test-only`) gäller bara den tillfälliga databasen i jobbet. De är inga riktiga hemligheter.

**Samma samling lokalt:** Environmentet `local` pekar på `http://localhost:5000`. I CI byts adressen med `--env-var`. När vi har driftsatt kan vi köra samma samling mot molnadressen för att kontrollera att allt fungerar där.

## Jobb 3: Lösenordsskanning med Gitleaks (`secret-scan`)

Jobbet letar efter lösenord, nycklar och tokens i **hela git-historiken**, inte bara i den senaste koden. Ett lösenord som har commitats en gång finns kvar i historiken även om det tas bort i nästa commit, och det räcker att någon tittar i en gammal commit för att hitta det.

| Steg | Vad det gör | Stoppar vid fel? |
| --- | --- | --- |
| Checkout med `fetch-depth: 0` | Hämtar hela historiken. Annars ser Gitleaks bara den senaste commiten | – |
| Installera Gitleaks | Laddar ner en låst version (8.21.2), så att resultatet inte ändras av sig självt, och kontrollerar filen mot kontrollsumman innan den packas upp | Ja |
| Sök efter hemligheter | `gitleaks git . --redact`. Hittar den något blir jobbet rött | Ja |

**Varför, när GitHub redan har secret scanning?** GitHubs egen skanning är påslagen, men den letar främst efter nycklar från kända tjänster (till exempel AWS och Stripe). Vanliga lösenord i en anslutningssträng, alltså den sortens misstag vi nästan gjorde i början, hittar den sällan.

**`--redact`:** Hittar Gitleaks något skrivs bara filen, raden och commiten ut, aldrig själva hemligheten. Annars skulle loggen i Actions sprida lösenordet vidare.

**Kontrollsumma (förslag från Sandra i #44):** Gitleaks laddas ner från internet varje gång jobbet körs. Därför jämför `sha256sum --check` filens SHA-256 med en kontrollsumma som står direkt i `ci.yml`. Stämmer den inte, till exempel om filen blivit trasig eller ändrats på vägen, blir jobbet rött innan programmet körs.

Först hämtades kontrollsumman från `gitleaks_8.21.2_checksums.txt` i samma release som filen. Då skyddade den inte om någon tog över själva releasen, eftersom båda filerna kunde bytas ut. Sandra föreslog i granskningen av #47 att skriva in den i `ci.yml` i stället. Nu ligger den i vårt repo och kan bara ändras via en granskad PR. Byts Gitleaks-versionen måste kontrollsumman bytas samtidigt.

**Kontroll för hand innan jobbet lades till (2026-12-10):** Jag sökte igenom hela historiken efter `Password=`, `PASSWORD:` och `IDENTIFIED BY`. Alla träffar var påhittade exempelvärden: `ci-test-only`, `local-ci-only`, `byt-till-eget-losenord`, `change_this_...` och `${MYSQL_PASSWORD}`, som läses från en lokal `.env` som inte checkas in.

**Begränsning:** Gitleaks känner igen mönster och slumpmässiga strängar. Ett enkelt lösenord som `Sommar2026` kan se ut som vanlig text och missas. Verktyget ersätter alltså inte regeln att riktiga lösenord bara ska ligga i user-secrets, `.env` eller GitHub Secrets.

**Avsiktlig feländring (2026-12-13, PR #48):** En demo-PR lade till filen `demo-gitleaks.txt` med en påhittad GitHub-token. Gitleaks gick igenom 147 commits, hittade token (`RuleID: github-pat`, fil och rad) och blev rött. Själva värdet visas bara som `REDACTED` i loggen. Gitleaks är ett krav i rulesetet, så merge blockerades. PR:en stängdes utan merge och grenen togs bort.

**Lärdom: Gitleaks söker i alla grenar.** Med `fetch-depth: 0` hämtas alla grenar, och Gitleaks går igenom hela historiken i dem. Så länge demo-grenen fanns kvar blev Gitleaks rött även i #47, som inte hade något med den att göra. När grenen var borttagen och jobbet kördes om blev det grönt. Hamnar ett riktigt lösenord i en gren stoppas alltså alla PR:ar tills det är borta, och det är rätt: lösenordet ligger då i repot, oavsett gren.

![Demo-PR: Gitleaks rött, bygget och Postman gröna](bidrag/Images/veronica/18-gitleaks-rod.png)

![Loggen från Gitleaks: fil, rad och commit, men värdet som REDACTED](bidrag/Images/veronica/18b-gitleaks-rod-details.png)

![PR #48: Gitleaks är ett krav (Required), rött, och merge är blockerad](bidrag/Images/veronica/18c-gitleaks-merging-blocked.png)

## Statisk kodanalys med CodeQL

`codeql.yml` innehåller jobbet *Kodanalys (CodeQL)*. CodeQL bygger API:et, gör en sökbar databas av koden och letar efter kända säkerhetsmönster, till exempel SQL-injektion, osäker hantering av indata och lösenord i koden.

| Inställning | Värde | Varför |
| --- | --- | --- |
| Regler | `security-extended` | Fler säkerhetsregler än standard |
| Bygge | `build-mode: manual` med .NET 10 | CodeQL läser koden medan den byggs. Utan rätt .NET-version byggs ingenting (samma lärdom som AV-11). |
| Behörighet | `security-events: write`, bara för det här jobbet | Jobbet behöver få spara sina fynd. Allt annat får bara läsa. |

**Vår regel för vad som stoppar** (ställs in i rulesetet *Skydda main*, regeln *Require code scanning results*):

| Fynd | Vad som händer |
| --- | --- |
| Säkerhetsfynd av nivå **High** eller **Critical** | Koden kan inte slås ihop med `main` |
| Fynd av typen **Error** | Koden kan inte slås ihop med `main` |
| Lägre nivåer (Medium, Low, Warning, Note) | Syns i pull requesten och under *Security → Code scanning*, men stoppar inte |

Själva CodeQL-jobbet blir grönt även när det hittar något. Det är regeln i rulesetet som stoppar.

**Första körningen (PR #28):** Grön på 1 min 24 s, med 0 fynd av 63 regler. I loggen syns att bygget kördes inne i analysen, så koden lästes faktiskt in. Troligen hittades inget eftersom alla SQL-frågor i `Repositories/` skickar värdena som parametrar.

![CodeQL: inga fynd](bidrag/Images/veronica/04-codeql-inga-fynd.png)

**Det CodeQL inte ser:** 0 fynd betyder bara att inga *kända mönster* hittades. Den ser inte lösenord i filer som aldrig har committats, fel i konfigurationen (som AV-06) eller att sessionskakan inte kräver HTTPS i Development. Därför behövs granskning och tester också.

**Regeln kom för tidigt (2026-12-04):** Vi slog på regeln innan `codeql.yml` fanns i `main`. Då väntade alla andra pull requests på ett CodeQL-resultat som aldrig kom, och PR #21 gick inte att slå ihop trots godkännande och grön CI. Vi stängde av regeln tillfälligt och slog på den igen när PR #28 var ihopslagen. **Lärdom:** en regel som kräver ett verktyg ska införas *efter* att verktyget finns i `main`.

## Regler för att slå ihop med `main`

Rulesetet **Skydda main** kräver allt det här innan en pull request kan slås ihop:

| Regel | Vad det betyder |
| --- | --- |
| Pull request krävs | Ingen kan pusha direkt till `main` |
| Minst 1 godkännande från någon annan | Ingen godkänner sin egen kod |
| Nytt godkännande efter ändringar | Pushar någon något nytt efter ett godkännande måste det granskas igen |
| Alla kommentarstrådar lösta | Frågor i granskningen måste vara besvarade och markerade som lösta |
| `build-and-test` och `API-test med Postman (Newman)` måste vara gröna | Röda tester stoppar, även om PR:en är godkänd |
| Inga CodeQL-fynd av nivå High eller Critical | Se CodeQL ovan |
| Ingen force push och ingen borttagning av `main` | Historiken kan inte skrivas om |

*Require branches to be up to date* är avstängt. Annars skulle varje pull request behöva uppdateras mot `main` varje gång någon annan slog ihop något.

![Rulesetet gäller main](bidrag/Images/veronica/05a-ruleset-mal.png)

![Inställningarna för pull request i rulesetet: ett godkännande, nya commitar tar bort godkännandet, och kommentarer måste vara lösta](bidrag/Images/veronica/05b-ruleset-regler.png)

På bilden är "Show additional settings" utfälld. Den visar att det krävs **ett godkännande**, att godkännandet **försvinner vid nya commitar**, och att alla **kommentarer måste vara lösta** innan merge.

Så här såg det ut när PR #24 hade gröna tester men ännu inte var godkänd. Knappen för att slå ihop är grå, och det finns **två** blockeringar: ingen har godkänt den, och den väntar på CodeQL-resultat (det var när CodeQL-regeln kom för tidigt, se ovan):

![Merge blockerad: granskning saknas och CodeQL-resultat väntas](bidrag/Images/veronica/06-merge-blockerad.png)

Och när någon pushar nya ändringar efter ett godkännande tas godkännandet bort automatiskt:

![Godkännandet avfärdades när koden ändrades](bidrag/Images/veronica/10-godkannande-avfardat-pr2.png)

## Säkerhet

Alla jobb har bara läsrätt till repot (`permissions: contents: read`). Det enda undantaget är att CodeQL-jobbet får spara sina fynd. Ett jobb ska aldrig ha mer behörighet än det behöver.

## Så granskar du resultatet

I pull requesten: klicka **Details** vid den kontroll du vill titta på. Testresultaten hittar du under fliken *Actions* → välj körningen → *Artifacts* (`testresultat` och `postman-resultat`). CodeQL-fynden finns under *Security → Code scanning*.

## Resultat

| Datum | Vad hände | Resultat |
| --- | --- | --- |
| 2026-11-30 | Första körningen | ✅ Grön, men .NET installerades aldrig (AV-11) |
| 2026-12-01 | Rättat efter granskning: eget steg som installerar .NET 10 (`ecb2e01`) | ✅ Grön, nu med rätt .NET |
| 2026-12-02 | Integrationstester i CI, PR #5 | ✅ Grön |
| 2026-12-02 | Nytt jobb för Postman, PR #19 | ✅ Grön: 16 anrop, 24 kontroller, 0 fel |
| 2026-12-03 | Dependency gate, PR #23 | ✅ Grön, och röd som väntat med ett sårbart paket |
| 2026-12-04 | CodeQL, PR #28 | ✅ Grön: 0 fynd av 63 regler |
| 2026-12-04 | Avsiktlig feländring (`MinAmount` 0,40), demo-PR #29 | ❌ Röd som väntat: testet för `0.49` fångade felet, och Postman-jobbet hoppades över. Stängd utan merge. |

**Den avsiktliga feländringen**, för att visa att pipelinen verkligen stoppar fel:

![Röd pipeline i demo-PR #29](bidrag/Images/veronica/12-rod-pipeline-pr29.png)

![Enhetstesterna i CI: 1 av 8 misslyckades](bidrag/Images/veronica/13-rott-test-i-ci.png)

Vilket test som föll (`Validate_AmountBelowMinimum_ReturnsError` med `0.49`) syns i den lokala körningen i [BUGS.md, AV-09](BUGS.md#av-09) och i CI-loggen.

## Kvar att göra

- [x] Avsiktlig feländring som visar att pipelinen blir röd (2026-12-04, PR #29)
- [x] Grön pipeline krävs för merge, båda jobben (2026-12-03)
- [x] Integrationstester med MySQL och känd testdata (2026-12-02, PR #5)
- [x] API-test med Postman och Newman mot riktigt API och databas (2026-12-02)
- [x] Dependency gate: High och Critical stoppar (2026-12-03)
- [x] Statisk kodanalys med CodeQL: High och Critical stoppar (2026-12-04, PR #28)
- [x] Lösenordsskanning med Gitleaks i hela historiken (2026-12-10)
- [ ] Gitleaks krävs i rulesetet. Läggs till först när jobbet finns i `main` (lärdomen från CodeQL)
- [ ] Avsiktlig feländring för Gitleaks: en demo-PR med ett påhittat lösenord ska bli röd
- [ ] Driftsättning till en molntjänst efter godkända kontroller, med lösenorden i GitHub Secrets
- [ ] Kontroll av det driftsatta API:et: kör Postman-samlingen mot molnadressen, plus en hälsokontroll som också testar databasen (se AV-06)
