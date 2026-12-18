# Testplan – inledande testning

Dec 1, 2026 · @Ida · uppdaterad 2 dec 2026 mot koden på `main` (`4cd2d41`) · status för C4a och automatiseringen uppdaterad 7 dec 2026 (Gry) · omstrukturerad efter projektuppgiftens fyra rubriker 17 dec 2026

> Ögonblicksbild. Huvuddelen beskriver läget 2026-12-07. Avsnitt med eget datum gäller det datumet. Aktuell status för reglerna finns i [docs/regler.md](regler.md). Testerna som körs i CI är Postman-filen och xUnit-projekten, se [README](../README.md).

## 1. Vad vi verifierar och risker

**Läget 17/12:** Vi verifierar att API:et följer reglerna i [regler.md](regler.md): budregler (R1–R6 är implementerade, R7 inte), att skapa auktion (A1–A6), starttid (S1–S5), lista auktioner (L1–L11, där kategori L3 inte byggs) samt auktionens tillstånd, resultat och behörighet. Riskerna är samlade i [Kvarvarande-risker.md](Kvarvarande-risker.md) (risk 1–18) och sammanfattade i riskmatrisen nedan. Inventeringen och hypoteserna under "Utgångsläge" är från 2–7/12.

### Utgångsläge (2–7/12)

Målet är att gruppen vet vad API:et faktiskt gör, inte vad vi tror att det gör, innan fler kodändringar görs. Testa mot `main` och skriv commit-id i varje testlogg, så att resultaten går att återskapa.

#### Inventering

API:et har 10 endpoints, och automatiserade tester finns i dag för `BidRules` (enhet), `UserRules` (enhet), `AuctionRules` (enhet) och tre integrationstester för `AuctionRepository` (`GetById` med okänt id, `Create` sparar auktionen, sluttid med tidszon läses tillbaka som samma tidpunkt i UTC). Kolumnen *Validering i koden* är vad som står i koden på `main`, inte vad som är verifierat. Fyll i *Utforskad* när ni har testat.

| Metod | URL | Inloggning | Validering i koden | Automatiska tester nu | Utforskad |
| --- | --- | --- | --- | --- | --- |
| POST | /api/users | Nej | E-post trimmas och görs till gemener (giltig, max 254), lösenord via `UserRules` (8–128, inte bara blanksteg), dubblett → 409. E-post kontrolleras före lösenord | `UserRulesTest` (enhet, bara lösenordet) | Bara som förberedelse (C4a, C5) |
| GET | /api/users/{id} | Ja | Bara egen användare, annars 403 | – | Delvis: C4b (403 för annan användare) |
| POST | /api/auth/login | Nej | E-post (trimmas, gemener) max 254, lösenord max 128, fel uppgifter → 401. Lyckad inloggning rensar gammal session | – | Bara som förberedelse (C4a, C5) |
| GET | /api/auth/login | Ja | Session krävs; 401 även om användaren i sessionen inte längre finns | – | Bara som förberedelse (C5) |
| DELETE | /api/auth/login | Nej | Rensar session och cookie, alltid 204 | – | Bara som förberedelse (C4a) |
| GET | /api/auctions | Nej | – (sorteras på `id`) | – | Nej, C7 ej påbörjad |
| GET | /api/auctions/{id} | Nej | 404 om okänd; räknar fram `ended` (`>=` sluttid), `currentPrice`, `winnerId` (bara när avslutad); buden sorteras högst först | – | Ja: C4b |
| POST | /api/auctions | Ja | Namn 1–200 tecken (trimmat), sluttid i framtiden, år ≥ 1000 | Postman TF-C4a1–TF-C4a5, påbörjat 7/12 (se C4a). Integration: `AuctionRepository.Create` (sparar, UTC), inte endpointen | Ja: C4a |
| GET | /api/auctions/{id}/bids | Nej | 404 om okänd auktion | – | Delvis: C4b (felaktigt id), C5 |
| POST | /api/auctions/{id}/bids | Ja | `BidRules`: > 0, max två decimaler, minst högsta bud + 1. Saknar: sluttid, säljare, startpris (se nedan) | `BidRulesTest` (enhet), `BidRepositoryTest` (integration) | Delvis: C4b, C5 |

