# Manuella och utforskande tester

Här står de tester vi har gjort för hand mot API:et, och vad vi såg. Varje testfall har en förutsättning, vad vi skickade, vad vi väntade oss och vad som faktiskt hände. När något inte stämde blev det en avvikelse (`AV-xx`), och den beskrivs och följs upp i [BUGS.md](BUGS.md).

**Status:** ✅ Godkänt · ❌ Fel (avvikelse) · ⚠️ Regeln var inte bestämd än · 🔁 Godkänt när vi testade igen efter rättningen

## Testmiljö

| Del | Vad vi använde |
| --- | --- |
| API | Lokalt på `http://localhost:5000` (`dotnet run`, miljön *Development*) |
| Databas | MySQL 8, databasen `auktioner`, kontot `auctionuser` |
| Verktyg | PowerShell `Invoke-WebRequest`. Postman eller en `.http`-fil fungerar likadant. |
| Version | Session 1: startkoden (commit `205b521`). Session 2: med rättningen av AV-01. |

> **Tänk på miljön:** User-secrets läses bara in i *Development*. Startar du API:et i en annan miljö måste du ge anslutningssträngen med miljövariabeln `ConnectionStrings__AuctionDatabase`. Det var så vi hittade AV-06.

## Session 1: Fungerar grunderna, och vad händer med felaktiga anrop? (2026-11-29)

**Syfte:** Se att det vanliga flödet fungerar, och undersöka hur API:et hanterar anrop som är fel.
**Hur vi tänkte:** Vi delade in indata i grupper som borde behandlas lika (giltig och ogiltig JSON, rätt och fel datumformat) och testade gränsvärden (antal decimaler, hur stora belopp som går).

| ID | Förutsättning | Vad vi skickade | Väntat | Faktiskt (session 1) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-01 | Tom databas | `POST /api/users` `{"email":"test@example.test","password":"DemoPassword123!"}` | 201, id och e-post men ingen lösenordshash | 201 | ✅ |
| TC-02 | TC-01 | `POST /api/auth/login` med samma uppgifter | 200, och en sessionskaka sätts | 200 | ✅ |
| TC-03 | Inloggad | `POST /api/auctions` `{"name":"Testauktion","endTime":"2026-12-31T12:00:00Z"}` | 201 | 201 | ✅ |
| TC-04 | TC-03 | `GET /api/auctions` | 200, och auktionen finns med | 200 | ✅ |
| TC-05 | Inloggad, en auktion finns | `POST /api/auctions/1/bids` `{"amount":100}` | 201 | 201 | ✅ |
| TC-06 | TC-05 | `GET /api/auctions/1` | 200, `currentPrice` 100, `ended` false, `winner` null | Som väntat | ✅ |
| TC-07 | Inloggad | `GET /api/users/1` (sitt eget id) | 200 | 200 | ✅ |
| TC-08 | Inloggad | `GET /api/auth/login` | 200, `authenticated: true` | 200 | ✅ |
| TC-09 | Inloggad | `DELETE /api/auth/login` | 204 | 204 | ✅ |
| TC-10 | – | `POST /api/users` med ett JSON-fel `{"email":"x@example.test",}` | 400 | 500 | 🔁 AV-01 |
| TC-11 | – | `POST /api/users` utan någon body | 400 | 500 | 🔁 AV-01 |
| TC-12 | – | `POST /api/users` med `Content-Type: text/plain` | 415 | 415 | ✅ |
| TC-13 | Inloggad | `POST /api/auctions` med `endTime: "2026-12-31 12:00"` | 400 | 500 | 🔁 AV-01 |
| TC-14 | Inloggad | `POST /api/auctions` med `endTime: "imorgon"` | 400 | 500 | 🔁 AV-01 |
| TC-15 | Inloggad, en auktion finns | Bud `{"amount":100.555}` (tre decimaler) | 400 | 400 | ✅ |
| TC-16 | Inloggad, en auktion finns | Bud `{"amount":99999999999999}` (för stort för databasen) | 400 | 500 | 🔁 AV-02 |
| TC-17 | Inloggad, en auktion finns | Bud `{"amount":"100"}` (som text) | 201 (R-09, beslut 2026-12-02) | 201 | ✅ AV-03 accepterad |
| TC-18 | Inloggad som säljaren | Bud på sin egen auktion | Regeln var inte bestämd | 201 (ursprungligt test) | 🔁 AV-04; omtest efter rättning finns i session 5 |
| TC-19 | Högsta budet är 100 | Nytt bud `{"amount":100}` | 400 (R-06: minst 100,50, beslut 2026-12-03) | 201 | 🔁 AV-05 |

