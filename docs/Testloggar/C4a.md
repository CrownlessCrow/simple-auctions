# Testlogg – grupp MAGI

Här skriver vi in vad vi har testat, vad vi hittade och vad som är kvar.

- Alla regler finns i [regler.md](regler.md).
- Alla manuella testfall för bud finns i [testmanus.md](testmanus.md).

Senast uppdaterad: 2026-12-08

---

## Sammanfattning: C4a – skapa auktioner

Utforskande test i Postman, 2026-12-02, Ida + Gry. 44 tester körda.

| Resultat | Antal | Vad |
|---|---|---|
| OK | 30 | Inloggning, behörighet, namnregler, tidszoner med offset, tom body, fel Content-Type, SQL-injektion |
| Buggar | 2 | **Fynd 8:** ogiltigt datum kraschar med 500 (6 tester). **Fynd 9:** `"name": null` kraschar med 500 (ska bekräftas) |
| Frågor till gruppen | 4 | Tid utan tidszon, minsta och största längd på en auktion, längd på namn. Minsta och största längd beslutades 2026-12-08 |
| Fel i testet | 3 | Fel metod (405), ogiltig JSON med enkla citattecken, ett 500-fel som inte gick att återskapa |

**Viktigaste fynden:**
1. Ogiltig input kraschar programmet (500) i stället för att ge ett tydligt fel (400). Troligen en och samma fix för fynd 8 och 9.
2. Tid utan tidszon tolkas som serverns lokala tid, så resultatet skiljer sig lokalt och i molnet (fynd 12).
3. Det saknades regler för hur kort och hur lång en auktion får vara (fynd 10 och 11). Beslutat 2026-12-08: minst 1 dag och högst 1 månad, regel A3 och A4 i [regler.md](regler.md).

**Att automatisera:**

| Test | Nivå | Varför | Status |
|---|---|---|---|
| `sellerId` i bodyn ignoreras, säljaren tas från sessionen | API-test | Beslutat. Kräver inloggning och sessionen | Ej skrivet |
| Skapa auktion utan inloggning ger 401 | API-test | Behörighet kan bara testas genom ett riktigt anrop | Ej skrivet |
| Ogiltigt datum ger 400 (fynd 8) | API-test | Regressionstest när buggen är rättad. Alla 6 varianterna som `[Theory]`. Kan inte enhetstestas, eftersom felet uppstår när JSON:en läses in, innan någon valideringskod körs | Ej skrivet |
| `"name": null` ger 400 (fynd 9) | API-test | Regressionstest när buggen är rättad | Ej skrivet |
| Tidszoner sparas som samma UTC-tid | API-test | Kontrollerar sparat värde, inte bara statuskod | Ej skrivet |
| Gränsvärden för namn: tomt, bara mellanslag, `null`, 1, 199, 200, 201 tecken, 200 tecken med mellanslag runt om | Enhetstest | Snabbt och isolerat | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Sluttid i framtiden: precis nu och 1 sekund sedan nekas | Enhetstest | Testet bestämmer själv vad "nu" är, så resultatet blir samma varje gång | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Sluttid före år 1000 nekas | Enhetstest | Går inte att nå via API:et. Regeln är numera överflödig, se lärdomar | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Minsta och största längd på en auktion (fynd 10, 11) | Enhetstest | Byggs med TDD nu när gruppen har beslutat gränserna | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Sluttid om 1 sekund och om 100 år ger 400 | API-test | Visar att endpointen faktiskt använder `AuctionRules`, jämför fynd 3 | Ej skrivet |

Enhetstesterna är skrivna. API-testerna är förslag som gruppen behöver godkänna, utom `sellerId` som är beslutat.

---

## Frågor till gruppen

Beslut som måste tas innan vi kan koda vidare. När en fråga är besluten skrivs beslutet in här och som en regel i [regler.md](regler.md). Sedan byggs den med TDD.

### Fråga 1: Hur ska en sluttid utan tidszon hanteras?

- **Bakgrund:** fynd 12. `"2030-01-01T12:00:00"` sparades som 11:00 UTC lokalt, men skulle bli 12:00 UTC på en molnserver.
- **Alternativ A:** neka med 400 och meddela att tidszon krävs.
- **Alternativ B:** tolka alltid tiden som UTC.
- **Beslut:** *Ej beslutat*

