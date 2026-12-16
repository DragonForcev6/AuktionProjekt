# Krav och auktionsregler

Här står reglerna för auktionstjänsten. Vi bestämmer och skriver ner en regel **innan** den byggs, och varje regel ska ha tester. Om koden och en regel säger olika saker är det en avvikelse, och den följs upp i [BUGS.md](BUGS.md) (`AV-xx`).

**Status:** ✅ Byggd och testad · 🔨 Bestämd men inte byggd än · ❓ Inte bestämd än

## Vilken sorts auktion?

**Engelsk auktion, alltså stigande bud.** Alla ser buden och höjer öppet. Den som har lagt det högsta giltiga budet när tiden går ut vinner, och slutpriset är vinnarens bud. Det finns ingen "köp nu"-knapp och ingen förlängning när någon budar i sista sekunden (anti-sniping).

Alla varor och användare i testdatan är påhittade. **Vi auktionerar ut köksredskap** (beslut 2026-12-03), till exempel "Gjutjärnsgryta 4 l", "Kockkniv 20 cm" och "Kaffekvarn manuell".

## Regler för bud

| ID | Regel | Status | Tester / avvikelse |
| --- | --- | --- | --- |
| R-01 | Bara inloggade användare får lägga bud. | ✅ | TC-05, `LoginOrderTests`; AV-07 |
| R-02 | Belopp anges i kronor med **högst två decimaler** (t.ex. 19,90). | ✅ | TC-15, `BidRulesTests` (`Validate_AmountWithThreeDecimals_ReturnsError`); Postman-anrop 14 och 17 |
| R-03 | Ett bud får vara högst **9 999 999 999,99 kr**. Det är det största belopp som får plats i databasens kolumn (`DECIMAL(12,2)`). | ✅ | `BidRulesTests`, TC-16, TC-22, TC-23; AV-02 |
| R-04 | **Säljaren väljer startpris** när auktionen skapas. Det får vara **0 kr** (det är standard om inget anges), men aldrig minus. Bud på 0 kr eller minus nekas alltid. Första budet räknas som en höjning från startpriset och måste vara minst **0,50 kr högre än startpriset**. Med startpris 0 betyder det minst 0,50 kr. (Ersätter 1 kr-regeln från 2026-12-01. Eget startpris beslutat 2026-12-07.) | ✅ | `BidRulesTests`, `AuctionRulesTests`, `AuctionRepositoryTests`, `BidRepositoryTests`; AV-09; TC-24, TC-25, TC-30–TC-36 |
| R-05 | Säljaren får **inte** buda på sin egen auktion. Svaret blir **403 Forbidden**. | ✅ Kod och manuell kontroll klara; regressionstestet verifierar 403 och att inget bud sparas. | `AdminAuthorizationTests.SellerBiddingOnOwnAuction_Returns403AndDoesNotSaveBid`; AV-04; TC-18; `MANUAL_TESTS.md`, session 5 |
| R-06 | Ett nytt bud måste vara minst **0,50 kr högre än nuvarande pris**. Nuvarande pris är det högsta budet hittills, eller startpriset om ingen har budat än. Är högsta budet 100 kr måste nästa vara minst 100,50 kr. Både 100,49 och 100 nekas med **400 Bad Request**. | ✅ | `BidRulesTests`, `BidRepositoryTests`; AV-05; TC-19; TC-35, TC-36 |
| R-07 | Bud tas emot till och med sluttiden. Bud efter sluttiden nekas med **409 Conflict** och meddelandet "The auction has ended." | ✅ | `AuctionRulesTests` (före, exakt vid och efter sluttiden); AV-12, AV-13 |
| R-08 | Det är servern som bestämmer budets tid (i UTC), inte den som budar. | ✅ | Koden i `BidRepository` |
| R-09 | Beloppet får skickas **både som tal och som text**: `100` och `"100"` fungerar båda. Samma regler (R-02 till R-06) gäller ändå, så `"10.555"` nekas precis som `10.555`. | ✅ (fungerade redan) | AV-03; TC-17; Postman-anrop 16 och 17 |

## Gränsfall

Det här är de knepiga lägena, och vad som ska hända i dem.