## Session 2: Testade igen efter rättningen av AV-01 (2026-11-30)

**Syfte:** Kontrollera rättningen av AV-01 för hand, utöver det automatiska testet, och prova några liknande fall.
**Version:** `Program.cs` med den nya undantagshanteringen (`StatusCodeSelector`).

| ID | Förutsättning | Vad vi skickade | Väntat | Faktiskt (session 2) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-10 | – | Som i session 1 | 400 | 400 | ✅ |
| TC-11 | – | Som i session 1 | 400 | 400 | ✅ |
| TC-13 | Inte inloggad | Som i session 1 | 401 | 400 | ❌ AV-07 (400 visar att AV-01 är rättad) |
| TC-14 | Inte inloggad | Som i session 1 | 401 | 400 | ❌ AV-07 (400 visar att AV-01 är rättad) |
| TC-20 | Användaren finns inte | `POST /api/auth/login` `{"email":"finnsinte@example.test","password":"x"}` | 401 | 401 | ✅ |
| TC-21 | API:et startat utan anslutningssträng (miljön *Production*) | `POST /api/auth/login` med en giltig body | Appen ska inte starta, eller ge ett tydligt fel | 500 när vi anropade, appen startade utan varning | ❌ AV-06 |

**Vad TC-13 och TC-14 visade:** Vi råkade köra dem utan att vara inloggade. Att svaret blev 400 och inte 500 visar att AV-01 är rättad. Men det visar också att bodyn kontrolleras innan inloggningen, och det blev AV-07.

**Testat igen 2026-12-03:**
- **TC-21, efter rättningen av AV-06:** API:et startat i *Production* utan anslutningssträng stoppar direkt med `InvalidOperationException: Missing ConnectionStrings:AuctionDatabase.` ✅
- **TC-13 och TC-14, efter rättningen av AV-07:** Utan inloggning blir svaret nu 401 för båda ✅. `GET /api/auctions` och `GET /api/auctions/1/bids` ger fortfarande 200 utan inloggning ✅.

## Session 3: Gränsvärden för budbelopp, efter rättningen av AV-02 (2026-11-30)

**Syfte:** Kontrollera rättningen av AV-02 hela vägen från endpoint via `BidRules` till databasen, och prova den undre gränsen.
**Hur vi tänkte:** Gränsvärden runt det största tillåtna beloppet (9 999 999 999,99) och runt 0.
**Version:** `BidRules` med `MaxAmount`. Vi skapade en ny testanvändare och auktion för sessionen.

| ID | Förutsättning | Vad vi skickade | Väntat | Faktiskt (session 3) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-16 | Inloggad, en auktion finns | Bud `{"amount":99999999999999}` | 400 | 400 | ✅ |
| TC-22 | Inloggad, en auktion finns | Bud `{"amount":10000000000.00}` (ett öre över max) | 400 | 400 | ✅ |
| TC-23 | Inloggad, en auktion finns | Bud `{"amount":9999999999.99}` (exakt max) | 201, och budet sparas | 201 | ✅ |
| TC-24 | Inloggad, en auktion finns | Bud `{"amount":0}` | 400 (R-04, beslut 2026-12-03) | 201, budet sparades | 🔁 AV-09 |
| TC-25 | Inloggad, en auktion finns | Bud `{"amount":-50}` | 400 (R-04, beslut 2026-12-03) | 201, budet sparades | 🔁 AV-09 |

**Vad TC-23 visade:** Gränsen i `BidRules` och storleken på kolumnen i databasen (`DECIMAL(12,2)`) stämmer överens just nu. Eftersom gränsen finns på två ställen gjorde vi ett automatiskt integrationstest av det (se tabellen nedan).

**TC-24 och TC-25** gav 201 när vi testade, eftersom regeln inte fanns än. Sedan AV-09 är rättad nekas de, och det kontrolleras av enhetstester.

## Session 4: Säkerhet i inloggningen (2026-12-07)

**Syfte:** Hitta en säkerhetsrisk och visa den med ett test.
**Hur vi tänkte:** Vad händer om någon försöker gissa lösenordet många gånger i rad? Vi tittade först i koden för inloggningen och såg att försöken inte räknas. Sedan testade vi det.
**Version:** `main` efter PR #32. API:et lokalt, miljön *local* i Postman.