### Fråga 2: Vad ska minsta längd på en auktion vara?

- **Bakgrund:** fynd 10. En auktion som slutar om 1 sekund godkänns.
- **Förslag:** till exempel 1 minut, 1 timme eller 1 dag.
- **Beslut (2026-12-08):** minst **1 dag**. Exakt 1 dag godkänns, 1 dag minus 1 sekund nekas. Regel A3 i [regler.md](regler.md).

### Fråga 3: Vad ska största längd på en auktion vara?

- **Bakgrund:** fynd 11. Auktioner som slutar om 100 år, eller år 9999, godkänns.
- **Förslag:** till exempel 7, 30 eller 90 dagar.
- **Beslut (2026-12-08):** högst **1 månad**, räknat som en kalendermånad (från 1 januari till 1 februari). Exakt 1 månad godkänns, 1 månad plus 1 sekund nekas. Regel A4 i [regler.md](regler.md).

### Fråga 5: Ska årsregeln tas bort?

- **Bakgrund:** koden nekar sluttider före år 1000. Med regel A2 (sluttiden ska ligga i framtiden) och A4 (högst 1 månad) kan en sluttid aldrig hamna före år 1000, så årsregeln kan aldrig vara den som nekar. Enhetstestet för år 999 blir grönt ändå, eftersom någon av de andra reglerna slår till.
- **Alternativ A:** ta bort årsregeln och dess test. Mindre kod och inga tester som ser ut att testa något de inte testar.
- **Alternativ B:** behåll den som ett extra skydd.
- **Beslut:** *Ej beslutat*

### Fråga 4: Vilken längd ska namnet på en auktion ha?

- **Bakgrund:** i dag tillåter koden 1–200 tecken efter att mellanslag runt om tagits bort. Det fungerar som det är skrivet (se testerna i C4a), men ett namn på 1 tecken, till exempel `"a"`, säger inget om vad som säljs. Gränsen 200 kommer från startkoden och är inget vi har bestämt själva.
- **Alternativ A:** behåll 1–200 tecken och skriv in det som en regel i regler.md.
- **Alternativ B:** höj minsta längd, till exempel till 3 tecken, och/eller ändra största längd.
- **Beslut:** *Ej beslutat*

---

## 1. Vad vi har testat

### Bud

**Regler vi har testat:**

| Regel | Exempel som nekas | Exempel som godkänns | Klar? |
|---|---|---|---|
| R1: Budet måste vara större än 0 | 0 kr, −100 kr | 0,01 kr, 100 kr | Ja |
| R2: Högst två decimaler | 100,555 kr | 100,01 kr | Ja |
| R4: Minst 1 kr högre än högsta budet | 100,99 kr när högsta är 100 kr | 101 kr när högsta är 100 kr | Ja |

**Hur vi testade:**
- **Automatiskt:** enhetstester i `BidRulesTest.cs`. Vi skrev testet först, såg det bli rött och fixade sedan koden.
- **Manuellt:** 8 testfall mot API:et (TF1–TF8 i testmanus.md). Alla godkända efter fixarna.

### Lösenord

| Regel | Exempel som nekas | Exempel som godkänns | Klar? |
|---|---|---|---|
| 8–128 tecken | 7 tecken, 129 tecken | 8 tecken, 128 tecken | Ja |
| Inte bara mellanslag | "        " | – | Ja |

**Hur vi testade:** enhetstester i `UserRulesTest.cs`, samma TDD-sätt som för bud.

### Auktioner

| Test | Vad det kontrollerar | Klar? |
|---|---|---|
| `GetById_UnknownId_ReturnsNull` | En auktion som inte finns ger inget svar | Ja |
| `Create_NewAuction_NewAuctionCreated` | En ny auktion sparas i databasen | Ja |

**Hur vi testade:** integrationstester i `AuctionRepositoryTest.cs` mot en testdatabas.
Testet skapar en egen användare och auktion och tar bort dem efteråt, så att databasen blir som förut.

### Regler för att skapa auktioner (enhetstester, C4a)

Skrivna 2026-12-08 med TDD, som uppföljning av C4a. Valideringen låg tidigare direkt i endpointen i `AuctionEndpoints.cs` och kunde därför inte enhetstestas. Den har flyttats till en egen klass, `AuctionRules`, på samma sätt som `BidRules` och `UserRules`. Testerna ligger i `AuctionRulesTest.cs`.

