# Bidrag: Veronica

Här skriver jag ner vad jag har gjort i projektet, så att jag har underlag till min individuella rapport och redovisningen. Nya grenar döper jag till `veronica-feature/<ämne>`. De första grenarna skapade jag innan vi bestämde det, så de heter något annat.

## Mina grenar och PR:ar

Läget 2026-12-10. 🗑️ betyder att grenen är borttagen (se nedan).

| Gren | PR | Status | Vad |
| --- | --- | --- | --- |
| `av-01-felhantering` | #1 | ✅ Ihopslagen | AV-01: trasig JSON ger 400 i stället för 500. Testprojekt och BUGS.md. |
| `av-02-budgranser` | #2 | ✅ Ihopslagen | AV-02: övre gräns för bud, med enhetstester. |
| `veronica-features` | #3 | ✅ Ihopslagen | Första CI-pipelinen: bygge och tester. |
| `integrationstester` | #5 | ✅ Ihopslagen | Integrationstester mot riktig MySQL (Testcontainers), kravdokumentet. |
| `veronica-feature/postman` | #19 | ✅ Ihopslagen | Postman-samlingen och Newman i CI. |
| `veronica-feature/av-12-sluttid` | #20 | ❌ Stängd | AV-12 med kontroll i `BidRepository`. Vi valde Peters lösning med 409 i stället. |
| `veronica-feature/av-06-fail-fast` | #21 | ✅ Ihopslagen | AV-06: appen stoppar vid start om anslutningssträngen saknas. |
| `veronica-feature/dependency-gate` | #23 | ✅ Ihopslagen | Dependency gate: stoppar vid sårbara NuGet-paket. |
| `veronica-feature/av-07-401-fore-400` | #24 | ✅ Ihopslagen | AV-07: 401 före 400 när man inte är inloggad. |
| `veronica-feature/codeql` | #28 | ✅ Ihopslagen | Statisk kodanalys med CodeQL. |
| `veronica-feature/felandring-demo` | #29 | ❌ Stängd med flit | Avsiktlig feländring för att visa att pipelinen blir röd. Skulle aldrig slås ihop. |
| `veronica-feature/images` | #31 | ❌ Stängd | Skärmdumparna. De kom med i #32 i stället. |
| `veronica-feature/lattlasta-dokument` | #32 | ✅ Ihopslagen | Dokumentationen omskriven med enklare språk. |
| `veronica-feature/postman-utokning` | #33 | ✅ Ihopslagen 🗑️ | Postman: läsa utan inloggning och belopp som text (AV-03). 20 anrop, 30 kontroller. |
| `veronica-feature/av-14-losenordskrav` | #34 | ✅ Ihopslagen 🗑️ | AV-14: lösenordskrav och spärr, plus testerna för användarnamn och e-post. |
| `veronica-feature/sakerhetsfynd` | Ingen egen | ✅ Ingår i #34 🗑️ | Själva fyndet AV-14, med bilder. Slogs ihop med åtgärden, eftersom de hör ihop. |
| `veronica-feature/registreringstester` | Ingen egen | ✅ Ingår i #34 🗑️ | Testerna för användarnamn och e-post (R-26) och API-testet för profil utan inloggning. Bara lokal. |
| `veronica-feature/scrumbeslut` | #35 | ✅ Ihopslagen 🗑️ | Scrumbesluten från 2026-12-07 och valet av Azure. |
| `veronica-feature/grenstadning` | #37 | ✅ Ihopslagen | Min logg efter #33–#35, borttagna grenar, ny bild 03 och uppdaterade dokument. |
| `veronica-feature/tc-15-decimaler` | #40 | ✅ Ihopslagen | Enhetstest för tre decimaler (TC-15, R-02). |
| `veronica-feature/azure-deploy` | Ingen | ❌ Bara lokal | Deploy-jobb till Azure. Ersatt av Render när Azure-kontot inte gick att skapa. |
| `veronica-feature/gitleaks` | #44 | ⏳ Väntar på granskning | Lösenordsskanning med Gitleaks i hela historiken. |
| `veronica-feature/postman-minsta-hojning` | #45 | ⏳ Väntar på granskning | Postman: minsta höjning (AV-05), anrop 18 och 19. 22 anrop, 34 kontroller. |
| `veronica-feature/render-deploy` | #46 | ⏳ Väntar på granskning | Deploy-jobb till Render, `.dockerignore` och dokumentationen av driftsättningen. |

**Borttagna grenar (2026-12-08):** När #33, #34 och #35 var ihopslagna tog jag bort `postman-utokning`, `av-14-losenordskrav`, `sakerhetsfynd`, `scrumbeslut` och `registreringstester`, både på GitHub och lokalt. Innan dess kontrollerade jag att varje gren fanns helt i `main`, så inget gick förlorat. Alla commits finns kvar i historiken och syns i PR:arna. Jag tog bort dem för att listan med grenar ska visa vad som pågår just nu och inte vara full av gamla grenar. De äldre grenarna från #1–#32 ligger kvar än så länge.

