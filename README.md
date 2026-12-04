# Simple Auctions

En liten startpunkt för kursprojektet i **Test, integration, leverans**. C#/.NET 10 Minimal API, MySQL och explicita SQL-frågor med MySqlConnector. Strukturen följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursguiderna om REST och sessionsinloggning.

## Kom igång

Du behöver .NET 10 SDK och MySQL 8.0.16 eller senare (exempelvis MySQL 8.4).

1. Klona repositoryt och gå till projektmappen.
2. Kör `Database/script.sql` i din SQL-klient. Skriptet skapar databas och tabeller utan att radera befintlig data.
3. Skapa ett separat databaskonto. Kör med ett administratörskonto och välj ett eget lösenord:

```sql
CREATE USER 'auctionuser'@'%' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'%';
```

Anpassa host om MySQL körs i exempelvis Docker.

4. Konfigurera lokal anslutning från projektmappen:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=byt-till-eget-losenord;"
dotnet run
```

API:et kör på `http://localhost:5000` med den medföljande utvecklingsprofilen. Konfiguration kan också ges med miljövariabeln `ConnectionStrings__AuctionDatabase`. Inga riktiga anslutningsuppgifter ska checkas in.

## Struktur

| Del | Ansvar |
| --- | --- |
| `Program.cs` | Konfiguration, DI, session och registrering av endpoints |
| `Models/` | User, Auction och Bid som records |
| `DTOs/` | Data in till API:et och användarsvar utan lösenordshash |
| `Endpoints/` | HTTP, session, grundvalidering och svar |
| `Repositories/` | Parameteriserad SQL och mappning från MySQL |
| `Rules/BidRules.cs` | Budregler som kan testas utan databas |
| `Database/script.sql` | Databas och tre tabeller |

En budläggning går från endpoint till BidRepository, som kontrollerar att auktionen finns, anropar `BidRules.Validate(amount)` och sparar budet. Budreglerna är avsiktligt ofullständiga: studenterna ska undersöka och vidareutveckla dem.

## Databas och regler

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), password_hash |
| auctions | id, name, end_time, seller_id |
| bids | id, amount, time, buyer_id, auction_id |

- Auktioner startar direkt och måste ha namn och en framtida sluttid.
- Budregel att beloppet får ha högst två decimaler.
- Inloggning krävs för att skapa auktioner och bud.
- Alla tider lagras i UTC. Skicka `endTime` som ISO 8601 med `Z` eller explicit offset.
- Säljare och köpare tas från sessionen. Budets tid sätts av servern.
- Auktionens status härleds från tiden.
- Det finns inga startpriser, reservationspriser, dolda bud, adminroller, ändrings-/raderingsfunktioner eller alternativa auktionstyper.

`GET /api/auctions/{id}` visar även `ended`, `currentPrice`, `winnerId` och `bids`. Pris är `null` före första budet och vinnare är `null` före avslut eller om bud saknas. Dessa värden lagras inte separat.

## Endpoints

| Metod | URL | Funktion |
| --- | --- | --- |
| POST | /api/users | Registrera användare |
| GET | /api/users/{id} | Visa egen användare (inloggning krävs) |
| POST | /api/auth/login | Logga in |
| GET | /api/auth/login | Kontrollera inloggning |
| DELETE | /api/auth/login | Logga ut |
| GET | /api/auctions | Lista auktioner |
| GET | /api/auctions/{id} | Visa auktion, bud och resultat |
| POST | /api/auctions | Skapa auktion |
| GET | /api/auctions/{id}/bids | Visa öppna bud |
| POST | /api/auctions/{id}/bids | Lägg bud |

Exempel på request bodies:

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
```

Samma format används för registrering och inloggning.

```json
{ "name": "En gammal synt", "endTime": "2030-01-01T12:00:00Z" }
```

## Tester

| Projekt | Nivå | Kräver databas |
| --- | --- | --- |
| `tests/SimpleAuctions.Tests.Unit` | Enhetstester av regler, t.ex. `BidRules` | Nej |
| `tests/SimpleAuctions.Tests.Api` | API-tester via `WebApplicationFactory` (statuskoder, felhantering) | Nej |
| `tests/SimpleAuctions.Tests.Integration` | Repositories mot riktig MySQL 8.4 i Docker (Testcontainers) | Ja, Docker Desktop måste vara igång |

Kör från projektmappen (testprojekten anges med sökväg eftersom `SimpleAuctions.csproj` ligger i roten):

```bash
dotnet test tests/SimpleAuctions.Tests.Unit
dotnet test tests/SimpleAuctions.Tests.Api
dotnet test tests/SimpleAuctions.Tests.Integration
```

Integrationstesterna startar en egen MySQL-container, kör `Database/script.sql` och återställer känd testdata före varje test. De rör aldrig den lokala utvecklingsdatabasen.

### Postman

`postman/` innehåller en Postman-samling som testar API:et som en riktig klient: registrering, inloggning/utloggning, auktioner och bud (16 anrop, 24 kontroller). Anropen körs i ordning eftersom inloggningen (sessionskakan) följer med.

- **I Postman:** Importera `postman/SimpleAuctions.postman_collection.json` och `postman/local.postman_environment.json`, välj environmentet `local`, starta API:et och kör *Run collection*.
- **I terminalen** (kräver Node.js eller Docker), med API:et igång:

```bash
npx newman run postman/SimpleAuctions.postman_collection.json -e postman/local.postman_environment.json
```

E-post och användarnamn skapas unika vid varje körning, så samlingen kan köras flera gånger mot samma databas.

## CI

GitHub Actions (`.github/workflows/ci.yml`) körs vid varje pull request och push till `main`:

1. **`build-and-test`:** bygger API:et, stoppar om något NuGet-paket har en känd sårbarhet av allvarlighet High/Critical (dependency gate) och kör enhets-, API- och integrationstester. Resultaten (`.trx`) sparas som artefakten `testresultat`.
2. **`api-postman`:** startar MySQL och API:et och kör Postman-samlingen med Newman. Resultatet sparas som artefakten `postman-resultat`.

Båda jobben måste vara gröna innan en pull request kan slås ihop med `main`.

Statisk kodanalys med CodeQL (`.github/workflows/codeql.yml`) körs vid samma tillfällen och dessutom varje måndag. Fynden visas under *Security → Code scanning*; säkerhetsfynd av nivå High eller Critical stoppar merge.

Se `docs/PIPELINE.md`. Öppna avvikelser finns som [GitHub-issues](https://github.com/DragonForcev6/AuktionProjekt/issues).

## Projektdokumentation

| Fil | Innehåll |
| --- | --- |
| `docs/REQUIREMENTS.md` | Auktionsregler, gränsfall och beslutslogg |
| `docs/MANUAL_TESTS.md` | Testmanus och resultat från utforskande testning |
| `docs/BUGS.md` | Buggar och avvikelser (`AV-xx`) med felanalys och rättning |
| `docs/PIPELINE.md` | CI/CD-flödets kontroller |
| `docs/TODO.md` | Gruppbeslut och återstående uppgifter |

## Avgränsning

Sessionsinloggningen följer kursens pedagogiska exempel med `HttpContext.Session`. Lösenord hashats med ASP.NET Cores `PasswordHasher`, och hash returneras aldrig till klienten. Sessioner finns i processens minne, försvinner vid omstart och delas inte mellan instanser. Produktionsläge kräver HTTPS för cookien. Produktionsautentisering, sessionsrotation, CSRF-skydd och inloggningsbegränsning behöver behandlas före verklig användning. 

Vidareutveckla startpunkten med testning, dokumentation och små funktionella steg enligt projektuppgiften.
