# Simple Auctions

Ett litet auktions-API som vi bygger vidare på i kursen **Test, integration, leverans**. Det är skrivet i C#/.NET 10 som ett Minimal API, med MySQL som databas och vanliga SQL-frågor via MySqlConnector. Upplägget följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursens guider om REST och sessionsinloggning.

## Driftsatt API

API:et är driftsatt på **https://auktioner-api.onrender.com** (Render, med MySQL-databasen på Aiven). Prova till exempel `GET https://auktioner-api.onrender.com/api/auctions`.

Gratisnivån somnar efter cirka 15 minuter utan anrop, så det första anropet kan ta ungefär en minut. Hur driftsättningen går till står i [PIPELINE.md](docs/PIPELINE.md).

## Kom igång

Du behöver .NET 10 SDK och MySQL 8.0.16 eller senare (till exempel MySQL 8.4).

1. Klona repot och gå till projektmappen.
2. Kör `Database/Database.sql` i din SQL-klient. Skriptet skapar databasen och tabellerna, men raderar inget som redan finns.
3. Skapa ett eget databaskonto för API:et. Kör det här som administratör och välj ett eget lösenord:

```sql
CREATE USER 'auctionuser'@'%' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON auktioner.* TO 'auctionuser'@'%';
```

Kör du MySQL i till exempel Docker kan du behöva ändra host-delen (`'%'`).

4. Spara anslutningssträngen lokalt och starta API:et:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=auktioner;User ID=auctionuser;Password=byt-till-eget-losenord;"
dotnet run
```

API:et svarar på `http://localhost:5000`. Du kan också ge anslutningssträngen med miljövariabeln `ConnectionStrings__AuctionDatabase`. **Riktiga lösenord ska aldrig checkas in i repot.** Saknas anslutningssträngen vägrar appen starta och säger vad som fattas (se AV-06 i [BUGS.md](docs/BUGS.md)).

## Så är koden uppdelad

| Del | Vad den gör |
| --- | --- |
| `Program.cs` | Inställningar, dependency injection, session, inloggningskontroll och registrering av endpoints |
| `Models/` | User, Auction och Bid som records |
| `DTOs/` | Det som skickas in till API:et, och användarsvar utan lösenordshash |
| `Endpoints/` | Tar emot HTTP-anropen, kollar sessionen och svarar |
| `Repositories/` | SQL-frågorna (med parametrar) och översättningen från databasen |
| `Rules/BidRules.cs` | Reglerna för bud, som kan testas utan databas |
| `Rules/AuctionRules.cs` | Regeln för när en auktion är avslutad |
| `Rules/UserRegistartionRules.cs` | Reglerna för registrering, t.ex. användarnamnets längd |
| `Database/Database.sql`| Databasen och de fyra tabellerna |

Ett bud går den här vägen: endpointen kollar att du är inloggad och att auktionen inte har slutat, sedan kontrollerar `BidRepository` att auktionen finns, `BidRules.Validate(amount)` kollar beloppet och budet sparas.

## Databas och regler

| Tabell | Kolumner |
| --- | --- |
| Användare | id, email, password_hash, username, is_admin |
| Auktioner | id, name, end_time, seller_id, start_price, current_price, bid_count, description |
| Bud | id, amount, time, buyer_id, auction_id |
| Köksredskap | id, Namn, Pris, Beskrivning |

- En auktion startar direkt och måste ha ett namn och en sluttid i framtiden.
- Ett bud får ha högst två decimaler och måste vara minst 0,50 kr. Hela regelverket finns i [REQUIREMENTS.md](docs/REQUIREMENTS.md).
- Du måste vara inloggad för att skapa auktioner och lägga bud. Att läsa auktioner och bud kräver ingen inloggning.
- Alla tider sparas i UTC. Skicka `endTime` i ISO 8601-format med `Z` eller en tidszon, t.ex. `2030-01-01T12:00:00Z`.
- Säljare och köpare tas från sessionen, och budets tid sätts av servern.
- Om en auktion är avslutad räknas ut från tiden, den sparas inte.
- Det finns inga reservationspriser, dolda bud.
- Administratörer kan kontrollera sin behörighet via /api/admin och ta bort auktioner via /api/admin/auctions/{id}. Det finns ingen publik endpoint för att tilldela administratörsbehörighet; detta hanteras direkt i databasen.

`GET /api/auctions/{id}` visar också `ended`, `currentPrice`, `winner` och `bids`. Priset är `null` tills någon har budat, och vinnaren är `null` tills auktionen är slut (eller om ingen budade).

## Endpoints

| Metod | URL | Vad den gör |
| --- | --- | --- |
| POST | /api/users | Registrera en användare |
| GET | /api/users/{id} | Visa din egen användare (kräver inloggning) |
| POST | /api/auth/login | Logga in med e-post eller användarnamn |
| GET | /api/auth/login | Kolla om du är inloggad |
| DELETE | /api/auth/login | Logga ut |
| GET | /api/auctions | Lista auktioner |
| GET | /api/auctions/{id} | Visa en auktion med bud och resultat |
| POST | /api/auctions | Skapa en auktion (kräver inloggning) |
| GET | /api/auctions/mine | Dina egna auktioner, även avslutade (kräver inloggning) |
| GET | /api/auctions/bidded | Auktioner du har budat på, varje auktion en gång (kräver inloggning) |
| GET | /api/auctions/{id}/bids | Visa buden på en auktion |
| POST | /api/auctions/{id}/bids | Lägg ett bud (kräver inloggning). Ger 409 om auktionen har slutat |

Exempel på vad man skickar in:

Registrering:

```json
{ "username": "seller", "email": "seller@example.test", "password": "DemoPassword123!" }
```

