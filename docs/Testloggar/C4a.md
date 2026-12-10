# Testlogg C4a – skapa auktioner

- Alla regler finns i [regler.md](../regler.md).
- Nästa session: [C4b – visa auktioner](C4b.md).
- Tester och fynd från före sessionerna: [Översikt](Oversikt.md).

Senast uppdaterad: 2026-12-09

---

## Sammanfattning

Utforskande test i Postman, 2026-12-02, Ida + Gry. 44 tester körda.

| Resultat | Antal | Vad |
|---|---|---|
| OK | 30 | Inloggning, behörighet, namnregler, tidszoner med offset, tom body, fel Content-Type, SQL-injektion |
| Buggar | 2 | **C4a-1:** ogiltigt datum kraschar med 500 (6 tester). **C4a-2:** `"name": null` kraschar med 500 (ska bekräftas) |
| Saknade regler | 3 | **C4a-3** och **C4a-4:** ingen minsta eller största längd på en auktion. Beslutat 2026-12-08: minst 1 dag och högst 1 månad. **C4a-5:** tid utan tidszon tolkas som serverns lokala tid |
| Fel i testet | 3 | Fel metod (405), ogiltig JSON med enkla citattecken (C4a-6), ett 500-fel som inte gick att återskapa |
| Frågor till gruppen | 8 | Fråga 1–6, 19 och 20. Fråga 2 och 3 beslutades 2026-12-08, fråga 19 2026-12-09 |

**Viktigaste fynden:**
1. Ogiltig input kraschar programmet (500) i stället för att ge ett tydligt fel (400). Troligen en och samma fix för C4a-1 och C4a-2.
2. Tid utan tidszon tolkas som serverns lokala tid, så resultatet skiljer sig lokalt och i molnet (C4a-5).
3. Det saknades regler för hur kort och hur lång en auktion får vara (C4a-3 och C4a-4). Beslutat 2026-12-08: minst 1 dag och högst 1 månad, regel A3 och A4 i [regler.md](../regler.md).

**Att automatisera:**

| Test | Nivå | Varför | Status |
|---|---|---|---|
| `sellerId` i bodyn ignoreras, säljaren tas från sessionen | API-test | Beslutat. Kräver inloggning och sessionen | Ej skrivet |
| Skapa auktion utan inloggning ger 401 | API-test | Behörighet kan bara testas genom ett riktigt anrop | Ej skrivet |
| Ogiltigt datum ger 400 (C4a-1) | API-test | Regressionstest när buggen är rättad. Alla 6 varianterna som `[Theory]`. Kan inte enhetstestas, eftersom felet uppstår när JSON:en läses in, innan någon valideringskod körs | Ej skrivet |
| `"name": null` ger 400 (C4a-2) | API-test | Regressionstest när buggen är rättad | Ej skrivet |
| Tidszoner sparas som samma UTC-tid | API-test | Kontrollerar sparat värde, inte bara statuskod | Ej skrivet |
| Gränsvärden för namn: tomt, bara mellanslag, `null`, 1, 199, 200, 201 tecken, 200 tecken med mellanslag runt om | Enhetstest | Snabbt och isolerat | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Sluttid i framtiden: precis nu och 1 sekund sedan nekas | Enhetstest | Testet bestämmer själv vad "nu" är, så resultatet blir samma varje gång | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Sluttid före år 1000 nekas | Enhetstest | Går inte att nå via API:et. Årsregeln kontrolleras före framtidsregeln, se fråga 19 | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Minsta och största längd på en auktion (C4a-3, C4a-4) | Enhetstest | Byggs med TDD nu när gruppen har beslutat gränserna | Skrivet 2026-12-08 i `AuctionRulesTest` |
| Sluttid om 1 sekund och om 100 år ger 400 | API-test | Visar att endpointen faktiskt använder `AuctionRules` | Ej skrivet |

Enhetstesterna är skrivna. API-testerna är förslag som gruppen behöver godkänna, utom `sellerId` som är beslutat.

