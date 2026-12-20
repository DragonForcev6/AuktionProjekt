# Buggar och avvikelser

Här samlar vi alla fel och konstigheter vi hittar i projektet: hur vi hittade dem, varför de uppstod och hur vi rättade dem. **AV-xx betyder Avvikelse nummer xx.** Samma nummer används i [MANUAL_TESTS.md](MANUAL_TESTS.md), testplanen, testkoden och commit-meddelandena, så att man kan följa ett fel genom allt.

## Så använder vi loggen

1. **Hittar du något nytt?** Ta nästa lediga nummer, lägg till en rad i översikten och skriv ett eget avsnitt längre ner.
2. **Skriv var felet ligger (felanalys):** *Kod*, *Test*, *Testdata*, *Miljö/konfiguration* eller *Krav saknas* (regeln är inte bestämd än).
3. **Rätta med TDD:** Skriv först ett test som visar felet (rött), rätta sedan koden (grönt). Skriv testets namn under *Regressionstest*.
4. **Uppdatera** status och testfallen i [MANUAL_TESTS.md](MANUAL_TESTS.md).

**Status:** 🔴 Öppen · 🟡 Väntar på beslut · 🟢 Åtgärdad · ⚪ Accepterad (vi gör inget åt det)
**Allvarlighet:** Hög (fel resultat eller säkerhetsrisk) · Medel (fel svar, men inget i databasen förstörs) · Låg (kosmetiskt eller ovanligt)

## Översikt

