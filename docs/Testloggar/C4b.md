# Testlogg C4b – visa auktioner

- Alla regler finns i [regler.md](../regler.md).
- Föregående session: [C4a – skapa auktioner](C4a.md).
- Tester och fynd från före sessionerna: [Översikt](Oversikt.md).

Senast uppdaterad: 2026-12-16

---

## Sammanfattning

Utforskande test i Postman, 2026-12-02 och 2026-12-03, Ida + Gry. 29 tester körda.

| Resultat | Antal | Vad |
|---|---|---|
| OK | 24 | Vinnare och pris vid noll, ett och flera bud, ingen vinnare under pågående auktion, felaktiga id ger 404, behörighet, skydd av personuppgifter (403), tider i UTC |
| Buggar | 1 | **C4b-2:** det går att buda på en avslutad auktion, och vinnaren byts ut i efterhand (2 tester) |
| Fel i testdatan | 1 | **C4b-1:** auktion 110 har två lika höga bud, inlagda direkt i databasen förbi regel R4 |
| Observation som blev en fråga | 1 | Vem som leder en pågående auktion syns inte tydligt (fråga 8) |
| Fel i testet | 1 | Id med klamrar, `{114}` i stället för `114` |
| Frågor till gruppen | 3 | Fråga 7–9. Fråga 8 och 9 beslutades 2026-12-16 |

**Viktigaste fynden:**
1. **Bud efter sluttid godkänns och kan byta vinnare (C4b-2).** Regel R6 är inte byggd. Hög prioritet.
2. **Testdatan bryter mot reglerna (C4b-1).** Lika höga bud finns i testdatan, och samtidiga bud kan ge samma resultat via API:et.
3. **Testisolering.** Bud som sparas av ett test ändrar resultatet för nästa test. Databasen ska återställas före varje testkörning, och varje test ska skapa sin egen data.

**Överlämnat till den som testar bud:** C4b-2 (bud efter sluttid, R6) och R5 (säljaren får inte buda på sin egen auktion). Observationerna om att lägga bud ligger utanför C4b:s charter.

**Att automatisera:**

| Testfall-id | Test | Nivå | Varför |
|---|---|---|---|
| TF-C4b1 | Hämta en nyskapad auktion: rätt fält, typer, säljare och sluttid | API-test | Grundfallet för att visa en auktion |
| TF-C4b2 | Tider visas i UTC | API-test | Skickar `+01:00` och kontrollerar att svaret är samma tidpunkt i UTC |
| TF-C4b3a, TF-C4b3b | Felaktigt id ger 404 (visa auktion, lägga bud) | API-test | Regressionstest för fråga 9, oavsett vilket beslut som tas |
| TF-C4b4 | Annan inloggad användare kan se auktionen (200) | API-test | Auktioner är öppna för alla inloggade |
| TF-C4b5 | Hämta auktion utan inloggning ger 200 | API-test | Auktioner är öppna att visa för alla |
| – | Vinnare och pris vid noll, ett och flera bud | Integrationstest | Testet skapar egen auktion och egna bud, och kontrollerar `winnerId` och `currentPrice`. Isolerat från testdatan |
| – | Pågående auktion med bud visar ingen vinnare | Integrationstest | Viktig regel som lätt kan gå sönder |
| – | Annan användares uppgifter ger 403 | API-test | Säkerhetstest som bara kan göras med riktig inloggning. Inget testfall-id än |

Alla rader är förslag som gruppen behöver godkänna.

---

## Testfall i Postman

Testfallen ligger i mappen *Testfall Visa auktion*. *TF-C4b5 Hämta auktion utloggad* ligger i mappen *Utloggad*. Samlingen är `.github/tests/SimpleAuctions.postman_collection.json` och körs med Newman i CI. Läget gäller `main` på `2ee49da`.

**Obs:** testfallen har id med två siffror (C4b-01), fynden har en siffra (C4b-1). Kolumnen *Testar* visar vad ett testfall hör till.