## 2026-11-29: Uppstart och utforskande testning

Jag började med att få igång allt lokalt: en MySQL-databas skapad med `Database/script.sql`, ett eget databaskonto och anslutningssträngen i user-secrets.

Sedan testade jag startkoden utforskande (session 1 i [MANUAL_TESTS.md](../MANUAL_TESTS.md)). Jag skrev 19 testfall med ekvivalensklasser och gränsvärden. Jag hittade fem avvikelser, AV-01 till AV-05:

- felaktig JSON gav 500
- för stora bud gav 500
- belopp skickat som text godkändes
- säljaren kunde buda på sin egen auktion
- ett nytt bud behövde inte vara högre än det förra

## 2026-11-30: Första rättningarna, repo och CI

**AV-01, felaktig JSON gav 500.** Jag skapade API-testprojektet och skrev testet `Register_WithMalformedJson_Returns400`. Det blev rött först (`Expected: BadRequest, Actual: InternalServerError`). Efter rättningen i `Program.cs` (`StatusCodeSelector` i undantagshanteraren) blev det grönt. När jag sedan testade om manuellt (session 2) hittade jag två nya fel: AV-06 (appen startar fast anslutningssträngen saknas) och AV-07 (man får 400 i stället för 401 när man inte är inloggad).

**AV-02, för stora bud gav 500.** Här skrev jag enhetstester i `BidRulesTests` med gränsvärdena `9999999999.99`, `10000000000.00`, `0.01` och `99999999999999`. Två av fyra var röda. Efter rättningen med `BidRules.MaxAmount` var alla fyra gröna. Jag testade också om via API:et (session 3): max + 0,01 gav 400 och exakt max gav 201. Samtidigt såg jag att bud på 0 och −50 sparades, vilket blev AV-09.

**Saker som krånglade:**
- Testprojektets filer följde med när API:et byggdes (AV-08). AI:ns första förslag, `Compile Remove`, räckte inte. Det som fungerade var `DefaultItemExcludes`.
- Editorn autokompletterade `SystemColors.Globalization` i stället för `System.Globalization`. Felet låg alltså i mitt test, inte i koden.
- En gång fick jag 500 vid inloggning. Det berodde på att jag råkade starta API:et i *Production*, där user-secrets inte läses in. Det var så jag hittade AV-06.

**Repo och samarbete.** Jag skapade gruppens gemensamma repo `DragonForcev6/AuktionProjekt`, bjöd in Peter och Sandra och flyttade över historiken från lärarens repo (den finns kvar som `upstream`). Jag skyddade `main` så att alla ändringar måste gå via en pull request och godkännas av någon annan. Sedan öppnade jag PR:er för AV-01 och AV-02.

**CI.** Jag skrev `.github/workflows/ci.yml`, som bygger, kör enhetstester och API-tester och sparar testresultaten. Första körningen blev grön. Mer om pipelinen finns i [PIPELINE.md](../PIPELINE.md).

**Säkerhet.** Jag hade två lokala kopior av databasskriptet med `CREATE USER` och ett riktigt lösenord. De kom aldrig in i repot, och jag raderade dem. Lösenord ska ligga i user-secrets eller miljövariabler, aldrig i filer som committas.

## 2026-12-01: Granskning och integrationstester

- Sandras godkännande av min PR #2 försvann av sig själv ("The merge-base changed after approval"). Min gren låg efter `main` eftersom PR #1 just hade slagits ihop. När jag uppdaterade grenen mot `main` kunde hon godkänna igen. Nu uppdaterar jag grenen innan jag ber om granskning.
- Sandra hittade två fel som våra tester hade missat: AV-10 (felmeddelandet berodde på serverns språkinställning) och AV-11 (CI installerade aldrig .NET 10). Jag rättade AV-11 i PR #3 och kollade i Actions-loggen att .NET faktiskt installerades.
- Jag provade REST Client och Postman i VS Code för att skicka anrop till API:et för hand (`api.http`).
- Jag skrev kravdokumentet [REQUIREMENTS.md](../REQUIREMENTS.md) utifrån det gruppen hade bestämt. När jag jämförde kraven med koden hittade jag två fel till: AV-12 (bud tas emot efter sluttiden) och AV-13 (`ended` räknar sluttiden som avslutad).
- Jag byggde integrationstestprojektet med Testcontainers (MySQL 8.4) och skrev testet för TC-23. För att se att testet verkligen fångar något ändrade jag kolumnen till `DECIMAL(11,2)`. Då blev testet rött, och när jag ändrade tillbaka blev det grönt.
- Jag granskade Peters PR #4 (registrering med användarnamn). `INSERT` använde kolumnen `username`, som inte fanns i `script.sql`, och valideringen anropades aldrig. CI var ändå grön, eftersom inget test rörde den nya koden. Peter stängde PR:en för att göra om den.