Fel som inte är rättade finns också som [GitHub-issues](https://github.com/DragonForcev6/AuktionProjekt/issues) (#10–#17). Skriv `Fixes #nr` i PR-texten, så stängs issuen automatiskt när PR:en slås ihop.

| ID | Vad är fel? | Allvarlighet | Felanalys | Status |
| --- | --- | --- | --- | --- |
| [AV-01](#av-01) | Trasig JSON eller fel datumformat ger 500 i stället för 400 | Medel | Kod | 🟢 Åtgärdad |
| [AV-02](#av-02) | Ett för stort bud ger 500 | Medel | Kod | 🟢 Åtgärdad |
| [AV-03](#av-03) | Belopp som text (`"100"`) godkänns | Låg | Krav saknas | ⚪ Accepterad (R-09) |
| [AV-04](#av-04) | Säljaren kan buda på sin egen auktion | Hög | Säljaren kan inte buda på sin egna auktion | 🟢 Åtgärdad |
| [AV-05](#av-05) | Ett bud behöver inte vara högre än det högsta budet | Hög | Krav saknas | 🟢 Åtgärdad |
| [AV-06](#av-06) | Appen startar utan anslutningssträng och ger 500 först när någon anropar den | Låg | Kod | 🟢 Åtgärdad |
| [AV-07](#av-07) | Den som inte är inloggad får 400 i stället för 401 vid en felaktig body | Låg | Kod | 🟢 Åtgärdad |
| [AV-08](#av-08) | Testprojektets filer följde med när API:et byggdes | Medel | Miljö/konfiguration | 🟢 Åtgärdad |
| [AV-09](#av-09) | Bud på 0 kr eller minus godkänns | Hög | Krav saknas | 🟢 Åtgärdad |
| [AV-10](#av-10) | Felmeddelandet för maxbelopp beror på datorns språkinställning | Låg | Kod (utlöses av miljön) | 🟢 Åtgärdad |
| [AV-11](#av-11) | CI installerade aldrig .NET 10 men blev ändå grön | Medel | Miljö/konfiguration | 🟢 Åtgärdad |
| [AV-12](#av-12) | Bud tas emot efter att auktionen har slutat | Hög | Kod | 🟢 Åtgärdad |
| [AV-13](#av-13) | Auktionen räknas som slut redan på sluttiden, fast regeln säger efter | Låg | Kod | 🟢 Åtgärdad |
| [AV-14](#av-14) | Inloggningen har ingen spärr, så man kan gissa lösenord hur många gånger som helst | Hög | Krav saknas | 🟢 Åtgärdad |

---

## AV-01

**Trasig JSON, tom body eller fel datumformat ger 500 i stället för 400**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-11-30 |
| Hittad | 2026-11-29, utforskande testning (TC-10, TC-11, TC-13, TC-14) |
| Allvarlighet | Medel: klienten får "serverfel" fast det är klientens anrop som är fel, och riktiga serverfel försvinner bland alla klientfel |
| Felanalys | **Kod** |

**Så här ser du felet:** Skicka `POST /api/users` med `{"email":"x@example.test",}` (notera kommatecknet på slutet).
**Väntat:** 400 Bad Request. **Faktiskt:** 500 Internal Server Error.

**Varför det hände:** När JSON inte går att läsa kastar ramverket ett `BadHttpRequestException` med statuskod 400. Men `app.UseExceptionHandler()` i `Program.cs` fångade alla undantag och svarade alltid 500. I serverloggen stod: `BadHttpRequestException: Failed to read parameter "CreateUserDto data" from the request body as JSON`.

**Så rättade vi det:** Undantagshanteraren i `Program.cs` behåller nu statuskoden när det är klientens fel:

```csharp
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError
});
```

Alla undantag fångas fortfarande, och svaret innehåller ingen stacktrace. Det är bara statuskoden som har ändrats.

**Regressionstest:** `InvalidRequestTests.Register_WithMalformedJson_Returns400` (API-test).
**Så vet vi att det fungerar:** Testet var rött före rättningen (`Expected: BadRequest, Actual: InternalServerError`) och grönt efter. Vi körde också TC-10, TC-11, TC-13 och TC-14 igen för hand 2026-11-30, och alla gav 400.

**Inte undersökt än:** Ramverket kastar troligen bara undantaget i miljön *Development* (det syns `throwOnBadRequest` i stacktracen). I *Production* svarar det kanske redan 400. För att veta säkert: kör startkoden (före rättningen) med `ASPNETCORE_ENVIRONMENT=Production`.

---

## AV-02

**Ett för stort bud ger 500**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-11-30 |
| Hittad | 2026-11-29, utforskande testning (TC-16), gränsvärden |
| Allvarlighet | Medel |
| Felanalys | **Kod**: valideringen hade ingen övre gräns |

**Så här ser du felet:** Logga in och skicka `POST /api/auctions/1/bids` med `{"amount":99999999999999}`.
**Väntat:** 400. **Faktiskt:** 500.

**Varför det hände:** Kolumnen `Bud.amount` i databasen är `DECIMAL(12,2)`, så det största belopp som får plats är 9 999 999 999,99. `BidRules.Validate` kollade bara antalet decimaler, så beloppet kom ända fram till databasen, och där kastade MySQL ett undantag.

**Så rättade vi det:** I `Rules/BidRules.cs` finns nu konstanten `MaxAmount = 9_999_999_999.99m` och kontrollen `amount > MaxAmount`, som ger ett felmeddelande. Endpointen gör om det till 400. Vi löste det medvetet *inte* i undantagshanteraren, eftersom 500 är ett bra skyddsnät om valideringen någon gång missar något.

**Regressionstest:** `BidRulesTests.Validate_AmountAboveMax_ReturnsError` (`10000000000.00`, `99999999999999`) och `BidRulesTests.Validate_AmountWithinLimits_ReturnsNull` (`9999999999.99`), enhetstester.
**Så vet vi att det fungerar:** Testerna var röda före rättningen (2 av 4: `Assert.NotNull() Failure: Value is null`) och gröna efter. För hand 2026-11-30: TC-16 och TC-22 gav 400, och TC-23 (`9999999999.99`) gav 201 och sparades i databasen.

**Risk som finns kvar:** Gränsen finns på två ställen, i `BidRules.MaxAmount` och i `DECIMAL(12,2)` i `Database/Database.sql`. Ändras det ena men inte det andra kommer felet tillbaka. Därför finns integrationstestet `BidRepositoryTests`, som sparar ett bud på `MaxAmount` i en riktig databas.

**Strul på vägen:** Testet kompilerade inte först (`SystemColors.Globalization`). Editorns autokomplettering hade valt `SystemColors` i stället för `System` och lagt till `using System.Drawing;`. Felanalys: **Test**, inte kod.

---

## AV-03

**Belopp som text (`"100"`) godkänns**

| | |
| --- | --- |
| Status | 🟢 Accepterad 2026-12-02 (gruppbeslut, regel R-09). Issue #10 stängd |
| Hittad | 2026-11-29, utforskande testning (TC-17) |
| Allvarlighet | Låg |
| Felanalys | **Krav saknas** |

**Varför det händer:** ASP.NET Core läser JSON med inställningen `AllowReadingFromString`, som gör att tal skickade som text också godkänns.
**Vad vi behövde bestämma:** Skulle vi godkänna det och skriva in det i kraven, eller stänga av inställningen så att bara riktiga tal godkänns?
**Beslut (2026-12-02):** Båda formaten godkänns. Det är nu en regel (R-09 i [REQUIREMENTS.md](REQUIREMENTS.md)), inte ett fel. Ingen kod behövde ändras.
**Test som låser beslutet (2026-12-07, Veronica):** Postman-anrop 16 skickar `{"amount": "150"}` → 201 och anrop 17 skickar `{"amount": "200.555"}` → 400. Om någon stänger av inställningen blir anrop 16 rött. Vi valde 200.555 och inte 10.555, eftersom 10.555 är lägre än det högsta budet och då skulle nekas av två skäl när AV-05 är klar. Nu är det bara decimalerna som är fel.

---

## AV-04

**Säljaren kan buda på sin egen auktion**

| | |
| --- | --- |
| Status |  🟢 Åtgärdad Kodändringen och manuellt Postman-omtest (403) är gjorda. Regeln bestämd 2026-12-01: 403 Forbidden (R-05). Issue #11 |
| Hittad | 2026-11-29, utforskande testning (TC-18). Syntes igen 2026-12-02 i Postman, där säljarens bud gav 201 |
| Allvarlighet | Hög: säljaren kan driva upp priset på sin egen vara |
| Felanalys | **Krav saknas**: det fanns varken regel eller kontroll |

**Beslut:** Säljaren får inte buda på sin egen auktion, och svaret ska vara 403.
**Genomförd ändring:** `Endpoints/BidEndpoints.cs` kontrollerar auktionens `SellerId` mot den inloggade användaren och svarar 403 när säljaren försöker buda på sin egen auktion. Manuell Postman-omtestning gav 403 (TC-18, session 5 i [MANUAL_TESTS.md](MANUAL_TESTS.md)).

**Reggressiontester:**
*AdminAuthorizationTests.SellerBiddingOnOwnAuction_Returns403AndDoesNotSaveBid(integrationstest) kontrollerar att säljarens bud ger 403 och inte sparas.

---

## AV-05

**Ett bud behöver inte vara högre än det högsta budet**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-08 (R-06). Issue #12 |
| Hittad | 2026-11-29, utforskande testning (TC-19) |
| Allvarlighet | Hög: med lika höga bud är det oklart vem som vinner |
| Felanalys | **Krav saknas**: `BidRules` kollade bara decimalerna |

**Vad vi såg:** Två bud på 100 godkändes på samma auktion.
**Beslut (2026-12-03):** Startpriset är 0. Varje bud måste vara minst 0,50 kr högre än det högsta, så det första måste vara minst 0,50. Lika bud nekas med 400 (beslut 2026-12-07: ett för lågt bud är ett ogiltigt belopp, precis som gör många decimaler). 

**Rättning, i två TDD-varv:**
1. **Regeln** (`Rules/BidRules.cs`): `Validate` tar emot `currentPrice` (högsta budet, eller startpriset om det byggs) och nekar belopp under `currentPrice + MinIncrement` (0,50). Felmeddelandet säger vilket belopp som krävs, t.ex. `Amount must be at least 100.50.`
2. **Databasen** (`Repositories/BidRepository.cs`): `Create` hämtar högsta budet med `SELECT MAX(amount)` och skickar det till regeln. Inga bud ger `NULL`, och då gäller bara den undre gränsen 0,50 (AV-09).

**Regressionstester:**
- Enhetstester: `BidRulesTests.Validate_AmountBelowCurrentPricePlusIncrement_ReturnsError` (`100.00` och `100.49` med pris 100) och `Validate_AmountAtCurrentPricePlusIncrement_ReturnsNull` (`100.50`).
- Integrationstester mot MySQL: `BidRepositoryTests.Create_BidBelowHighestBidPlusIncrement_IsRejected` (bud på 100, sedan 100,49 - exakt felmeddelande och bara ett bud sparat) och `Create_BidAtHighestBidPlusIncrement_IsSaved` (100, sedan 100,50 - båda sparade).
- Postman (2026-12-10): anrop 18 (`150.49` efter budet 150 → 400 och exakt felmeddelande `Amount must be at least 150.50.`) och 19 (`150.50` → 201). Körs i CI och har körts mot Render.
- Avsiktlig feländring i Postman (2026-12-10): `MinIncrement` ändrades tillfälligt till `0.49m`. Anrop 18 blev rött (201 i stället för 400, och inget felmeddelande), och 19 blev rött som följd, eftersom 150,49 då redan var högsta bud. 30 av 34 kontroller gröna, de 4 röda bara i anrop 18 och 19 ([bild 17](bidrag/Images/veronica/17-felandring-postman-rott-summering.png)). Återställd, 34 av 34 gröna.

**Verifiering:**
- Varv 1: rött först (2 av 14 enhetstester föll: `100.00` och `100.49` godkändes), grönt efter (14 av 14).
- Varv 2: rött först (1 av 3 integrationstester föll: `Expected: "Amount must be at least 100.50."`, `Actual: null`), grönt efter (3 av 3). Enhets- och API-testerna fortfarande gröna.
- Avsiktlig feländring: `<` ändrades till `<=` i `BidRules`. `Validate_AmountAtCurrentPricePlusIncrement_ReturnsNull` blev rött, eftersom 100,50 nekades felaktigt. Återställd, 14 av 14 gröna.
- Test och rättning ligger i separata commits för båda varven.

**Kvar:** **Samtidiga bud** hanteras inte. Om två bud kommer exakt samtidigt kan båda läsa samma högsta bud innan något av dem har sparats, och då godkänns båda. En lösning är att låsa auktionen under kontrollen (en transaktion med `SELECT … FOR UPDATE`). Det är inte beslutat och står som kvarvarande risk i testplanen.

---

## AV-06

**Appen startar utan anslutningssträng och ger 500 först när någon anropar den**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-03 (issue #13) |
| Hittad | 2026-11-30, av en slump: API:et startades i *Production*, där user-secrets inte läses in |
| Allvarlighet | Låg lokalt, Medel vid driftsättning |
| Felanalys | **Kod** (felet utlöstes av **miljön**) |

**Vad vi såg:** Appen startade utan problem och `GET /` svarade, men inloggningen gav 500. I loggen: `InvalidOperationException: Missing ConnectionStrings:AuctionDatabase`.
**Varför det är farligt:** En felinställd server ser frisk ut ända tills någon anropar något som behöver databasen. En enkel kontroll mot `/` efter driftsättningen skulle inte märka något.

**Så rättade vi det:** `Program.cs` kollar anslutningssträngen direkt när appen startar, och stoppar om den saknas eller är tom (fail fast):

```csharp
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("AuctionDatabase")))
    throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");
```

**Regressionstest:** `InvalidRequestTests.App_WithoutConnectionString_FailsAtStartup` (API-test). Startar appen med en tom anslutningssträng och kontrollerar att starten misslyckas och att felet nämner `ConnectionStrings:AuctionDatabase`.

**Så vet vi att det fungerar:**
- **TDD:** Testet var rött före rättningen ("No exception was thrown") och grönt efter. Testet och rättningen ligger i olika commits.
- **Feländring:** När vi tillfälligt ändrade felmeddelandet till "Missing database." blev testet rött ("Sub-string not found"). Testet kontrollerar alltså även *varför* appen stoppar.
- **Testat igen (TC-21):** API:et startat i *Production* utan anslutningssträng stoppar direkt och lyssnar aldrig på någon port.

**Följdfel vi hittade i testerna:** AV-01-testet i samma klass hade nyckeln felstavad, med ett mellanslag (`"ConnectionStrings: AuctionDatabase"`). Det märktes inte lokalt, eftersom user-secrets fyllde i den riktiga nyckeln. I CI finns inga user-secrets, så efter rättningen hade AV-01-testet blivit rött där. Nu körs testklassen i miljön `Testing` (utan user-secrets, som i CI) och nyckeln är rättad.

**Kvar:** Kontrollen fångar bara att strängen *saknas*, inte att den är fel (fel lösenord, databasen nere). För det behövs en hälsokontroll som testar databasen efter driftsättningen, se [PIPELINE.md](PIPELINE.md).

---

## AV-07

**Den som inte är inloggad får 400 i stället för 401 vid en felaktig body**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-03 (issue #14) |
| Hittad | 2026-11-30, när vi testade TC-13 och TC-14 igen utan att vara inloggade |
| Allvarlighet | Låg |
| Felanalys | **Kod** |

**Så här ser du felet:** Utan att logga in, skicka `POST /api/auctions` med `{"name":"X","endTime":"imorgon"}`.
**Väntat:** 401, eftersom inloggningen ska kollas först. **Faktiskt:** 400.
**Varför det hände:** Ramverket läser och kontrollerar bodyn innan koden i endpointen körs, så inloggningskontrollen hann aldrig köras.
**Bedömning:** En liten informationsläcka, eftersom den som inte är inloggad kan se hur indata kontrolleras.

**Så rättade vi det:** Ett endpoint-filter räcker inte, eftersom filter körs *efter* att bodyn har lästs. Vi gjorde så här i stället:
- `Endpoints/RequiresLogin.cs` är en markering för endpoints som kräver inloggning.
- `POST /api/auctions` och `POST /api/auctions/{id}/bids` har fått markeringen med `.WithMetadata(new RequiresLogin())`.
- I `Program.cs` finns ett middleware direkt efter `UseSession()`. Det svarar 401 om endpointen är markerad och ingen är inloggad, och då läses bodyn aldrig.

De gamla kontrollerna i endpointsen (`if (... is null) return Results.Unauthorized();`) finns kvar som ett extra skydd.

**Regressionstest:** `LoginOrderTests.Post_NotLoggedIn_WithInvalidBody_Returns401` (API-test med tre fall): ett datum som "imorgon" (TC-14), trasig JSON och ett belopp som inte är ett tal.

**Så vet vi att det fungerar:**
- **TDD:** Alla tre fallen var röda före rättningen (`Expected: Unauthorized, Actual: BadRequest`) och gröna efter. Testet och rättningen ligger i olika commits.
- **Feländring:** Utan markeringen på bud-endpointen blev just budfallet rött.
- **Testat igen för hand:** TC-13 och TC-14 utan inloggning ger 401. `GET /api/auctions` och `GET /api/auctions/1/bids` ger fortfarande 200 utan inloggning.
- Anrop som inloggad (skapa auktion, lägga bud) kontrolleras av Postman-samlingen i CI.

![Commit-historiken för AV-07: testet (rött) committades före rättningen](bidrag/Images/veronica/09-tdd-commits-av07.png)

**Lucka:** När vi gjorde feländringen råkade GET-endpointen för bud också få markeringen. Inget automatiskt test märkte det, vi såg det bara i diffen. Det saknades alltså ett test som visar att man *kan* läsa utan att vara inloggad.
**Luckan stängd (2026-12-07, Veronica):** Postman-anrop 10b (`GET /api/auctions`) och 10c (`GET /api/auctions/{id}/bids`) körs efter utloggningen och kontrollerar att svaret är 200 och en lista.

---

## AV-08

**Testprojektets filer följde med när API:et byggdes**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-11-30 |
| Hittad | 2026-11-30, när testprojektet byggdes |
| Allvarlighet | Medel: bygget gick sönder |
| Felanalys | **Miljö/konfiguration**: instruktionen från AI var inte komplett |

**Vad vi såg:** `error MSB3030: Could not copy the file "...\bin\Debug\net10.0\tests\SimpleAuctions.Tests.Api\bin\Debug\net10.0\tests\..."`, alltså mappar inuti mappar som blev djupare för varje bygge.
**Varför det hände:** `SimpleAuctions.csproj` ligger i roten av repot och tar automatiskt med alla filer i alla undermappar. AI:ns förslag, `<Compile Remove="tests/**" />`, tog bara bort `.cs`-filerna. Testprojektets andra filer i `bin` och `obj` kopierades in i API:ets bygge varje gång.
**Så rättade vi det:** I `SimpleAuctions.csproj`:

```xml
<DefaultItemExcludes>$(DefaultItemExcludes);tests/**</DefaultItemExcludes>
```

De nästlade `bin`-mapparna fick tas bort för hand (sökvägarna var för långa för vanlig borttagning).
**Så vet vi att det fungerar:** `dotnet test tests/SimpleAuctions.Tests.Api` bygger och går igenom.
**Lärdom:** Förslag från AI måste provas på riktigt. Felet syntes först vid andra bygget.

---

## AV-09

**Bud på 0 kr eller minus godkänns**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-03 (R-04). Issue #15 |
| Hittad | 2026-11-30, när vi läste `BidRules` under arbetet med AV-02. Bekräftat för hand (TC-24, TC-25) |
| Allvarlighet | Hög: ett bud på minus sparas och kan påverka pris och vinnare |
| Felanalys | **Krav saknas**: det fanns ingen undre gräns i `BidRules` |

**Så här såg du felet:** Logga in och skicka `POST /api/auctions/{id}/bids` med `{"amount":0}` eller `{"amount":-50}`.
**Före rättningen:** 201, och budet sparades.
**Beslut (2026-12-03):** Startpriset är 0, och bud på 0 eller minus nekas. Det första budet måste vara minst 0,50 kr (startpriset plus minsta höjningen, se AV-05).

**Så rättade vi det:** `Rules/BidRules.cs` har fått konstanten `MinAmount = 0.50m` och kontrollen `amount < MinAmount`, som ger ett felmeddelande (400). Meddelandet formateras med `InvariantCulture`, precis som efter AV-10.
**Regressionstest:** `BidRulesTests.Validate_AmountBelowMinimum_ReturnsError` med `0.49` (precis under gränsen), `0` och `-1`. `Validate_AmountWithinLimits_ReturnsNull` testar nu `0.50` i stället för `0.01`, som inte längre är giltigt.
**Så vet vi att det fungerar:** Rött före rättningen (3 av 8: `Assert.NotNull() Failure: Value is null`), grönt efter (8 av 8). Testet och rättningen ligger i olika commits.

![Commit-historiken i Sandras PR #27: testet (rött) committades före rättningen](bidrag/Images/veronica/09b-tdd-commits-av09.png)

**Feländring (2026-12-04, Veronica):** För att visa att testet verkligen vaktar gränsen ändrades `MinAmount` med flit till 0,40 i demo-PR #29. Då godkändes plötsligt 0,49, och testet för `0.49` blev rött, först lokalt och sedan i CI. Pipelinen stoppade, och PR:en stängdes utan merge.

Lokalt syns vilket test som föll:

![Testet för 0.49 blev rött lokalt](bidrag/Images/veronica/11-felandring-lokalt-rott.png)

I CI blev 1 av 8 enhetstester rött, och pipelinen stoppade:

![Enhetstesterna i CI: 1 av 8 misslyckades](bidrag/Images/veronica/13-rott-test-i-ci.png)
**Kvar:** Regeln att varje bud måste vara minst 0,50 kr högre än det högsta (R-06) rättas i [AV-05](#av-05).

---

## AV-10

**Felmeddelandet för maxbelopp beror på datorns språkinställning**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-02 |
| Hittad | 2026-12-01, när Sandra granskade PR #2 |
| Allvarlighet | Låg: fel text, men inte fel beslut |
| Felanalys | **Kod**, utlöses av **miljön** |

**Vad vi såg:** `BidRules` skapade meddelandet med `$"Amount must not exceed {MaxAmount}."`. Då används datorns språkinställning, så en svensk dator svarade `9999999999,99` medan en server med engelsk inställning (till exempel en Linux-server i molnet) svarade `9999999999.99`. Samma anrop gav alltså olika svar beroende på var det kördes.
**Varför testerna missade det:** Testerna kollade bara att det *kom* ett fel (`Assert.NotNull`), inte vad det stod i det.

**Så rättade vi det:** `Rules/BidRules.cs` skriver nu beloppet med `MaxAmount.ToString(CultureInfo.InvariantCulture)`, som ser likadant ut överallt.
**Regressionstest:** `BidRulesTests.Validate_AmountAboveMax_MessageIsCultureInvariant` (enhetstest). Sätter språket till svenska och kontrollerar att meddelandet innehåller `9999999999.99`.
**Så vet vi att det fungerar:** Rött före rättningen (`String: "Amount must not exceed 9999999999,99."`, `Not found: "9999999999.99"`), grönt efter. Testet och rättningen ligger i olika commits.

---

## AV-11

**CI installerade aldrig .NET 10 men blev ändå grön**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-01 |
| Hittad | 2026-12-01, när Sandra granskade PR #3 |
| Allvarlighet | Medel: pipelinen kunde börja krångla, eller testa mot fel version, när GitHub uppdaterar sina servrar |
| Felanalys | **Miljö/konfiguration** |

**Vad vi såg:** I `ci.yml` låg `dotnet-version: 10.0.x` under steget `actions/checkout@v4`, i stället för under ett eget `actions/setup-dotnet@v4`-steg. Checkout bryr sig inte om inställningar den inte känner till, och gav bara varningen *"Unexpected input(s) 'dotnet-version'"*. Pipelinen använde den .NET-version som råkade finnas på GitHubs server.
**Varför det hände:** Steget `setup-dotnet` föll bort när filen skrevs, och inställningen hamnade under fel steg.
**Så rättade vi det:** Ett eget steg `- uses: actions/setup-dotnet@v4` med `dotnet-version: 10.0.x` efter checkout (commit `ecb2e01`).
**Så vet vi att det fungerar:** Körningen på `ecb2e01` blev grön, steget *Run actions/setup-dotnet@v4* syns och varningen är borta.
**Lärdom:** En grön pipeline betyder att kontrollerna gick igenom, inte att de är rätt inställda. Felet syntes bara som en varning och hittades vid granskning, inte av något test. Pipelinens inställningar behöver granskas precis som annan kod.

---

## AV-12

**Bud tas emot efter att auktionen har slutat**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-04 (issue #16) |
| Hittad | 2026-12-01, när vi läste koden under arbetet med kravdokumentet (regel R-07) |
| Allvarlighet | Hög: en avslutad auktion kunde få en ny vinnare i efterhand |
| Felanalys | **Kod**: sluttiden kontrollerades inte när ett bud lades |

**Vad vi såg:** `GET /api/auctions/{id}` kunde visa att auktionen var slut (`ended: true`), men ett nytt bud togs ändå emot och ändrade vinnaren.
**Varför det hände:** Det fanns ingen kontroll av sluttiden innan budet sparades.

**Så rättade vi det:** `BidEndpoints` hämtar auktionen och kollar med `AuctionRules.IsEnded` om den har slutat innan budet sparas. Har den slutat blir svaret **409 Conflict** med meddelandet "The auction has ended." Gruppen valde 409 och den här lösningen 2026-12-04 (se beslutsloggen i [REQUIREMENTS.md](REQUIREMENTS.md)).

**Så vet vi att det fungerar:**
- Regeln för när en auktion är slut testas med enhetstesterna i `AuctionRulesTests` (se AV-13).
- Att endpointen svarar rätt är testat för hand: ett bud på en pågående auktion (auktion 5) gav `201 Created`, och ett bud på en avslutad auktion (auktion 4) gav `409 Conflict` med "The auction has ended."

**Lucka:** Det finns inget automatiskt test av att endpointen svarar 409. Gruppen bestämde att inte ha något API-test för det, eftersom det kräver en databas med en auktion vars sluttid redan har passerat.

**Lärdom:** Regler som styr vad en användare får göra måste kontrolleras på servern, inte bara i klienten.

---

## AV-13

**Auktionen räknas som slut redan på sluttiden, fast regeln säger efter**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-04 (issue #17) |
| Hittad | 2026-12-01, när vi jämförde koden med beslutet "ett bud precis på sluttiden gäller" ([REQUIREMENTS.md](REQUIREMENTS.md)) |
| Allvarlighet | Låg: gäller bara exakt på sluttiden |
| Felanalys | **Kod** (koden skrevs innan regeln var bestämd) |

**Vad vi såg:** Koden räknade auktionen som slut när tiden var *lika med eller efter* sluttiden (`>=`). Enligt regeln ska ett bud precis på sluttiden gälla, så auktionen ska räknas som slut först när tiden har *passerat* sluttiden (`>`).

**Så rättade vi det:** Jämförelsen ändrades till `>` (PR #22, 2026-12-03). Regeln samlades sedan på ett ställe, `AuctionRules.IsEnded`, som används både för att visa om auktionen är slut och för att neka bud i AV-12 (PR #30, 2026-12-04):

```csharp
public static bool IsEnded(DateTimeOffset endTime, TimeProvider timeProvider)
{
    return timeProvider.GetUtcNow() > endTime;
}
```

**Regressionstest:** `AuctionRulesTests` (enhetstest med en fejkad klocka, så att tiden går att styra). Tre fall: 10 ticks före sluttiden (inte slut), exakt på sluttiden (inte slut) och 10 ticks efter (slut).

**Exempel på två sanningar som säger olika saker:** Beslutet i kravdokumentet och koden sa emot varandra. Det upptäcktes när kraven skrevs ner, inte av något test. När felet hittades fick vi uppdatera koden, lägga till tester och ändra flera dokument.

---

## AV-14

**Inloggningen har ingen spärr, så man kan gissa lösenord hur många gånger som helst**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-07 (spärr per konto och lösenordskrav). Se kända begränsningar nedan. |
| Hittad | 2026-12-07, när vi letade efter ett säkerhetsfynd i inloggningen (Veronica) |
| Allvarlighet | Hög: säkerhetsrisk |
| Felanalys | **Krav saknas** (ingen regel för hur många inloggningsförsök som är tillåtna) |

**Vad vi såg:** `POST /api/auth/login` svarar 401 vid fel lösenord, men räknar inte försöken. Det finns ingen gräns, ingen fördröjning och inget `429 Too Many Requests`.

**Så visade vi det (TC-26):** I Postman Runner körde vi bara anrop *05 Logga in fel lösenord*, 30 gånger i rad mot samma konto. Alla 30 gav 401, inget gav 429. De 30 försöken tog under 4 sekunder, alltså ungefär 450 försök i minuten från en enda dator.

![Postman Runner: 30 felaktiga inloggningar, alla 401, inget 429](bidrag/Images/veronica/14-30-felaktiga-inloggningar.png)

![Sammanfattning: 30 av 30 gav 401](bidrag/Images/veronica/14b-30-felaktiga-inloggningar-summering.png)

**Varför det är farligt:** En angripare kan låta ett skript prova en lista med vanliga lösenord mot en e-postadress (en *brute force-attack*). Med 450 försök i minuten tar det ungefär 20 minuter att prova 10 000 vanliga lösenord. Den som har ett svagt lösenord blir av med kontot, och angriparen kan lägga bud i deras namn.

**Ett fynd till i samma område:** Det finns inget krav på hur långt lösenordet måste vara. `UserRegistrationRules` kräver bara att det inte är tomt och högst 128 tecken, så lösenordet `a` godkänns. Det gör det ännu lättare att gissa rätt.

**Åtgärd, i två delar (beslut 2026-12-07: byggs före inlämningen):**

**1. Spärr efter 5 felaktiga försök ✅ (2026-12-07, Veronica).** Efter 5 felaktiga inloggningar mot samma konto svarar API:et **429 Too Many Requests** i **5 minuter**, även om lösenordet är rätt. En lyckad inloggning nollställer räknaren.
- **Hur:** Klassen `LoginAttemptTracker` räknar misslyckade försök i serverns minne. Sedan 2026-12-15 räknas de per konto-id, så att försök med e-post och med användarnamn räknas ihop (R-25). Inmatning som inte är ett konto räknas på texten. Den tar en `TimeProvider`, så att tiden går att styra i testerna. Inloggningen kontrollerar spärren *innan* databasen används. E-posten görs om till små bokstäver utan mellanslag först, så att `Blocked@Example.test` inte kan användas för att kringgå spärren.
- **Regressionstester:**
  - `LoginAttemptTrackerTests` (enhetstester med en fejkad klocka): 4 försök ger ingen spärr, 5 ger spärr, fortfarande spärrat efter 4 min 59 s, släppt efter 5 min, en lyckad inloggning nollställer, och andra konton påverkas inte.
  - `LoginBlockTests.Login_AfterFiveFailures_Returns429` (API-test): ett konto med 5 misslyckade försök får 429. Ingen databas behövs.
  - `UsernameTests.Login_FailuresWithEmailAndUsername_CountTogether_Returns429` (integrationstest, 2026-12-15): 3 fel med e-post och 2 med användarnamn spärrar kontot, även när sjätte försöket har rätt lösenord.
- **TDD:** Enhetstesterna var röda först (spärren slog aldrig till). API-testet var rött med "väntat 429, fick 500", eftersom inloggningen gick vidare till databasen. Tester och kod ligger i olika commits.
- **Feländring:** När gränsen ändrades från `>=` till `>`, så att spärren kom först efter 6 försök, blev 2 enhetstester röda.
- **Testat igen (TC-26):** Samma Runner-test som förut, 30 felaktiga inloggningar. Nu gav försök 1–5 401 och försök 6–30 **429**. Testet i anrop 05 väntar sig 401, så de 25 sista visas som *Failed* i Runner. Det är just det som visar att spärren fungerar.

![Efter spärren: 5 gröna (401) och 25 röda (429) av 30 försök](bidrag/Images/veronica/14c-efter-sparr-429.png)

**2. Krav på lösenordet vid registrering ✅ (2026-12-07, Veronica):** minst **12 tecken**, med minst en **stor bokstav**, en **liten bokstav** och en **siffra**. Annars 400. Specialtecken är tillåtna men inget krav, eftersom längden gör mest för säkerheten. Kontrollerna ligger i `UserRegistrationRules.Validate`.
- **Regressionstest:** `UserRegistrationRulesTests` (enhetstester).
  - `Validate_ValidPassword_ReturnsNull` godkänner `Abcdefghij12` (exakt 12 tecken) och `DemoPassword123!` (med specialtecken, samma som i Postman).
  - `Validate_WeakPassword_ReturnsNotNull` nekar `Abcdefghij1` (11 tecken), `abcdefghij12` (ingen stor bokstav), `ABCDEFGHIJ12` (ingen liten bokstav) och `Abcdefghijkl` (ingen siffra).
- **TDD:** Testerna committades först och var röda: de fyra svaga lösenorden godkändes ("Value is null"). Efter rättningen var alla enhetstester gröna.
- **Feländring:** När gränsen tillfälligt sänktes till 11 tecken (`< 11`) blev fallet `Abcdefghij1` rött.

**Hur mycket hjälper det?** Takten bestäms av vår server, inte av hur smart angriparen är. Med spärren hinner man 5 försök var 5:e minut, alltså ungefär **1 försök i minuten** per konto.

| Antal lösenord att prova | Utan spärr (~450/min) | Med spärren (~1/min) |
| --- | --- | --- |
| De 100 vanligaste | 13 sekunder | 1 timme 40 minuter |
| De 10 000 vanligaste | 22 minuter | **ungefär 7 dygn** |
| 1 miljon | 37 timmar | **ungefär 2 år** |
| Alla möjliga lösenord med 12 tecken (stora och små bokstäver och siffror, ungefär 3 × 10²¹) | Omöjligt | Omöjligt |

**Varför vi behöver båda delarna:** Spärren gör att man bara hinner prova vanliga lösenord, och kravet gör att de vanligaste korta lösenorden inte går att välja. Men människor väljer ofta förutsägbara lösenord som ändå uppfyller kraven, till exempel `Sommaren2024`. En angripare, eller en AI som vet något om användaren (namn, födelseår, husdjur), börjar med sådana gissningar. Då kan det räcka med några tiotal försök.

**Kända begränsningar:**
- **Ingen spärr per IP-adress.** Vi valde att bara spärra per konto. Spärren per konto fungerar oavsett hur många datorer angriparen har, och det var huvudpoängen. En spärr per IP med gränsen 5 vore farlig för oss: bakom molntjänstens lastbalanserare kan alla användare se ut att ha samma IP-adress, och i ett skolnätverk delar hela klassen en adress. Då skulle 5 felskrivningar från vem som helst spärra alla. En IP-spärr kräver `ForwardedHeaders` och en mycket högre gräns.
- **En angripare kan prova *ett* vanligt lösenord mot *många* konton** (password spraying). Spärren per konto stoppar inte det, men lösenordskraven gör det svårare.
- **Vem som helst kan låsa ute någon annan i 5 minuter** genom att skriva fel lösenord med flit. Därför är spärren tillfällig och låser inte kontot för gott.
- **Bara en server:** Räkningen sparas i serverns minne, precis som sessionerna. Den nollställs när appen startas om. Det räcker för oss.
- **Nästa steg:** neka lösenord som finns på listor över vanliga lösenord.


**Database correction – Foreign key constraint**

- Under utvecklingen uppstod ett problem med en foreign key-relation i databasschemat.
Vi undersökte den tidigare databasschemakonfigurationen och 
genomförde en korrigering för att säkerställa att relationerna mellan tabellerna fungerade korrekt.
För att bevara ändringshistoriken sparades:
- docker-schema-before-fk-fix.sql – tidigare schema före korrigeringen.
- docker-rollback-fk-fix.sql – SQL-script för att återställa korrigeringen.
- Dessa filer är dokumentation och felsökningsunderlag. De ska inte köras som en del av den vanliga databasinstallationen.