| Regel | Exempel som nekas | Exempel som godkänns | Testtyp |
|---|---|---|---|
| A1: Namn 1–200 tecken efter trimning | tomt, bara mellanslag, `null`, 201 tecken | 1, 199, 200 tecken, 200 tecken med mellanslag runt om | `[Theory]` + `[Fact]` |
| A2: Sluttiden ska ligga i framtiden | precis nu, 1 sekund sedan | – | `[Theory]` |
| A3: Minst 1 dag (fynd 10) | 1 sekund, 1 timme, 1 dag minus 1 sekund | exakt 1 dag | `[Theory]` + `[Fact]` |
| A4: Högst 1 månad (fynd 11) | 1 månad plus 1 sekund, om 100 år, år 9999 | exakt 1 månad | `[Fact]` |
| A5: Inte före år 1000 | år 999 | – | `[Fact]`, se fråga 5 |

**Hur vi testade:**
- **Fast "nu":** `Validate` får tiden "nu" som parameter i stället för att läsa datorns klocka. Testerna använder en fast tidpunkt (2030-01-01 12:00 UTC), så att de ger samma resultat varje gång, på varje dator och i pipelinen.
- **Rött (2026-12-08):** testerna skrevs först. Bygget misslyckades med *"The name 'AuctionRules' does not exist in the current context"*.
- **Grönt (2026-12-08):** `AuctionRules.Validate` skrevs med reglerna A1, A2 och A5 från endpointen, och A3 och A4 lades till efter beslutet. Alla 19 testfall i `AuctionRulesTest` godkända.
- **Ändrat test:** testet som godkände en sluttid om 1 sekund togs bort när regel A3 beslutades. Ett test som stämde med den gamla regeln blir fel när regeln ändras, så testet ändras först.

### Utforskande test C4a – skapa auktioner

**Charter:** Utforska att skapa auktioner med olika namn, sluttider och med/utan inloggning för att upptäcka hur valideringen och behörigheten beter sig.

| | |
|---|---|
| **Datum** | 2026-12-02 |
| **Testat av** | Ida + Gry |
| **Verktyg** | Postman |
| **Timebox** | 45 min |
| **Status** | Klar. Fynd 9 ska bekräftas med ett omtest |

#### Förväntningar

Utgångspunkt i koden: man måste vara inloggad, namnet ska vara 1–200 tecken efter att mellanslag runt om tagits bort, `endTime` ska ligga i framtiden och ha ett år från 1000. Säljaren tas från sessionen, inte från bodyn.

**Grundregel:** felaktig input från användaren ska alltid ge ett 4xx-svar med ett begripligt meddelande, aldrig 500.

| Område | Test | Förväntat resultat |
|---|---|---|
| Inloggning | Utan sessionscookie | 401 Unauthorized |
| | Inloggad | 201 Created |
| | Efter utloggning (`DELETE /api/auth/login`) | 401 Unauthorized |
| Namn | `""` (tomt) | 400 Bad Request |
| | `" "` (bara mellanslag) | 400 Bad Request |
| | 1 tecken | 201 Created |
| | 200 tecken | 201 Created |
| | 201 tecken | 400 Bad Request |
| | 200 tecken plus mellanslag runt om | 201 Created, namnet sparas utan mellanslagen |
| | å, ä, ö och emoji | 201 Created, namnet sparas exakt som det skickades |
| | `<script>` och `'; DROP TABLE auctions;--` | 201 Created, sparas som vanlig text. Tabellen ska finnas kvar |
| | `name` saknas eller är `null` | 400 Bad Request |
| Sluttid | I det förflutna | 400 Bad Request |
| | Precis nu | 400 Bad Request |
| | Om 1 sekund | Koden godkänner den (201). Gruppen anser att den borde nekas, se fynd 10 |
| | Om 100 år | 201 Created |
| | År 0999 | 400 Bad Request |
| | År 9999 | 201 Created |
| | `endTime` saknas | 400 Bad Request |
| | Text som inte är ett datum, eller datum med mellanslag | 400 Bad Request med meddelande om ogiltigt datum |
| Tidszoner | Samma ögonblick med `Z`, `+02:00` och `-05:00` | 201 Created. Alla tre sparas som samma tid i UTC |
| | `2030-01-01T12:00:00` utan tidszon | Ska beslutas av gruppen: nekas med 400, eller tolkas som UTC? |
| Övrigt | `sellerId` skickas med i bodyn | 201 Created. `sellerId` ignoreras, säljaren blir den inloggade användaren |
| | Tom body | 400 Bad Request |
| | Fel Content-Type (inte JSON) | 4xx-fel, inte 500 |