| ID | Förutsättning | Vad vi skickade | Väntat | Faktiskt (session 4) | Status |
| --- | --- | --- | --- | --- | --- |
| TC-26 | En registrerad användare | `POST /api/auth/login` med fel lösenord, 30 gånger i rad (Postman Runner, bara anrop 05, 30 iterationer) | Efter några försök: 429 Too Many Requests | 401 alla 30 gångerna, på under 4 sekunder | 🔁 AV-14 |

**Testat igen efter rättningen av AV-14 (2026-12-07):** Samma Runner-test gav 401 på försök 1–5 och **429** på försök 6–30 ✅.

## Session 5: Säljarspärr och adminradering (2026-12-13)

**Miljö:** Den isolerade Postman-testmiljön körde API:et på `http://localhost:5001` och MySQL på `localhost:3310`, via `compose.postman-test.yaml`. Auktion 3 (`Postman Admin Delete Test`) användes. Före raderingen fanns auktionen och dess tre bud.

| ID | Förutsättning och anrop | Förväntat | Faktiskt | Status |
| --- | --- | --- | --- | --- |
| TC-18, omtest | Inloggad som säljaren; lägg bud på den egna auktionen | 403 | 403 | ✅ AV-04 manuellt omtestad |
| TC-27 | Ingen inloggning; `DELETE /api/admin/auctions/3` | 401; auktion och bud finns kvar | 401; data finns kvar | ✅ |
| TC-28 | Inloggad som vanlig användare; `DELETE /api/admin/auctions/3` | 403; auktion och bud finns kvar | 403; data finns kvar | ✅ |
| TC-29 | Inloggad som admin; `DELETE /api/admin/auctions/3`, följt av `GET /api/auctions/3` och `GET /api/auctions/3/bids` | 204; därefter 404 för auktion och bud |  ✅ |

Resultaten ovan är manuella Postman-kontroller. De ska inte tolkas som att automatiska testkörningar har körts.

## Session 6: Startpris och beskrivning (2026-12-16)

**Miljö:** API:et lokalt på `http://localhost:5000`, MySQL 8.4 i Docker. Anropen ligger i en egen Postman-samling (`Sandra R-04 manuellt`) och körs inte i CI. En säljare och en köpare registrerades först. Auktionen i TC-30 fick id 2.

| ID | Förutsättning och anrop | Förväntat | Faktiskt | Status |
| --- | --- | --- | --- | --- |
| TC-30 | Inloggad som säljare; `POST /api/auctions` med `startPrice` 100.50 och en beskrivning | 201; svaret visar startpris och beskrivning | 201; `startPrice` 100.50 och beskrivningen sparades | ✅ R-04 |
| TC-31 | Som TC-30 men `startPrice` -1 | 400, `Start price must not be negative.` | 400 med samma meddelande | ✅ |
| TC-32 | Som TC-30 men `startPrice` 10.555 | 400, `Start price must have at most two decimal places.` | 400 med samma meddelande | ✅ |
| TC-33 | Som TC-30 men utan `startPrice` och `description` | 201; `startPrice` 0 och `description` null | 201; 0 och null | ✅ |
| TC-34 | `GET /api/auctions/2` | 200; svaret visar `startPrice` och `description` | 200; båda syns | ✅ |
| TC-35 | Inloggad som köpare; första budet på auktion 2 är 100.99 | 400, `Amount must be at least 101.00.` | 400 med samma meddelande | ✅ R-06 |
| TC-36 | Som TC-35 men 101.00 | 201 | 201 | ✅ R-06 |

Resultaten ovan är manuella Postman-kontroller.

## Vilka tester har vi gjort automatiska?