| Testfall | Anrop | Testdata | Förväntat | Testar | Kontroll i dag | Att åtgärda | Status |
|---|---|---|---|---|---|---|---|
| C4b-01 Hämta auktionen från C4a-01 (TF-C4b1) | `GET /api/auctions/{auctionId}` | Auktionen som skapades i C4a-01 | 200 OK. `name` är `"Test"`, `sellerId` är den inloggade, `ended: false`, `currentPrice: null`, `winnerId: null` | Visa auktion utan bud | 6 kontroller: statuskod 200, id stämmer med `auctionId`, alla fält finns, fälttyperna, sluttiden är ett giltigt datum i framtiden, auktionen har inte slutat och har inga bud | Kontrollera också `name` och `sellerId` | Kontroller tillagda 7/12. Förväntat grönt, körningen är inte sparad |
| C4b-02 Tider i UTC (TF-C4b2) | `GET /api/auctions/{auctionId}` | Samma auktion som C4b-01 | `endTime` visas i UTC (`+00:00`) och är samma ögonblick som skickades | Beslutet att tider visas i UTC | 2 kontroller: statuskod 200, `endTime` innehåller `+00:00` | Testet visar formatet men inte omräkningen, eftersom C4a-01 redan skickar tiden i UTC (`Z`). Skapa en egen auktion med `+01:00` och kontrollera att svaret är en timme tidigare i UTC | Kontroller tillagda 7/12. Förväntat grönt, körningen är inte sparad |
| C4b-03a Auktions-id som inte finns (TF-C4b3a) | `GET /api/auctions/0` | Id 0 (tidigare 100, sedan 9999) | 404 Not Found | Felaktigt id, fråga 9 | 1 kontroll: statuskod 404 | – | Kontroll tillagd 7/12. Förväntat grönt, körningen är inte sparad |
| C4b-03b Lista bud, auktions-id som inte finns (TF-C4b3b) | `GET /api/auctions/0/bids` | Id 0 | 404 Not Found | Felaktigt id, fråga 9 | 1 kontroll: statuskod 404 | Samma id (0) som i TF-C4b3a. Namnet är TF-C4b3b, utan nolla, som de andra (så heter det i Postman) | Kontroll finns i samlingen i repot. Körningen är inte sparad |
| C4b-03c Lägga bud, auktions-id som inte finns | – | – | – | – | – | **Borttaget ur samlingen 7/12.** Att lägga bud på en auktion som inte finns testas av TF-B9 | – |
| C4b-04 Annan användare kan se auktionen (TF-C4b4) | `GET /api/auctions/{auctionId}`, inloggad som en annan användare än säljaren | Auktionen från C4a-01 (`auctionId`) | 200 OK. Samma auktion, och den inloggade är inte säljaren | Auktioner är öppna för alla inloggade | 3 kontroller: statuskod 200, `id` är samma som `auctionId`, och `sellerId` är inte den inloggade användarens id (`currentUserId`) | Tidigare hämtade anropet en användare (`GET /api/users/1`) och namnet passade inte. Anropet är nu rättat så att det testar en auktion | Kontroller finns i samlingen i repot. Körningen är inte sparad |
| C4b-05 Hämta auktion utloggad (TF-C4b5) | `GET /api/auctions/{auctionId}`, efter utloggning | Senast skapade auktion (ändrat från auktion 1 den 7/12) | 200 OK, alla kan visa en auktion | Behörighet | 6 kontroller, samma som TF-C4b1 | Se kommentar nedan | Kontroller tillagda 7/12. Förväntat grönt, körningen är inte sparad |

Fram till 7/12 hade inget testfall en `pm.test`, så Newman räknade alla som godkända oavsett svar. Under dagen fick TF-C4b1, TF-C4b2, TF-C4b3a och TF-C4b5 kontroller, och testfallen bytte namn till TF-C4b-stilen, som för C4a.

**TF-C4b5 beror på ordningen i samlingen.** Testfallet läser `auctionId`, som sätts av den senaste förfrågan som skapat en auktion. Körs hela samlingen i CI är det inte en C4-auktion utan *Skapa auktion* i C5-mappen, eftersom den kommer senare. Kontrollen "har inga bud" håller bara så länge ingen lägger bud på just den auktionen. Säkrare är att testfallet skapar sin egen auktion, eller sparar id:t i en egen variabel, till exempel `c4AuctionId`.