**Kontrollera varje gång, inte bara statuskoden:**
- **Statuskod:** 201, 400 eller 401 enligt tabellen.
- **Location-headern:** ska peka på `/api/auctions/{id}`.
- **Sparade värden:** gör `GET /api/auctions/{id}` och kontrollera att `name` är trimmat, att `endTime` är rätt ögonblick i UTC och att `sellerId` är ditt användar-id.

Auktioner som skapas blir kvar i databasen. Namnge dem `C4a-...` så att de går att hitta och städa bort efteråt.

#### Observationer

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Skapa användare | `POST /api/users` | 201 Created | Ja |
| Session sparas | – | Sessionscookien `SimpleAuctions.Session` syns i Postman | Ja |
| Logga in | `POST /api/auth/login` | 200 OK | Ja |
| Logga ut | `DELETE /api/auth/login` | Fungerar | Ja |
| Sluttid i det förflutna: `2026-12-01`, dagen före testet | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Sluttid om 1 sekund | `POST /api/auctions` | 201 Created, auktionen godkänns | Nej. En auktion som tar slut efter 1 sekund går inte att buda på |
| Sluttid om 100 år | `POST /api/auctions` | 201 Created, auktionen godkänns | Ja enligt koden, men gruppen ifrågasätter om det är rimligt, se fynd 11 |
| Sluttid år 0999 | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Sluttid år 9999 | `POST /api/auctions` | 201 Created, auktionen godkänns | Nej. En auktion ska inte kunna pågå i nästan 8 000 år, se fynd 11 |
| Text i stället för datum: `"endTime": "imorgon"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400 Bad Request med meddelande om ogiltigt datum, se fynd 8 |
| Ogiltigt datum, månad 13: `"2030-13-01T12:00:00Z"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400 Bad Request med meddelande om ogiltigt datum, se fynd 8 |
| Ogiltigt datum, 30 februari: `"2030-02-30T12:00:00Z"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400 Bad Request med meddelande om ogiltigt datum, se fynd 8 |
| Ogiltig tid, timme 25: `"2030-01-01T25:00:00Z"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400 Bad Request med meddelande om ogiltigt datum, se fynd 8 |
| Tidszon UTC: `"2030-01-01T12:00:00Z"` | `POST /api/auctions` | 201 Created, sparas som 12:00 UTC | Ja |
| Tidszon +02:00: `"2030-01-01T14:00:00+02:00"` | `POST /api/auctions` | 201 Created, sparas som 12:00 UTC | Ja |
| Tidszon −05:00: `"2030-01-01T07:00:00-05:00"` | `POST /api/auctions` | 201 Created, sparas som 12:00 UTC | Ja |
| Utan tidszon: `"2030-01-01T12:00:00"` | `POST /api/auctions` | 201 Created, sparas som **11:00 UTC** | Nej. Tiden tolkas som serverns lokala tid (svensk vintertid, UTC+1), se fynd 12 |
| `sellerId` i bodyn, första försöket: `{ 'name': "Test2", "endTime": "{{futureTime}}", "sellerId": "131" }` | `POST /api/auctions` | **500 Internal Server Error** | Nej, men felet låg i testet: `'name'` hade enkla citattecken, vilket gör JSON:en ogiltig. Se fynd 13 |
| `sellerId` i bodyn, med giltig JSON: `{ "name": "C4a-seller", "endTime": "2030-01-01T12:00:00Z", "sellerId": 131 }` | `POST /api/auctions` | 201 Created | Ja. **Automatisera: API-test** |
| Tom body: `{}` | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Ingen body alls (Body: none) | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Fel Content-Type: giltig body skickad som Text i stället för JSON | `POST /api/auctions` | 415 Unsupported Media Type, ingen auktion skapas | Ja. API:et nekar kontrollerat i stället för att krascha |
| Body med bara `name`, `endTime` saknas | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Body med bara `endTime`, `name` saknas, första försöket | `POST /api/auctions` | **500 Internal Server Error** | Nej, men kunde inte återskapas. Troligen fel i testdatan, se nästa rad |
| Body med bara `endTime`, omtest: `{ "endTime": "2030-01-01T12:00:00Z" }` | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Datum utan bindestreck, tid och tidszon: `20261201` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400 Bad Request med meddelande om ogiltigt datum |
| Skapa auktion med felaktigt datum (ett mellanslag i `endTime`) | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400 Bad Request med meddelande om ogiltigt datum |
| Skapa auktion, inloggad | `POST /api/auctions` | 201 Created | Ja |
| Skapa auktion efter att cookien `SimpleAuctions.Session` tagits bort | `POST /api/auctions` | Nekas, användaren räknas som utloggad och ingen auktion skapas | Ja |
| Namn med 199 tecken (`name199`) | `POST /api/auctions` | 201 Created, namnet sparas med 199 tecken | Ja |
| Namn med 200 tecken (`name200`), övre gränsen | `POST /api/auctions` | 201 Created, namnet sparas med 200 tecken | Ja |
| Namn med 201 tecken (`name201`), precis över gränsen | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Namn med 200 tecken plus mellanslag runt om (`name200whitespace`) | `POST /api/auctions` | 201 Created, mellanslagen tas bort och namnet sparas med 200 tecken | Ja |
| Kort namn med mellanslag runt om: `"  dator  "` | `POST /api/auctions` | 201 Created, svaret visar `"dator"` utan mellanslag | Ja |
| Tomt namn `""` | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Bara mellanslag `" "` | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Namn med 1 tecken, undre gränsen | `POST /api/auctions` | 201 Created | Ja |
| Namn med å, ä, ö och emoji | `POST /api/auctions` | 201 Created, namnet sparas exakt som det skickades | Ja |
| HTML/skript som namn: `<script>alert(1)</script>` | `POST /api/auctions` | 201 Created, sparas som vanlig text | Ja |
| SQL-injektion som namn: `'; DROP TABLE auctions;--` | `POST /api/auctions` | Namnet sparas som vanlig text och tabellen finns kvar | Ja |
| `name` saknas i bodyn | `POST /api/auctions` | Felmeddelande om att namn måste anges, ingen auktion skapas | Ja |
| Hämta skapad auktion, metoden stod kvar på POST | `POST /api/auctions/{id}` | **405 Method Not Allowed** | Nej. Felet låg i testet: vi glömde byta från POST till GET |
| Hämta skapad auktion med rätt metod | `GET /api/auctions/{id}` | Auktionen visas | Ja |
| `"name": null` | `POST /api/auctions` | **500 Internal Server Error** | Nej. Förväntat: 400 Bad Request med meddelande om att namn måste anges |

