# Simple Auctions

En liten startpunkt för kursprojektet i **Test, integration, leverans**. C#/.NET 10 Minimal API, MySQL och explicita SQL-frågor med MySqlConnector. Strukturen följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursguiderna om REST och sessionsinloggning.

Tjänsten är en auktionstjänst för musikinstrument och musiktillbehör.

## Kom igång

Du behöver .NET 10 SDK och MySQL 8.0.16 eller senare (exempelvis MySQL 8.4).

1. Klona repositoryt och gå till projektmappen.
2. Kör `Database/init.sql` i din SQL-klient. Skriptet skapar databas och tabeller utan att radera befintlig data.
3. Skapa ett separat databaskonto. Kör med ett administratörskonto och välj ett eget lösenord:

```sql
CREATE USER 'auctionuser'@'localhost' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'localhost';
```

Anpassa host om MySQL körs i exempelvis Docker.

4. Konfigurera lokal anslutning från projektmappen:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=byt-till-eget-losenord;"
dotnet run
```

API:et kör på `http://localhost:5000` med den medföljande utvecklingsprofilen. Konfiguration kan också ges med miljövariabeln `ConnectionStrings__AuctionDatabase`. Inga riktiga anslutningsuppgifter ska checkas in.

## Återställa testdatabasen

Kör från mappen `SimpleAuctions/Database` med ett konto som får radera och skapa databasen:

```bash
mysql --default-character-set=utf8mb4 -u root -p -e "source reset.sql"
```

Det **raderar databasen `simple_auctions`** och skapar den på nytt med testdata. Seed-användarna kan inte logga in, så registrera egna testkonton via `POST /api/users`.

### I DBeaver eller en annan databasklient

`reset.sql` fungerar bara i `mysql`-klienten i terminalen, eftersom `SOURCE` är ett kommando där. Kör i stället dessa steg i ordning, och kör varje gång hela skriptet (i DBeaver: **Execute SQL Script**, Alt+X. I DataGrip: högerklicka på filen, välj **Run** och sedan din MySQL-anslutning. Steg 1 körs i en query console):

1. `DROP DATABASE IF EXISTS simple_auctions;`
2. `Database/init.sql`
3. `Database/seed_testdata_simple_auctions.sql`

Uppdatera sedan anslutningen (**Refresh**). Kontrollfrågan sist i seed-skriptet ska visa 10 användare, 10 auktioner och 21 bud.

## Struktur

| Del | Ansvar |
| --- | --- |
| `Program.cs` | Konfiguration, DI, session och registrering av endpoints |
| `Models/` | User, Auction och Bid som records |
| `DTOs/` | Data in till API:et och användarsvar utan lösenordshash |
| `Endpoints/` | HTTP, session, grundvalidering och svar |
| `Repositories/` | Parameteriserad SQL och mappning från MySQL |
| `Services/` | `UserService`: registrering av användare |
| `Rules/` | Regler som kan testas utan databas: `BidRules`, `AuctionRules`, `AdminRules`, `LoginRules` och `UserRules` |
| `Database/init.sql` | Databas och tre tabeller |
| `Database/seed_testdata_simple_auctions.sql` | Testdata |
| `Database/reset.sql` | Återställer testdatabasen, se Återställa testdatabasen |
| `SimpleAuctions.Tests/` | Tester |
| `docs/` | Regler (`regler.md`), testplan, testloggar och övrig dokumentation |
| `.github/workflows/` | Pipelinen: `test.yml` och `deploy.yml`, se Driftsättning |
| `.github/tests/` | Postman-samlingen som Newman kör i CI |
| `.github/database/` | Testdata för CI (`init.sql`) |
| `.github/scripts/` | Skript som sammanställer säkerhetsrapporterna (hemligheter, beroenden, SAST) |
| `Dockerfile` | Bygger och kör API:et på Render |

En budläggning går från endpoint till BidRepository, som kontrollerar att auktionen finns och är aktiv, kör budreglerna och sparar budet. Budreglerna är dokumenterade och testade, se [docs/regler.md](docs/regler.md).

## Databas och regler

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), password_hash, is_admin (0 eller 1, standard 0) |
| auctions | id, name, end_time, seller_id, cancelled (0 eller 1, standard 0), start_price (DECIMAL(12,2), standard 0) |
| bids | id, amount, time, buyer_id, auction_id |

- Auktioner startar direkt och måste ha namn och en framtida sluttid.
- Budreglerna beskrivs i [docs/regler.md](docs/regler.md).
- Inloggning krävs för att skapa auktioner och bud.
- Bara en admin får avbryta en auktion. Utan inloggning ger `POST /api/auctions/{id}/cancel` 401, en inloggad användare som inte är admin får 403 och en auktion som inte finns ger 404. En avslutad eller redan avbruten auktion kan inte avbrytas (400). Bud på en avbruten auktion nekas.
- En användare blir admin genom att `users.is_admin` sätts till 1 i databasen. API:et har ingen endpoint för det.
- Alla tider lagras i UTC. Skicka `endTime` som ISO 8601 med `Z` eller explicit offset.
- Säljare och köpare tas från sessionen. Budets tid sätts av servern.
- Auktionens status härleds från tiden.
- Det finns inga reservationspriser, dolda bud eller alternativa auktionstyper. En auktion kan ha ett startpris (`startPrice`, standard 0), och första budet måste vara minst startpriset enligt R3 i [docs/regler.md](docs/regler.md). En admin kan avbryta en pågående auktion, se `POST /api/auctions/{id}/cancel`.