---

## Frågor och beslut

Beslut som måste tas innan vi kan koda vidare. När en fråga är besluten skrivs beslutet in här och som en regel i [regler.md](../regler.md). Sedan byggs den med TDD. Frågorna är numrerade i en följd för alla sessioner. Fråga 1–6 finns i [C4a](C4a.md).

### Fråga 7: Hur förhindrar vi lika höga bud, och vem vinner om det ändå händer?

- **Bakgrund:** C4b-1. Auktion 110 har två bud på 99,00 kr. Gruppen anser att det inte ska gå: ett nytt bud måste alltid vara minst 1 kr högre än högsta budet (R4). Via API:et nekas lika bud redan, men om två bud skickas exakt samtidigt kan båda komma igenom.
- **Att besluta:** ska testdatan rättas så att den följer R4? Ska vi skydda mot samtidiga bud i koden?
- **Om lika bud ändå uppstår, vem ska vinna?** Just nu visas den som lade priset först (köpare 118 på auktion 110). Ska det vara regeln, och ska den i så fall skrivas in i regler.md?
- **Beslut:** *Ej beslutat*

### Fråga 8: Ska API:et visa vem som leder en pågående auktion?

- **Bakgrund:** observationen om auktion 110. Medan en auktion pågår är `winnerId` `null`, och det finns inget fält som visar vem som leder. Man måste själv titta på det översta budet i `bids` för att se det.
- **Alternativ A:** behåll som i dag. Ledaren går att utläsa ur `bids`.
- **Alternativ B:** lägg till ett fält, till exempel `leaderId`, som visar vem som har högsta budet medan auktionen pågår. `winnerId` fylls fortfarande bara i när auktionen är avslutad.
- **Att tänka på:** ska alla kunna se vem som leder, eller bara den inloggade budgivaren själv?
- **Beslut (2026-12-16):** alternativ A, vi ändrar inget. Ledaren syns redan i budhistoriken: det översta budet i `bids` är det högsta. Något `leaderId` byggs inte.

### Fråga 9: Ska ett felaktigt id ge 404 Not Found eller 400 Bad Request?

- **Bakgrund:** alla felaktiga id ger i dag 404, både id som inte finns (0, −1, 500) och id som inte ens är ett giltigt heltal (2147483648, fler än 10 siffror). Vi skulle helst vilja ha 400 när id:t har fel format. Samtidigt måste API:et vara konsekvent: samma sorts fel ska ge samma statuskod på alla endpoints. regler.md säger inget om detta.
- **Två olika fall att skilja på:**
  - **Id:t har rätt format men finns inte** (0, −1, 500). Här är 404 det vanliga svaret, och det är vad API:et gör i dag.
  - **Id:t har fel format** (för stort, text, decimaltal). Här är frågan om svaret ska vara 404 eller 400.
- **Argument för 404:**
  - Det är vad API:et redan gör. Alla felaktiga id vi har testat gav 404.
  - Från klientens håll finns det ingen auktion på den adressen, oavsett varför.
  - Ingen ny kod behövs, så ingen risk att vi gör det inkonsekvent av misstag.
- **Argument för 400:**
  - Det är mer exakt. Felet ligger i anropet, inte i att något saknas.
  - Klienten får veta att anropet är felbyggt och inte behöver leta efter en auktion som inte kan finnas.
  - Det matchar hur vi redan svarar på ogiltig input i bodyn, till exempel ett tomt namn.
- **Att väga:** vilket argument väger tyngst för oss? Om vi väljer 400 måste ändringen göras på alla endpoints som tar ett id, annars blir API:et inkonsekvent.
- **Beslut (2026-12-16):** vi ändrar inget nu, felaktiga id fortsätter att ge **404** på alla endpoints. Att byta till 400 för id i fel format kräver ändringar i alla endpoints som tar ett id. Det är en känd begränsning, se risk 17 i [Kvarvarande-risker.md](../Kvarvarande-risker.md).