**Slutsats hittills:**
- Registrering, inloggning och utloggning fungerar som de ska.
- En inloggad användare kan skapa en auktion (201).
- Behörigheten fungerar: utan sessionscookie är man utloggad och kan inte skapa en auktion.
- Gränsvärdet för namnets längd fungerar: 1, 199 och 200 tecken godkänns, 201 tecken nekas med 400. Tomt namn och bara mellanslag nekas med 400. Mellanslag före och efter namnet tas bort innan längden kontrolleras.
- Specialtecken fungerar: å, ä, ö och emoji sparas korrekt.
- `<script>` sparas som vanlig text. API:et returnerar JSON, så det körs inte här, men en framtida webbsida som visar namnet måste skydda sig mot det (kvarvarande risk).
- API:et är skyddat mot SQL-injektion via namnet: `'; DROP TABLE auctions;--` sparas som text och tabellen finns kvar.
- Tidszoner hanteras rätt: samma ögonblick skickat med `Z`, `+02:00` och `-05:00` godkänns (201) och sparas som samma tid, 12:00 UTC.
- Utan tidszon tolkas tiden som serverns lokala tid: `12:00` sparades som 11:00 UTC. Resultatet beror alltså på var servern körs, se fynd 12.
- En body utan `endTime` nekas med 400, som den ska.
- Ett namn som saknas helt nekas med 400, som det ska.
- `"name": null` får programmet att krascha med 500, se fynd 9.
- En sluttid i det förflutna nekas med 400, som den ska. Det gäller även år 0999.
- En sluttid om 1 sekund godkänns. Det finns ingen minsta längd på en auktion, se fynd 10.
- Sluttider om 100 år och år 9999 godkänns. Det finns ingen största längd heller, se fynd 11.
- Ett felaktigt datumformat (med mellanslag, `20261201` utan bindestreck och tid, texten `"imorgon"`) och datum som inte finns (månad 13, 30 februari, timme 25) får programmet att krascha med 500 i stället för att svara med ett tydligt felmeddelande, se fynd 8.

