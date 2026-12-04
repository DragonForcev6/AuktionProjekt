# Buggar och avvikelser

Logg över alla buggar, avvikelser och problem som upptäcks i projektet, hur de analyserats och hur de rättats. **AV-xx = Avvikelse nr xx.** ID:n är desamma som i [MANUAL_TESTS.md](MANUAL_TESTS.md), testplan, testkod och commit-meddelanden.

## Så här används loggen

1. Ny avvikelse → nästa lediga `AV-xx`, lägg till i översikten och skriv en post nedan.
2. **Felanalys:** ange var felet ligger: *Kod*, *Test*, *Testdata*, *Miljö/konfiguration* eller *Krav saknas* (regeln är inte beslutad).
3. **TDD-rättning:** skriv först ett test som visar felet (rött), rätta sedan (grönt). Ange testets namn under *Regressionstest*.
4. Uppdatera status och berörda testfall i [MANUAL_TESTS.md](MANUAL_TESTS.md).

**Status:** 🔴 Öppen · 🟡 Väntar på beslut · 🟢 Åtgärdad · ⚪ Accepterad (ingen åtgärd)
**Allvarlighet:** Hög (fel affärsresultat/säkerhet) · Medel (fel svar, men ingen dataskada) · Låg (kosmetiskt/ovanligt)

## Översikt