| Fall | Vad som gäller | Status |
| --- | --- | --- |
| **Två lika höga bud** | Det bud som lades **först** (enligt serverns klocka) gäller. Ett senare bud med samma belopp är inte högre än det högsta och nekas enligt R-06. | ✅ (nekas av R-06, `BidRulesTests` och `BidRepositoryTests` med `100.00`) |
| **Inga bud alls** | Auktionen slutar utan vinnare, och `winner` och `currentPrice` är `null`. | ✅ `AuctionWinnerEndpointTests.GetAuction_WhenEndedWithoutBids_ReturnsNoWinner` |
| **Avslutad auktion med bud** | Svaret visar högsta budgivarens id och användarnamn i objektet `winner`; `currentPrice` är det högsta budet. Före sluttiden är `winner` `null`. Det här är ett medvetet API-kontraktsbyte: det tidigare numeriska fältet `winnerId` ersätts av objektet `winner` med `id` och `username`. | ✅ `AuctionWinnerEndpointTests` (de tre vinnartesterna godkända 2026-12-15) |
| **Bara ett bud** | Det budet vinner, och slutpriset blir det beloppet. | 🔨 Vinnaren testas med flera bud; separat test med exakt ett bud saknas. |
| **Bud precis på sluttiden** | **Gäller.** Ett bud som kommer exakt på `endTime` är giltigt. Auktionen räknas som slut först när tiden har passerat `endTime`. | ✅ (`AuctionRulesTests`, AV-13) |
| **Bud efter sluttiden** | Nekas med 409 Conflict. | ✅ (AV-12, verifierat manuellt) |
| **Bud på auktion som inte finns** | En inloggad användares budförsök svarar 404 Not Found och sparar inget bud. | ✅ `AdminAuthorizationTests.PlaceBid_WhenAuctionDoesNotExist_Returns404` (2026-12-15) |
| **GET för auktion som inte finns** | `GET /api/auctions/999` ska svara 404 Not Found. | ✅ `AuctionWinnerEndpointTests.GetAuction_WhenAuctionDoesNotExist_ReturnsNotFound` (godkänt 2026-12-16) |
| **Två bud samtidigt** | Två bud som kommer nästan samtidigt får inte båda godkännas som "högst" om de inte är högre än varandra. Det kräver att kontrollen och sparandet sker i ett svep i databasen. | ❓ |

**Hur exakt är tiden?** Tider sparas i UTC med mikrosekunder (`DATETIME(6)`). Vem som var "först" avgörs av serverns klocka. Har två bud exakt samma tid vinner det med lägst id.

## Registrering och säkerhet i inloggningen