`GET /api/auctions/{id}` visar även `cancelled`, `startPrice`, `ended`, `currentPrice`, `winnerId` och `bids`. Pris är `null` före första budet. Vinnare är `null` före avslut, om bud saknas och om auktionen är avbruten. `cancelled` lagras i databasen. De andra värdena lagras inte separat.

## Endpoints

| Metod | URL | Funktion |
| --- | --- | --- |
| GET | / | Visar att API:et körs |
| GET | /health | Hälsokontroll |
| POST | /api/users | Registrera användare |
| GET | /api/users/{id} | Visa egen användare (inloggning krävs) |
| POST | /api/auth/login | Logga in |
| GET | /api/auth/login | Kontrollera inloggning |
| DELETE | /api/auth/login | Logga ut |
| GET | /api/auctions | Lista auktioner |
| GET | /api/auctions/bidded | Visa auktioner jag har budat på, även avslutade och avbrutna, med tidigaste sluttid först (inloggning krävs, annars 401) |
| GET | /api/auctions/{id} | Visa auktion, bud och resultat |
| POST | /api/auctions | Skapa auktion |
| POST | /api/auctions/{id}/cancel | Avbryt auktion (bara admin, bara en pågående auktion) |
| GET | /api/auctions/{id}/bids | Visa öppna bud |
| POST | /api/auctions/{id}/bids | Lägg bud |

`GET /api/auctions` har valfria parametrar:

- `?sort=name` eller `?sort=endTime`. Utan `sort` kommer listan i id-ordning.
- `?status=active` visar bara pågående auktioner. Utan `status` visas alla auktioner.
- `?seller=me` visar bara den inloggades egna auktioner (som säljare), både pågående och avslutade. Ej inloggad ger 401 med ett `message`. Regel L10 och L11 i [docs/regler.md](docs/regler.md).

Parametrarna går att kombinera, och villkoren gäller då samtidigt (`?status=active&seller=me` ger egna pågående auktioner). Ett okänt värde, eller två värden för samma parameter, ger 400 Bad Request med ett `message`. Reglerna står i avsnittet Lista auktioner i [docs/regler.md](docs/regler.md).

Exempel på request bodies:

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
```

Samma format används för registrering och inloggning.

```json
{ "name": "En gammal synt", "endTime": "2030-01-01T12:00:00Z", "startPrice": 500 }
```

## Avgränsning

Sessionsinloggningen följer kursens pedagogiska exempel med `HttpContext.Session`. Lösenord hashas med ASP.NET Cores `PasswordHasher`, och hash returneras aldrig till klienten. Sessioner finns i processens minne, försvinner vid omstart och delas inte mellan instanser. Produktionsläge kräver HTTPS för cookien. Det finns en enkel inloggningsspärr: efter 5 misslyckade inloggningar för samma e-postadress ger `POST /api/auth/login` 429, även med rätt lösenord. Räknaren finns i processens minne och har ingen tidsgräns: en spärrad adress låses upp först när tjänsten startas om. Produktionsautentisering, sessionsrotation, CSRF-skydd och en inloggningsbegränsning med tidsgräns behöver behandlas före verklig användning. 

Vidareutveckla startpunkten med testning, dokumentation och små funktionella steg enligt projektuppgiften.


## Driftsättning (Render)

**Live-API:** https://simple-auctions-kw9b.onrender.com (gratisnivån somnar efter cirka 15 min, första anropet kan ta upp till en minut)

- Hälsokontroll: `GET /health`
- Exempel: `GET /api/auctions`

Vid push till `main` och gröna tester i `test.yml` körs `.github/workflows/deploy.yml` i GitHub Environment `production` (kräver manuellt godkännande av en i gruppen).

- **Secrets (`production`):** `RENDER_DEPLOY_HOOK_URL`, `RENDER_API_KEY`
- **Variables (`production`):** `RENDER_SERVICE_ID`, `API_HEALTH_URL`
- **Repository secret:** `DB_PASSWORD` (bara för testdatabasen i CI)
- **Render:** Bygger och kör `Dockerfile` (.NET 10). Auto-Deploy är avstängt, så bara pipelinen kan deploya. Miljövariabeln `ConnectionStrings__AuctionDatabase` pekar på skolans MySQL-server (Render har ingen MySQL), med SSL.
- **Verifiering efter deploy:** väntar tills Render visar `live`, sedan `GET /health` och `GET /api/auctions` (`200 OK`). Det andra anropet bevisar att API:t når databasen.
- **Testdata i produktion:** läggs in manuellt en gång i gruppens databas på skolans server, och `reset.sql` får aldrig köras mot produktion. Se [docs/PIPELINE.md](docs/PIPELINE.md#testdata-i-produktion).