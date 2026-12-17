# Testmanus – Bud

Område: lägga bud (`POST /api/auctions/{id}/bids`).
Regler: R1–R6 (bud) och S1–S5 (starttid) i `docs/regler.md`.
Underlag: Use Case "Lägga bud" och TF1–TF8 i `docs/testmanus.md`, charter C1 i `docs/Testloggar/C1.md`.

## Förutsättningar

- API:et igång (`dotnet run` i `SimpleAuctions/`), MySQL-containern i Docker igång.
- Testat mot `main`, commit `4cd2d41`.
- Omtest 14/12 (TF-B8, TF-B11–B13) mot `main` efter merge av #22, lokalt API.
- Meddelandena i TF-B2 och TF-B4 är på svenska sedan #30 (15/12).
- Postman: collection "Testfall Auction API" (`.github/tests/SimpleAuctions.postman_collection.json`), environment `AuctionApiEnv` (`{{baseUrl}}`).
- Två användare: en **budgivare** och en **säljare** (registrerade via `POST /api/users`, eftersom seed-användarna inte kan logga in).
- En pågående auktion som någon annan äger (här: auktion 1) och en auktion som budgivaren själv äger (skapad med `POST /api/auctions`).

## Steg (samma för alla testfall)

1. Logga in: `POST {{baseUrl}}/api/auth/login` med e-post och lösenord (sessionscookie sätts).
2. Lägg bud: `POST {{baseUrl}}/api/auctions/{id}/bids`
   - Header: `Content-Type: application/json`
   - Body: `{ "amount": <belopp> }`
3. Jämför statuskod och `message` med kolumnen *Förväntat*.

## Testfall

Teknik: **EK** = ekvivalensklass, **GV** = gränsvärde, **Neg** = negativt test (ogiltig indata), **Beh** = behörighet.

