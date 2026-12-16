# Testmanus – Bud

Område: lägga bud (`POST /api/auctions/{id}/bids`).
Regler: R1–R6 i `docs/regler.md`.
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
| TF-B9 | Auktionen finns | Neg | auktion 9999, 100 | 404 | 404 (2/12) | ✅ | API |
| TF-B10 | R5 inte egen auktion | Beh | säljaren budar på egen auktion, 100 | 403 | **201** (2/12) → 403 + "Du kan inte buda på din egen auktion." (16/12) | ✅ Fixad | Integration + API (TF-B10) |
| TF-B11 | Ogiltig body | Neg | `{ "amount": "abc" }` | 400 | **500** (2/12) → 400 efter fix i #22 (14/12) | ✅ Fixad i #22 | API (manuellt omtest) |
| TF-B12 | Ogiltig body | Neg | trasig JSON (`abc` utan citattecken) | 400 | **500** (2/12) → 400 efter fix i #22 (14/12) | ✅ Fixad i #22 | API (manuellt omtest) |
| TF-B13 | Ogiltig body | Neg | helt tom body | 400 | **500** (2/12) → 400 efter fix i #22 (14/12) | ✅ Fixad i #22 | API (manuellt omtest) |
| TF-B14 | R3 minst startpris | GV | a) 99,99 på startpris 100 b) exakt 100 c) startpris −1 d) startpris 10,555 | a) 400 b) 201 c) 400 d) 400 | a) 400 b) 201 c) 400 d) 400 (15/12) | ✅ Fixad | Enhet + integration + API (TF-B14a–d) |
| TF-B15 | R6 sluttid | EK ogiltig | bud högsta + 1 på avslutad seed-auktion 111 | 400 | 201 (3/12) → **400 efter fix i #9** (5/12) | ✅ Fixad | API (pm.test, rött → grönt) |

## Spår: från charter till automatiserat test

| Observation i C1 | Blev testfall | Automatiserat test |
|---|---|---|
| #6 bud 0 → 400 | TF-B2 | `BidRulesTest.Validate_ReturnsError_WhenAmountIsZeroOrNegative` (finns) + `pm.test` (ska göras) |
| #9–11 R4 med gränsvärden | TF-B5, TF-B6, TF-B7 | `BidRulesTest` R4-testerna (finns) + `pm.test` (ska göras) |
| #19 säljaren kan buda på egen auktion | TF-B10 | `BidRulesTest.IsOwnAuction_*` (finns på `feature/budregler-tdd`) + API-test som först ska vara **rött** (201), sedan grönt (403) efter att `IsOwnAuction` kopplats in i `BidEndpoints` |
| #16–17 ogiltig body → 500 | TF-B11, TF-B12, TF-B13 | Fixat i #22 (500 → 400). Omtestat manuellt i Postman 14/12. Inte inlagt i collection än |
| #20 startpris saknas | TF-B14 | `BidRulesTest` R3-testerna (finns på `feature/budregler-tdd`). API-test väntar på `start_price` |

## Val av testnivå och motivering

Princip (Idas testplan): välj den **lägsta** nivå som fortfarande kan upptäcka felet. Lägre nivå = snabbare och stabilare, men varje nivå bevisar något de andra inte gör.

| Testfall | Nivå | Varför |
|---|---|---|
| TF-B2–B7 (R1, R2, R4) | **Enhet + API** | Enhetstestet visar att regeln räknar rätt, snabbt och utan databas. Men R4 visade 29/11 att alla enhetstester kan vara gröna medan API:et ändå släpper igenom felet (`BidRepository` skickade inte med högsta budet). Därför behövs också ett API-test som visar att regeln **används**. |
| TF-B10 (R5) | **Integration + API** | Tydligaste exemplet: i C1 fick säljaren buda på sin egen auktion (201). Felet satt i kopplingen mellan endpoint och regel, och den syns bara när hela kedjan körs. Integrationstestet `Create_SellerBidsOnOwnAuction_IsRejected` och TF-B10 i Postman täcker det. |
| TF-B8 (401), TF-B9 (404) | **API** | Handlar om session och om auktionen finns i databasen. Ingen egen regel att enhetstesta, felet kan bara uppstå i hela kedjan HTTP → endpoint → databas. |
| TF-B11–B13 (ogiltig body) | **API** | Felet uppstår när JSON tolkas, **innan** vår kod körs. Det går inte att skriva ett enhetstest för det. |
| TF-B14 (R3) | **Enhet, integration och API** | Blockerad till 15/12 eftersom databasen saknade startpris (paritetsfynd 1/12). Nu finns `start_price`, och regeln testas på alla tre nivåerna. |
| TF-B15 (R6) | **Integration eller manuellt** | Tidsberoende: testet behöver en auktion vars sluttid passerat. Kräver känd testdata (seed) eller att tiden kan styras. Manuellt tills dess. |

### Varför inte bara API-tester?
API-tester är långsammare och kräver att API och databas är igång. När ett API-test blir rött vet man inte direkt **var** felet sitter. Ett rött enhetstest pekar ut regeln direkt. Båda behövs: enhetstestet säger **vad** som är fel, API-testet säger **att** det är fel för användaren.

### Varför inte bara enhetstester?
R4 (29/11), lösenordet (30/11) och R5 (2/12) visar samma sak tre gånger: regeln var rätt och testad, men API:et använde den inte. Ett enhetstest kan aldrig upptäcka det.

## Öppna frågor

- Ska man få buda över sitt eget högsta bud? (C1 #12, idag tillåtet, står inte i `regler.md`)
- ~~När läggs `start_price` till i `auctions`?~~ Tillagd 15/12 (feat/r3-startpris).
- Ska `{ }` (amount saknas) ge ett eget meddelande, t.ex. "Amount is required"? (C1 #17b)
- ~~R4-meddelandet saknar punkt i slutet (C1 #13).~~ Löst i #30 (15/12).