Avvikelser som inte är åtgärdade finns också som [GitHub-issues](https://github.com/DragonForcev6/AuktionProjekt/issues) (#10–#17, skapade 2026-12-02). Skriv `Fixes #nr` i PR-texten så stängs issuen när PR:en slås ihop.

| ID | Titel | Allvarlighet | Felanalys | Status |
| --- | --- | --- | --- | --- |
| [AV-01](#av-01) | Felaktig JSON/datum ger 500 i stället för 400 | Medel | Kod | 🟢 Åtgärdad |
| [AV-02](#av-02) | För stort budbelopp ger 500 | Medel | Kod | 🟢 Åtgärdad |
| [AV-03](#av-03) | Belopp som sträng accepteras | Låg | Krav saknas | ⚪ Accepterad (R-09) |
| [AV-04](#av-04) | Säljaren kan buda på sin egen auktion | Hög | Krav saknas | 🔴 Öppen (regel beslutad) |
| [AV-05](#av-05) | Bud behöver inte vara högre än nuvarande högsta bud | Hög | Krav saknas | 🔴 Öppen (regel beslutad) |
| [AV-06](#av-06) | Saknad anslutningssträng ger 500 vid varje anrop i stället för att appen vägrar starta | Låg | Kod | 🟢 Åtgärdad |
| [AV-07](#av-07) | Ej inloggad användare får 400 i stället för 401 vid felaktig body | Låg | Kod | 🟢 Åtgärdad |
| [AV-08](#av-08) | Testprojektets filer följde med i API-projektets bygge | Medel | Miljö/konfiguration | 🟢 Åtgärdad |
| [AV-09](#av-09) | Bud på 0 eller negativt belopp accepteras | Hög | Krav saknas | 🔴 Öppen (regel beslutad) |
| [AV-10](#av-10) | Felmeddelandet för maxbelopp beror på serverns språkinställning | Låg | Kod (utlöses av miljö) | 🟢 Åtgärdad |
| [AV-11](#av-11) | CI installerade aldrig .NET 10 men blev ändå grön | Medel | Miljö/konfiguration | 🟢 Åtgärdad |
| [AV-12](#av-12) | Bud tas emot efter att auktionen har avslutats | Hög | Kod | 🔴 Öppen |
| [AV-13](#av-13) | Auktionen räknas som avslutad redan vid sluttiden, i strid med regeln | Låg | Kod | 🔴 Öppen |

---

## AV-01

**Felaktig JSON, tom body eller ogiltigt datumformat ger 500 i stället för 400**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-11-30 |
| Hittad | 2026-11-29, utforskande testning (TC-10, TC-11, TC-13, TC-14) |
| Allvarlighet | Medel: klienten får "serverfel" fast det är klientens anrop som är fel; riktiga serverfel drunknar bland klientfel |
| Felanalys | **Kod** |

**Reproducera:** `POST /api/users` med body `{"email":"x@example.test",}` (avslutande kommatecken).
**Förväntat:** 400 Bad Request. **Faktiskt:** 500 Internal Server Error.

**Orsak:** När JSON inte kan tolkas kastar minimal API ett `BadHttpRequestException` (statuskod 400). `app.UseExceptionHandler()` i `Program.cs` fångade alla undantag och svarade alltid 500. Serverloggen visade: `BadHttpRequestException: Failed to read parameter "CreateUserDto data" from the request body as JSON`.

**Rättning:** `Program.cs`, undantagshanteraren behåller statuskoden för klientfel:

```csharp
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError
});
```

Alla undantag fångas fortfarande och svaret är ProblemDetails utan stacktrace; bara statuskoden skiljer sig.

**Regressionstest:** `InvalidRequestTests.Register_WithMalformedJson_Returns400` (API-test).
**Verifiering:** Testet var rött före rättningen (`Expected: BadRequest, Actual: InternalServerError`) och grönt efter. TC-10, TC-11, TC-13 och TC-14 kördes om manuellt 2026-11-30 och gav 400.

**Kvar att undersöka:** Ramverket kastar troligen bara undantaget i miljön *Development* (`throwOnBadRequest` syns i stacktracen). I *Production* svarar det sannolikt redan 400 utan undantag. Ej verifierat: kör startkoden (före rättningen) med `ASPNETCORE_ENVIRONMENT=Production`.

---

## AV-02

**För stort budbelopp ger 500**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-11-30 |
| Hittad | 2026-11-29, utforskande testning (TC-16), gränsvärdesanalys |
| Allvarlighet | Medel |
| Felanalys | **Kod**: valideringen saknar övre gräns |

**Reproducera:** Inloggad, `POST /api/auctions/1/bids` med `{"amount":99999999999999}`.
**Förväntat:** 400. **Faktiskt:** 500.

**Orsak:** Kolumnen `bids.amount` är `DECIMAL(12,2)` (max 9 999 999 999,99). `BidRules.Validate` kontrollerar bara antal decimaler, så beloppet når databasen och MySQL kastar `MySqlException`.

**Rättning:** `Rules/BidRules.cs`, konstanten `MaxAmount = 9_999_999_999.99m` och kontrollen `amount > MaxAmount` → felmeddelande, som endpointen gör om till 400. Löses medvetet *inte* i undantagshanteraren: 500 är rätt skyddsnät om valideringen någon gång missar.

**Regressionstest:** `BidRulesTests.Validate_AmountAboveMax_ReturnsError` (`10000000000.00`, `99999999999999`) och `BidRulesTests.Validate_AmountWithinLimits_ReturnsNull` (`9999999999.99`, `0.01`), enhetstester.
**Verifiering:** Enhetstesterna var röda före rättningen (`Assert.NotNull() Failure: Value is null`, 2 av 4) och gröna efter (4 av 4). Manuellt mot API:et 2026-11-30: TC-16 och TC-22 gav 400, TC-23 (`9999999999.99`) gav 201 och sparades i databasen.

**Kvarvarande risk:** Gränsen finns på två ställen: `BidRules.MaxAmount` och `DECIMAL(12,2)` i `Database/script.sql`. Ändras det ena men inte det andra kommer felet tillbaka. Ett automatiserat integrationstest som sparar `MaxAmount` mot riktig databas saknas än (TC-23 gjordes manuellt).

**Felsökning under rättningen:** Testet kompilerade först inte (`SystemColors.Globalization`): autokomplettering i editorn hade valt `SystemColors` i stället för `System` och lagt till `using System.Drawing;`. Felanalys: **Test**, inte kod.

---

## AV-03

**Belopp som sträng (`"100"`) accepteras**

| | |
| --- | --- |
| Status | ⚪ Accepterad 2026-12-02 (gruppbeslut, regel R-09). Issue #10 stängd |
| Hittad | 2026-11-29, utforskande testning (TC-17) |
| Allvarlighet | Låg |
| Felanalys | **Krav saknas** |

**Orsak:** ASP.NET Core använder `JsonSerializerDefaults.Web`, där `NumberHandling = AllowReadingFromString`.
**Beslut som behövs:** Acceptera och dokumentera i kraven, eller stäng av `AllowReadingFromString` (`ConfigureHttpJsonOptions`) så att endast JSON-tal godkänns.
**Beslut (2026-12-02):** Båda formaten godkänns. Beteendet är nu en regel (R-09 i [REQUIREMENTS.md](REQUIREMENTS.md)), inte ett fel. Ingen kodändring.
**Kvar:** Ett test som låser beslutet, så att ingen av misstag stänger av `AllowReadingFromString`: Postman-anrop med `{"amount": "150"}` → 201, och `{"amount": "10.555"}` → 400.

---

## AV-04

**Säljaren kan buda på sin egen auktion**

| | |
| --- | --- |
| Status | 🔴 Öppen. Regel beslutad 2026-12-01: 403 Forbidden (R-05). Issue #11 |
| Hittad | 2026-11-29, utforskande testning (TC-18). Syntes igen 2026-12-02 i Postman: säljarens bud gav 201 |
| Allvarlighet | Hög: säljaren kan driva upp priset (shill bidding) |
| Felanalys | **Krav saknas**: ingen regel och ingen kontroll |

**Beslut som behövs:** Regel i kravdokumentet. Förslag: säljaren får inte buda på egen auktion → 403 eller 400.
**Föreslagen rättning:** Kontroll i budlogiken (kräver auktionens `SellerId`). Enhetstest med mockat repository + API-test.

---

## AV-05

**Bud behöver inte vara högre än nuvarande högsta bud**

| | |
| --- | --- |
| Status | 🔴 Öppen. Regel beslutad 2026-12-03: minsta höjning 0,50 kr (R-06). Issue #12 |
| Hittad | 2026-11-29, utforskande testning (TC-19) |
| Allvarlighet | Hög: lika bud gör vinnaren oklar |
| Felanalys | **Krav saknas**: `BidRules` validerar bara decimaler |

**Observation:** Två bud på 100 accepterades på samma auktion.
**Beslut som behövs:** Giltigt första bud (≥ startpris?), minsta höjning (fast belopp eller procent?), vad som gäller vid lika bud.
**Beslut (2026-12-03):** Startpris 0. Varje bud minst 0,50 kr över nuvarande högsta bud; första budet alltså minst 0,50. Lika bud nekas. Rättas ihop med AV-09.
**Föreslagen rättning:** Regler i `BidRules`, enhetstester med gränsvärden (högsta bud, högsta bud + minsta höjning − 0,01, högsta bud + minsta höjning). Samtidiga bud kräver integrationstest mot riktig databas.

---

## AV-06

**Saknad anslutningssträng ger 500 vid varje anrop i stället för att appen vägrar starta**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-03 (issue #13) |
| Hittad | 2026-11-30, av misstag: API:et startades i *Production*, där user-secrets inte läses in |
| Allvarlighet | Låg lokalt, Medel vid driftsättning |
| Felanalys | **Kod** (felet utlöstes av **miljön**) |

**Observation:** Appen startade utan problem och `GET /` svarade, men inloggning gav 500. Loggen: `InvalidOperationException: Missing ConnectionStrings:AuctionDatabase` i `UserRepository`-konstruktorn.
**Risk:** En felkonfigurerad driftsättning ser frisk ut tills någon anropar en endpoint som använder databasen. En enkel hälsokontroll mot `/` i pipelinen skulle inte upptäcka felet.
**Föreslagen rättning:** Kontrollera anslutningssträngen i `Program.cs` vid start (fail fast), och/eller en hälsoendpoint som verifierar databasanslutningen och används vid verifiering av deployment.

**Rättning:** `Program.cs` kontrollerar anslutningssträngen direkt efter `CreateBuilder` och stoppar appen om den saknas eller är tom (fail fast):

```csharp
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("AuctionDatabase")))
    throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");
```

**Regressionstest:** `InvalidRequestTests.App_WithoutConnectionString_FailsAtStartup` (API-test). Startar appen med tom anslutningssträng och kontrollerar att starten misslyckas och att felet nämner `ConnectionStrings:AuctionDatabase`.

**Verifiering:**
- TDD: testet var rött före rättningen ("No exception was thrown") och grönt efter. Rött test och rättning ligger i separata commits.
- Feländring: med felmeddelandet ändrat till "Missing database." blev testet rött ("Sub-string not found"); återställt gav grönt. Testet kontrollerar alltså även *varför* appen stoppar.
- Omtest TC-21: API:et startat i *Production* utan anslutningssträng avbryts direkt med `InvalidOperationException: Missing ConnectionStrings:AuctionDatabase.` och lyssnar aldrig på någon port.

**Följdändring i testerna:** AV-01-testet i samma klass hade nyckeln felstavad (`"ConnectionStrings: AuctionDatabase"`, med mellanslag). Lokalt märktes det inte, eftersom user-secrets fyllde i den riktiga nyckeln. I CI finns inga user-secrets, så efter rättningen hade AV-01-testet blivit rött där. Klassen körs nu i miljön `Testing` (inga user-secrets, som i CI) och nyckeln är rättad.

**Kvar:** Fail fast fångar bara att strängen *saknas*, inte att den är fel (fel lösenord, databasen nere). Det kräver en hälsoendpoint som testar databasanslutningen vid verifiering efter driftsättning, se [PIPELINE.md](PIPELINE.md).

---

## AV-07

**Ej inloggad användare får 400 i stället för 401 vid felaktig body**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-03 (issue #14) |
| Hittad | 2026-11-30, omtest av TC-13/TC-14 utan inloggning |
| Allvarlighet | Låg |
| Felanalys | **Kod** |

**Reproducera:** Utan inloggning, `POST /api/auctions` med `{"name":"X","endTime":"imorgon"}`.
**Förväntat:** 401 (inloggning kontrolleras först). **Faktiskt:** 400.
**Orsak:** Body tolkas av ramverket innan endpointens sessionskontroll körs.
**Bedömning:** Liten informationsläcka (oinloggad får veta hur indata valideras). Rättas naturligast om inloggningskontrollen flyttas till ett endpoint-filter eller en auktoriseringspolicy som körs före modellbindning.

**Rättning:** Ett endpoint-filter räcker inte, eftersom filter körs *efter* att bodyn har lästs. I stället:
- `Endpoints/RequiresLogin.cs`: en markering (metadata) för endpoints som kräver inloggning.
- `POST /api/auctions` och `POST /api/auctions/{id}/bids` har fått `.WithMetadata(new RequiresLogin())`.
- `Program.cs`: ett middleware direkt efter `UseSession()` svarar 401 om endpointen har markeringen och ingen är inloggad. Bodyn läses aldrig.

Kontrollerna `if (... is null) return Results.Unauthorized();` i endpoints ligger kvar som extra skydd.

**Regressionstest:** `LoginOrderTests.Post_NotLoggedIn_WithInvalidBody_Returns401` (API-test, `[Theory]` med tre fall): ogiltigt datum ("imorgon", TC-14), trasig JSON och ett belopp som inte är ett tal.

**Verifiering:**
- TDD: alla tre fallen röda före rättningen (`Expected: Unauthorized, Actual: BadRequest`), gröna efter. Rött test och rättning i separata commits.
- Feländring: utan markeringen på bud-endpointen blev just budfallet rött.
- Omtest mot körande API: TC-13 och TC-14 utan inloggning ger 401. `GET /api/auctions` och `GET /api/auctions/1/bids` ger fortfarande 200 utan inloggning.
- Inloggade anrop (skapa auktion, lägga bud) kontrolleras av Postman-samlingen i CI.

**Lucka:** Under feländringen fick GET-endpointen för bud av misstag markeringen. Inget automatiskt test märkte det; det upptäcktes i diffen. Ett test som visar att läsning *inte* kräver inloggning saknas (behöver databas, passar i Postman-samlingen).

---

## AV-08

**Testprojektets filer följde med i API-projektets bygge**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-11-30 |
| Hittad | 2026-11-30, när testprojektet byggdes |
| Allvarlighet | Medel: bygget gick sönder |
| Felanalys | **Miljö/konfiguration**: instruktion från AI var ofullständig |

**Observation:** `error MSB3030: Could not copy the file "...\bin\Debug\net10.0\tests\SimpleAuctions.Tests.Api\bin\Debug\net10.0\tests\..."`, alltså allt djupare nästlade mappar.
**Orsak:** `SimpleAuctions.csproj` ligger i repots rot och inkluderar automatiskt alla filer i undermappar. AI-förslaget `<Compile Remove="tests/**" />` uteslöt bara `.cs`-filer; testprojektets `.json`-filer i `bin/obj` kopierades in i API-projektets utdata vid varje bygge.
**Rättning:** I `SimpleAuctions.csproj`:

```xml
<DefaultItemExcludes>$(DefaultItemExcludes);tests/**</DefaultItemExcludes>
```

Nästlade `bin`-mappar raderades (sökvägarna var för långa för vanlig borttagning).
**Verifiering:** `dotnet test tests/SimpleAuctions.Tests.Api` bygger och går igenom.
**Lärdom:** AI-genererade instruktioner måste verifieras genom att faktiskt köras. Felet syntes först vid andra bygget.

---

## AV-09

**Bud på 0 eller negativt belopp accepteras**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-03 (R-04). Issue #15 |
| Hittad | 2026-11-30, kodgranskning av `BidRules` under arbetet med AV-02; bekräftad manuellt (TC-24, TC-25) |
| Allvarlighet | Hög: ett negativt bud sparas och kan påverka pris och vinnare |
| Felanalys | **Krav saknas**: ingen undre gräns i `BidRules` |

**Reproducera:** Inloggad, `POST /api/auctions/{id}/bids` med `{"amount":0}` eller `{"amount":-50}`.
**Faktiskt (före rättning):** 201, budet sparas.
**Beslut (2026-12-03):** Startpris 0; bud på 0 eller negativt nekas; första budet minst 0,50 (= startpris + minsta höjning, se AV-05).

**Rättning:** `Rules/BidRules.cs`, ny konstant `MinAmount = 0.50m` och kontrollen `amount < MinAmount`- felmeddelande (400). Meddelandet formateras med `InvariantCulture`, som efter AV-10.
**Regressionstest:** `BidRulesTest.Validate_AmountBelowMinimum_ReturnsError`med `0.49` (precis under gränsen), `0`och `-1`. `Validate_AmountWithinLimits_ReturnsNull` testar nu `0.50` i stället för `0.01`, som inte längre är giltigt. 
**Verifiering:** Rött före rättning (3 av 8 misslyckades: `Assert.NotNull() Failure: Value is Null`), grönt efter (8 av 8). Testet och rättningen ligger i separata commits.
**Kvar:** Regeln att varje bud måste vara minst 0,50 kr över nuvarande högsta bud (R-06) Rättas i [AV-05](#av-05).

---

## AV-10

**Felmeddelandet för maxbelopp beror på serverns språkinställning**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-02 |
| Hittad | 2026-12-01, kodgranskning av PR #2 (Sandra) |
| Allvarlighet | Låg: fel text, inte fel beslut |
| Felanalys | **Kod**, utlöses av **miljön** |

**Observation:** `BidRules` skapade meddelandet med `$"Amount must not exceed {MaxAmount}."`. Stränginterpolering använder serverns kultur, så en svensk dator svarade `9999999999,99` medan en server med engelsk eller invariant kultur (t.ex. en Linux-container i molnet) svarade `9999999999.99`. Samma anrop gav alltså olika svar i olika miljöer.
**Varför testerna missade det:** Enhetstesterna kontrollerade bara att ett fel returneras (`Assert.NotNull`), inte felmeddelandets text.

**Rättning:** `Rules/BidRules.cs` formaterar nu beloppet med `MaxAmount.ToString(CultureInfo.InvariantCulture)`.
**Regressionstest:** `BidRulesTests.Validate_AmountAboveMax_MessageIsCultureInvariant` (enhetstest). Sätter kulturen till "sv-SE" och kontrollerar att meddelandet innehåller `9999999999.99`.
**Verifiering:** Testet var rött före rättningen (1 av 5 misslyckades: `String: "Amount must not exceed 9999999999,99."`, `Not found: "9999999999.99"`) och grönt efter (5 av 5). Testet och rättningen ligger i separata commits.

---

## AV-11

**CI installerade aldrig .NET 10 men blev ändå grön**

| | |
| --- | --- |
| Status | 🟢 Åtgärdad 2026-12-01 |
| Hittad | 2026-12-01, kodgranskning av PR #3 (Sandra) |
| Allvarlighet | Medel: pipelinen kunde börja fallera, eller testa mot fel version, när GitHub uppdaterar sina servrar |
| Felanalys | **Miljö/konfiguration** |

**Observation:** I `.github/workflows/ci.yml` låg `dotnet-version: 10.0.x` under `actions/checkout@v4` i stället för under ett eget `actions/setup-dotnet@v4`-steg. Checkout ignorerar okända inställningar och gav bara varningen *"Unexpected input(s) 'dotnet-version'"*. Pipelinen använde den .NET-version som råkade vara förinstallerad på GitHubs server.
**Orsak:** Steget `setup-dotnet` föll bort när filen skrevs; inställningen blev kvar under fel steg.
**Rättning:** Eget steg `- uses: actions/setup-dotnet@v4` med `dotnet-version: 10.0.x` efter checkout (commit `ecb2e01`).
**Verifiering:** Körningen på `ecb2e01` blev grön och innehåller steget *Run actions/setup-dotnet@v4*; varningen är borta.
**Lärdom:** En grön pipeline betyder att kontrollerna gick igenom, inte att kontrollerna är rätt konfigurerade. Felet syntes bara som en varning och hittades vid granskning, inte av något test. Pipelinens konfiguration behöver granskas som annan kod.

---

## AV-12

**Bud tas emot efter att auktionen har avslutats**

| | |
| --- | --- |
| Status | 🔴 Öppen (hittad i kod, ej verifierad mot API) |
| Hittad | 2026-12-01, kodgranskning vid arbetet med kravdokumentet (regel R-07) |
| Allvarlighet | Hög: en avslutad auktion kan få ny vinnare i efterhand |
| Felanalys | **Kod** |

**Observation:** `BidRepository.Create` kontrollerar bara att auktionen finns, aldrig `end_time`. `GET /api/auctions/{id}` kan alltså visa `ended: true` och en vinnare, men ett nytt högre bud tas ändå emot och ändrar vinnaren.
**Verifiera manuellt:** Skapa en auktion med sluttid om 1–2 minuter, vänta tills den passerats, lägg ett bud. Förväntat 400; troligt faktiskt 201.
**Föreslagen rättning (TDD):** Integrationstest som lägger bud på en auktion med `end_time` i dåtid (sätts direkt i testdatan) → ska nekas (rött). Kontroll av sluttiden i `BidRepository.Create`, med serverns tid (grönt). Tidskontrollen bör kunna testas med en fejkad klocka (`TimeProvider`) så att gränsfallet "exakt vid sluttiden" går att testa på enhetsnivå.

---

## AV-13

**Auktionen räknas som avslutad redan vid sluttiden, i strid med regeln**

| | |
| --- | --- |
| Status | 🔴 Öppen |
| Hittad | 2026-12-01, kodgranskning mot beslutet "bud exakt vid sluttiden gäller" ([REQUIREMENTS.md](REQUIREMENTS.md)) |
| Allvarlighet | Låg: gäller bara exakt sluttidpunkt |
| Felanalys | **Kod** (koden skrevs innan regeln beslutades) |

**Observation:** `AuctionEndpoints.cs` sätter `ended = DateTimeOffset.UtcNow >= auction.EndTime`. Enligt regeln är auktionen öppen *till och med* sluttiden och ska räknas som avslutad först när tiden är *efter* sluttiden (`>`).
**Föreslagen rättning:** Samla regeln "är auktionen avslutad?" på ett ställe (används både för status och vid budkontroll i AV-12), med enhetstester för `endTime − 1 µs`, `endTime` och `endTime + 1 µs` med fejkad klocka.
**Exempel på parallella källor till sanning:** Beslutet i kravdokumentet och koden säger olika saker. Upptäcktes när kraven skrevs ner, inte av något test.