##### Budreglerna R1–R6: spec, kod och test

Statusen i `regler.md` stämmer inte helt med koden. Det här är läget på `main`:

| Regel | Implementerad i koden | Enhetstest | Status i `regler.md` | Anmärkning |
| --- | --- | --- | --- | --- |
| R1 > 0 | Ja (`BidRules`) | Ja (0, −0,01, −100, 0,01, 100) | ✅ | Saknat `amount` i body blir 0 och ger samma fel |
| R2 max två decimaler | Ja (`BidRules`) | Bara giltigt fall (150,50) | ✅ | Ogiltigt fall (100,001) saknar enhetstest, bara testat manuellt (TF4) |
| R3 minst startpris | **Nej** | – | ⬜ | Det finns inget startpris i modellen, databasen eller API:et (README: "inga startpriser"). Regeln går inte att implementera utan ett beslut och en schemaändring |
| R4 minst +1 kr | Ja (`BidRules`) | Ja (lika, lägre, +0,99, +1, +50) | ⬜ | Dokumentet är efter, regeln är klar |
| R5 säljaren får inte buda | **Nej** | – | ⬜ | `BidRepository.Create` hämtar aldrig säljaren. Testmanus A7 förväntar 403 |
| R6 inga bud efter sluttid | **Nej** | – | ⬜ | Bud på avslutade auktioner (6–10) tas emot. Testmanus A8 förväntar 400 |

Mer som syns i koden och som charters bör pröva (hypoteser, inte verifierat):