### Beslut som är tagna

- **Tider sparas och visas i UTC (2026-12-03).** Klienten ansvarar för att visa tiden i användarens tidszon. Ska skrivas in i regler.md.
- **Inget eget fält för ledaren (2026-12-16).** Ledaren i en pågående auktion syns redan i `bids`, så `leaderId` byggs inte. Alternativ A, se fråga 8.
- **Felaktiga id fortsätter att ge 404 (2026-12-16)**, även id i fel format. Känd begränsning, se fråga 9.

---

## Session

**Charter:** Utforska att visa auktioner, med och utan bud, pågående och avslutade, för att se hur bud, vinnare och pris visas.

| | |
|---|---|
| **Datum** | 2026-12-02 och 2026-12-03 |
| **Testat av** | Ida + Gry |
| **Verktyg** | Postman, mappen `Testfall Visa auktion` |
| **Status** | Pågår |

### Förväntningar

Utgångspunkt i koden: alla kan visa en auktion, även utan inloggning. Vinnare och pris räknas fram från buden varje gång auktionen visas. Det högsta budet är aktuellt pris, och vinnaren visas bara när auktionen är avslutad.

| Område | Test | Förväntat resultat |
|---|---|---|
| Bud, vinnare och pris | Auktion utan bud | Inga bud, ingen vinnare |
| | Avslutad auktion med ett bud | Budgivaren vinner, budet är slutpris |
| | Avslutad auktion med flera bud | Högsta budet vinner och är slutpris. Buden visas med högsta först |
| | Pågående auktion med bud | Aktuellt pris visas, men ingen vinnare |
| Felaktigt id | Id som inte finns, för stort, text eller decimaltal | 404 Not Found, aldrig 500 |
| Behörighet | Visa auktion utan inloggning, som säljare och som köpare | 200 OK för alla |
| | Slå upp en annan användare | 403 Forbidden |
| Tider | Auktion skapad med svensk tidszon | Samma tidpunkt visas i UTC |
| Lägga bud | Bud på avslutad auktion | Nekas |

### Observationer

#### Bud, vinnare och pris

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Visa **pågående** auktion utan bud | `GET /api/auctions/{id}` | Auktionen och dess uppgifter går att se. Inga bud och ingen vinnare | Ja |
| Visa **avslutad** auktion utan bud | `GET /api/auctions/{id}` | Auktionen och dess uppgifter går att se. Inga bud och ingen vinnare | Ja. Hur pris och status ska visas när en auktion avslutas utan bud är en öppen fråga, se fråga 6 i [C4a](C4a.md) |
| Visa avslutad auktion med ett enda bud (auktion 115, "Armbandsur") | `GET /api/auctions/115` | 200 OK. `ended: true`, `currentPrice: 760`, `winnerId: 120`. Ett bud i `bids`: 760 kr från köpare 120 | Ja. Med ett enda bud blir den budgivaren vinnare och budet blir slutpris |
| Visa avslutad auktion med flera bud (auktion 113) | `GET /api/auctions/113` | 200 OK. `currentPrice: 30.00`, `winnerId: 117`. Fyra bud i `bids`, sorterade från högst till lägst: 30,00 kr (köpare 117), 22,50 kr (köpare 118), 18,00 kr (köpare 117), 15,00 kr (köpare 116) | Ja. Högsta budet vinner och blir slutpris. Buden visas med högsta först |
| Visa pågående auktion med två lika höga bud (auktion 110, "Lampa från 60-talet") | `GET /api/auctions/110` | 200 OK. `ended: false`, `currentPrice: 99.00`, `winnerId: null`. Två bud på 99,00 kr: köpare 118 (lagt först) visas före köpare 119 | Visningen: Ja, ingen vinnare medan auktionen pågår. Själva buden: Nej, två lika höga bud ska inte kunna finnas, se C4b-1 |
| Vem API:et visar som ledare på auktion 110 just nu | `GET /api/auctions/110` | Det finns inget eget fält för ledare, och `winnerId` är `null` medan auktionen pågår. Köpare 118, som lade 99,00 kr först, står överst i `bids` och skulle bli vinnare när auktionen avslutas | Observation. Se fråga 7 och 8 |