**Kvar att utforska i sessionen:** testa om `"name": null` med giltig JSON och fast datum, för att bekräfta fynd 9.

Öppna frågor från sessionen finns överst i dokumentet under **Frågor till gruppen**.

**Kvarvarande risk och testmiljö (fynd 12):** så länge frågan inte är beslutad och åtgärdad beror sluttiden på serverns tidszon. Lokalt hos oss (svensk tid) och i molnet (oftast UTC) ger samma anrop olika sluttid. Det betyder också att ett test som går igenom lokalt kan ge ett annat resultat i pipelinen eller i den driftsatta miljön.

### Senaste körningen

2026-12-01: alla 19 enhetstester godkända.
Integrationstesterna kördes inte då, eftersom de behöver testdatabasen.

---

## 2. Vad vi hittade

| # | Vad som var fel | Vad vi gjorde |
|---|---|---|
| 1 | Man kunde buda 0 kr eller minus | Lade till regel R1 |
| 2 | Man kunde buda lika mycket eller mindre än högsta budet | Lade till regel R4 |
| 3 | R4 fungerade i testet men inte i API:et, eftersom högsta budet aldrig hämtades | Fixade `BidRepository` så att högsta budet hämtas |
| 4 | Lösenordet "1" godkändes (säkerhetsrisk) | Kräver nu 8–128 tecken |
| 5 | Koden gick inte att bygga: `GetAll` såg olika ut i klassen och i interfacet | Gjorde dem lika |
| 6 | regler.md och README säger olika saker om startpris och admin | Projektuppgiften kräver båda. README ska uppdateras |
| 7 | regler.md säger att R4 inte är klar, men den är klar | Ska uppdateras i regler.md |
| 8 | Ett felaktigt datumformat i `endTime` får `POST /api/auctions` att krascha. Hittat med sex varianter: datum med ett mellanslag, `20261201` utan bindestreck, tid och tidszon, texten `"imorgon"`, månad 13, 30 februari och timme 25. Båda ger 500 Internal Server Error (hittat i C4a) | **Ej åtgärdat.** Felet ligger i koden: felaktig input från användaren ska ge 400 Bad Request med ett meddelande om ogiltigt datum, inte krascha programmet. Med ett korrekt datum fungerar det (201) |
| 9 | `"name": null` får `POST /api/auctions` att krascha med 500 Internal Server Error (hittat i C4a). Ett namn som saknas helt ger däremot 400, som det ska. Ett tidigare försök med bara `endTime` gav 500 men kunde inte återskapas | **Ej åtgärdat, ska bekräftas.** Testa om `"name": null` med giltig JSON. Ger det fortfarande 500 ligger felet i koden: `null` ska ge 400 Bad Request med meddelande |
| 10 | En auktion med sluttid om 1 sekund godkänns (hittat i C4a). Ingen hinner buda innan den är slut | **Beslutat, under arbete.** Ingen krasch, utan en regel som saknades. Beslut 2026-12-08: minst 1 dag (regel A3). Enhetstester och regeln i `AuctionRules` klara, alla gröna. Kvar: att endpointen använder `AuctionRules` |
| 11 | En auktion med sluttid om 100 år, och även år 9999, godkänns (hittat i C4a). Ingen rimlig auktion pågår så länge | **Beslutat, under arbete.** Ingen krasch, utan en regel som saknades. Beslut 2026-12-08: högst 1 månad (regel A4). Byggs tillsammans med fynd 10, i samma tester och samma klass |
| 12 | En sluttid utan tidszon, `"2030-01-01T12:00:00"`, godkänns och sparas som 11:00 UTC (hittat i C4a). Tiden tolkas som serverns lokala tid. Samma anrop ger alltså olika sluttid beroende på var servern körs: lokalt i Sverige blir det 11:00 UTC, på en molnserver som går på UTC blir det 12:00 | **Ej åtgärdat.** Gruppen behöver besluta: ska tid utan tidszon nekas med 400, eller alltid tolkas som UTC? Skriv in beslutet i regler.md |
| 13 | Ett extra fält `sellerId` i bodyn verkade få `POST /api/auctions` att krascha med 500 (hittat i C4a) | **Löst, felet låg i testet.** Bodyn hade `'name'` med enkla citattecken, som inte är giltig JSON. Med giltig JSON gav samma test 201 Created. Ingen bugg i koden. Att ogiltig JSON ger 500 i stället för 400 är däremot samma bugg som fynd 8 |