**Fel jag gjorde i integrationstesterna, och vad som hittade dem:**

| Fel | Typ | Hittades av | Vad jag lärde mig |
| --- | --- | --- | --- |
| Bygget kunde inte skriva `SimpleAuctions.exe` ("file is locked by SimpleAuctions") | Miljö | Bygget | API:et körde fortfarande i bakgrunden. Stäng `dotnet run` med Ctrl+C innan testerna byggs. |
| Halv rad `Path.Combine(AppContext.))` i `MySqlFixture` | Test | Kompilatorn (CS1001) | Syntaxfel stoppas direkt. |
| `DisposeAsynk` i stället för `DisposeAsync` | Test | Kompilatorn | `IAsyncLifetime` kräver exakt rätt metodnamn, så stavfelet syntes. |
| `"ConnectionString:AuctionDatabase"` utan **s** | Test | Granskning innan jag körde | Kompilatorn kollar inte text inom citattecken. Testet hade kraschat först när det kördes. (Egenskapen `db.ConnectionString` heter däremot rätt utan s.) |
| `RestAsynk` i stället för `ResetAsync` | Test (läsbarhet) | Granskning | Det kompilerade, eftersom jag hade stavat fel likadant på båda ställena. Jag bytte namn med F2, som ändrar alla ställen på en gång. |
| `new MySqlBuilder()` utan image | Test | Varning (CS0618) | Gammalt sätt att skriva. Ändrat till `new MySqlBuilder("mysql:8.4")`. |
| CI-steget för integrationstesterna låg efter "Spara testresultat" | CI | Granskning av `ci.yml` | Pipelinen hade gått igenom, men resultatfilen hade inte kommit med. Ordningen på stegen spelar roll. |

Kompilatorn hittar syntaxfel och fel metodnamn. Fel i text, som konfigurationsnycklar och SQL, syns först när koden körs. Därför behövs både tester som faktiskt körs och någon som granskar.

## 2026-12-02: Granskningar, issues och Postman