#### Felaktigt id

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Id som inte finns | `GET /api/auctions/500` | 404 Not Found | Ja |
| Id 0 | `GET /api/auctions/0` | 404 Not Found | Ja |
| Negativt id | `GET /api/auctions/-1` | 404 Not Found | Ja |
| Id större än vad ett heltal rymmer | `GET /api/auctions/2147483648` | 404 Not Found | Ja, ingen krasch. Men se fråga 9 |
| Id med fler än 10 siffror | `GET /api/auctions/12345678901` | 404 Not Found | Ja, ingen krasch. Men se fråga 9 |
| Id med klamrar, `{114}` i stället för `114` | `GET /api/auctions/{114}` | 404 Not Found | Ja. Fel i testet: klamrarna i `{id}` betyder "sätt in ett id här" och ska inte skrivas ut |
| Text som id | `GET /api/auctions/abc` | 404 Not Found | Ja, ingen krasch |
| Decimaltal som id | `GET /api/auctions/1.5` | 404 Not Found | Ja, ingen krasch |
| Lägga bud, id som inte finns | `POST /api/auctions/500/bids` | 404 Not Found | Ja |
| Lägga bud, för stort id | `POST /api/auctions/2147483648/bids` | 404 Not Found | Ja, ingen krasch |
| Lista bud, id som inte finns | `GET /api/auctions/500/bids` | 404 Not Found | Ja |
| Lista bud, för stort id | `GET /api/auctions/2147483648/bids` | 404 Not Found | Ja, ingen krasch |

**Varför alla ger 404:** adressen i koden är `/api/auctions/{id:int}`. Id:t måste vara ett heltal som ryms i en `int`, alltså högst 2 147 483 647. Är det inte det hittar servern ingen adress som passar, och svarar 404 som om sidan inte fanns. Ett heltal som ryms men saknas i databasen, som 0, −1 och 500, ger också 404, men av ett annat skäl: auktionen hittas inte.

#### Behörighet

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Visa auktion utan att vara inloggad | `GET /api/auctions/{id}` | 200 OK | Ja. Auktioner är öppna att visa för alla |
| Visa auktion inloggad som säljaren av auktionen | `GET /api/auctions/{id}` | 200 OK | Ja |
| Visa auktion inloggad som köpare | `GET /api/auctions/{id}` | 200 OK | Ja |
| Vilken information om andra budgivare som syns | `GET /api/auctions/{id}` | Bara budgivarnas id (`buyerId`) visas i `bids`. Ingen e-post eller annan information om användaren | Ja. Andra användares personuppgifter skyddas |
| Försöka se en annan budgivares användaruppgifter via deras `buyerId`, inloggad som en annan användare | `GET /api/users/{buyerId}` | 403 Forbidden | Ja. Man får bara se sin egen användare |

**Säljare och köpare:** API:et skiljer inte på säljare och köpare vid inloggning. Alla loggar in på samma sätt, och rollen avgörs av vad man gör: den som skapar en auktion är säljare av den, den som budar är köpare. Därför ser alla samma sak när de visar en auktion.

**Där det ska finnas en skillnad:** säljaren ska inte kunna buda på sin egen auktion. Det är regel R5 i regler.md, som inte är byggd än. Den hör till testningen av bud och är överlämnad till den som testar bud.

#### Tidszoner

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Bud och tider på auktioner skapade med svensk tidszon | `GET /api/auctions/{id}` | Tiderna stämmer, och buden ligger i rätt ordning | Ja |
| Skapa auktion med svensk tid, `"endTime": "...T12:00:00+01:00"`, och visa den | `POST /api/auctions`, sedan `GET /api/auctions/{id}` | Svaret visar `...T11:00:00+00:00` | Ja. Det är samma tidpunkt, skriven i UTC i stället för svensk tid |