**Varför fynd 3 är viktigt:** ett godkänt enhetstest betyder inte att regeln används i API:et. Därför behövs tester på flera nivåer.

**Varför fynd 5–7 är viktiga:** kod och dokumentation hade glidit isär. Det är exempel på det uppgiften kallar "parallella källor till sanning".

---

## 3. Vad vi har lärt oss

- **Grenar:** en ändring finns bara i den gren där den sparades. Vi trodde att koden försvunnit, men den låg i en annan gren.
- **Rätt test på rätt ställe:** kontrollen av namn och sluttid sker i API:et, inte i databasdelen. Den ska därför testas med API-tester.
- **Varje test hör hemma på en viss nivå:** en regel som inte går att nå via API:et kan bara testas med ett enhetstest, direkt på valideringen. Exempel: koden nekar sluttider före år 1000. När vi testade år 0999 via API:et nekades det redan av regeln "sluttiden måste vara i framtiden". API-testet visar därför inte att årsregeln fungerar. För att kunna enhetstesta den flyttade vi valideringen från endpointen till en egen klass, `AuctionRules`, på samma sätt som `BidRules` och `UserRules`.
- **Ett test kan se ut att testa något det inte testar:** när regel A4 (högst 1 månad) kom till kan en sluttid före år 1000 aldrig nå årsregeln. Testet för år 999 blir ändå grönt, men det är framtidsregeln eller maxregeln som nekar, inte årsregeln. Ett grönt test bevisar alltså bara att *något* nekade, inte *vilken* regel. Se fråga 5.
- **Tid i tester:** en regel som jämför med "nu" blir svår att testa om den läser datorns klocka, eftersom "nu" ändras mellan två anrop. Därför skickas "nu" in som parameter, och testerna använder en fast tidpunkt.
- **Regler först, sedan test, sedan kod:** fynd 10 och 11 gick inte att bygga med TDD förrän gruppen hade bestämt gränserna, eftersom ett test behöver ett exakt förväntat värde. När beslutet kom (1 dag och 1 månad) blev ett gammalt test fel: det godkände en sluttid om 1 sekund. Det testet ändrades först, innan koden.
- **Fel i testet, inte i koden:** när vi skulle hämta en auktion fick vi 405 Method Not Allowed. Vi hade glömt att byta metod från POST till GET i Postman. API:et har bara GET på `/api/auctions/{id}`, så POST nekas med 405. Med GET fungerade det. Ett misslyckat test betyder alltså inte alltid att API:et är fel. Det kan lika gärna vara testet, testdatan eller miljön.
- **415, 400 och 500 betyder olika saker:** när vi skickade bodyn som Text i stället för JSON fick vi 415 Unsupported Media Type. Postman skickar då headern `Content-Type: text/plain`. Endpointen läser bara JSON (`application/json`), så servern nekar direkt utan att läsa innehållet. Det spelade ingen roll att texten såg ut som JSON, servern tittar på headern.

  | Kod | Betyder | Exempel hos oss |
  |---|---|---|
  | 415 | Fel format på bodyn, servern läser den inte alls | Text i stället för JSON |
  | 400 | Rätt format, men innehållet är ogiltigt | Tomt namn, sluttid i det förflutna |
  | 500 | Servern kraschade, ett fel i koden | Datum som inte går att tolka (fynd 8) |

  415 och 400 är kontrollerade svar som talar om vad klienten gjorde fel. 500 betyder att servern inte hanterade situationen. Därför är fynd 8 och 9 buggar, men inte 415.
- **Kontrollera testdatan innan man drar slutsatser om koden:** `sellerId` i bodyn verkade krascha programmet (fynd 13). Det visade sig att bodyn hade `'name'` med enkla citattecken, vilket inte är giltig JSON. Med rätt JSON fungerade det. Precis som med 405-felet låg felet i testet, inte i API:et.
- **async Task:** tester som pratar med databasen ska skrivas som `async Task`, annars vet testverktyget inte när de är klara.