Inloggning, med **antingen** e-post **eller** användarnamn (skickar man båda blir svaret 400):

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
{ "username": "seller", "password": "DemoPassword123!" }
```

Efter 5 misslyckade inloggningar spärras kontot i 5 minuter (429). Försök med e-post och med användarnamn räknas ihop, eftersom det är samma konto.

Skapa auktion:

```json
{ "name": "Gjutjärnsgryta 4 l", "endTime": "2030-01-01T12:00:00Z" }
```

## Tester

| Projekt | Vad som testas | Behövs databas? |
| --- | --- | --- |
| `tests/SimpleAuctions.Tests.Unit` | Reglerna, t.ex. `BidRules`, `AuctionRules`, registreringsreglerna och spärren mot lösenordsgissning | Nej |
| `tests/SimpleAuctions.Tests.Api` | Hela API:et via `WebApplicationFactory`: statuskoder, felhantering, inloggningsordning, spärren (429) samt profil och mina auktioner utan inloggning (401) | Nej |
| `tests/SimpleAuctions.Tests.Integration` | Repositories mot en riktig MySQL 8.4 i Docker (Testcontainers), och hela API:et mot samma databas, t.ex. inloggning med användarnamn och spärren per konto (`UsernameTests`) och mina auktioner (`MyAuctionsTests`) | Ja, Docker Desktop måste vara igång |

Kör dem från projektmappen. Testprojekten anges med sökväg, eftersom `SimpleAuctions.csproj` ligger i roten:

```bash
dotnet test tests/SimpleAuctions.Tests.Unit
dotnet test tests/SimpleAuctions.Tests.Api
dotnet test tests/SimpleAuctions.Tests.Integration
```

Integrationstesterna startar en egen MySQL-container, kör `Database/Database` och lägger in känd testdata före varje test. De rör aldrig din lokala databas.

### Postman

I `postman/` finns en Postman-samling som testar API:et som en riktig användare skulle göra: registrera, logga in och ut, skapa auktion och lägga bud (24 anrop och 38 kontroller). Anropen körs i ordning, eftersom inloggningen (sessionskakan) följer med mellan dem.

- **I Postman:** importera `postman/SimpleAuctions.postman_collection.json` och `postman/local.postman_environment.json`, välj environmentet `local`, starta API:et och klicka *Run collection*.
- **I terminalen** (kräver Node.js), med API:et igång:

```bash
npx newman run postman/SimpleAuctions.postman_collection.json -e postman/local.postman_environment.json
```

E-post och användarnamn blir unika varje gång, så samlingen kan köras många gånger mot samma databas.

## CI

GitHub Actions kör två workflows vid varje pull request och varje push till `main`:

1. **`ci.yml`**
   - **`build-and-test`** bygger API:et, stoppar om något NuGet-paket har en känd säkerhetsbrist av nivå High eller Critical (dependency gate) och kör enhets-, API- och integrationstesterna. Resultaten sparas som artefakten `testresultat`.
   - **`api-postman`** startar MySQL och API:et och kör Postman-samlingen med Newman. Resultatet sparas som artefakten `postman-resultat`.
   - **`secret-scan`** letar efter lösenord, nycklar och tokens i hela git-historiken med Gitleaks.
   - **`deploy`** driftsätter till Render, men bara efter en merge till `main` och när de tre jobben ovan är gröna. Deploy-hooken ligger som secret i GitHub-miljön `production`.
2. **`codeql.yml`** söker efter säkerhetsproblem i koden (statisk kodanalys). Den körs också varje måndag. Fynden syns under *Security → Code scanning*.

En pull request kan inte slås ihop med `main` förrän `build-and-test`, Postman-jobbet och Gitleaks är gröna, CodeQL inte har hittat något av nivå High eller Critical och någon annan har godkänt den.

Mer om pipelinen finns i [PIPELINE.md](docs/PIPELINE.md). Öppna fel finns som [GitHub-issues](https://github.com/DragonForcev6/AuktionProjekt/issues).

## Projektdokumentation

| Fil | Vad du hittar där |
| --- | --- |
| `docs/REQUIREMENTS.md` | Auktionsreglerna, gränsfallen och alla beslut vi har tagit |
| `docs/TESTPLAN.md` | Vad vi testar, vilka risker vi prioriterar, testmetoder, testdata och testmiljöer |
| `docs/MANUAL_TESTS.md` | Våra manuella tester och vad de gav |
| `docs/BUGS.md` | Alla fel och avvikelser (`AV-xx`), varför de uppstod och hur de rättades |
| `docs/PIPELINE.md` | Vad CI/CD-pipelinen kontrollerar och varför |
| `docs/TODO.md` | Vad som är kvar att göra och vad som väntar på beslut |
| `docs/bidrag/` | Var och ens logg över sitt arbete |

## Begränsningar

Inloggningen bygger på kursens exempel med `HttpContext.Session`. Lösenorden hashas med ASP.NET Cores `PasswordHasher`, och hashen skickas aldrig tillbaka till klienten.

Sessionerna ligger i serverns minne. De försvinner när appen startas om och delas inte mellan flera servrar. I produktionsläge kräver sessionskakan HTTPS. Lösenord måste ha minst 12 tecken med stor och liten bokstav och siffra, och efter 5 felaktiga inloggningar spärras kontot i 5 minuter (429, se AV-14 i [BUGS.md](docs/BUGS.md)). Innan API:et används på riktigt behövs mer: riktig autentisering, nya sessioner efter inloggning och CSRF-skydd.

I molnet nollställs sessionerna och inloggningsspärren varje gång Render startar om API:et, till exempel när gratisnivån har somnat. Databasen på Aiven körs på provkrediter som tar slut omkring 2027-01-09.