- **Krock mellan bud (C5):** `BidRepository.Create` läser högsta budet och sparar sedan i två separata satser utan transaktion eller lås. Två bud på samma belopp samtidigt kan båda godkännas. **Bekräftat i C5 (C5-1), åtgärdat 5/12 (`7ced936`), integrationstest och mutationstest 15/12 (#36).**
- **Ordning:** budet sparas med serverns tid, men auktionens sluttid jämförs aldrig mot den (R6).
- **Tester på API-nivå:** `Program.cs` saknar `public partial class Program` och testprojektet saknar `Microsoft.AspNetCore.Mvc.Testing`. xUnit med testserver kräver därför först en liten ändring. Bara `IAuctionRepository` har ett interface, så `BidRepository` och `UserRepository` går inte att ersätta med NSubstitute i endpointtester utan ett nytt interface.
- **Död kod:** `UserEndpoints.cs` och `BidRules.cs` innehåller bortkommenterad gammal kod. Det påverkar inte beteendet, men notera det i C6.

Kvarvarande risker och begränsningar: se [docs/Kvarvarande-risker.md](Kvarvarande-risker.md).

### Riskmatris

Siffrorna är risknummer i [Kvarvarande-risker.md](Kvarvarande-risker.md), där detaljer och åtgärder finns. Prioritet = sannolikhet × konsekvens: 1–2 Låg, 3–4 Medel, 6–9 Hög. Risk 1 och 6 är åtgärdade och ingår inte.

| Sannolikhet ↓ / Konsekvens → | 1 Liten | 2 Märkbar | 3 Allvarlig |
| --- | --- | --- | --- |
| **3 Trolig** | 4, 13, 14, 18 | 2 | 8 |
| **2 Möjlig** | 5, 17 | 3, 9, 10, 11, 12, 15 | – |
| **1 Osannolik** | – | 7, 16 | – |

## 2. Tester och varför

**Läget 17/12:** Tre testnivåer används. Enhetstester i xUnit testar reglerna (Rules-klasserna i `SimpleAuctions/Rules`) och `UserService` med NSubstitute. Integrationstester i xUnit körs mot en testdatabas (se [integrationstester.md](integrationstester.md)) när felet bara syns med riktig data, till exempel SQL, tider i UTC och samtidiga bud. API-tester görs i Postman och körs med Newman i CI, och prövar statuskoder, inloggning och behörighet. xUnit med testserver (`Mvc.Testing`) används inte. Ny funktionalitet byggs med TDD, till exempel #45 (L10/L11), #44 (R5) och #54 (S1–S5).

Automatiserade testfall för C4a: se [Automatisering av C4a (7/12)](#automatisering-av-c4a-712).

### Utgångsläge (2–7/12)

#### Syfte och arbetsordning

1. **Inventera** – lista endpoints, regler och vad som redan är testat (avsnittet ovan, ca 30 min).
2. **Utforska** – kör charters i Postman, timeboxat 45–60 min per charter. Paren testar varandras delar.
3. **Skriv testmanus** – av det som är värt att upprepa, med mallen nedan.
4. **Välj nivå och automatisera** – avgör per testfall om det blir enhets-, integrations- eller API-test. Ny funktionalitet byggs med TDD.

#### Befintliga testfiler (från Inventering)

Tomma testfiler som redan finns: `AuctionApiTest`, `AuthApiTest`, `BidApiTest`, `BidRepositoryTest`, `UserApiTest` och `UserRepositoryTest` (den sista har en tom klass). `AuctionRepositoryTest` kräver miljövariabeln `TEST_AUCTION_DB`. Uppdatering 2026-12-18: de tomma filerna AuctionApiTest, AuthApiTest, BidApiTest och UserApiTest är borttagna. API-testerna görs i Postman och körs med Newman i CI.

#### Testcharters

Åtta charters täcker hela API:et. En charter är ett uppdrag, inte ett manus: *Utforska \<område> med \<resurser> för att upptäcka \<information>*. Kolumnen *Testas av* följer gruppens fördelning: Ida och Gry testar auktioner och sortering, Martin och Albin testar användare och bud. Grundkoden är given, så alla charters testar kod som ingen i gruppen har skrivit.

| ID | Charter | Testas av | Timebox |
| --- | --- | --- | --- |
| C1 | Utforska budläggning med pågående och avslutade seed-auktioner och flera inloggade användare, även säljaren, för att upptäcka vilka av R1–R6 som faktiskt upprätthålls. Förväntat enligt koden: R1, R2 och R4 upprätthålls, R5 och R6 inte, R3 kan inte testas (inget startpris) | Martin + Albin | 60 min |
| C2 | Utforska registrering med gränsvärden och ekvivalensklasser för lösenord och e-post för att upptäcka vad som släpps igenom | Martin + Albin | 45 min |
| C3 | Utforska inloggning, utloggning och sessionen med och utan cookie för att upptäcka var åtkomst ges eller nekas | Martin + Albin | 45 min |
| C4a | Utforska att skapa auktioner med olika namn, sluttider, tidszoner och med/utan inloggning för att upptäcka hur valideringen och behörigheten beter sig | Ida + Gry | 45 min |
| C4b | Utforska att visa en auktion före och efter sluttid, med inga, ett och flera bud, för att upptäcka hur ended, currentPrice och winnerId räknas fram | Ida + Gry | 45 min |
| C5 | Utforska samtidiga bud på samma auktion med Postman Runner eller två klienter för att upptäcka vad som händer när anrop krockar och hur auktionens resultat påverkas | Ida + Gry | 30 min |
| C6 | Utforska regler.md, README och testmanus.md mot koden för att upptäcka var dokumentation och kod säger olika saker. Redan hittat vid läsning, bekräfta och leta vidare: se listan nedan | Alla, var för sig | 30 min |
| C7 | Utforska listningen av auktioner (GET /api/auctions) med många, få och inga auktioner för att upptäcka i vilken ordning och form de kommer, som underlag för sorteringen. På `main` sorteras listan på `id` och det finns inget `sort`-parameter. Grenen `feature-listning` lägger till `?sort=name\|endTime` (okänt värde faller tillbaka på `id`), testa den efter merge | Ida + Gry | 45 min |

Fördelning (förslag, 2026-12-01): Ida + Gry ca 165 min (C4a, C4b, C5, C7), Martin + Albin ca 150 min (C1–C3), plus C6 för alla. C4b och C5 handlar om auktionens resultat, därför ligger de hos auktionsparet trots att de använder bud. Albin lämnade gruppen 11/12.

**Under varje session**, skriv en kort logg direkt (inte i efterhand):

- Datum, vem, commit, charter-ID
- Vad du provade (anrop + testdata)
- Observationer, märkta **Bugg**, **Fråga** (oklart krav) eller **Idé** (nytt testfall)
- Vad som ska bli testmanus eller automatiserat test

C5 och C6 är de som oftast ger stoff till VG-resonemang i rapporten: risker som är svåra att testa och paritet mellan specifikation, kod och tester.

#### Mall för testmanus

Återanvänd formatet i `docs/testmanus.md` (use case → förutsättningar → steg → testfallstabell), så blir alla manus lika. Lägg till tre kolumner som gör spårbarheten synlig: **Regel**, **Teknik** och **Automatiseras som**.

Varje manus börjar med:

- **Use case / område** och vilka regler (R-id) det täcker
- **Förutsättningar** – API igång, commit, databasens läge (seed körd?), inloggad som vem
- **Steg** – metod, URL, headers, body

Testfallstabell (exempel: lösenord). Id:n TF-PW1–TF-PW4 är bara ett exempel på formatet:

| ID | Regel | Teknik | Testdata | Förväntat | Faktiskt | Status | Automatiseras som |
| --- | --- | --- | --- | --- | --- | --- | --- |
| TF-PW1 | Lösenord 8–128 | Gränsvärde | 7 tecken |  |  |  |  |
| TF-PW2 | Lösenord 8–128 | Gränsvärde | 8 tecken |  |  |  |  |
| TF-PW3 | Lösenord 8–128 | Gränsvärde | 128 tecken |  |  |  |  |
| TF-PW4 | Lösenord 8–128 | Gränsvärde | 129 tecken |  |  |  |  |

#### Testnivåer

Välj den lägsta nivå som fortfarande kan upptäcka felet. Ju lägre nivå, desto snabbare och stabilare test – men varje nivå bevisar något de andra inte gör.

| Nivå | Vad den bevisar | Verktyg i projektet | Ett fall hör hit när… |
| --- | --- | --- | --- |
| Enhet | En regel räknar rätt isolerat | xUnit, `[Theory]`/`[InlineData]`, NSubstitute | regeln kan anropas utan databas och HTTP |
| Integration | Koden och databasen fungerar ihop (SQL, mappning, tider i UTC) | xUnit mot testdatabas (`TEST_AUCTION_DB`) | felet bara syns när riktig data läses eller skrivs |
| API | Hela kedjan HTTP → endpoint → regel → databas, med statuskoder och session | Postman + Chai (körs med Newman i CI), eller xUnit med testserver | det handlar om statuskod, inloggning, behörighet eller JSON-svar |
| Manuellt kvar | Svårt eller dyrt att automatisera | Testmanus | t.ex. tidsberoende eller samtidighet, tills ni hittat ett sätt |

När en observation kräver ny kod (t.ex. en regel som saknas) blir den ett rött test först – inte en fix först och ett test sen.

#### Kontroll av felmeddelanden (beslutat 2026-12-15)

När flera olika fel ger samma statuskod, till exempel 400, kontrollerar testet vad meddelandet säger. Annars kan testet inte se vilket fel som faktiskt inträffade. Vi kollar då att vissa nyckelord finns med i meddelandet `(to.include)` i stället för hela texten, så att testet inte blir rött av ett stavfel eller en omformulering. Om felet är det enda som kan ge den statuskoden räcker det att kolla att det finns ett meddelande. Äldre tester som jämför exakt text får vara kvar som de är.

### AI-stöd och samstämmighet

Gruppen har använt AI till implementation, testförslag och granskning. AI-förslag räknas som utkast: specifikationen (`regler.md`), koden, testerna och dokumentationen kontrolleras mot varandra i PR-granskningen innan något mergas. Avvikelser mellan dokument och kod samlas i [Analys.md](Analys.md), avsnittet "Dokumentation som säger emot koden". Exemplen nedan är ett urval. Gruppens medlemmar lägger till egna exempel.

| Exempel | Vad AI föreslog | Vad vi kontrollerade mot | Vad vi gjorde |
| --- | --- | --- | --- |
| Postmans AI-förslag (C1: Martin och Albin). Belägg: [C1.md](Testloggar/C1.md) (TF-B15) och [testmanus-inloggning.md](testmanus-inloggning.md) | "Fix the failing status code assertion" och "Fix JSON body email value" | Kraven i [regler.md](regler.md) | Avböjde förslagen. Testerna speglar kraven |
| PR #45, integrationstestet för `?seller` | Undvika `Assert.Equal(2, ...)`, med motiveringen att databasen kan innehålla andra auktioner | Testet: säljaren skapas i testet och kan inte ha gamla auktioner | `Assert.Equal(2, auctions.Count)` ingår i testet så att det även fångar dubbletter. Rättat innan testet committades (`51c6ed5`). AI-förslaget fanns bara i samtalet |
| Riskmatrisen 17/12 | PR #53 och #54 "väntar" och sortering på pris "saknar beslut" | `main` (båda mergade 2026-12-16) och gruppens beslut (sorteringen byggs i PR #59) | Rättat före commit. Beskrivs i PR:en för grenen `docs/testplan-rubriker` |

## 3. Testdata och miljö

**Läget 17/12:** Tre miljöer används. *Lokalt:* var och en kör mot en egen testdatabas som anges med `TEST_AUCTION_DB`, med seed-data (användare 1–10, auktioner 1–10) enligt README, [Köra testerna](../README.md#köra-testerna). *CI:* en MySQL 8.4-container (`.github/workflows/test.yml`) som byggs från `.github/database/init.sql` (användare 101–120 och auktioner 101–115, dessutom användare 1 som Postman loggar in med och auktion 1). Postman-testerna bygger på den datan. *Produktion:* Render mot skolans MySQL 8.0-server (8.0.46, kontrollerat 2026-12-16), se [PIPELINE.md](PIPELINE.md).

### Utgångsläge (2–7/12)

**Vilken commit gäller? (läge 2/12)** `main` är på `4cd2d41`, men sedan `2422f92` (PR #1–#3 inmergade) har bara dokument tillkommit. Koden är alltså oförändrad och inventeringen ovan gäller för båda. Grenen `feature-listning` (sortering av auktionslistan) är inte mergad, så C7 testar `main` tills den är det. Byter koden på `main` igen: uppdatera inventeringen och skriv det nya commit-id:t i loggarna.

Testdata: `Database/seed_testdata_simple_auctions.sql` skapar användare 1–10, pågående auktioner 1–5 och avslutade 6–10. Seed-användarna kan inte logga in, så registrera egna testkonton via `POST /api/users`.

Databas, seed och CI: se README, [Köra testerna](../README.md#köra-testerna), och [PIPELINE.md](PIPELINE.md).

## 4. Resultat, avvikelser och begränsningar

**Läget 17/12:** Senaste körningen av `test.yml` på `main` är [körning 50031579010](https://github.com/CrownlessCrow/simple-auctions/actions/runs/50031579010) (commit `73fb4c5`, 2026-12-17): xUnit (enhets- och integrationstester) 136 godkända och 1 överhoppat av 137, och Newman 194 assertions utan fel. Kända fel (C2-E11, rött med avsikt) körs separat: 8 assertions, 1 förväntat fel. Alla körningar finns under [GitHub Actions](https://github.com/CrownlessCrow/simple-auctions/actions/workflows/test.yml). Öppna risker och begränsningar: [Kvarvarande-risker.md](Kvarvarande-risker.md), och aktuell status per regel: [regler.md](regler.md) och [testloggarna](Testloggar/).

### Utgångsläge (2–7/12)

#### Status och fynd

Läget 2026-12-07 för C4a, och för vilka fynd som är åtgärdade. Övriga rader är från 2026-12-03. Detaljer, frågor och beslut finns i loggarna.

| Charter | Status | Fynd | Öppna frågor |
| --- | --- | --- | --- |
| C1–C3 | Ingen logg ännu | – | – |
| [C4a](Testloggar/C4a.md) | Klar. Automatisering i Postman pågår (7/12). C4a-2 ska bekräftas | **C4a-1:** ogiltigt datum ger 500, bekräftat igen 7/12 med TF-C4a3 (rött). **C4a-2:** `"name": null` ger 500. **C4a-3, C4a-4:** ingen minsta eller största längd på en auktion. **C4a-5:** tid utan tidszon tolkas som serverns lokala tid. **C4a-6:** fel i testet, löst | 1–6 |
| [C4b](Testloggar/C4b.md) | Pågår | **C4b-1:** två lika höga bud i testdatan. **C4b-2:** bud på avslutad auktion godkänns och kan byta vinnare (hög prioritet) | 7–9 |
| [C5](Testloggar/C5.md) | Klar | **C5-1:** samtidiga, lika höga bud godkändes båda i 3 av 12 körningar. Åtgärdat 5/12, integrationstest och mutationstest 15/12 (#36) | 10 (beslutad) |
| C6 | Ingen logg ännu | – | – |
| [C7](Testloggar/C7.md) | Ej påbörjad | – | – |

C4b-2 (bud efter sluttid, R6) och C5-1 (samtidiga bud, R4) är åtgärdade i koden i `7ced936` (5/12), och testas av TF-B15 respektive TF-S3 och TF-S5 i Postman. C5-1 har sedan 15/12 också ett integrationstest (`BidRepositoryTest.Create_TenSameBidsAtTheSameTime_OnlyOneIsSaved`), och ett mutationstest visar att både integrationstestet och Postman-testerna blir röda om `FOR UPDATE` tas bort (#36). C4a-1 till C4a-5 och C4b-1 är inte åtgärdade.

##### Automatisering av C4a (7/12)

Ida + Gry. Testfallen ligger i Postman, mappen *Testfall Skapa auktion*. TF-C4a3 ligger i den mappen, och TF-C4a6 ligger i mappen *Utloggad*. Båda körs som vanliga tester i CI. Detaljer och kod finns i [C4a](Testloggar/C4a.md).

| Testfall | Testar | Kontroller | Status |
| --- | --- | --- | --- |
| TF-C4a1 Giltig auktion | Grundfallet | Statuskod 201, namn, säljare | Grönt (3 av 3). Kontrollerat att testet kan bli rött |
| TF-C4a2 SellerId i bodyn ignoreras | Att säljaren tas från sessionen | Statuskod 201, `sellerId` är inte 8 utan den inloggade | Grönt (2 av 2). Kontrollerat att testet kan bli rött |
| TF-C4a3 Ogiltigt datum | Fynd C4a-1 | Statuskod 400, felmeddelande | Rött, som förväntat: 500. Väntar på rättning av koden |
| TF-C4a4 Sluttid i det förflutna | Validering av sluttid | Statuskod 400, felmeddelande | Förväntat grönt enligt koden, körningen är inte sparad |
| TF-C4a5 `"name": null` | Fynd C4a-2 | Statuskod 400, felmeddelande | Bodyn rättad 7/12. Förväntat grönt enligt koden. Blir det grönt kan C4a-2 avskrivas som ej återskapad |
| TF-C4a6 Skapa auktion utloggad | Behörighet | Inga ännu | Saknar kontroll. `Location`-raden kraschar på 401 |

Testfallen för C4b har också fått kontroller 7/12: TF-C4b1, TF-C4b2, TF-C4b3a och TF-C4b4. TF-C4b3b och TF-C4b4 saknar fortfarande kontroller. Detaljer finns i [C4b](Testloggar/C4b.md).

**Avvikelser mellan dokument och kod att utgå från i C6 (läge 2/12, flera är lösta, se regler.md):**

- `regler.md` markerar R4 som ⬜ men den är implementerad och enhetstestad.
- `regler.md` och `testmanus.md` talar om startpris (R3), admin och avbruten auktion, medan README säger att startpriser och adminroller inte finns. Koden har inget av dem.
- `regler.md` är fortfarande märkt "Väntar på gruppens godkännande".
- `testmanus.md` TF8 använder auktion 101 som "finns inte". Det stämmer med nuvarande seed-data (id 1–10), men inte om fler än 100 auktioner skapats. Förutsättningen "Auktion 1 finns" gäller bara om seed inte körts. Välj ett id som aldrig finns (t.ex. 999999) eller skriv vilket läge databasen ska ha.
- `testmanus.md` förväntar 403 för R5 och 400 för R6. Det är en ny specifikation som ännu inte finns i koden.

Kvarvarande risker och begränsningar: se [docs/Kvarvarande-risker.md](Kvarvarande-risker.md).

## Övrigt

### Var dokumentationen hamnar

Allt som är gruppens gemensamma underlag ska ligga i repot, så att det granskas i PR och syns som era individuella bidrag.

| Vad | Var | Varför |
| --- | --- | --- |
| Regler (R, A, L, S) | `docs/regler.md` | Specifikationen som tester och kod kontrolleras mot |
| Testplan (denna) | `docs/Testplan – inledande testning.md` | Går att granska och versionshantera |
| Charter-loggar | `docs/Testloggar/C1.md` osv. | Rådata som visar vad utforskningen gav |
| Testmanus | `docs/testmanus.md`, `docs/testmanus-bud.md` och `docs/testmanus-inloggning.md` | Manuella testfall per område |
| Avvikelser | Testloggarna och Trello, länkade från manus | Spårbart från fynd → rött test → fix |
| Egna reflektioner | Ditt rapportunderlag | Underlag till den individuella rapporten |

Commita charter-loggar och manus i egna commits med tydliga meddelanden, t.ex. `Docs: charter C2 registrering, gränsvärden lösenord`.

### Frågor och beslut

- [x] Ska vi testa mot en gemensam testdatabas eller var och en lokalt, och vem kör seed-skriptet före en session? **Beslut:** Var och en testar mot en egen lokal testdatabas. CI bygger en egen från `init.sql` (README, [Köra testerna](../README.md#köra-testerna)).
- [x] Blir API-testerna Postman/Newman, xUnit med testserver, eller båda? **Beslut:** Postman/Newman. `Mvc.Testing` används inte.
- [x] Var loggar vi avvikelser: GitHub Issues eller Trello? **Beslut:** Trello och testloggarna.
- [x] Stämmer fördelningen av charters i tabellen ovan? **Beslut:** Genomförd. Loggar finns för C1–C5 och C7.
- [x] R3: ska auktioner få ett startpris (schemaändring, ny DTO, ny regel), eller stryker vi R3 ur `regler.md`? **Beslut:** Startpris är byggt i PR #48 (R3).
- [x] Ska `feature-listning` mergas före C7, och vem granskar den? **Beslut:** Mergad som PR #4.
- [x] Vilka statuskoder gäller för R5 och R6 (403 respektive 400 enligt `testmanus.md`)? Besluta före de blir röda tester. **Beslut:** R5 ger 403 (PR #44). R6 ger 400 (TF-B15 i [testmanus-bud.md](testmanus-bud.md)).
- [x] Ska vi införa interface för `BidRepository` och `UserRepository`, och en testserver (`Mvc.Testing`), för att kunna skriva API-tester i xUnit? **Beslut:** `IUserRepository` finns (PR #20), och `UserService` har ett mocktest (PR #26). `IBidRepository` och testserver införs inte, eftersom API-testerna görs i Postman.