---

## 4. Kvar att göra

### Buggar att rätta i koden

Fixas med TDD: skriv först ett test som visar felet (rött), rätta koden (grönt). Testet blir sedan ett regressionstest.

| Fynd | Bugg | Hur man återskapar den | Förväntat efter fix | Klar? |
|---|---|---|---|---|
| 8 | Felaktigt datumformat kraschar programmet | `POST /api/auctions` med `"endTime": "20261201"`, `"endTime": "imorgon"`, `"endTime": "2030-13-01T12:00:00Z"` eller ett datum med mellanslag | 400 Bad Request med meddelande om ogiltigt datum | Nej |
| 9 | `"name": null` kraschar programmet (ska bekräftas) | `POST /api/auctions` med `{ "name": null, "endTime": "2030-01-01T12:00:00Z" }` | 400 Bad Request med meddelande om att namn måste anges | Nej |
| 10 | Ingen minsta längd på en auktion, sluttid om 1 sekund godkänns | `POST /api/auctions` med `endTime` om 1 sekund | 400 Bad Request med meddelande om att auktionen måste pågå i minst 1 dag (regel A3, beslutad 2026-12-08) | Nej. Klar i `AuctionRules` (grönt), men endpointen använder den inte än |
| 11 | Ingen största längd på en auktion, sluttid om 100 år och år 9999 godkänns | `POST /api/auctions` med `endTime` om 100 år eller `"9999-12-31T23:59:59Z"` | 400 Bad Request med meddelande om att auktionen får pågå i högst 1 månad (regel A4, beslutad 2026-12-08) | Nej. Klar i `AuctionRules` (grönt), men endpointen använder den inte än |
| 12 | Tid utan tidszon tolkas som serverns lokala tid | `POST /api/auctions` med `"endTime": "2030-01-01T12:00:00"` | Antingen 400 Bad Request med meddelande om att tidszon krävs, eller sparas som 12:00 UTC. **Beslutas först av gruppen** | Nej |

Fynd 8 och 9 har samma mönster: en body som inte ser ut som förväntat ger 500 i stället för ett kontrollerat svar. Det gäller även ogiltig JSON, som enkla citattecken runt ett fältnamn. De kan troligen rättas med samma lösning.

Fynd 10, 11 och 12 är av en annan typ: koden gör som den är skriven, men en regel saknas. Därför ska reglerna först beslutas och skrivas in i regler.md. Fynd 10 och 11 är beslutade och byggs tillsammans som regel A3 och A4. Fynd 12 väntar fortfarande på beslut (fråga 1).

**Påverkan på Postman-testerna:** när A3 och A4 är på plats i API:et kommer flera anrop i C4a att ge 400 i stället för 201: sluttid om 1 sekund, om 100 år och år 9999. Det gäller även anrop som använder en fast sluttid långt fram, till exempel `"2030-01-01T12:00:00Z"` i tidszonstesterna. De behöver en sluttid mellan 1 dag och 1 månad från nu, till exempel räknad fram i ett pre-request script.

### Dokumentation att uppdatera

- [ ] Fynd 6: README ska beskriva startpris och admin
- [ ] Fynd 7: markera R4 som klar i regler.md

### Tester att skriva

- [x] Enhetstester för reglerna A1–A5 i `AuctionRulesTest.cs`. Valideringen flyttad till klassen `AuctionRules` (2026-12-08)
- [x] `AuctionRules`: A3 och A4 tillagda, alla 19 testfall gröna (2026-12-08)
- [ ] Endpointen `POST /api/auctions` ska anropa `AuctionRules.Validate` i stället för sin egen kontroll (refaktorering). Kör C4a i Postman igen efteråt, jämför fynd 3
- [ ] Uppdatera Postman-testerna med sluttider mellan 1 dag och 1 månad fram (se ovan)
- [ ] Tester för sortering av auktionslistan
- [ ] Utforskande test C4a: fortsätt med sluttider, tidszoner och övrigt
- [ ] Regler och tester för R3 (startpris), R5 (säljaren får inte buda) och R6 (inga bud efter sluttid)
- [ ] Integrationstester för bud (`BidRepositoryTest.cs` är tom)
- [ ] API-tester (filerna finns men är tomma)
- [ ] Enhetstester med mockning
- [ ] Ändra koden med flit och visa att ett test hittar felet