| Testfall | Testnivå | Varför den nivån | Status |
| --- | --- | --- | --- |
| TC-10 | API-test | Felet låg i hur HTTP-anropet hanteras och syns bara när hela API:et körs | ✅ `InvalidRequestTests.Register_WithMalformedJson_Returns400` |
| TC-21 | API-test | Att appen vägrar starta syns först när hela appen byggs upp | ✅ `InvalidRequestTests.App_WithoutConnectionString_FailsAtStartup` (2026-12-03) |
| TC-11, TC-13, TC-14 (inloggad) | API-test (regression för AV-01) | Samma orsak som TC-10 men andra indata, passar som `[Theory]` | Inte påbörjat |
| TC-13, TC-14 (inte inloggad) | API-test | Kontrollerar att inloggningen kollas innan bodyn (AV-07) | ✅ `LoginOrderTests.Post_NotLoggedIn_WithInvalidBody_Returns401` (tre fall, 2026-12-03) |
| TC-01 till TC-09, TC-20 | API-test i Postman | Statuskoder, session, in- och utloggning | ✅ Postman-samlingen (24 anrop, 38 kontroller), körs i CI (2026-12-02, utökad 2026-12-07, 2026-12-10 och 2026-12-16) |
| TC-15, TC-16 via API:et | API-test i Postman | Tre decimaler och för stort belopp ger 400 hela vägen | ✅ Anrop 13 och 14 i Postman-samlingen |
| TC-16, TC-22, TC-23 | Enhetstest (`BidRules`) | Ren regellogik med gränsvärden, snabbt och utan databas | ✅ `BidRulesTests` |
| TC-24, TC-25 | Enhetstest (`BidRules`) | Undre gränsen för bud (R-04) | ✅ `Validate_AmountBelowMinimum_ReturnsError` (`0.49`, `0`, `-1`) |
| TC-23 | Integrationstest | Att gränsen i koden och i databasen stämmer överens | ✅ `BidRepositoryTests` mot riktig MySQL. Med fel kolumnstorlek (`DECIMAL(11,2)`) blev testet rött (2026-12-01) |
| Bud efter sluttiden (AV-12, AV-13) | Enhetstest (`AuctionRules`) | Tiden går att styra med en fejkad klocka, så gränsfallet "exakt vid sluttiden" kan testas | ✅ `AuctionRulesTests` (före, exakt vid och efter). Att endpointen svarar 409 är testat för hand. |
| Lösenordskrav (AV-14) | Enhetstest (`UserRegistrationRules`) | Ren regellogik med gränsfall (11 och 12 tecken), snabbt och utan databas | ✅ `UserRegistrationRulesTests` (2026-12-07) |
| Användarnamn och e-post vid registrering (R-26) | Enhetstest (`UserRegistrationRules`) | Ren regellogik med gränsvärden, snabbt och utan databas | ✅ `UserRegistrationRulesTests`: 50/51 tecken för användarnamn, 254/255 för e-post, tomt, mellanslag och fel format. Tre feländringar gav vardera ett rött test (2026-12-08) |
| Profil utan inloggning (`GET /api/users/{id}`) | API-test | Att sessionen kontrolleras före allt annat syns bara när hela API:et körs. Ingen databas behövs, eftersom kontrollen sker först. | ✅ `UserProfileTests.GetUser_NotLoggedIn_Returns401`. Med kontrollen bortkommenterad blev svaret 403 i stället för 401, och testet blev rött (2026-12-08) |
| Spärr efter 5 felaktiga inloggningar (AV-14, TC-26) | Enhetstest (`LoginAttemptTracker`) och API-test | Tiden styrs med en fejkad klocka, så gränserna 4/5 försök och 4:59/5:00 minuter kan testas utan att vänta. API-testet visar att inloggningen svarar 429, utan databas. | ✅ `LoginAttemptTrackerTests` (sex fall) och `LoginBlockTests.Login_AfterFiveFailures_Returns429` (2026-12-07) |
| Inloggning med användarnamn och spärr per konto (R-23, R-25) | Integrationstest, API-test och Postman | Lösenordskontrollen och spärren per konto syns bara när hela API:et körs mot en riktig databas. Att både e-post och användarnamn ger 400 behöver ingen databas. | ✅ `UsernameTests` (tre fall), `UserRepositoryTests`, `InvalidRequestTests.Login_WithBothEmailAndUsername_Returns400` och Postman-anrop 11. Testerna skrevs först och var röda innan koden fanns (TDD, 2026-12-14–15). Testet för upptaget användarnamn blev rött med ett ledigt namn |
| TC-19 | Enhetstest (`BidRules`) och integrationstest (`BidRepository`) | Regeln går att testa utan databas, men högsta budet hämtas ur databasen, så kopplingen behöver testas mot riktig MySQL | ✅ `Validate_AmountBelowCurrentPricePlusIncrement_ReturnsError`, `Validate_AmountAtCurrentPricePlusIncrement_ReturnsNull`, `Create_BidBelowHighestBidPlusIncrement_IsRejected`, `Create_BidAtHighestBidPlusIncrement_IsSaved` (2026-12-08) |
| TC-15 | Enhetstest (`BidRules`) | Tre decimaler nekas. Regellogik, snabbt och utan databas | Enhetstest saknas. Täcks än så länge av Postman-anrop 14 och 17 |
| TC-18/AV-04 | Integrationstest av API:t mot MySQL | Kontrollera att säljaren får 403 när hen försöker buda på sin egen auktion och att inget bud sparas | ✅ `AdminAuthorizationTests.SellerBiddingOnOwnAuction_Returns403AndDoesNotSaveBid`; manuellt omtest i session 5 |
| Läsa utan att vara inloggad | API-test i Postman | Att `GET` för auktioner och bud *inte* kräver inloggning. Luckan upptäcktes vid AV-07. | ✅ Anrop 10b och 10c (2026-12-07) |
| TC-17 (belopp som text, AV-03) | API-test i Postman | Låser beslutet R-09 hela vägen genom API:et. Om någon stänger av inställningen `AllowReadingFromString` blir testet rött. | ✅ Anrop 16 (`"150"` → 201) och 17 (`"200.555"` → 400) (2026-12-07) |
| Startpris och beskrivning (R-04, R-06, TC-30–TC-36) | Enhetstest (`AuctionRules`) och integrationstest (`AuctionRepository`, `BidRepository`) | Reglerna för startpriset testas utan databas. Att startpris och beskrivning sparas, och att första budet jämförs med startpriset, kräver riktig MySQL. Endpointen kräver inloggning, och inloggning kräver databas, så den testades manuellt i Postman. | ✅ `ValidateStartPrice` (sex fall), `Create_WithStartPriceAndDescription_IsSavedAndReadBack`, `Create_WithoutStartPrice_DefaultsToZero`, `Create_FirstBidBelowStartPricePlusIncrement_IsRejected`, `Create_FirstBidAtStartPricePlusIncrement_IsSaved`. Tre TDD-varv med röda tester först (2026-12-14–15) |
| Vinnare för avslutad auktion | API-integrationstest mot MySQL | Verifierar vinnare med bud, att aktiva auktioner inte visar vinnare och att avslutade auktioner utan bud saknar vinnare. | ✅ `AuctionWinnerEndpointTests` (3/3 godkända, 2026-12-15) |
| Bud på auktion som inte finns | API-integrationstest mot MySQL | Verifierar att en inloggad användares budförsök på ett okänt auktions-id ger 404 och inte sparar något bud. | ✅ `AdminAuthorizationTests.PlaceBid_WhenAuctionDoesNotExist_Returns404` (1/1 godkänt, 2026-12-15) |
| Mina auktioner och auktioner jag har budat på (R-34) | Integrationstest (`AuctionRepository` och hela API:et) och API-test | Att rätt auktioner hämtas, och att en auktion med flera bud bara kommer med en gång, kräver riktig MySQL. Att adresserna kräver inloggning syns utan databas. | ✅ `MyAuctionsTests` (tre fall) , `MyAuctionsEndpointTests.Get_NotLoggedIn_Returns401` (två fall) och Postman-anrop 20 och 21, 2026-12-16. Med fel nyckel i sessionen (`"GetBidOnBy"` i stället för `"UserId"`) var API-testet fortfarande grönt, men integrationstestet blev rött (401). Efter Sandras granskning kontrollerar `GetBidOnBy_ReturnsEachAuctionOnce` att varje bud sparas. När samma bud på 100 av misstag lades två gånger blev testet rött ("Amount must be at least 100.50"), så kontrollen fungerar. |

## Vad gav de manuella testerna oss?

- **Fel i hur delarna samverkar, inte i reglerna:** AV-01 och AV-02 handlar om hur ramverket, valideringen och databasen fungerar tillsammans. Ett enhetstest av `BidRules` hade aldrig hittat dem.
- **Regler som saknades:** AV-03, AV-04 och AV-05 visade att vi måste bestämma regler som "minsta höjning" och "får man buda på sin egen auktion" innan de kan testas. Det blev underlag till kravdokumentet.
- **Fynd vi inte hade planerat:** AV-06 hittade vi av misstag när vi startade API:et i fel miljö, och AV-07 när vi testade igen utan att vara inloggade. Sådant är svårt att förutse i testfall som skrivs i förväg.
