# Auktionsregler – grupp MAGI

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
| R3 | Första budet måste vara minst startpriset | startpris − 0,01 nekas, startpris godkänns | ⬜ |
| R4 | Ett nytt bud måste vara minst 1 kr högre än högsta budet | +0,99 nekas, +1,00 godkänns | ⬜ |
| R5 | Säljaren får inte buda på sin egen auktion | – | ⬜ |
| R6 | Bud nekas när sluttiden är nådd | 1 sekund före godkänns, exakt sluttid nekas | ⬜ |

## Regler för att skapa en auktion
Gäller `POST /api/auctions`. Reglerna kontrolleras i `AuctionRules` och testas i `AuctionRulesTest.cs`. Bakgrund och testresultat finns i [Testloggar/C4a.md](Testloggar/C4a.md).

| Id | Regel | Gränsvärden att testa | Status |
|---|---|---|---|
| A1 | Namnet ska vara 1–200 tecken efter att mellanslag runt om tagits bort | tomt, bara mellanslag och 201 tecken nekas. 1 och 200 tecken godkänns | ✅ Fanns redan |
| A2 | Sluttiden ska ligga i framtiden | precis nu nekas, 1 sekund sedan nekas | ✅ Fanns redan |
| A3 | Auktionen ska pågå i minst 1 dag | 1 dag minus 1 sekund nekas, exakt 1 dag godkänns | 🟡 Beslutad 2026-12-08 (C4a-3). Klar i `AuctionRules`, används inte av endpointen än |
| A4 | Auktionen får pågå i högst 1 månad (kalendermånad) | exakt 1 månad godkänns, 1 månad plus 1 sekund nekas. Från 31 januari är gränsen 28 februari | 🟡 Beslutad 2026-12-08 (C4a-4). Klar i `AuctionRules`, används inte av endpointen än |
| A5 | Sluttiden får inte vara före år 1000 | år 999 nekas | ✅ Fanns redan. Kontrolleras före A2, annars nås den aldrig. Beslutat 2026-12-09, fråga 19 i C4a |

Man måste vara inloggad för att skapa en auktion, se Behörighet.

## Auktionens tillstånd
Ej påbörjad → Aktiv → Avslutad. En admin kan avbryta en aktiv auktion (→ Avbruten).
Bud tillåts bara när auktionen är **Aktiv**.

## Resultat
- Vinnaren är den med högsta giltiga bud när sluttiden har passerats.
- Inga bud betyder ingen vinnare.

## Behörighet
- Man måste vara inloggad för att skapa auktioner och lägga bud (annars 401).
- Bara admin får avbryta en auktion (annars 403).