| ID | Regel | Teknik | Testdata | Förväntat | Faktiskt | Status | Automatiseras som |
|---|---|---|---|---|---|---|---|
| TF-B1 | Giltigt bud | EK giltig | auktion 1, 5000 | 201 | 201 (2/12) | ✅ | API |
| TF-B2 | R1 > 0 | GV | 0 | 400 "Beloppet måste vara större än noll." | 201 före fix (25/11), 400 efter fix (28/11, 2/12) | ✅ | Enhet + API |
| TF-B3 | R1 > 0 | EK ogiltig | −100 | 400 | 400 (2/12) | ✅ | Enhet + API |
| TF-B4 | R2 max två decimaler | EK ogiltig | 10,555 | 400 "Beloppet får ha högst två decimaler." | 400 (29/11, 2/12) | ✅ | Enhet + API |
| TF-B5 | R4 minst +1 kr | GV | lika med högsta (5000) | 400 | 201 före fix (28/11), 400 efter fix (29/11, 2/12) | ✅ | Enhet + API |
| TF-B6 | R4 minst +1 kr | GV | högsta + 0,99 (5000,99) | 400 | 400 (2/12) | ✅ | Enhet + API |
| TF-B7 | R4 minst +1 kr | GV | högsta + 1 (5001) | 201 | 201 (2/12) | ✅ | Enhet + API |
| TF-B8 | Inloggning krävs | Beh | utloggad, 6000 | 401 | 401 (29/11, 2/12, 14/12, 15/12) | ✅ (felmeddelande "Du behöver vara inloggad." sedan #31, 15/12) | API |
| TF-B9 | Auktionen finns | Neg | auktion 9999 (0 i Postman), 100 | 404 | 404 (2/12) | ✅ | API |
| TF-B10 | R5 inte egen auktion | Beh | säljaren budar på egen auktion, 100 | 403 | **201** (2/12) → 403 + "Du kan inte buda på din egen auktion." (16/12) | ✅ Fixad | Integration + API (TF-B10) |
| TF-B11 | Ogiltig body | Neg | `{ "amount": "abc" }` | 400 | **500** (2/12) → 400 efter fix i #22 (14/12) | ✅ Fixad i #22 | API (manuellt omtest) |
| TF-B12 | Ogiltig body | Neg | trasig JSON (`abc` utan citattecken) | 400 | **500** (2/12) → 400 efter fix i #22 (14/12) | ✅ Fixad i #22 | API (manuellt omtest) |
| TF-B13 | Ogiltig body | Neg | helt tom body | 400 | **500** (2/12) → 400 efter fix i #22 (14/12) | ✅ Fixad i #22 | API (manuellt omtest) |
| TF-B14a | R3 minst startpris | GV | första bud 99,99 på startpris 100 | 400 "Beloppet måste vara minst startpriset." | 400 (15/12) | ✅ Fixad | Enhet + integration + API |
| TF-B14b | R3 minst startpris | GV | första bud exakt 100 på startpris 100 | 201 | 201 (15/12) | ✅ Fixad | Enhet + integration + API |
| TF-B14c | R3 giltigt startpris | EK ogiltig | `POST /api/auctions` med startpris −1 | 400 | 400 (15/12) | ✅ Fixad | API |
| TF-B14d | R3 giltigt startpris | EK ogiltig | `POST /api/auctions` med startpris 10,555 | 400 | 400 (15/12) | ✅ Fixad | API |
| TF-B15 | R6 sluttid | EK ogiltig | bud högsta + 1 på avslutad seed-auktion 111 | 400 | 201 (3/12) → **400 efter fix i #9** (5/12) | ✅ Fixad | API (pm.test, rött → grönt) |
| TF-B16 ("Mina bud visar auktionen") | Se auktioner man har budat på | Beh | inloggad budgivare → `GET /api/auctions/bidded` | 200, auktionen från TF-B1 finns i listan | 200 (CI, 16/12) | ✅ | API |
| TF-B17 ("Mina bud utloggad") | Inloggning krävs | Beh | utloggad → `GET /api/auctions/bidded` | 401 "Du behöver vara inloggad." | 401 (CI, 16/12) | ✅ | API |

### Starttid (S1–S5)

Ligger i mappen *Testfall bud* i Postman, eftersom TF-ST7 är ett bud. TF-ST1–TF-ST6 körs som säljare, TF-ST7 som budgivare.

| ID | Regel | Teknik | Testdata | Förväntat | Faktiskt | Status | Automatiseras som |
|---|---|---|---|---|---|---|---|
| TF-ST1 ("Skapa auktion med starttid") | S1 starttid sparas | EK giltig | `POST /api/auctions`, start om 1 dag, slut om 3 dagar | 201, `startTime` är samma tidpunkt som skickades | 201 (16/12) | ✅ | Enhet + integration + API |
| TF-ST2 ("Starttid samma som sluttid") | S2 start före slut | GV | `POST /api/auctions`, start = slut | 400 "Starttiden måste vara före sluttiden." | 400 (16/12) | ✅ | Enhet + API |
| TF-ST3 ("Visa ej påbörjad auktion") | S5 | EK | `GET /api/auctions/{id}` på auktionen från TF-ST1 | 200, rätt `startTime`, `started: false` | 200 (16/12) | ✅ | API |
| TF-ST4 ("Visa auktion utan starttid") | S1, S5 | EK | `GET /api/auctions/{id}` på en auktion utan starttid | 200, `startTime: null`, `started: true` | 200 (16/12) | ✅ | Integration (`startTime`) + API |
| TF-ST5 ("Ej påbörjad visas inte som aktiv") | S4 | EK ogiltig | `GET /api/auctions?status=active` | 200, auktionen från TF-ST1 är inte med | 200 (16/12) | ✅ | Integration + API |
| TF-ST6 ("Ej påbörjad visas bland egna auktioner") | S4, L10 | EK giltig | `GET /api/auctions?seller=me` | 200, auktionen från TF-ST1 är med | 200 (16/12) | ✅ | API |
| TF-ST7 ("Bud före starttiden") | S3 | Neg | bud 100 på auktionen från TF-ST1 | 400 "Auktionen har inte startat än." | 400 (16/12) | ✅ | Integration + API |

## Spår: från charter till automatiserat test

| Observation i C1 | Blev testfall | Automatiserat test |
|---|---|---|
| #6 bud 0 → 400 | TF-B2 | `BidRulesTest.Validate_ReturnsError_WhenAmountIsZeroOrNegative` + `pm.test` (finns) |
| #9–11 R4 med gränsvärden | TF-B5, TF-B6, TF-B7 | `BidRulesTest` R4-testerna + `pm.test` (finns) |
| #19 säljaren kan buda på egen auktion | TF-B10 | `BidRepositoryTest.Create_SellerBidsOnOwnAuction_IsRejected` + `pm.test` (finns). Fixat i #44 (201 → 403), kontrollen ligger i `BidRepository` |
| #16–17 ogiltig body → 500 | TF-B11, TF-B12, TF-B13 | Fixat i #22 (500 → 400). Omtestat manuellt i Postman 14/12. Saknar fortfarande test i samlingen (kontrollerat 17/12) |
| #20 startpris saknas | TF-B14a–d | `BidRulesTest` R3-testerna, `BidRepositoryTest` R3-testerna (a och b) + `pm.test` (a–d, finns) |

## Val av testnivå och motivering

Princip (Idas testplan): välj den **lägsta** nivå som fortfarande kan upptäcka felet. Lägre nivå = snabbare och stabilare, men varje nivå bevisar något de andra inte gör.

| Testfall | Nivå | Varför |
|---|---|---|
| TF-B2–B7 (R1, R2, R4) | **Enhet + API** | Enhetstestet visar att regeln räknar rätt, snabbt och utan databas. Men R4 visade 29/11 att alla enhetstester kan vara gröna medan API:et ändå släpper igenom felet (`BidRepository` skickade inte med högsta budet). Därför behövs också ett API-test som visar att regeln **används**. |
| TF-B10 (R5) | **Integration + API** | Tydligaste exemplet: i C1 fick säljaren buda på sin egen auktion (201). Felet satt i kopplingen mellan endpoint och regel, och den syns bara när hela kedjan körs. Integrationstestet `Create_SellerBidsOnOwnAuction_IsRejected` och TF-B10 i Postman täcker det. |
| TF-B8 (401), TF-B9 (404) | **API** | Handlar om session och om auktionen finns i databasen. Ingen egen regel att enhetstesta, felet kan bara uppstå i hela kedjan HTTP → endpoint → databas. |
| TF-B11–B13 (ogiltig body) | **API** | Felet uppstår när JSON tolkas, **innan** vår kod körs. Det går inte att skriva ett enhetstest för det. |
| TF-B14a–d (R3) | **Enhet, integration och API** | Blockerad till 15/12 eftersom databasen saknade startpris (paritetsfynd 1/12). Nu finns `start_price`, och regeln testas på alla tre nivåerna (a och b). Ett ogiltigt startpris (c och d) stoppas i endpointen och testas bara via API:et. |
| TF-B15 (R6) | **Integration + API** | Tidsberoende: testet behöver en auktion vars sluttid passerat. API-testet använder auktion 111 i CI-datan. Integrationstestet `Create_EndedAuction_IsRejected` flyttar själv sluttiden bakåt. |

### Varför inte bara API-tester?
API-tester är långsammare och kräver att API och databas är igång. När ett API-test blir rött vet man inte direkt **var** felet sitter. Ett rött enhetstest pekar ut regeln direkt. Båda behövs: enhetstestet säger **vad** som är fel, API-testet säger **att** det är fel för användaren.

### Varför inte bara enhetstester?
R4 (29/11), lösenordet (30/11) och R5 (2/12) visar samma sak tre gånger: regeln var rätt och testad, men API:et använde den inte. Ett enhetstest kan aldrig upptäcka det.

## Öppna frågor

- Ska man få buda över sitt eget högsta bud? (C1 #12, idag tillåtet, står inte i `regler.md`)
- ~~När läggs `start_price` till i `auctions`?~~ Tillagd 15/12 (feat/r3-startpris).
- Ska `{ }` (amount saknas) ge ett eget meddelande, t.ex. "Amount is required"? (C1 #17b)
- ~~R4-meddelandet saknar punkt i slutet (C1 #13).~~ Löst i #30 (15/12).

### Tillägg 17/12: testmanuset stämmer med Postman (Trello #23)
- **Varför:** Postman-samlingen hade fått nya tester som inte fanns i testmanuset, och spår-tabellen var inaktuell. Postman-samlingen i repot och koden är facit. Postman-jobbet i CI är grönt på `main` `61d00ac`.
- **Nytt:** TF-B16, TF-B17 och TF-ST1–TF-ST7. TF-B14 är uppdelad i a–d som i Postman.
- **Rättat:** spår-tabellen för TF-B2, TF-B5–B7, TF-B10 och TF-B14, och testnivån för TF-B15.
- **Belopp i Postman:** TF-B1, TF-B5–B7 och TF-B15 räknar ut beloppet från högsta budet (+1, +0, +0,99 och så vidare). Beloppen i tabellen är från de manuella testerna.
- **Kvar:** TF-B11–B13 (ogiltig body) saknar test i Postman.