**Granskning och samarbete**
- Sandra granskade min PR #5 och hittade fyra fel i dokumentationen. En mening låg under fel avvikelse, och PIPELINE.md och TODO.md sa emot PR:en. Jag rättade dem och PR:en slogs ihop.
- Jag granskade Sandras PR #7 (AV-10) och godkände den. Hon hade lagt det röda testet i en egen commit före rättningen, precis som det ska vara. Jag noterade en oanvänd `using` som kan tas bort senare.
- Jag granskade Peters PR #6 och #8 (registrering). De första versionerna saknade kolumnen `username` i `script.sql`, så registreringen gav 500 för alla utom Peter. Den sista versionen kontrollerade jag med ett tillfälligt integrationstest mot en riktig MySQL. Registreringen fungerade och dubbletter stoppades av `UNIQUE`. Kvar är att `GET /api/users/{id}` visar `username: null`.
- Gruppen ville att granskningskommentarerna skrivs med egna ord. Jag använder AI för att hitta fynden, men skriver kommentaren själv.
- Jag lade upp de åtta öppna avvikelserna som issues på GitHub (#10–#17) med etiketterna `bug` och `beslut behövs`.

**Postman och CI**
- Jag byggde en Postman-samling med 16 anrop. Den testar registrering (201, 409, 400), inloggning (401, 200), att skapa auktion (201, och 400 om sluttiden redan har passerat), utloggning (204, och sedan 401 för att visa att sessionen är borta), bud (401 utan inloggning, 201, 400 över maxbeloppet, 400 med tre decimaler) och att auktionens pris och status stämmer.
- Jag använder två konton, en säljare och en köpare, så att samlingen fortsätter fungera när AV-04 rättas. E-post och användarnamn görs unika med `Date.now()`, så att samlingen kan köras flera gånger.
- AV-04 syntes direkt: säljaren fick lägga bud på sin egen auktion (201).
- Jag lade in samlingen i CI som ett eget jobb, `api-postman`. Det startar en MySQL-databas och API:et och kör sedan samlingen med Newman.

**Det här gick fel med Postman**

| Fel | Vad som hände | Vad jag lärde mig |
| --- | --- | --- |
| Fel environment valt, så `{{baseUrl}}` hittades inte | "getaddrinfo ENOTFOUND" | Kolla att rätt environment är valt |
| `/bids` saknades i adressen | 405 Method Not Allowed | 405 betyder att adressen finns, men inte för den metoden |
| Ett kommatecken saknades i bodyn (anrop 04) | 400, men för att JSON var trasig, inte för att e-posten var fel. Testet var grönt av fel anledning | Ett grönt test säger inget om det kan bli grönt av fel orsak. Kolla även felmeddelandet |
| Testerna låg under *Pre-request* i stället för *Post-response* (02, 06, 11) | Testerna kördes aldrig mot svaret | Kolla att varje test faktiskt syns under Test Results |
| Ett skrivfel i skriptet (anrop 12) | Hela skriptet stoppades, även statustestet | Ett enda skrivfel kan tysta flera tester |

När allt var rättat gick alla 16 anrop och 24 kontroller igenom med Newman. Innan rättningen kördes bara 18 av kontrollerna.

**Miljö.** Min dator kraschade, och Docker Desktop startade inte av sig själv, så MySQL-containern var nere. Efter Peters ändring fick jag också köra `ALTER TABLE users ADD COLUMN username ...` i min lokala databas, eftersom `CREATE TABLE IF NOT EXISTS` inte ändrar en tabell som redan finns.

## 2026-12-03: AV-06, appen ska inte starta utan databas

AV-06 (issue #13) hittade jag av en slump när jag startade API:et i fel miljö. Appen startade utan anslutningssträng och såg frisk ut, men gav 500 först när någon anropade databasen.

- Jag skrev API-testet `App_WithoutConnectionString_FailsAtStartup`, som startar appen med tom anslutningssträng och förväntar sig att starten misslyckas. Det blev rött ("No exception was thrown"), och jag committade det för sig.
- Sedan lade jag till en kontroll i `Program.cs` som stoppar appen direkt om `ConnectionStrings:AuctionDatabase` saknas. Då blev testet grönt.
- Jag ändrade felmeddelandet tillfälligt och testet blev rött, så det kontrollerar även *varför* starten misslyckas. Jag testade också TC-21 igen i *Production*: nu stoppar appen direkt.
- På vägen hittade jag ett dolt fel i mitt eget AV-01-test: nyckeln var felstavad med ett mellanslag. Det märktes inte lokalt, eftersom user-secrets fyllde i den riktiga nyckeln, men efter rättningen hade testet blivit rött i CI. Nu körs testklassen i miljön `Testing`, precis som i CI.

**Lärdom:** ett test som är grönt hos mig kan bero på min lokala konfiguration. Testerna bör köras i samma miljö som i CI.

## 2026-12-03: AV-07, 401 före 400

Om man inte var inloggad och skickade en trasig body fick man 400 i stället för 401. Det beror på att .NET läser bodyn innan koden i endpointen körs, så inloggningskollen hanns aldrig med.

Jag skrev testet `LoginOrderTests` med tre fall: ett datum som "imorgon", trasig JSON och ett bud som inte är ett tal. Alla tre blev röda (`Expected: Unauthorized, Actual: BadRequest`), och jag committade testet för sig.

Rättningen blev ett middleware i `Program.cs` som kollar inloggningen innan bodyn läses, plus en markering (`RequiresLogin`) på de två POST-endpoints som kräver inloggning. Efter det var alla fyra API-tester gröna. När markeringen togs bort från bud-endpointen blev budfallet rött igen, så testet fångar det.

Två saker jag lärde mig:
- VS Code gjorde om `Encoding.UTF8` till `Encoding, Utf8` och lade till en `using` jag inte hade skrivit. Felet låg i mitt test, inte i koden. Nu kollar jag förslagslistan och raderna överst i filen.
- När feländringen skulle återställas hamnade markeringen av misstag även på GET-endpointen för bud. Inget test märkte det; det syntes bara i diffen. Det saknas alltså ett test som visar att man *kan* läsa utan att vara inloggad. Det står nu i TODO.

## 2026-12-03: Grön pipeline krävs och dependency gate

- Jag ändrade reglerna för `main` så att båda CI-jobben måste vara gröna innan en PR kan slås ihop (*Require status checks to pass*). Nu räcker det inte med ett godkännande om testerna är röda.
- På grenen `veronica-feature/dependency-gate` lade jag till ett steg i pipelinen som kollar om något NuGet-paket har en känd säkerhetsbrist. Brister med allvarlighet High eller Critical stoppar pipelinen. Moderate och Low syns i loggen men stoppar inte. Varför jag drog gränsen där står i [PIPELINE.md](../PIPELINE.md).
- Jag provade steget åt båda hållen. Utan ändringar gick det igenom. När jag tillfälligt lade till ett gammalt paket med en känd brist (`System.Text.Json 8.0.4`) stoppade det. En kontroll som jag aldrig har sett bli röd vet jag inte om den fungerar.

## 2026-12-04: Statisk kodanalys med CodeQL

Statisk kodanalys är ett krav i uppgiften och saknades fortfarande, så jag tog den. Jag lade CodeQL i en egen workflow-fil (`codeql.yml`) i stället för i `ci.yml`, eftersom min PR med dependency gaten redan ändrar `ci.yml` och jag ville slippa en konflikt till.

CodeQL körs vid varje PR och push till `main`, och dessutom varje måndag. Den veckovisa körningen finns för att CodeQL får nya regler, och då kan fel hittas i kod som ingen har rört. Jag gav bara det här jobbet rätt att spara fynd; resten av pipelinen kan fortfarande bara läsa.

Första körningen (PR #28) gav 0 fynd. Innan jag litade på det kontrollerade jag i loggen att bygget faktiskt kördes inne i analysen, för ett grönt resultat kan också betyda att verktyget aldrig läste någon kod. Jag tror att nollan beror på att alla SQL-frågor använder parametrar. Men jag noterade också vad CodeQL *inte* ser: lösenordet i de lokala skriptkopiorna, AV-06 och sessionskakan utan HTTPS i Development hade den inte hittat. Verktyget ersätter alltså inte granskning.

Jobbet blir grönt även när CodeQL hittar något, så det stoppar ingenting av sig självt. Därför lade jag till regeln *Require code scanning results* i rulesetet för `main`: säkerhetsfynd av nivå High eller Critical stoppar merge. Det blir vår uttalade regel, på samma sätt som för dependency gaten.

**Strul på vägen:** När jag skulle lägga till regeln fick jag meddelandet "This ruleset does not target any resources". Jag hade råkat börja skapa ett nytt, tomt ruleset i stället för att ändra det befintliga "Skydda main". En commit hängde sig också: VS Code väntade på ett meddelande i fliken `COMMIT_EDITMSG`, och den committen hade fått med filer som inte skulle med (`api.http`). Jag avbröt den genom att stänga fliken utan meddelande. Lärdom: välj filerna och skriv meddelandet innan jag klickar *Commit*.

**Regeln kom för tidigt.** Sandra godkände min PR #21 och alla kontroller var gröna, men den gick ändå inte att slå ihop. CodeQL-regeln väntade på ett resultat som aldrig kom, eftersom `codeql.yml` bara fanns i min CodeQL-gren och inte i `main`. Jag stängde av regeln tillfälligt, slog ihop #21 och slog på regeln igen direkt när #28 var ihopslagen. Lärdom: en regel som kräver ett verktyg ska införas *efter* att verktyget finns i `main`.

**Avsiktlig feländring.** För att visa att pipelinen faktiskt stoppar fel ändrade jag `BidRules.MinAmount` från 0,50 till 0,40 i en demo-PR (#29). `build-and-test` blev röd: testet för `0.49` fångade felet, och Postman-jobbet hoppades över eftersom det bara körs när bygget är grönt. Jag tog skärmdumpar och stängde PR:en utan merge.

![Den röda pipelinen i demo-PR #29](Images/veronica/12-rod-pipeline-pr29.png)

![Enhetstesterna i CI: 1 av 8 misslyckades](Images/veronica/13-rott-test-i-ci.png)

Testet som föll är `Validate_AmountBelowMinimum_ReturnsError` med `0.49`. Det syns både i bilden ovan och i [bilden från min lokala körning](Images/veronica/11-felandring-lokalt-rott.png), där jag såg det först.

**Nästa idé:** Gitleaks i CI. GitHubs egen secret scanning är påslagen, men den letar främst efter nycklar från kända tjänster och inte efter vanliga lösenord i anslutningssträngar, alltså precis den sortens misstag vi nästan gjorde i början.

## 2026-12-07: Säkerhetsfyndet AV-14, lösenordskrav och spärr

Vi skulle hitta en säkerhetsrisk och visa den med ett test. Jag tittade i koden för inloggningen och såg att misslyckade försök inte räknas någonstans. I Postman körde jag sedan anrop 05 (fel lösenord) 30 gånger i Runner. Alla 30 gav 401 på under fyra sekunder, och inget stoppade dem (TC-26, [bild 14](Images/veronica/14-30-felaktiga-inloggningar.png) och [14b](Images/veronica/14b-30-felaktiga-inloggningar-summering.png)). Samtidigt såg jag att lösenordet `a` godkändes vid registrering.

Jag räknade på hur lång tid det tar att gissa sig fram. Utan spärr hinner man ungefär 450 försök i minuten, så de 10 000 vanligaste lösenorden tar 22 minuter. Vi bestämde att bygga en åtgärd före inlämningen, i två delar:

1. **Lösenordskrav (R-24):** minst 12 tecken, med stor bokstav, liten bokstav och siffra. Specialtecken är tillåtna men inget krav, eftersom vårt eget testlösenord i Postman har ett.
2. **Spärr (R-25):** efter 5 misslyckade inloggningar mot samma konto svarar API:et 429 i 5 minuter. Då tar 10 000 lösenord ungefär 7 dygn i stället för 22 minuter.

Båda delarna gjordes med TDD: testerna var röda först och ligger i egna commits. Lösenordstesterna skrev jag själv. För spärren använde jag en fejkad klocka, så att testerna kan kontrollera 4:59 och 5:00 minuter utan att vänta. API-testet var först rött av fel anledning, eftersom tjänsten inte var registrerad. Det blev rött på rätt sätt ("väntat 429, fick 500") först när den var det. Feländringarna fångades: `>=` ändrat till `>` gav två röda tester, och `< 11` gav ett.

Efter rättningen körde jag samma Runner-test igen. Försök 1–5 gav 401 och försök 6–30 gav 429 ([bild 14c](Images/veronica/14c-efter-sparr-429.png)).

**Något jag valde bort:** spärr per IP-adress. På Azure och i skolnätverket delar många samma adress, så en enda person skulle kunna låsa ute alla. Peter frågade om spärren skulle gälla per konto, och vi kom fram till att det är det naturliga. Det står nu i R-25. När inloggning med användarnamn kommer (R-23) måste spärren gälla kontot, inte bara e-postadressen.

## 2026-12-08: Tester för användarnamn och e-post vid registrering

Registreringsreglerna i `UserRegistrationRules` hade bara tester för lösenordet. Användarnamn och e-post var inte testade alls.

Jag testade gränsvärdena, alltså precis vid gränsen och ett steg över:

| Fall | Värde | Förväntat |
| --- | --- | --- |
| Användarnamn, längsta tillåtna | 50 tecken | Godkänns |
| Användarnamn, för långt | 51 tecken | Nekas |
| Användarnamn tomt eller med mellanslag | `""`, `"Test are"` | Nekas |
| E-post, längsta tillåtna | 254 tecken | Godkänns |
| E-post, för lång | 255 tecken | Nekas |
| E-post i fel format | `"inte-en-epost"` | Nekas |

Långa strängar går inte att skriva direkt i `[InlineData]`, så jag skickar in längden som ett tal och bygger strängen i testet med `new string('a', length)`.

**Det jag lärde mig:**
- Utan `[Theory]` körs testet inte alls. Det blir varken rött eller grönt.
- Ordningen på parametrarna spelar roll. Först skickade jag in e-posten på användarnamnets plats, och då testade jag fel sak.
- Min första version av testet med 255 tecken byggde e-posten utan `@`. Testet var grönt, men det var för att formatet var fel, inte längden. En feländring visade det: när jag gjorde längdregeln trasig förblev testet grönt. Efter att jag lade till `@example.test` blev det rött som det skulle.

**Feländringar** (en i taget, tillbaka efter varje):

| Ändring i regeln | Test som blev rött |
| --- | --- |
| E-post `> 254` till `> 255` | `Validate_TooLongEmail_ReturnsNotNull` (255) |
| Användarnamn `> 50` till `> 51` | `Validate_TooLongUsername_ReturnsNotNull` (51) |
| Kontrollen av mellanslag borttagen | `Validate_InvalidUsername_ReturnsNotNull` ("Test are") |

Varje feländring gav exakt ett rött test, och det var rätt test. Med regeln tillbaka var alla 13 tester gröna.

Den första feländringen syns i [bild 14d](Images/veronica/14d-felandring-epost-rott.png): regeln är ändrad till `> 255` högst upp, och testet för 255 tecken är rött (1 av 13).

### API-test: profil utan inloggning

`GET /api/users/{id}` ska bara visa din egen profil. Det fanns inget test för vad som händer när man inte är inloggad, så jag skrev `UserProfileTests.GetUser_NotLoggedIn_Returns401`. Det är ett API-test som körs utan databas, eftersom endpointen kontrollerar sessionen innan den frågar databasen. Jag använde `LoginBlockTests` som mall.

Testet var grönt direkt, eftersom koden redan fanns. Därför gjorde jag en feländring: jag kommenterade bort raden `if (userId is null) return Results.Unauthorized();`. Då blev svaret **403 Forbidden** i stället för 401, eftersom nästa rad jämför `1 != null`, och testet blev rött. Utan kontrollen säger API:et alltså "du får inte se den här profilen" i stället för "du är inte inloggad". Efter `git restore` var alla 7 API-tester gröna igen.

## 2026-12-09: Granskningar och test för tre decimaler

**Granskning av Sandras #38 (AV-05).** Den var mycket bra: TDD i två varv (regeln och databasen), en feländring, och risken med samtidiga bud dokumenterad. Jag hittade några stavfel och att datumet för beslutet om 400 skilde sig mellan BUGS.md (2026-12-07) och hennes logg (2026-12-04). Jag frågade Sandra om det var okej att vi rättade det i hennes gren, och hon sa ja. Jag letade i min egen logg: beslutet om minst 0,50 kr togs 2026-12-03, men statuskoden 400 bestämdes 2026-12-07.

**Granskning av Peters #39 (databasskriptet).** Alla API-tester var röda. Orsaken var raden `public partial class Program { }` i en testfil. Eftersom den låg i testprojektets namespace skapade den en ny, tom `Program`, och då hittade testerna inte API:et. Jag förklarade det för Peter och påpekade att `script.sql` togs bort utan att CI och integrationstesterna ändrades.

**TC-15, tre decimaler.** Det fanns inget enhetstest för att tre decimaler nekas, bara Postman. Jag skrev `Validate_AmountWithThreeDecimals_ReturnsError` med `10.555` och `100.505`. Jag valde belopp som är över 0,50 och under maxbeloppet, så att de bara kan nekas för decimalernas skull. Det var samma fälla som med e-posttestet. Testet kontrollerar dessutom själva felmeddelandet. Feländringen `decimal.Round(amount, 3)` gjorde båda fallen röda.

## 2026-12-10: Postman för minsta höjning, Gitleaks och driftsättning på Render

**Granskningar.** Peters #39 kom tillbaka som #41. Där hittade jag tre fel i README som hade gjort att en ny utvecklare inte kom igång: `ON auktioner*` utan punkt, fel nyckel (`AuktionDatabase`) och ett felstavat databasnamn. Peter rättade dem och #41 slogs ihop. I hans gamla #36 låg admin-koden, som han sedan flyttade till #42. Jag granskade också Sandras testplan (#43) och hittade bland annat att integrationstesterna bara har en auktion, inte två som det stod.

**Ny lokal databas.** Efter #41 heter databasen `auktioner`, så jag körde `Database.sql`, `GRANT` och nya user-secrets. Registreringen gav sedan 500. Felet var mitt eget: jag hade klistrat in kommandot med platshållaren `DITT-LÖSENORD` kvar. Loggen visade `Access denied for user 'auctionuser'`. **Lärdom:** ett API som redan kör läser inte om user-secrets, och ett 500 kan bero på miljön och inte på koden.

**Postman för minsta höjning (AV-05), PR #45.** Två nya anrop: 150,49 → 400 och 150,50 → 201. TODO sa 100,49 och 100,50, men anrop 16 lägger budet 150, så gränsen låg där. Tre saker gick fel på vägen:
- Jag körde anrop 18 ensamt och fick 401. Anropen hänger ihop: inloggningen och auktionen skapas i tidigare anrop, så samlingen måste köras i ordning.
- Jag duplicerade anrop 17, så beloppet följde med som text (`"150.49"`). Då hade anropen testat två regler samtidigt (R-06 och R-09), och därför ändrade vi till tal.
- Jag använde först `include` för felmeddelandet. `eql` är bättre, eftersom det kräver exakt rätt meddelande, på samma sätt som `Assert.Equal`.

Feländringen: med `MinIncrement = 0.49m` blev anrop 18 rött (201 i stället för 400) och 19 rött som följd. Resten av samlingen var grön, 30 av 34 ([bild 17](Images/veronica/17-felandring-postman-rott-summering.png)). Efter `git restore` var allt grönt igen.

**Gitleaks, PR #44.** Ett nytt CI-jobb som letar efter lösenord i hela git-historiken. Innan jag lade till det sökte vi igenom historiken för hand, och alla lösenord som någon gång har commitats var påhittade exempel.

**Driftsättning.** Varken Azure for Students eller ett vanligt Azure-konto gick att skapa. Skolfältet tömdes, och kortkontrollen nekade två olika kort. Flera i klassen hade samma problem, och läraren bestämde att vi använder **Render**. Render har ingen MySQL, så databasen ligger på **Aiven**. Jag:
- skapade databasen på Aiven och anslöt med DBeaver (det krävde SSL och `allowPublicKeyRetrieval=true` i adressen)
- körde `Database.sql` och skapade ett eget konto för API:et med bara de rättigheter det behöver
- skapade webbtjänsten på Render med Docker och anslutningssträngen som miljövariabel, inte i repot
- körde Postman-samlingen mot `https://auktioner-api.onrender.com`: **34 av 34 kontroller gröna** ([bild 15](Images/veronica/15-postman-mot-render.png), [bild 16](Images/veronica/16-render-live.png))

Deploy-jobbet i CI (anropar Renders deploy hook efter merge, när alla tester är gröna) ligger i PR:en för `veronica-feature/render-deploy`.

## Skärmdumpar

Bilder jag har tagit som underlag till rapporten. Alla ligger i [Images/veronica](Images/veronica/).

| Nr | Bild | Vad den visar |
| --- | --- | --- |
| 01 | [Grön pipeline, PR #28](Images/veronica/01-ci-gron-pr28.png) | Bygge, tester, Postman och CodeQL körs vid varje PR |
| 02 | [Artefakter](Images/veronica/02-artefakter-testresultat.png) | Testresultaten sparas och kan laddas ner för granskning |
| 03 | [Newman i CI](Images/veronica/03-newman-postman-ci.png) | Postman-samlingen: 20 anrop, 30 kontroller, 0 fel (bilden tagen om efter #33, 2026-12-08) |
| 04 | [CodeQL](Images/veronica/04-codeql-inga-fynd.png) | Statisk kodanalys utan fynd |
| 05a, 05b | [Ruleset, mål](Images/veronica/05a-ruleset-mal.png) och [regler](Images/veronica/05b-ruleset-regler.png) | `main` är skyddad: PR, grön pipeline och CodeQL krävs. 05b visar inställningarna för PR: ett godkännande krävs, det försvinner vid nya commitar, och alla kommentarer måste vara lösta innan merge. |
| 06 | [Blockerad merge](Images/veronica/06-merge-blockerad.png) | Gröna tester räcker inte. PR #24 var blockerad av två skäl: ingen hade godkänt den, och den väntade på CodeQL-resultat när regeln hade kommit för tidigt. |
| 07 | [Min granskning av PR #26](Images/veronica/07-granskning-pr26.png) | Granskning hittade att GET för bud hade försvunnit, trots grön CI |
| 07b | [Sandras granskning av PR #5](Images/veronica/07b-granskning-sandra-pr5.png) | Granskningen går åt båda hållen |
| 08 | [Issues](Images/veronica/08-issues-avvikelser.png) | Avvikelserna som issues med etiketter och ansvarig |
| 09 | [TDD, AV-07](Images/veronica/09-tdd-commits-av07.png) | Min PR #24: testet committades före rättningen |
| 09b | [TDD, AV-09](Images/veronica/09b-tdd-commits-av09.png) | **Sandras** PR #27, som exempel på att hela gruppen arbetar test först. AV-09 är Sandras rättning, inte min. |
| 10 | [Godkännande avfärdat, PR #2](Images/veronica/10-godkannande-avfardat-pr2.png) | Nya ändringar kräver ny granskning |
| 11 | [Feländring lokalt](Images/veronica/11-felandring-lokalt-rott.png) | Testet blev rött hos mig först |
| 12, 13 | [Röd pipeline, PR #29](Images/veronica/12-rod-pipeline-pr29.png) och [rött test](Images/veronica/13-rott-test-i-ci.png) | Pipelinen stoppar ett avsiktligt fel. Bild 13 visar testet som föll (`Validate_AmountBelowMinimum_ReturnsError`) och sammanfattningen, 1 av 8 rött. |
| 14, 14b | [30 felaktiga inloggningar](Images/veronica/14-30-felaktiga-inloggningar.png) och [summering](Images/veronica/14b-30-felaktiga-inloggningar-summering.png) | Säkerhetsfyndet AV-14: alla 30 försök gav 401 och inget stoppade dem |
| 14c | [Efter spärren](Images/veronica/14c-efter-sparr-429.png) | Samma test efter åtgärden: de första 5 ger 401, de 25 som kommer efter stoppas med 429 |
| 14d | [Feländring, e-post](Images/veronica/14d-felandring-epost-rott.png) | Längdregeln för e-post ändrad till `> 255`, och testet för 255 tecken blev rött. Före min rättning var testet grönt även med felet. |
| 15 | [Postman mot Render](Images/veronica/15-postman-mot-render.png) | Samlingen körd mot `https://auktioner-api.onrender.com`: 34 av 34 kontroller gröna, med anrop 18 och 19 för minsta höjning |
| 16 | [Render live](Images/veronica/16-render-live.png) | Första driftsättningen: Deploy succeeded, Live, och loggen visar `Hosting environment: Production` på port 8080 |
| 17 | [Feländring, Postman](Images/veronica/17-felandring-postman-rott-summering.png) | `MinIncrement` tillfälligt 0,49: anrop 18 och 19 blev röda, 30 av 34 gröna. Visar att de nya anropen fångar felet. Bilden ligger i PR #45 |

## Hur jag har använt AI

- Jag har använt AI (Claude Code) för förslag på hur testerna kan läggas upp, för felsökning och för dokumentationen. Testerna har jag skrivit själv.
- Jag har kört och kontrollerat varje förslag innan jag använt det. AV-08 är ett exempel på ett AI-förslag som inte räckte, och det märktes först när jag byggde.
- Jag har försökt hålla dokumenten samstämmiga. Varje avvikelse har samma ID (`AV-xx`) i [BUGS.md](../BUGS.md), [MANUAL_TESTS.md](../MANUAL_TESTS.md), testnamnen och commit-meddelandena. När jag rättade AV-02 uppdaterade jag till exempel kod, tester, BUGS.md, MANUAL_TESTS.md och TODO.md i samma commit.