**Varför 12:00 blir 11:00:** `12:00+01:00` betyder "klockan 12 i en tidszon som ligger en timme före UTC". Det är samma ögonblick som `11:00+00:00`, alltså 11:00 UTC. API:et sparar och visar alla tider i UTC, som README beskriver. Tiden har inte blivit fel, den är bara skriven på ett annat sätt.

**Vems ansvar är det att visa svensk tid?** Det vore bekvämt för oss att få svaret i svensk tid. Men API:et vet inte var den som tittar befinner sig. En köpare i London och en i Stockholm tittar på samma auktion och vill se olika klockslag. Därför svarar API:er nästan alltid i UTC, och det är appen eller webbsidan som visar tiden som räknar om den till användarens egen tidszon. Gruppen har beslutat att behålla UTC, se Beslut som är tagna.

#### Lägga bud (utanför C4b:s charter, överlämnat till den som testar bud)

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Lägga bud på pågående auktion | `POST /api/auctions/{id}/bids` | Budet sparas med rätt tid. `winnerId` sätts när auktionen är avslutad | Ja |
| Samma användare lägger flera bud på samma auktion | `POST /api/auctions/{id}/bids` | Alla buden godkänns | Ja |
| Lägga bud på **avslutad** auktion | `POST /api/auctions/{id}/bids` | **Budet godkänns** | Nej. Bud efter sluttiden ska nekas, se C4b-2 |
| Lägga bud på avslutad auktion, högre än vinnarens bud | `POST /api/auctions/{id}/bids` | **Budet godkänns och den nya budgivaren blir vinnare.** Vinnaren byts ut i efterhand | Nej. Vinnaren ska vara låst när auktionen är avslutad, se C4b-2 |

### Slutsats

- Auktioner utan bud går att visa, både pågående och avslutade. De har inga bud och ingen vinnare.
- En avslutad auktion med ett enda bud visar rätt vinnare och pris: den enda budgivaren vinner, och priset är budets belopp.
- En avslutad auktion med flera bud visar rätt vinnare och pris: den som lagt högsta budet vinner, och priset är det högsta budet. Samma köpare kan ha lagt flera bud (köpare 117 i auktion 113). Buden listas med högsta först.
- En pågående auktion visar ingen vinnare, även när den har bud (auktion 110).
- Vid lika höga bud visas det bud som lades först överst. Två lika höga bud ska dock inte kunna finnas (C4b-1).
- Felaktiga id ger 404 på visa auktion, oavsett om id:t inte finns, är för stort, är text eller är ett decimaltal. På lägga bud och lista bud ger id som inte finns och för stora id också 404. Beslutat 2026-12-16 att behålla 404 även för id i fel format (fråga 9).
- Alla kan visa auktioner, både utan inloggning och inloggade som säljare eller köpare (200 OK). API:et skiljer inte på säljare och köpare vid inloggning.
- Om andra budgivare syns bara deras id, inte e-post eller annan information. Försöker man slå upp en annan användare med id:t får man 403 Forbidden. Personuppgifter skyddas.
- Tider visas alltid i UTC. En auktion skapad med `12:00+01:00` visas som `11:00+00:00`, vilket är samma tidpunkt. Att visa svensk tid är klientens ansvar, inte API:ets.
- Att lägga bud fungerar på pågående auktioner: tiden sparas rätt, och samma användare kan lägga flera bud.
- **Allvarligt:** det går att buda på en avslutad auktion. Ett högre bud efter sluttiden byter ut vinnaren i efterhand (C4b-2).

### Kvar att utforska

- Lista alla auktioner (`GET /api/auctions`): visas även avslutade auktioner? Projektuppgiften kräver att man kan lista **aktiva** auktioner.

---

## Avvikelser