R-24 och R-25 kom från säkerhetsfyndet [AV-14](BUGS.md#av-14) och beslutades 2026-12-07. R-26 fanns redan i koden och skrevs ner 2026-12-08, när den fick tester.

| ID | Regel | Status | Tester / avvikelse |
| --- | --- | --- | --- |
| R-24 | Ett lösenord måste ha minst **12 tecken**, med minst en **stor bokstav**, en **liten bokstav** och en **siffra**. Specialtecken är tillåtna men inget krav. Annars nekas registreringen med 400. | ✅ | `UserRegistrationRulesTests`; AV-14 |
| R-25 | Efter **5 misslyckade inloggningar** mot **samma konto** är kontot spärrat i **5 minuter**. Under tiden svarar inloggningen **429 Too Many Requests**, även om lösenordet är rätt. En lyckad inloggning nollställer räknaren. Spärren gäller kontot, oavsett om man loggar in med e-post eller användarnamn. | ✅ | `LoginAttemptTrackerTests`, `LoginBlockTests`, `UsernameTests.Login_FailuresWithEmailAndUsername_CountTogether_Returns429`; AV-14; TC-26 |
| R-26 | Ett användarnamn måste ha **1–50 tecken** och får inte innehålla mellanslag. E-posten måste ha ett giltigt format och högst **254 tecken**. Annars nekas registreringen med 400. | ✅ | `UserRegistrationRulesTests` (gränsvärden 50/51 och 254/255) |

**Inte spärr per IP-adress:** I molnet och i skolnätverk kan många användare dela samma IP-adress. En spärr per IP skulle då låsa ute alla. Se kända begränsningar i AV-14.

## Användare och behörighet

| ID | Regel | Status |
| --- | --- | --- |
| R-20 | Alla registrerade användare får skapa auktioner. | ✅ |
| R-21 | En auktion måste ha ett namn (1–200 tecken) och en sluttid i framtiden. | ✅ |
| R-22 | Det finns **admin**-användare (`is_admin`). En admin kan **ta bort en auktion när som helst**, även en som pågår. Auktionens bud tas bort samtidigt. Utan giltig session svarar API:et **401 Unauthorized**; en inloggad icke-admin får **403 Forbidden**; lyckad radering svarar **204 No Content**; saknad auktion svarar **404 Not Found**. | ✅ Manuellt verifierad i Postman | `AdminAuthorizationTests`; TC-27–TC-29 i MANUAL_TESTS.md |
| R-23 | Man kan logga in med **användarnamn eller e-post**, tillsammans med lösenordet. Båda är unika. Skickar man båda, eller ingen av dem, blir svaret **400**. | ✅ `UserRepositoryTests`, `InvalidRequestTests.Login_WithBothEmailAndUsername_Returns400`, `UsernameTests` (inloggning 200, upptaget användarnamn 409); Postman-anrop 11 |

## Auktioner: starttid, kategori och listor

| ID | Regel | Status |
| --- | --- | --- |
| R-30 | Säljaren kan välja en **starttid**. Om ingen anges startar auktionen direkt. Sluttiden måste vara efter starttiden. Före starttiden går det inte att buda. | 🔨 |
| R-31 | Varje auktion har en **kategori**. Kategorierna ligger i en egen tabell i databasen. | 🔨 |
| R-32 | Som standard visar listan aktiva auktioner. Med `includeEnded=true` visas även avslutade auktioner. | ✅ |
| R-33 | Listan kan sorteras på namn, effektivt aktuellt pris, antal bud och säljarens användarnamn. Standardordningen är sluttid stigande; lika värden sorteras efter id stigande. | ✅ |
| R-34 | En inloggad användare kan se **sina egna auktioner**, även de som inte har startat än, och **auktioner man har budat på**. | ✅ `GET /api/auctions/mine` och `GET /api/auctions/bidded`, båda kräver inloggning. Egna auktioner visas även när de har slutat. `MyAuctionsTests`, `MyAuctionsEndpointTests` (Veronica, 2026-12-16). |

## Öppna frågor

- **Samtidiga bud:** Hur ser vi till att kontrollen och sparandet sker i ett svep? Troligen med en transaktion som låser raden.
- **Hur blir man admin?** Till exempel genom att sätta `is_admin` direkt i databasen. Det finns ingen endpoint för det.
- **Bud före starttiden:** Vilken statuskod ska svaret ha? 409, som vid bud efter sluttiden, vore konsekvent.
- **Kategorierna** behöver läggas in i `Database/Database.sql`, så att alla och CI har dem (de finns än så länge bara i Peters lokala databas).

## Beslutslogg

Alla beslut vi har tagit i gruppen, i den ordning de togs.

| Datum | Beslut |
| --- | --- |
| 2026-12-01 | Vi kör engelsk auktion. |
| 2026-12-01 | Minsta bud är 1,00 kr, och ören (högst två decimaler) är tillåtna. *Ersatt 2026-12-03.* |
| 2026-12-01 | Säljaren får inte buda på sin egen auktion (403). |
| 2026-12-01 | Vid lika bud gäller det som lades först. Ett ensamt bud vinner. Ett bud precis på sluttiden gäller. |
| 2026-12-02 | Belopp får skickas både som tal och som text (`100` och `"100"`), R-09. AV-03 är alltså inget fel och behöver ingen kodändring. |
| 2026-12-03 | Startpriset är 0 kr, och bud på 0 eller minus nekas. Varje bud måste vara minst 0,50 kr högre än det högsta, även det första (minst 0,50). Ersätter 1 kr-regeln (R-04, R-06). |
| 2026-12-03 | Testdatan ska vara köksredskap. |
| 2026-12-04 | Bud efter sluttiden nekas med **409 Conflict**, och kontrollen ligger i endpointen (Peters lösning). Den andra lösningen, med kontroll i `BidRepository` och 400, valdes bort (R-07, AV-12). |
| 2026-12-04 | AV-12 får inget eget API-test. Regeln testas med enhetstesterna för `AuctionRules.IsEnded`, och att endpointen svarar 409 är verifierat manuellt. |
| 2026-12-07 | Ett för lågt bud (R-06) nekas med **400 Bad Request**, eftersom det är ett ogiltigt belopp, precis som för många decimaler, för stort belopp eller under 0,50. 409 används bara när auktionens tillstånd stoppar budet, t.ex. när den har slutat. |
| 2026-12-07 | Inloggning med användarnamn **eller** e-post (R-23). |
| 2026-12-07 | Säljaren väljer startpris (0 kr eller mer). Varje bud, även det första, måste vara minst 0,50 kr högre än nuvarande pris (R-04, R-06). |
| 2026-12-07 | Auktioner har en kategori (R-31). Peter gör kategorierna. |
| 2026-12-07 | Starttid är valfri. Utan starttid startar auktionen direkt (R-30). |
| 2026-12-07 | Listan kan sorteras på namn, nuvarande bud, antal bud och säljare. Avslutade auktioner visas bara med ett filter (R-32, R-33). |
| 2026-12-07 | Admin kan ta bort en auktion när som helst (R-22). |
| 2026-12-07 | Vi driftsätter på **Azure**: App Service för API:et och Azure Database for MySQL. Skäl: stöd för .NET direkt, riktig MySQL, HTTPS ingår (behövs för sessionskakan i Production), färdiga GitHub Actions för deploy, och studentkonto utan kreditkort. |
| 2026-12-10 | Vi driftsätter på **Render** i stället för Azure, efter beslut från läraren. Varken Azure for Students eller ett vanligt Azure-konto gick att skapa. Render bygger API:et från `Dockerfile`, och MySQL-databasen ligger på Aiven (MySQL 8.4, Frankfurt) eftersom Render inte har MySQL. |
| 2026-12-10 | Produktlistan i `Insert_Data.sql` (tabellen `Köksredskap`) behålls som den är, trots riktiga produktnamn. Den används inte av API:et eller testerna. Användare, auktioner och bud i testerna är påhittade. |
| 2026-12-15 | Inloggningen tar emot **antingen** `email` **eller** `username`, aldrig båda (400). Spärren räknas per **konto-id**, så misslyckade försök med e-post och med användarnamn räknas ihop (R-23, R-25). Inmatning som inte är ett konto räknas fortfarande på texten (AV-14). |
| 2026-12-16 | Startpriset får ha högst två decimaler och högst samma maxbelopp som ett bud (9 999 999 999,99). Beskrivningen är valfri och får vara högst **2000 tecken**. En tom beskrivning sparas som `null`. Fel ger 400 (R-04). |
