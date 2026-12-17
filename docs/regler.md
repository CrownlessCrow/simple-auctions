# Auktionsregler – grupp MAGI

Tjänsten är en auktionstjänst för musikinstrument och musiktillbehör.

## Auktionstyp
Rekommenderat **engelsk auktion (stigande)**. Budgivarna höjer öppet, och det högsta giltiga budet vinner när tiden går ut. 


**Väntar på gruppens godkännande**




### Varför engelsk auktion?
- **Effektivitet:** Den befintliga koden är redan byggd som en engelsk auktion. Vi bygger vidare i stället för att bygga om.
- **Kvalitet:** Tydliga regler med mätbara gränsvärden gör att varje regel kan testas grundligt.
- **Säkerhet:** Buden är öppna, så det finns ingen hemlig data som kan läcka.

### Bortvalda alternativ
| Typ | Varför vi valde bort den |
|---|---|
| Holländsk | Priset måste sänkas automatiskt över tid, vilket ger mer komplex logik |
| Förseglat bud / Vickrey | Bud måste döljas för andra, vilket ger en större säkerhetsrisk |
| Omvänd | Vänder på hela modellen och kräver omskrivning av koden |
| Köp nu / förlängning | Bygger på engelsk auktion. Kan läggas till senare om tid finns |