---

## Frågor och beslut

Beslut som måste tas innan vi kan koda vidare. När en fråga är besluten skrivs beslutet in här och som en regel i [regler.md](../regler.md). Sedan byggs den med TDD. Frågorna är numrerade i en följd för alla sessioner. Fråga 7–9 finns i [C4b](C4b.md).

### Fråga 1: Hur ska en sluttid utan tidszon hanteras?

- **Bakgrund:** C4a-5. `"2030-01-01T12:00:00"` sparades som 11:00 UTC lokalt, men skulle bli 12:00 UTC på en molnserver.
- **Alternativ A:** neka med 400 och meddela att tidszon krävs.
- **Alternativ B:** tolka alltid tiden som UTC.
- **Beslut:** *Ej beslutat*

### Fråga 2: Vad ska minsta längd på en auktion vara?

- **Bakgrund:** C4a-3. En auktion som slutar om 1 sekund godkänns.
- **Förslag:** till exempel 1 minut, 1 timme eller 1 dag.
- **Beslut (2026-12-08):** minst **1 dag**. Exakt 1 dag godkänns, 1 dag minus 1 sekund nekas. Regel A3 i [regler.md](../regler.md).

### Fråga 3: Vad ska största längd på en auktion vara?

- **Bakgrund:** C4a-4. Auktioner som slutar om 100 år, eller år 9999, godkänns.
- **Förslag:** till exempel 7, 30 eller 90 dagar.
- **Beslut (2026-12-08):** högst **1 månad**, räknat som en kalendermånad (från 1 januari till 1 februari). Exakt 1 månad godkänns, 1 månad plus 1 sekund nekas. Regel A4 i [regler.md](../regler.md).

### Fråga 4: Vilken längd ska namnet på en auktion ha?

- **Bakgrund:** i dag tillåter koden 1–200 tecken efter att mellanslag runt om tagits bort. Det fungerar som det är skrivet (se Observationer – namn), men ett namn på 1 tecken, till exempel `"a"`, säger inget om vad som säljs. Gränsen 200 kommer från startkoden och är inget vi har bestämt själva.
- **Alternativ A:** behåll 1–200 tecken och skriv in det som en regel i regler.md.
- **Alternativ B:** höj minsta längd, till exempel till 3 tecken, och/eller ändra största längd.
- **Beslut:** *Ej beslutat*

### Fråga 5: Ska det finnas ett startpris?

- **Bakgrund:** i dag kan man inte ange något startpris när man skapar en auktion. Det första budet kan vara hur lågt som helst, så länge det är över 0 kr (R1). Projektuppgiften säger att auktioner ska kunna skapas "med beskrivning, startpris och sluttid", och regler.md har redan regel R3 om startpris, men den är inte byggd.
- **Att besluta om svaret är ja:** måste startpriset anges, eller är det frivilligt? Får det vara 0 kr? Ska första budet vara minst startpriset eller högre än startpriset?
- **Beslut:** *Ej beslutat*

### Fråga 6: Vad står varan för vid avslutad budgivning utan bud?

- **Bakgrund:** i dag visar `GET /api/auctions/{id}` `currentPrice: null` och `winnerId: null` för en avslutad auktion utan bud. Vi har testat att pågående och avslutade auktioner utan bud går att visa, och att de saknar bud och vinnare (se [C4b](C4b.md)). Projektuppgiften kräver att vi dokumenterar vad som händer när en auktion saknar bud.
- **Alternativ A:** inget pris och ingen vinnare (`null`), som i dag. Varan är osåld.
- **Alternativ B:** visa startpriset som pris, om vi inför startpris (fråga 5), men fortfarande ingen vinnare.
- **Att besluta också:** ska det synas tydligt att auktionen slutade utan försäljning, till exempel med en status som "Avslutad utan bud"?
- **Beslut:** *Ej beslutat*

### Fråga 19: Ska årsregeln tas bort?