| # | Vad | Typ | Status och hantering |
|---|---|---|---|
| C4b-1 | Auktion 110 har två bud på 99,00 kr från olika köpare. Regel R4 säger att ett nytt bud måste vara minst 1 kr högre än högsta budet | Fel i testdatan, risk i koden | **Ej åtgärdat.** Buden har lagts in direkt i databasen via `seed_testdata_simple_auctions.sql`, förbi API:et och regel R4. Via API:et nekas ett lika högt bud (TF5 i testmanus.md). Men om två bud skickas exakt samtidigt kan båda läsa samma högsta bud innan något av dem har sparats, och då kan lika höga bud hamna i databasen även via API:et. **Bekräftat i [C5](C5.md) (C5-1).** Beslutas i fråga 7 och 10 |
| C4b-2 | Det går att buda på en avslutad auktion. Är budet högre än vinnarens bud blir den nya budgivaren vinnare, så resultatet av en avslutad auktion kan ändras i efterhand | Bugg i koden | **Ej åtgärdat, hög prioritet. Överlämnat till den som testar bud.** Regel R6 (bud nekas när sluttiden är nådd) finns i regler.md men är inte byggd. `BidRepository` kontrollerar att auktionen finns, men inte att den fortfarande pågår. Vinnaren räknas fram från högsta budet varje gång auktionen visas, så ett nytt bud ändrar resultatet direkt |

---

## Lärdomar

- **Testisolering:** när vi testade att buda på avslutade auktioner sparades buden i databasen. Om ett test lägger ett bud på auktion 111 har 111 ett bud mer nästa gång. Ett annat test, till exempel "vem är `winnerId` på 111", kan då plötsligt få ett annat svar. Testerna påverkar varandra, och det blir svårt att felsöka: är testet fel, koden fel eller testdatan ändrad? Så gör vi i stället:
  - **Återställ databasen före varje testkörning.** Kör `script.sql` och `seed_testdata_simple_auctions.sql` igen, så att alla tester börjar från samma kända läge.
  - **Varje test skapar sin egen testdata.** Ett test som ska lägga bud skapar sin egen användare och auktion i stället för att använda en delad auktion som 111. Så gör redan `Create_NewAuction_NewAuctionCreated` i `AuctionRepositoryTest.cs`, som också tar bort sin data efteråt.
  - **Unika värden i testdatan:** e-post måste vara unik i databasen. Vi har lagt till en tidsstämpel efter den slumpade e-postadressen när testet skapar en användare för att buda. Då kan två testkörningar aldrig försöka skapa samma användare och krocka med varandra. Tidsstämpeln gör det också lätt att se när en testanvändare skapades och att städa bort den.
  - **Manuella tester i Postman:** använd delade auktioner från testdatan bara för att *läsa*. Skapa nya auktioner, namngivna `C4b-...`, när vi ska *ändra* något, till exempel lägga bud.

  Projektuppgiften kräver "en separat testdatabas med känd, återställbar testdata". Testisolering är skälet till det kravet.
- **401 och 403 betyder olika saker:** 401 Unauthorized betyder att servern inte vet vem du är, du är inte inloggad. 403 Forbidden betyder att servern vet vem du är, men att du inte har rätt att se det du frågar efter.
- **Testdata kan bryta mot reglerna:** testdatan lades in direkt i databasen och gick förbi regel R4 (C4b-1). Testdata, regler och kod är olika källor till sanning som måste stämma med varandra.

---

## Kvar att göra

### Buggar och regler att rätta i koden

Fixas med TDD: skriv först ett test som visar felet (rött), rätta koden (grönt). Testet blir sedan ett regressionstest.

| # | Vad | Hur man återskapar det | Förväntat efter fix | Klar? |
|---|---|---|---|---|
| C4b-1 | Lika höga bud i testdatan, och risk för lika bud vid samtidiga anrop | `GET /api/auctions/110` | Testdatan följer R4. **Beslutas först i fråga 7** | Nej |
| C4b-2 | Bud på avslutad auktion godkänns och kan byta vinnare. Överlämnat till den som testar bud | `POST /api/auctions/{id}/bids` på en avslutad auktion | 400 Bad Request. Ett bud exakt vid sluttiden och efter den nekas, ett bud 1 sekund före godkänns. Lägg till testfall A8 i testmanus.md | Nej |

### Tester att skriva

- [ ] Automatiserade tester enligt tabellen **Att automatisera** i sammanfattningen
- [ ] Utforskande test av att lista auktioner (`GET /api/auctions`)
