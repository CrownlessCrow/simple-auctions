# Testplan – inledande testning

Dec 1, 2026 · @Ida

## Syfte och arbetsordning

Målet är att gruppen vet vad API:et faktiskt gör, inte vad vi tror att det gör, innan fler kodändringar görs. Testa mot `main` på commit `2422f92` (PR #1–#3 inmergade) och skriv commit-id i varje testlogg, så att resultaten går att återskapa.

1. **Inventera** – lista endpoints, regler och vad som redan är testat (avsnittet nedan, ca 30 min).
2. **Utforska** – kör charters i Postman, timeboxat 45–60 min per charter. Paren testar varandras delar.
3. **Skriv testmanus** – av det som är värt att upprepa, med mallen nedan.
4. **Välj nivå och automatisera** – avgör per testfall om det blir enhets-, integrations- eller API-test. Ny funktionalitet byggs med TDD.

**Krav kontra VG:** manuell/utforskande testning, testmanus och automatiserade tester på flera nivåer krävs för G. För VG räcker inte fler tester – det är att du kan *motivera* varför ett fall testas på en viss nivå och hur utforskningen ledde fram till testmanus och automatisering. Spara därför spåret: charter → observation → testfall → automatiserat test.

## Inventering

API:et har 10 endpoints, och automatiserade tester finns i dag bara för `BidRules`, `UserRules` och ett integrationstest för `AuctionRepository`. Kolumnen *Validering i koden* är vad som står i koden på `2422f92`, inte vad som är verifierat. Fyll i *Utforskad* när ni har testat.

| Metod | URL | Inloggning | Validering i koden | Automatiska tester nu | Utforskad |
| --- | --- | --- | --- | --- | --- |
| POST | /api/users | Nej | E-post (giltig, max 254), lösenord via `UserRules` (8–128, inte bara blanksteg), dubblett → 409 | `UserRulesTest` (enhet) |  |
| GET | /api/users/{id} | Ja | Bara egen användare, annars 403 | – |  |
| POST | /api/auth/login | Nej | E-post max 254, lösenord max 128, fel uppgifter → 401 | – |  |
| GET | /api/auth/login | Ja | Session krävs | – |  |
| DELETE | /api/auth/login | Nej | Rensar session och cookie | – |  |
| GET | /api/auctions | Nej | – | – |  |
| GET | /api/auctions/{id} | Nej | 404 om okänd; räknar fram `ended`, `currentPrice`, `winnerId` | – |  |
| POST | /api/auctions | Ja | Namn 1–200 tecken (trimmat), sluttid i framtiden | – |  |
| GET | /api/auctions/{id}/bids | Nej | 404 om okänd auktion | – |  |
| POST | /api/auctions/{id}/bids | Ja | `BidRules`: > 0, max två decimaler, minst högsta bud + 1 | `BidRulesTest` (enhet) |  |

Tomma testfiler som redan finns: `AuctionApiTest`, `AuthApiTest`, `BidApiTest`, `BidRepositoryTest`, `UserApiTest` och `UserRepositoryTest`. `AuctionRepositoryTest` kräver miljövariabeln `TEST_AUCTION_DB`.

Testdata: `Database/seed_testdata_simple_auctions.sql` skapar användare 101–120, pågående auktioner 101–110 och avslutade 111–115. Seed-användarna kan inte logga in, så registrera egna testkonton via `POST /api/users`.

## Testcharters

Åtta charters täcker hela API:et. En charter är ett uppdrag, inte ett manus: *Utforska \<område> med \<resurser> för att upptäcka \<information>*. Kolumnen *Testas av* följer gruppens fördelning: Ida och Gry testar auktioner och sortering, Martin och Albin testar användare och bud. Grundkoden är given, så alla charters testar kod som ingen i gruppen har skrivit.

| ID | Charter | Testas av | Timebox |
| --- | --- | --- | --- |
| C1 | Utforska budläggning med pågående och avslutade seed-auktioner och flera inloggade användare, även säljaren, för att upptäcka vilka av R1–R6 som faktiskt upprätthålls | Martin + Albin | 60 min |
| C2 | Utforska registrering med gränsvärden och ekvivalensklasser för lösenord och e-post för att upptäcka vad som släpps igenom | Martin + Albin | 45 min |
| C3 | Utforska inloggning, utloggning och sessionen med och utan cookie för att upptäcka var åtkomst ges eller nekas | Martin + Albin | 45 min |
| C4a | Utforska att skapa auktioner med olika namn, sluttider, tidszoner och med/utan inloggning för att upptäcka hur valideringen och behörigheten beter sig | Ida + Gry | 45 min |
| C4b | Utforska att visa en auktion före och efter sluttid, med inga, ett och flera bud, för att upptäcka hur ended, currentPrice och winnerId räknas fram | Ida + Gry | 45 min |
| C5 | Utforska samtidiga bud på samma auktion med Postman Runner eller två klienter för att upptäcka vad som händer när anrop krockar och hur auktionens resultat påverkas | Ida + Gry | 30 min |
| C6 | Utforska regler.md, README och testmanus.md mot koden för att upptäcka var dokumentation och kod säger olika saker | Alla, var för sig | 30 min |
| C7 | Utforska listningen av auktioner (GET /api/auctions) med många, få och inga auktioner för att upptäcka i vilken ordning och form de kommer, som underlag för sorteringen | Ida + Gry | 45 min |

Fördelning (förslag, 2026-12-01): Ida + Gry ca 165 min (C4a, C4b, C5, C7), Martin + Albin ca 150 min (C1–C3), plus C6 för alla. C4b och C5 handlar om auktionens resultat, därför ligger de hos auktionsparet trots att de använder bud.

**Under varje session**, skriv en kort logg direkt (inte i efterhand):

- Datum, vem, commit, charter-ID
- Vad du provade (anrop + testdata)
- Observationer, märkta **Bugg**, **Fråga** (oklart krav) eller **Idé** (nytt testfall)
- Vad som ska bli testmanus eller automatiserat test

C5 och C6 är de som oftast ger stoff till VG-resonemang i rapporten: risker som är svåra att testa och paritet mellan specifikation, kod och tester.

## Mall för testmanus

Återanvänd formatet i `docs/testmanus.md` (use case → förutsättningar → steg → testfallstabell), så blir alla manus lika. Lägg till tre kolumner som gör spårbarheten synlig: **Regel**, **Teknik** och **Automatiseras som**.

Varje manus börjar med:

- **Use case / område** och vilka regler (R-id) det täcker
- **Förutsättningar** – API igång, commit, databasens läge (seed körd?), inloggad som vem
- **Steg** – metod, URL, headers, body

Testfallstabell (exempel: ditt lösenordsmanus, där gränsvärdena återstår):

| ID | Regel | Teknik | Testdata | Förväntat | Faktiskt | Status | Automatiseras som |
| --- | --- | --- | --- | --- | --- | --- | --- |
| TF-U1 | Lösenord 8–128 | Gränsvärde | 7 tecken |  |  |  |  |
| TF-U2 | Lösenord 8–128 | Gränsvärde | 8 tecken |  |  |  |  |
| TF-U3 | Lösenord 8–128 | Gränsvärde | 128 tecken |  |  |  |  |
| TF-U4 | Lösenord 8–128 | Gränsvärde | 129 tecken |  |  |  |  |

Tips: *Faktiskt* skrivs med datum, som i budmanuset ("201 före fix, 400 efter fix (29/11)"). Det är just den historiken som visar TDD-cykeln i rapporten.

## Testnivåer

Välj den lägsta nivå som fortfarande kan upptäcka felet. Ju lägre nivå, desto snabbare och stabilare test – men varje nivå bevisar något de andra inte gör.

| Nivå | Vad den bevisar | Verktyg i projektet | Ett fall hör hit när… |
| --- | --- | --- | --- |
| Enhet | En regel räknar rätt isolerat | xUnit, `[Theory]`/`[InlineData]`, NSubstitute | regeln kan anropas utan databas och HTTP |
| Integration | Koden och databasen fungerar ihop (SQL, mappning, tider i UTC) | xUnit mot testdatabas (`TEST_AUCTION_DB`) | felet bara syns när riktig data läses eller skrivs |
| API | Hela kedjan HTTP → endpoint → regel → databas, med statuskoder och session | Postman + Chai (körs med Newman i CI), eller xUnit med testserver | det handlar om statuskod, inloggning, behörighet eller JSON-svar |
| Manuellt kvar | Svårt eller dyrt att automatisera | Testmanus | t.ex. tidsberoende eller samtidighet, tills ni hittat ett sätt |

**Övning innan ni automatiserar:** placera TF-U1–U4 och tre observationer från C1 i tabellen och skriv en mening var om *varför* just den nivån. Fundera särskilt på om ett fall behöver testas på mer än en nivå, och vad det i så fall tillför. Det är det resonemanget examinatorn letar efter.

När en observation kräver ny kod (t.ex. en regel som saknas) blir den ett rött test först – inte en fix först och ett test sen.

## Var dokumentationen hamnar

Allt som är gruppens gemensamma underlag ska ligga i repot, så att det granskas i PR och syns som era individuella bidrag.

| Vad | Var | Varför |
| --- | --- | --- |
| Regler R1–R6 | `docs/regler.md` | Specifikationen som tester och kod kontrolleras mot |
| Testplan (denna, när den är bestämd) | `docs/testplan.md` | Går att granska och versionshantera |
| Charter-loggar | `docs/utforskande/C1.md` osv. | Rådata som visar vad utforskningen gav |
| Testmanus | `docs/testmanus-<område>.md` | Ett manus per område: bud, användare, auth, auktioner |
| Avvikelser | GitHub Issues (eller Trello), länkade från manus | Spårbart från fynd → rött test → fix |
| Egna reflektioner | Ditt rapportunderlag | Underlag till den individuella rapporten |

Commita charter-loggar och manus i egna commits med tydliga meddelanden, t.ex. `Docs: charter C2 registrering, gränsvärden lösenord`.

## Frågor till gruppen

- [ ] Ska vi testa mot en gemensam testdatabas eller var och en lokalt, och vem kör seed-skriptet före en session?
- [ ] Blir API-testerna Postman/Newman, xUnit med testserver, eller båda?
- [ ] Var loggar vi avvikelser: GitHub Issues eller Trello?
- [ ] Stämmer fördelningen av charters i tabellen ovan?