- **Bakgrund:** koden nekar sluttider före år 1000 (regel A5). Med regel A2 (sluttiden ska ligga i framtiden) och A4 (högst 1 månad) kan en sluttid aldrig hamna före år 1000, så årsregeln kan aldrig vara den som nekar. Enhetstestet för år 999 blir grönt ändå, eftersom någon av de andra reglerna slår till.
- **Alternativ A:** ta bort årsregeln och dess test. Mindre kod och inga tester som ser ut att testa något de inte testar.
- **Alternativ B:** behåll den som ett extra skydd.
- **Beslut (2026-12-09, efter Idas granskning av PR #24):** alternativ B, men årsregeln flyttas så att den kan nås. Den kontrolleras nu direkt efter namnet, **före** regeln om att sluttiden ska ligga i framtiden. Testet för år 999 kontrollerar det exakta meddelandet, så det kan bara bli grönt om det är årsregeln som nekar.

### Fråga 20: Vilket språk ska felmeddelandena ha?

- **Bakgrund:** meddelandena i `AuctionRules` är på svenska, till exempel "Namn måste finnas". Resten av API:et svarar på engelska. Det syns först när endpointen börjar använda `AuctionRules`. Påpekat av Ida i granskningen av PR #24.
- **Alternativ A:** engelska i hela API:et. `AuctionRules` och dess tester ändras.
- **Alternativ B:** svenska i hela API:et. Övriga endpoints ändras.
- **Att tänka på:** testerna kontrollerar nu den exakta texten, så varje meddelande som ändras måste ändras i testet också.
- **Beslut:** *Ej beslutat.* Tas senast i PR:en där endpointen börjar använda `AuctionRules`.

### Beslut som är tagna

- **Längden på en auktion ska begränsas** (C4a-3, C4a-4). Beslutat 2026-12-08: minst 1 dag och högst 1 månad, se fråga 2 och 3.
- **Årsregeln behålls och görs nåbar** (2026-12-09), se fråga 19.
- **1 månad är en kalendermånad** (2026-12-08, regel A4). Från 31 januari blir det 28 februari, eftersom .NET avrundar nedåt till sista dagen i månaden. Testat 2026-12-09.

---

## Session

**Charter:** Utforska att skapa auktioner med olika namn, sluttider och med/utan inloggning för att upptäcka hur valideringen och behörigheten beter sig.

| | |
|---|---|
| **Datum** | 2026-12-02 |
| **Testat av** | Ida + Gry |
| **Verktyg** | Postman, mappen C4a Create auctions |
| **Timebox** | 45 min |
| **Status** | Klar. C4a-2 ska bekräftas med ett omtest |

### Förväntningar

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
| | Om 1 sekund | Koden godkänner den (201). Gruppen anser att den borde nekas, se C4a-3 |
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

### Observationer

#### Inloggning och behörighet

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Skapa användare | `POST /api/users` | 201 Created | Ja |
| Session sparas | – | Sessionscookien `SimpleAuctions.Session` syns i Postman | Ja |
| Logga in | `POST /api/auth/login` | 200 OK | Ja |
| Logga ut | `DELETE /api/auth/login` | Fungerar | Ja |
| Skapa auktion, inloggad | `POST /api/auctions` | 201 Created | Ja |
| Skapa auktion efter att cookien `SimpleAuctions.Session` tagits bort | `POST /api/auctions` | Nekas, användaren räknas som utloggad och ingen auktion skapas | Ja |

#### Namn

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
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
| Body med bara `endTime`, `name` saknas, första försöket | `POST /api/auctions` | **500 Internal Server Error** | Nej, men kunde inte återskapas. Troligen fel i testdatan, se nästa rad |
| Body med bara `endTime`, omtest: `{ "endTime": "2030-01-01T12:00:00Z" }` | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| `"name": null` | `POST /api/auctions` | **500 Internal Server Error** | Nej. Förväntat: 400 Bad Request med meddelande om att namn måste anges, se C4a-2 |

#### Sluttid

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Sluttid i det förflutna: `2026-12-01`, dagen före testet | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Sluttid om 1 sekund | `POST /api/auctions` | 201 Created, auktionen godkänns | Nej. En auktion som tar slut efter 1 sekund går inte att buda på, se C4a-3 |
| Sluttid om 100 år | `POST /api/auctions` | 201 Created, auktionen godkänns | Ja enligt koden, men gruppen ifrågasätter om det är rimligt, se C4a-4 |
| Sluttid år 0999 | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Sluttid år 9999 | `POST /api/auctions` | 201 Created, auktionen godkänns | Nej. En auktion ska inte kunna pågå i nästan 8 000 år, se C4a-4 |
| Body med bara `name`, `endTime` saknas | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Text i stället för datum: `"endTime": "imorgon"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400 Bad Request med meddelande om ogiltigt datum, se C4a-1 |
| Ogiltigt datum, månad 13: `"2030-13-01T12:00:00Z"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400, se C4a-1 |
| Ogiltigt datum, 30 februari: `"2030-02-30T12:00:00Z"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400, se C4a-1 |
| Ogiltig tid, timme 25: `"2030-01-01T25:00:00Z"` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400, se C4a-1 |
| Datum utan bindestreck, tid och tidszon: `20261201` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400, se C4a-1 |
| Datum med ett mellanslag i `endTime` | `POST /api/auctions` | **500 Internal Server Error**, programmet kraschar | Nej. Förväntat: 400, se C4a-1 |

#### Tidszoner

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| Tidszon UTC: `"2030-01-01T12:00:00Z"` | `POST /api/auctions` | 201 Created, sparas som 12:00 UTC | Ja |
| Tidszon +02:00: `"2030-01-01T14:00:00+02:00"` | `POST /api/auctions` | 201 Created, sparas som 12:00 UTC | Ja |
| Tidszon −05:00: `"2030-01-01T07:00:00-05:00"` | `POST /api/auctions` | 201 Created, sparas som 12:00 UTC | Ja |
| Utan tidszon: `"2030-01-01T12:00:00"` | `POST /api/auctions` | 201 Created, sparas som **11:00 UTC** | Nej. Tiden tolkas som serverns lokala tid (svensk vintertid, UTC+1), se C4a-5 |

#### Övrigt

| Steg | Anrop | Resultat | Som förväntat? |
|---|---|---|---|
| `sellerId` i bodyn, första försöket: `{ 'name': "Test2", "endTime": "{{futureTime}}", "sellerId": "131" }` | `POST /api/auctions` | **500 Internal Server Error** | Nej, men felet låg i testet: `'name'` hade enkla citattecken, vilket gör JSON:en ogiltig. Se C4a-6 |
| `sellerId` i bodyn, med giltig JSON: `{ "name": "C4a-seller", "endTime": "2030-01-01T12:00:00Z", "sellerId": 131 }` | `POST /api/auctions` | 201 Created | Ja. **Automatisera: API-test** |
| Tom body: `{}` | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Ingen body alls (Body: none) | `POST /api/auctions` | 400 Bad Request, ingen auktion skapas | Ja |
| Fel Content-Type: giltig body skickad som Text i stället för JSON | `POST /api/auctions` | 415 Unsupported Media Type, ingen auktion skapas | Ja. API:et nekar kontrollerat i stället för att krascha |
| Hämta skapad auktion, metoden stod kvar på POST | `POST /api/auctions/{id}` | **405 Method Not Allowed** | Nej. Felet låg i testet: vi glömde byta från POST till GET |
| Hämta skapad auktion med rätt metod | `GET /api/auctions/{id}` | Auktionen visas | Ja |

### Slutsats

- Registrering, inloggning och utloggning fungerar som de ska.
- En inloggad användare kan skapa en auktion (201). Utan sessionscookie är man utloggad och kan inte skapa en auktion.
- Gränsvärdet för namnets längd fungerar: 1, 199 och 200 tecken godkänns, 201 tecken nekas med 400. Tomt namn och bara mellanslag nekas med 400. Mellanslag före och efter namnet tas bort innan längden kontrolleras.
- Specialtecken fungerar: å, ä, ö och emoji sparas korrekt.
- `<script>` sparas som vanlig text. API:et returnerar JSON, så det körs inte här, men en framtida webbsida som visar namnet måste skydda sig mot det (kvarvarande risk).
- API:et är skyddat mot SQL-injektion via namnet: `'; DROP TABLE auctions;--` sparas som text och tabellen finns kvar.
- Ett namn som saknas helt nekas med 400, men `"name": null` får programmet att krascha med 500 (C4a-2).
- En sluttid i det förflutna nekas med 400. Det gäller även år 0999. En body utan `endTime` nekas med 400.
- Sluttider om 1 sekund, om 100 år och år 9999 godkänns. Det finns varken minsta eller största längd på en auktion (C4a-3, C4a-4).
- Ett felaktigt datumformat (med mellanslag, `20261201`, texten `"imorgon"`) och datum som inte finns (månad 13, 30 februari, timme 25) får programmet att krascha med 500 i stället för att svara med ett tydligt felmeddelande (C4a-1).
- Tidszoner med offset hanteras rätt: samma ögonblick skickat med `Z`, `+02:00` och `-05:00` sparas som samma tid, 12:00 UTC.
- Utan tidszon tolkas tiden som serverns lokala tid: `12:00` sparades som 11:00 UTC. Resultatet beror alltså på var servern körs (C4a-5).
- Fel Content-Type ger 415, och en tom body eller ingen body ger 400. Inget av det kraschar.

**Kvarvarande risk och testmiljö (C4a-5):** så länge fråga 1 inte är beslutad och åtgärdad beror sluttiden på serverns tidszon. Lokalt hos oss (svensk tid) och i molnet (oftast UTC) ger samma anrop olika sluttid. Det betyder också att ett test som går igenom lokalt kan ge ett annat resultat i pipelinen eller i den driftsatta miljön.

### Kvar att utforska

- Testa om `"name": null` med giltig JSON och fast datum, för att bekräfta C4a-2.

---

## Enhetstester för AuctionRules (2026-12-08)

Skrivna med TDD, som uppföljning av sessionen. Valideringen låg tidigare direkt i endpointen i `AuctionEndpoints.cs` och kunde därför inte enhetstestas. Den har flyttats till en egen klass, `AuctionRules`, på samma sätt som `BidRules` och `UserRules`. Testerna ligger i `AuctionRulesTest.cs`.

| Regel | Exempel som nekas | Exempel som godkänns | Testtyp |
|---|---|---|---|
| A1: Namn 1–200 tecken efter trimning | tomt, bara mellanslag, `null`, 201 tecken | 1, 199, 200 tecken, 200 tecken med mellanslag runt om | `[Theory]` + `[Fact]` |
| A2: Sluttiden ska ligga i framtiden | precis nu, 1 sekund sedan | – | `[Theory]` |
| A3: Minst 1 dag (C4a-3) | 1 sekund, 1 timme, 1 dag minus 1 sekund | exakt 1 dag | `[Theory]` + `[Fact]` |
| A4: Högst 1 månad (C4a-4) | 1 månad plus 1 sekund, om 100 år, år 9999. Från 31 januari: 28 februari plus 1 sekund | exakt 1 månad. Från 31 januari: 28 februari | `[Fact]` |
| A5: Inte före år 1000 | år 999 | – | `[Fact]`, se fråga 19 |

Alla feltester kontrollerar det exakta meddelandet med `Assert.Equal`, inte bara att det finns ett fel.

**Hur vi testade:**
- **Fast "nu":** `Validate` får tiden "nu" som parameter i stället för att läsa datorns klocka. Testerna använder en fast tidpunkt (2030-01-01 12:00 UTC), så att de ger samma resultat varje gång, på varje dator och i pipelinen.
- **Rött (2026-12-08):** testerna skrevs först. Bygget misslyckades med *"The name 'AuctionRules' does not exist in the current context"*.
- **Grönt (2026-12-08):** `AuctionRules.Validate` skrevs med reglerna A1, A2 och A5 från endpointen, och A3 och A4 lades till efter beslutet. Alla 19 testfall i `AuctionRulesTest` godkända.
- **Ändrat test:** testet som godkände en sluttid om 1 sekund togs bort när regel A3 beslutades. Ett test som stämde med den gamla regeln blir fel när regeln ändras, så testet ändras först.

**Efter granskning av PR #24 (2026-12-09).** Ida granskade PR:en och hittade tre saker:
- **Feltesterna kontrollerade bara `Assert.NotNull`.** De bevisade att *något* nekade, inte *vilken* regel. Testet för år 999 var grönt fast det var regeln om högst 1 månad som nekade. Alla feltester ändrades till `Assert.Equal` med det exakta meddelandet. Då blev testet för år 999 **rött**, som väntat.
- **Årsregeln gick inte att nå.** Den flyttades före framtidsregeln i `AuctionRules`. Då blev testet **grönt**, och nu av rätt skäl. Se fråga 19.
- **31 januari plus 1 månad blir 28 februari.** Två gränsfallstester lades till: 28 februari 12:00 godkänns och 28 februari 12:00:01 nekas, när "nu" är 31 januari 12:00.

Vid rättningen försvann framtidsregeln ur koden av misstag, och ett test fick samma namn som ett annat, så bygget misslyckades. Den versionen hann pushas, men rättades i nästa commit. Därefter var **alla 21 testfall gröna**. Påpekandena om formatering, alltså indrag och radbrytning sist i filen, är också åtgärdade.

---

## Avvikelser

| # | Vad | Typ | Status och hantering |
|---|---|---|---|
| C4a-1 | Ett felaktigt datumformat i `endTime` får `POST /api/auctions` att krascha med 500. Hittat med sex varianter: datum med ett mellanslag, `20261201` utan bindestreck, tid och tidszon, texten `"imorgon"`, månad 13, 30 februari och timme 25 | Bugg i koden | **Ej åtgärdat.** Felaktig input från användaren ska ge 400 Bad Request med ett meddelande om ogiltigt datum, inte krascha programmet. Med ett korrekt datum fungerar det (201) |
| C4a-2 | `"name": null` får `POST /api/auctions` att krascha med 500. Ett namn som saknas helt ger däremot 400, som det ska. Ett tidigare försök med bara `endTime` gav 500 men kunde inte återskapas | Bugg i koden (ska bekräftas) | **Ej åtgärdat.** Testa om med giltig JSON. Ger det fortfarande 500 ska `null` ge 400 Bad Request med meddelande |
| C4a-3 | En auktion med sluttid om 1 sekund godkänns. Ingen hinner buda innan den är slut | Saknad regel | **Beslutat, under arbete.** Beslut 2026-12-08: minst 1 dag (fråga 2, regel A3). Enhetstester och regeln i `AuctionRules` klara, alla gröna. Kvar: att endpointen använder `AuctionRules` |
| C4a-4 | En auktion med sluttid om 100 år, och även år 9999, godkänns. Ingen rimlig auktion pågår så länge | Saknad regel | **Beslutat, under arbete.** Beslut 2026-12-08: högst 1 månad (fråga 3, regel A4). Byggs tillsammans med C4a-3, i samma tester och samma klass |
| C4a-5 | En sluttid utan tidszon, `"2030-01-01T12:00:00"`, godkänns och sparas som 11:00 UTC. Tiden tolkas som serverns lokala tid. Lokalt i Sverige blir det 11:00 UTC, på en molnserver som går på UTC blir det 12:00 | Saknad regel, beror på miljön | **Ej åtgärdat.** Beslutas i fråga 1 och skrivs in i regler.md |
| C4a-6 | Ett extra fält `sellerId` i bodyn verkade få `POST /api/auctions` att krascha med 500 | Fel i testet | **Löst.** Bodyn hade `'name'` med enkla citattecken, som inte är giltig JSON. Med giltig JSON gav samma test 201 Created. Att ogiltig JSON ger 500 i stället för 400 hör till C4a-1 |

**Mönster:** C4a-1 och C4a-2 har samma orsak: en body som inte ser ut som förväntat ger 500 i stället för ett kontrollerat svar. Det gäller även ogiltig JSON, som enkla citattecken runt ett fältnamn. De kan troligen rättas med samma lösning.

C4a-3, C4a-4 och C4a-5 är av en annan typ: koden gör som den är skriven, men en regel saknas. Därför ska reglerna först beslutas och skrivas in i regler.md. C4a-3 och C4a-4 kan byggas tillsammans som en regel om tillåten längd på en auktion.

---

## Lärdomar

- **Rätt test på rätt ställe:** kontrollen av namn och sluttid sker i endpointen, inte i databasdelen. Den ska därför testas med API-tester.
- **Varje test hör hemma på en viss nivå:** en regel som inte går att nå via API:et kan bara testas med ett enhetstest, direkt på valideringen. Exempel: koden nekar sluttider före år 1000. När vi testade år 0999 via API:et nekades det redan av regeln "sluttiden måste vara i framtiden". API-testet visar därför inte att årsregeln fungerar. För att kunna enhetstesta den flyttade vi valideringen från endpointen till en egen klass, `AuctionRules`, på samma sätt som `BidRules` och `UserRules`.
- **Ett test kan se ut att testa något det inte testar:** när regel A4 (högst 1 månad) kom till kan en sluttid före år 1000 aldrig nå årsregeln. Testet för år 999 blir ändå grönt, men det är framtidsregeln eller maxregeln som nekar, inte årsregeln. Ett grönt test bevisar alltså bara att *något* nekade, inte *vilken* regel. Lösningen var att kontrollera det exakta meddelandet med `Assert.Equal`. Då blev testet rött och visade felet, se fråga 19.
- **Granskning hittar det testerna missar:** Idas granskning av PR #24 hittade både de svaga kontrollerna och gränsfallet 31 januari. Inget av det syntes när testerna var gröna.
- **Tid i tester:** en regel som jämför med "nu" blir svår att testa om den läser datorns klocka, eftersom "nu" ändras mellan två anrop. Därför skickas "nu" in som parameter, och testerna använder en fast tidpunkt.
- **Regler först, sedan test, sedan kod:** C4a-3 och C4a-4 gick inte att bygga med TDD förrän gruppen hade bestämt gränserna, eftersom ett test behöver ett exakt förväntat värde. När beslutet kom (1 dag och 1 månad) blev ett gammalt test fel: det godkände en sluttid om 1 sekund. Det testet ändrades först, innan koden.
- **Fel i testet, inte i koden:** när vi skulle hämta en auktion fick vi 405 Method Not Allowed. Vi hade glömt att byta metod från POST till GET i Postman. API:et har bara GET på `/api/auctions/{id}`, så POST nekas med 405. Ett misslyckat test betyder alltså inte alltid att API:et är fel. Det kan lika gärna vara testet, testdatan eller miljön.
- **Kontrollera testdatan innan man drar slutsatser om koden:** `sellerId` i bodyn verkade krascha programmet (C4a-6). Det visade sig att bodyn hade `'name'` med enkla citattecken, vilket inte är giltig JSON. Med rätt JSON fungerade det.
- **415, 400 och 500 betyder olika saker:** när vi skickade bodyn som Text i stället för JSON fick vi 415 Unsupported Media Type. Postman skickar då headern `Content-Type: text/plain`. Endpointen läser bara JSON (`application/json`), så servern nekar direkt utan att läsa innehållet. Det spelade ingen roll att texten såg ut som JSON, servern tittar på headern.

  | Kod | Betyder | Exempel hos oss |
  |---|---|---|
  | 415 | Fel format på bodyn, servern läser den inte alls | Text i stället för JSON |
  | 400 | Rätt format, men innehållet är ogiltigt | Tomt namn, sluttid i det förflutna |
  | 500 | Servern kraschade, ett fel i koden | Datum som inte går att tolka (C4a-1) |

  415 och 400 är kontrollerade svar som talar om vad klienten gjorde fel. 500 betyder att servern inte hanterade situationen. Därför är C4a-1 och C4a-2 buggar, men inte 415.

---

## Kvar att göra

### Buggar och regler att rätta i koden

Fixas med TDD: skriv först ett test som visar felet (rött), rätta koden (grönt). Testet blir sedan ett regressionstest.

| # | Vad | Hur man återskapar det | Förväntat efter fix | Klar? |
|---|---|---|---|---|
| C4a-1 | Felaktigt datumformat kraschar programmet | `POST /api/auctions` med `"endTime": "20261201"`, `"endTime": "imorgon"`, `"endTime": "2030-13-01T12:00:00Z"` eller ett datum med mellanslag | 400 Bad Request med meddelande om ogiltigt datum | Nej |
| C4a-2 | `"name": null` kraschar programmet (ska bekräftas) | `POST /api/auctions` med `{ "name": null, "endTime": "2030-01-01T12:00:00Z" }` | 400 Bad Request med meddelande om att namn måste anges | Nej |
| C4a-3 | Ingen minsta längd på en auktion | `POST /api/auctions` med `endTime` om 1 sekund | 400 Bad Request med meddelande om att auktionen måste pågå i minst 1 dag (regel A3, beslutad 2026-12-08) | Nej. Klar i `AuctionRules` (grönt), men endpointen använder den inte än |
| C4a-4 | Ingen största längd på en auktion | `POST /api/auctions` med `endTime` om 100 år eller `"9999-12-31T23:59:59Z"` | 400 Bad Request med meddelande om att auktionen får pågå i högst 1 månad (regel A4, beslutad 2026-12-08) | Nej. Klar i `AuctionRules` (grönt), men endpointen använder den inte än |
| C4a-5 | Tid utan tidszon tolkas som serverns lokala tid | `POST /api/auctions` med `"endTime": "2030-01-01T12:00:00"` | Antingen 400 Bad Request med meddelande om att tidszon krävs, eller sparas som 12:00 UTC. **Beslutas först i fråga 1** | Nej |

**Påverkan på Postman-testerna:** när A3 och A4 är på plats i API:et kommer flera anrop i C4a att ge 400 i stället för 201: sluttid om 1 sekund, om 100 år och år 9999. Det gäller även anrop som använder en fast sluttid långt fram, till exempel `"2030-01-01T12:00:00Z"` i tidszonstesterna. De behöver en sluttid mellan 1 dag och 1 månad från nu, till exempel räknad fram i ett pre-request script.

### Tester att skriva

- [x] Enhetstester för reglerna A1–A5 i `AuctionRulesTest.cs`. Valideringen flyttad till klassen `AuctionRules` (2026-12-08)
- [x] `AuctionRules`: A3 och A4 tillagda, alla 19 testfall gröna (2026-12-08)
- [x] Efter granskning: exakta meddelanden i alla feltester, gränsfall 31 januari och nåbar årsregel, alla 21 testfall gröna (2026-12-09)
- [ ] Endpointen `POST /api/auctions` ska anropa `AuctionRules.Validate` i stället för sin egen kontroll (refaktorering). Kör C4a i Postman igen efteråt
- [ ] Uppdatera Postman-testerna med sluttider mellan 1 dag och 1 månad fram (se ovan)
- [ ] Automatiserade API-tester enligt tabellen **Att automatisera** i sammanfattningen