## Budregler
| Id | Regel | Gränsvärden att testa | Status |
|---|---|---|---|
| R1 | Ett bud måste vara större än 0 | 0 nekas, 0,01 godkänns | ✅ Klar |
| R2 | Högst två decimaler | 100,01 godkänns, 100,001 nekas | ✅ Fanns redan |
| R3 | Första budet måste vara minst startpriset | startpris − 0,01 nekas, startpris godkänns | ✅ Klar 15/12 (kolumn `start_price`, standard 0). Tester: `BidRulesTest` R3, `BidRepositoryTest.Create_FirstBidBelowStartPrice_IsRejected` / `…ExactlyStartPrice_IsAccepted`, TF-B14a–d |
| R4 | Ett nytt bud måste vara minst 1 kr högre än högsta budet | +0,99 nekas, +1,00 godkänns | ✅ Rättad 29/11 (BidRepository hämtar högsta budet). Tester: `BidRulesTest`, `BidRepositoryTest.Create_BidNotOneKrHigher_IsRejected`, TF-B5–B7. Samtidiga bud skyddas med `FOR UPDATE` (C5, PR #36) |
| R5 | Säljaren får inte buda på sin egen auktion | – | ✅ Rättad 15/12 (403). Tester: `BidRepositoryTest.Create_SellerBidsOnOwnAuction_IsRejected`, TF-B10 |
| R6 | Bud nekas när sluttiden är nådd | 1 sekund före godkänns, exakt sluttid nekas | ✅ Rättad i #9 (5/12). Tester: `BidRepositoryTest.Create_EndedAuction_IsRejected`, TF-B15 |
| R7 | En köpare får inte buda över sitt eget ledande bud | – | ⛔ Inte implementerad. Gruppen har beslutat att inte bygga den före inlämningen 18/12. Se risk 18 i [Kvarvarande-risker.md](Kvarvarande-risker.md) |

## Regler för att skapa en auktion
Gäller `POST /api/auctions`. Endpointen har egna kontroller i `AuctionEndpoints` och anropar inte `AuctionRules.Validate`. Reglerna finns också i `AuctionRules` och testas i `AuctionRulesTest.cs`. Bakgrund och testresultat finns i [Testloggar/C4a.md](Testloggar/C4a.md).

| Id | Regel | Gränsvärden att testa | Status |
|---|---|---|---|
| A1 | Namnet ska vara 1–200 tecken efter att mellanslag runt om tagits bort | tomt, bara mellanslag och 201 tecken nekas. 1 och 200 tecken godkänns | ✅ Fanns redan |
| A2 | Sluttiden ska ligga i framtiden | precis nu nekas, 1 sekund sedan nekas | ✅ Fanns redan |
| A3 | Auktionen ska pågå i minst 1 dag | 1 dag minus 1 sekund nekas, exakt 1 dag godkänns | 🟡 Beslutad 2026-12-08 (C4a-3). Klar i `AuctionRules`, används inte av endpointen än |
| A4 | Auktionen får pågå i högst 1 månad (kalendermånad) | exakt 1 månad godkänns, 1 månad plus 1 sekund nekas. Från 29–31 januari är gränsen sista dagen i februari (28 februari, eller 29 februari vid skottår) | 🟡 Beslutad 2026-12-08 (C4a-4). Klar i `AuctionRules`, används inte av endpointen än |
| A5 | Sluttiden får inte vara före år 1000 | år 999 nekas | ✅ Fanns redan. Kontrolleras före A2 i `AuctionRules`. Beslutad 2026-12-16: regeln behålls som den är, som ett extra skydd (fråga 19 i C4a) |
| A6 | Beskrivningen är frivillig och får vara högst 1000 tecken (mellanslag runt om tas bort). Bara mellanslag räknas som ingen beskrivning (null) | 1000 tecken godkänns, 1001 nekas (400) | ✅ Klar 16/12. Tester: `AuctionRepositoryTest.Create_WithDescription_*` / `Create_WithoutDescription_*`, TF-C4a9–11 |

Man måste vara inloggad för att skapa en auktion, se Behörighet.

## Starttid
En auktion kan få en starttid med `startTime` i `POST /api/auctions`. Byggd 2026-12-16 på `feat/starttid`. Postman-testerna TF-ST1–TF-ST7 ligger i mappen *Testfall bud*.

| Id | Regel | Att testa | Status |
|---|---|---|---|
| S1 | Starttiden är valfri. Utan starttid startar auktionen direkt. En starttid som redan har passerat godkänns, och auktionen räknas då som startad. Starttiden lagras i UTC i kolumnen `start_time`, där `NULL` betyder att auktionen startar direkt | Med starttid: samma tidpunkt sparas, i UTC. Utan: `startTime` är `null` | ✅ Klar. Tester: `ValidateStartTime_NoStartTime_ReturnsNull`, `Create_WithStartTime_StartTimeIsSavedInUtc`, `Create_WithoutStartTime_StartTimeIsNull`, TF-ST1 |
| S2 | Starttiden måste vara före sluttiden, annars 400 med "Starttiden måste vara före sluttiden." | 1 sekund före godkänns, exakt samma tid nekas, 1 timme efter nekas | ✅ Klar. Tester: `ValidateStartTime_OneSecondBeforeEnd_ReturnsNull`, `ValidateStartTime_StartEqualsEnd_ReturnsError`, `ValidateStartTime_StartAfterEnd_ReturnsError`, TF-ST2 |
| S3 | Bud före starttiden nekas med 400 och "Auktionen har inte startat än." | Auktion som startar i morgon: budet nekas och inget sparas | ✅ Klar. Tester: `BidRepositoryTest.Create_AuctionNotStarted_IsRejected`, TF-ST7 |
| S4 | `?status=active` visar inte auktioner som inte har startat (se L2). De syns i hela listan och i `?seller=me` | En utan starttid och en som har startat är med, en som startar i morgon är inte med | ✅ Klar. Tester: `GetAll_ActiveOnly_ExcludesNotStartedAuctions`, TF-ST5, TF-ST6 |
| S5 | `GET /api/auctions/{id}` visar `startTime` och `started` (true eller false) | Startar i morgon: `started` är `false`. Utan starttid: `startTime` är `null` och `started` är `true` | ✅ Klar. Tester: TF-ST3 och TF-ST4 i Postman, körs i CI |

A3 och A4 räknar auktionens längd från nu, inte från starttiden. De används inte av endpointen än.

## Lista auktioner
Gäller `GET /api/auctions`. Bakgrund och testresultat finns i [Testloggar/C7.md](Testloggar/C7.md).

| Id | Regel | Att testa | Status |
|---|---|---|---|
| L1 | Listan utan parameter visar alla auktioner, även avslutade | Både pågående och avslutade finns med | ✅ Fanns redan |
| L2 | Det finns en lista med bara aktiva auktioner, `?status=active`. Aktiv betyder att auktionen har startat (S4), att sluttiden ligger efter nu och att auktionen inte är avbruten. Stora och små bokstäver spelar ingen roll. Ett tomt eller saknat `status` visar alla auktioner. Ett okänt värde, eller två `status`-värden, ger 400 Bad Request med ett meddelande | En auktion som slutade för 1 sekund sedan, eller slutar exakt nu, är inte med. En som slutar om 1 sekund är med. `?status=Active` ger samma lista som `?status=active`, `?status=` ger alla, och `?status=ended` ger 400 | ✅ Byggd i PR #32. Beslutad 2026-12-09 (fråga 11, fynd C7-1). Att avbrutna auktioner inte är med är beslutat 2026-12-15 (fråga 21) och byggt (`cancelled = 0` i `GetAll`). ✅ Avbrutna och ej startade utesluts, test C7-03 i Postman (2026-12-17). Test: C7-01b och C7-03 i Postman, `TryParseStatus_ReturnsTrue_WhenStatusIsAllowed`, `TryParseStatus_ReturnsFalse_WhenStatusIsUnknown`, `GetAll_ActiveOnly_ReturnsOnlyAuctionsEndingAfterNow`, `GetAll_ActiveOnly_ExcludesNotStartedAuctions` |
| L3 | Auktioner har en kategori, och listan kan filtreras på kategori, `?category=` | Bara auktioner i den valda kategorin visas | ⛔ Byggs inte. Gruppbeslut 2026-12-14 (14/12): filtrering på kategori byggs inte. Det är en känd begränsning: auktioner har ingen kategori i databasen eller API:et, och `?category=` finns inte. Tidigare delbeslut 2026-12-09 (fråga 16, C7-5) gäller inte längre. C7-04 kördes manuellt i Postman och var rött med avsikt. Det är inte automatiserat i CI och finns inte i samlingen i repot, eftersom det beskriver en funktion som inte finns |
| L4 | Sortering på namn, `?sort=name`, följer svenskt alfabet: Å, Ä och Ö kommer efter Z, i den ordningen | Namn som börjar på Å, Ä och Ö kommer sist | ✅ Byggd i PR #4 (`utf8mb4_sv_0900_ai_ci`). Beslutad 2026-12-09 (bugg C7-3). Test: C7-09 i Postman, `GetAll_SortByName_FollowsSwedishAlphabet` |
| L5 | Auktioner med samma sluttid sorteras på id, lägst först, när listan sorteras på sluttid | Auktion 6, 7 och 9 i seed-datan har samma sluttid och ska komma i ordningen 6, 7, 9 | ✅ Byggd i PR #4. Beslutad 2026-12-09 (C7-4). Test: C7-10 i Postman, `GetAll_SortByEndTime_EarliestFirstAndSameEndTimeById` |
| L6 | Stora och små bokstäver spelar ingen roll i `sort`: `Name` och `NAME` sorterar som `name`, och `endtime` som `endTime` | `?sort=Name` ger samma ordning som `?sort=name` | ✅ Byggd i PR #4. Beslutad 2026-12-09 (fråga 15, C7-2). Test: C7-11 och C7-12 i Postman, `TryParseSort_ReturnsTrue_WhenSortIsAllowed` |
| L7 | Ett okänt värde i `sort` ger 400 Bad Request med ett meddelande om vilka värden som är tillåtna. Gäller till exempel `hack`, `end_time` och två `sort`-värden | `?sort=hack` ger 400 och ett `message`, aldrig 500 | ✅ Byggd i PR #4. Beslutad 2026-12-09 (fråga 15, C7-2). Test: C7-13, C7-14, C7-16 och C7-18 i Postman, `TryParseSort_ReturnsFalse_WhenSortIsUnknown` |
| L8 | Ett tomt eller saknat `sort` betyder ingen sortering, och listan kommer i id-ordning | `?sort=` ger 200 och samma ordning som utan `sort` | ✅ Fungerar redan. Beslutad 2026-12-09 (fråga 15). Test i Postman, C7-15 |
| L9 | Sortering på sluttid är bara stigande: den auktion som går ut först kommer överst. Det finns ingen fallande ordning | `?sort=endTime` ger tidigaste sluttid först | ✅ Fungerar i `feature-listning`. Beslutad 2026-12-09 (fråga 18). Test: C7-10 i Postman (körs i CI). C7-19 kördes manuellt i Postman och är inte automatiserat i CI |
| L10 | En inloggad användare ser sina egna auktioner med `GET /api/auctions?seller=me`. Egna betyder att användaren är säljare. Både pågående och avslutade är med, andras auktioner är inte med | A har en egen auktion och B har en: A ser bara sin egen. A:s avslutade auktion är med. Utan egna auktioner blir svaret 200 och `[]`. Ej inloggad ger 401 och ett `message` | ✅ Byggd i PR #45. Beslutad 2026-12-14. Test: TryParseSeller_ReturnsTrue_WhenSellerIsAllowed, TryParseSeller_ReturnsFalse_WhenSellerIsUnknown, GetAll_WithSellerId_ReturnsOnlyThatSellersAuctions, TF-Egna-1–3 i Postman |
| L11 | `seller` följer samma principer som `sort`: stora och små bokstäver spelar ingen roll (`ME` = `me`, jfr L6), ett tomt `seller` betyder inget filter (jfr L8), och alla andra värden ger 400 Bad Request med ett meddelande om att bara `me` är tillåtet (jfr L7) | `?seller=ME` ger samma svar som `?seller=me`. `?seller=` ger hela listan. `?seller=5` och `?seller=hack` ger 400 och ett `message`, aldrig 500 | ✅ Byggd i PR #45. Beslutad 2026-12-14. Test: TryParseSeller_ReturnsTrue_WhenSellerIsAllowed, TryParseSeller_ReturnsFalse_WhenSellerIsUnknown, GetAll_WithSellerId_ReturnsOnlyThatSellersAuctions, TF-Egna-4–7 i Postman |
| L12 | Sortering på pris, `?sort=price`. Pris betyder aktuellt pris: högsta budet, eller startpriset om auktionen saknar bud. Billigast först (stigande, jfr L9). Vid lika pris kommer lägst id först (jfr L5). Stora och små bokstäver spelar ingen roll (jfr L6) | Auktion med startpris 500 utan bud kommer före auktion med startpris 100 och bud 600. Lika pris sorteras på id | ✅ Byggd 16/12 (TDD). Test: TryParseSort_ReturnsTrue_WhenSortIsAllowed, GetAll_SortByPrice_CheapestFirstUsingHighestBidOrStartPrice. C7-21–22 i Postman (körs i CI) visar att `PRICE` ger samma ordning som `price`. Själva prisordningen testas bara i xUnit, eftersom svaret inte innehåller aktuellt pris. |
| L13 | Sortering på budstatus, `?sort=bids`. Budstatus betyder antal bud. Flest bud först (populärast överst), auktioner utan bud sist. Vid lika antal kommer lägst id först (jfr L5). Stora och små bokstäver spelar ingen roll (jfr L6) | Auktion med 2 bud kommer före auktion med 1 bud, som kommer före auktion utan bud. Lika antal sorteras på id | ✅ Byggd 16/12 (TDD). Test: TryParseSort_ReturnsTrue_WhenSortIsAllowed, GetAll_SortByBids_MostBidsFirstAndSameCountById, C7-23–24 i Postman (körs i CI) visar att `BIDS` ger samma ordning som `bids`. Själva budordningen testas bara i xUnit, eftersom svaret inte innehåller antal bud. |

Listan är öppen för alla, även utan inloggning.

**Beslut 2026-12-16: sortering på pris och budstatus byggs inte nu.** Vi avvaktar, eftersom uppgiften bara nämner pris och budstatus som exempel på faktorer. Listan kan sorteras på namn och sluttid (L4–L9). Se fråga 16 i [C7](Testloggar/C7.md).

**Beslut 2026-12-17: sortering på pris och budstatus byggs ändå (#59).** Vi ändrade oss eftersom Trello #45 räknade det som G-krav och det gick att bygga utan databasändring. Nu täcker listan alla tre exempel i uppgiften (tidpunkter, pris, budgivningsstatus). Se L12 och L13 ovan och fråga 16 i [C7](Testloggar/C7.md).

## Auktionens tillstånd
Ej påbörjad → Aktiv → Avslutad. En admin kan avbryta en auktion som inte är avslutad (→ Avbruten), även en ej påbörjad.
Bud tillåts bara när auktionen är **Aktiv**.

En auktion med en starttid i framtiden är Ej påbörjad tills starttiden nås. Utan starttid är den aktiv direkt när den skapas. Den avslutas när sluttiden nås. Tillståndet härleds från starttiden, sluttiden och fältet `cancelled`, det lagras inte separat. Säljaren ser sina ej påbörjade auktioner med `?seller=me` (L10), vilket uppfyller kravet i uppgiften "Se egna auktioner, inklusive ej påbörjade".

## Resultat
- Vinnaren är den med högsta giltiga bud när sluttiden har passerats.
- Inga bud betyder ingen vinnare.
- Två bud kan aldrig vara lika höga (R4: nästa bud måste vara minst 1 kr högre). Vid samtidiga bud låses auktionen (`FOR UPDATE`), så det bud som når databasen först godkänns och det andra nekas (C5-1, rättat i #36). Det finns därför alltid bara en vinnare. Ordningen bestäms av serverns tid, inte av när köparen klickade, eftersom klientens tid kan förfalskas.

**Exempel:** högsta bud är 90 kr och två köpare budar 100 kr samtidigt.

```
A klickar först, men har långsamt nätverk → når servern efter 80 ms
B klickar sist, men har snabbt nätverk    → når servern efter 30 ms ✅ vinner
A: 100 kr är inte minst 1 kr högre än 100 → 400 nekas
```

Servern använder sin egen tid, eftersom klientens tid kan förfalskas. Test: `Create_TenSameBidsAtTheSameTime_OnlyOneIsSaved`.
## Behörighet
- Man måste vara inloggad för att skapa auktioner och lägga bud (annars 401).
- Svaret 401 när man inte är inloggad ska ha ett felmeddelande, ett icke-tomt message-fält i JSON-svaret (gruppens beslut 2026-12-09). Testas av TF-C4a6 (skapa auktion) och TF-B8 (lägga bud). Beslutat 15/12: misslyckad inloggning (TF-L2 och TF-L3) ger 401 med meddelandet "Fel e-post eller lösenord."
- **Inloggning med e-post (beslut 2026-12-17):** Uppgiften säger användarnamn och lösenord. Vi använder e-post som unikt inloggningsnamn, eftersom startrepot redan gjorde det. Läraren har godkänt avsteget.
- Bara admin får avbryta en auktion (annars 403).