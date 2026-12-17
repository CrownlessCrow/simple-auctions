# Analys av testarbetet – läget 2026-12-09

Gry Holgersson · gren `Listing-tester-C7` · gäller koden på `main` (`2ee49da`), plus `AuctionRules` på grenen `docs/testplan-c4a` och sorteringen på grenen `feature-listning` (PR #4)

Analysen sammanfattar vad gruppen har testat fram till i dag, vad testerna faktiskt visar och vad som återstår. Underlaget är testplanen, testloggarna C4a–C7, seed- och SQL-skripten, Postman-samlingen som körs i CI och koden på `main`.

- Testplan: [Testplan – inledande testning](Testplan%20–%20inledande%20testning.md)
- Testloggar: [Översikt](Testloggar/Oversikt.md), [C4a](Testloggar/C4a.md), [C4b](Testloggar/C4b.md), [C5](Testloggar/C5.md), [C7](Testloggar/C7.md)
- Regler: [regler.md](regler.md)

> **Uppdatering 2026-12-15:** kategori byggs inte (gruppbeslut 14/12), se L3 i [regler.md](regler.md). Det som står nedan om att kategori ska byggas (fråga 16 och C7-5) gäller därför inte längre. Resten av analysen är oförändrad.

---

## Sammanfattning

1. **De två allvarligaste fynden är åtgärdade i koden.** Bud efter sluttid (C4b-2, R6) och samtidiga lika höga bud (C5-1, R4) rättades i `7ced936`. Båda täcks av Postman-tester i CI. De saknar fortfarande tester på lägre nivå.
2. **Auktionsdelen skyddas inte av CI.** Postman-samlingen har 22 kontroller (`pm.test`). Ingen av dem gäller att skapa eller visa auktioner. Testfallen C4a-01 till C4b-04 körs, men de godkänns alltid, eftersom de inte kontrollerar något. Under dagen har vi börjat rätta det: C4a-01 och C4a-02 har nu kontroller, se *Automatisering av C4* nedan.
3. **Testdatan finns i tre versioner som inte stämmer med varandra.** Postman-testerna fungerar bara mot CI:s egen databas, inte mot den seed vi kör lokalt.
4. **Dokumentationen har inte hunnit med koden.** Testloggarna och `regler.md` säger att C4b-2, C5-1 och R6 inte är åtgärdade, och fråga 10 står som ej beslutad, fast koden redan har valt en lösning.
5. **C4a-3 och C4a-4 är beslutade och byggda som regel, men inte i API:et.** Den 8/12 beslutades att en auktion ska pågå i minst 1 dag och högst 1 månad. Valideringen flyttades till en egen klass, `AuctionRules`, med 19 enhetstester, alla gröna. Endpointen använder ännu inte klassen, och arbetet ligger på grenen `docs/testplan-c4a`. C4a-1, C4a-2 och C4a-5 är fortfarande öppna, liksom R3, R5 och fråga 1 och 4–9.
6. **C7 (lista auktioner) är genomförd.** Listan visar även avslutade auktioner, och felaktiga parametrar ignoreras utan felmeddelande. Sorteringen i `feature-listning` fungerar och är skyddad mot SQL-injektion, men sorterar å, ä och ö som a och o.
7. **Listningen har nu regler och tester, men ingen ny kod.** Den 9/12 tog gruppen sju beslut om listningen, regel L1–L9 i `regler.md`. Varje beslut fick ett test i Postman, C7-01 till C7-20. Flera är röda med avsikt och beskriver hur API:et ska fungera. Koden som gör dem gröna är inte skriven, se *Automatisering av C7* nedan.

---

## Vad som är gjort

| Datum | Vad | Nivå | Var |
|---|---|---|---|
| 28–29/11 | Budregler R1, R2, R4 med TDD, och manuellt testmanus TF1–TF8 | Enhet, manuellt | `BidRulesTest.cs`, [testmanus.md](testmanus.md) |
| 29/11–1/12 | Lösenordsregler (8–128 tecken, inte bara blanksteg) med TDD | Enhet | `UserRulesTest.cs` |
| 1/12 | `AuctionRepository`: okänt id och skapa auktion, med städning av testdata | Integration | `AuctionRepositoryTest.cs` |
| 1–2/12 | Testplan med inventering, charters C1–C7 och val av testnivå | – | Testplanen |
| 2/12 | C4a: skapa auktioner, 44 tester | Utforskande, Postman | [C4a](Testloggar/C4a.md) |
| 2–3/12 | C4b: visa auktioner, 29 tester | Utforskande, Postman | [C4b](Testloggar/C4b.md) |
| 3/12 | C5: samtidiga bud, 12 körningar | Utforskande, curl | [C5](Testloggar/C5.md) |
| 4/12 | Seed-data förenklad, `script.sql` döpt till `init.sql`, `reset.sql` tillagd (PR #7) | Testmiljö | `SimpleAuctions/Database/` |
| 5/12 | CI i GitHub Actions: hemlighetsskanning, beroenden, CodeQL, xUnit och Postman via Newman | CI | `.github/` |
| 5/12 | Rättning av R4 vid samtidiga bud och R6 | Kod | `7ced936` |
| 7/12 | Kontroller i Postman för C4a-01, C4a-02 och TF-C4a3, i live-session | API | Postman-samlingen |
| 8/12 | `AuctionRules` med TDD: validering flyttad från endpointen, och reglerna minst 1 dag och högst 1 månad (C4a-3, C4a-4). 19 testfall, alla gröna | Enhet | `AuctionRulesTest.cs`, gren `docs/testplan-c4a` (`bde2d75`) |
| 8/12 | C7: lista auktioner, 29 tester mot `main` och `feature-listning` | Utforskande, Postman | [C7](Testloggar/C7.md) |

Seed- och SQL-skripten har körts och testats av gruppen, och Postman-testerna har körts mot databasen.

### Hur Ida och jag har arbetat

Gruppen har delat upp arbetet enligt testplanen: Ida och jag har tagit auktionerna, och Albin och Martin har tagit användare och bud. Postman-testerna för bud (mappen *Bids*, TF-B1–TF-B15) är alltså Albins och Martins.

C4a, C4b och C5, seed-skripten och Postman-testerna för auktioner har Ida och jag gjort tillsammans. Jag har en instabil internetanslutning och måste dela från telefonen. Min dator klarar då inte att köra API:et, databasen och Postman samtidigt. Därför har vi delat upp arbetet så här:

- **Ida** har kodat och kört testerna på sin dator.
- **Vi båda** har diskuterat vad som ska testas och hur resultaten ska tolkas. Ibland har jag förklarat för Ida vad hon ska skriva, och vi har hjälpts åt.
- **Jag** har skrivit testloggarna och hållit reda på att allt som ska dokumenteras kommer med: observationer, fynd, frågor till gruppen, beslut och lärdomar.

Därför står Ida som författare till många av commitarna med kod och testdata, trots att arbetet är gemensamt. Mina commitar är bland annat testloggarna C4a–C6 (`f71980a`), testplanen och dokumentet om integrationstester (`e738d29`), och flytten av dokumentationen till `docs` (`ad7ade2`). Jag har också granskat och mergat PR #3, #7 och #8.

#### Live-samarbete i Postman (från 2026-12-07)

Den 7 december hittade vi Postmans funktion för live-samarbete. Flera i ett team kan vara inne i samma samling samtidigt och skriva tillsammans, och ändringarna syns direkt hos alla.

**Vad det ändrade för oss:**

- **Jag kan koda själv.** Live-sessionen fungerar utan att det hackar, trots att jag delar internet från telefonen. Att köra API:et, databasen och Postman på min egen dator gick inte.
- **Vi skriver testerna tillsammans i stället för att jag förklarar.** Tidigare berättade jag vad Ida skulle skriva. Nu kan vi båda skriva i samma testskript.
- **Arbetsfördelningen blir jämnare och syns bättre.** Ida kör fortfarande API:et och databasen på sin dator. Testskripten i Postman kan vi nu skriva båda två.

**Att tänka på:**

- Ändringar syns i samlingen först när de är **sparade**. Osparade ändringar (en orange prick på fliken) kommer inte med när samlingen exporteras till repot.
- Git visar fortfarande inte vem som skrev vad i Postman. Det som körs i CI är den exporterade filen `.github/tests/SimpleAuctions.postman_collection.json`, och den commitas av den som exporterar. Därför skriver vi i testloggen vem som har gjort vad.

### Automatiska tester i dag

| Fil | Tester | Nivå |
|---|---|---|
| `BidRulesTest.cs` | 11 fall (1 `[Fact]`, 10 `[InlineData]`) | Enhet |
| `UserRulesTest.cs` | 8 fall (1 `[Fact]`, 7 `[InlineData]`) | Enhet |
| `AuctionRepositoryTest.cs` | 2 | Integration |
| `AuctionRulesTest.cs` | 19 fall (9 `[Fact]`, 10 `[InlineData]`). Finns på grenen `docs/testplan-c4a`, inte på `main` än | Enhet |
| `AuctionApiTest`, `AuthApiTest`, `BidApiTest`, `BidRepositoryTest`, `UserApiTest`, `UserRepositoryTest` | 0, filerna är tomma | – |
| Postman-samlingen (CI) | 22 kontroller: inloggning 9, bud 10, samtidighet 3 | API |
| Postman, mappen *C7-lista auktioner* | 21 requester med kontroller (C7-01 till C7-20 och C7-01b), skrivna 9/12. Flera är röda med avsikt. Ligger i den egna samlingen *Testfall Auction API* och körs inte i CI än | API |

---

## Testnivåer: vad täcks var

| Område | Enhet | Integration | API (Postman i CI) | Utforskande |
|---|---|---|---|---|
| Budregler R1, R2, R4 | Ja | Nej | Ja (TF-B1–B7) | Ja (TF1–TF8) |
| R4 vid samtidiga bud (C5-1) | Går inte | Ja, 15/12: 10 samtidiga bud med `Task.WhenAll` (#36) | Ja, en körning (TF-S3, TF-S5) | Ja (C5) |
| R6 bud efter sluttid (C4b-2) | Nej | Nej | Ja (TF-B15) | Ja (C4b) |
| Lösenord | Ja | Nej | Nej | Delvis |
| Inloggning och session | – | – | Ja (TF-L1–L8) | Delvis (C3) |
| Skapa auktion (C4a) | Ja, 8/12: `AuctionRulesTest`, namn och sluttid inklusive minst 1 dag och högst 1 månad. **Endpointen använder inte regeln än** | Ja, bara att den sparas | Påbörjat 7/12: C4a-01 kontrollerar inloggning, namn och säljare. C4a-02 kontrollerar att `sellerId` i bodyn ignoreras. Övriga saknar kontroll | Ja (C4a) |
| Visa auktion, vinnare och pris (C4b) | Nej | Bara okänt id | **Körs men kontrolleras inte** | Ja (C4b) |
| Lista auktioner (C7) | Nej | Nej | Påbörjat 9/12: C7-01 till C7-20 i Postman, inte i CI än. Flera röda med avsikt | Ja (C7, 8/12) |

**Mönstret:** budreglerna testas på flera nivåer. Auktionsdelen, som vårt par ansvarar för, är grundligt utforskad men saknar nästan helt automatiska tester. Det vi lärde oss i C4a, C4b och C7 skyddas alltså inte mot att gå sönder igen. `AuctionRulesTest` är det första steget, men så länge endpointen inte använder `AuctionRules` skyddar enhetstesterna inte API:et. Det är samma lärdom som fynd 3 i Översikt.

---

## Fynd och status

Statusen nedan gäller koden på `main` i dag. Den skiljer sig från testloggarna, som skrevs före rättningen den 5/12.

| # | Fynd | Status i koden | Test som visar det | Status i loggen |
|---|---|---|---|---|
| C2-1 | E-post med domän utan punkt, till exempel `a@localhost`, godkänns och ger 201 | Öppen, väntar på fråga 12 | C2-E11 (API, Albin och Martin): `c2e11@localhost` ger 201 | Ej åtgärdat |
| C4a-1 | Ogiltigt datum ger 500 | Öppen. **Bekräftad igen 7/12** | TF-C4a3 (API), rött som förväntat: `"imorgon"` ger 500 | Ej åtgärdat |
| C4a-2 | `"name": null` ger 500 | Öppen, ska bekräftas | TF-C4a5 (API), rättat 7/12. Förväntat grönt enligt koden, så fyndet kan avskrivas om körningen bekräftar det | Ej åtgärdat |
| C4a-3, C4a-4 | Ingen minsta eller största längd på en auktion | **Beslutat 8/12:** minst 1 dag, högst 1 månad (fråga 2 och 3). Byggt i `AuctionRules` på grenen `docs/testplan-c4a`, men endpointen använder inte klassen än. API:et godkänner alltså fortfarande 1 sekund och år 9999 | `AuctionRulesTest` (enhet), grönt | Beslutat, under arbete. Loggen på `docs/testplan-c4a` använder den gamla numreringen, fynd 10 och 11 |
| C4a-5 | Tid utan tidszon tolkas som serverns lokala tid | Öppen, väntar på fråga 1 | – | Ej åtgärdat |
| C4b-1 | Två lika höga bud i testdatan | Avsiktligt gränsfall i seed (auktion 10) | – | Ej åtgärdat |
| C4b-2 | Bud på avslutad auktion godkänns och byter vinnare | **Åtgärdat i `7ced936`** | TF-B15 (API) | Ej åtgärdat, behöver uppdateras |
| C5-1 | Samtidiga lika höga bud godkänns båda | **Åtgärdat i `7ced936`** | TF-S3 och TF-S5 (API), integrationstest 15/12 (#36) | Uppdaterat 15/12 (#36) |
| C7-1 | Listan visar avslutade auktioner, och `?status=active` ignoreras | **Beslutat 9/12:** en lista med alla och en lista med bara aktiva (fråga 11, regel L2). Byggt i PR #32 (`?status=active`) | C7-01b (sluttiden) och C7-03 (starttid och avbrutna) i Postman, gröna | Åtgärdat |
| C7-2 | Felaktiga parametrar ignoreras tyst och ger 200 OK, till exempel `?sort=Name` och `?sort=hack` | **Beslutat 9/12:** skiftläget ska inte spela roll (regel L6), och okända värden ger 400 med meddelande (regel L7). Inte byggt | C7 (utforskande), C7-11 till C7-14 och C7-18 (Postman), röda med avsikt | Beslutat, ej byggt |
| C7-3 | Å, Ä och Ö sorteras som A och O | **Bugg.** Beslutat 9/12 att svensk ordning ska gälla (regel L4). Orsak: databasens sorteringsregel `utf8mb4_unicode_ci` | C7-20 (utforskande), C7-09 (Postman), rött | Ej åtgärdat |
| C7-4 | Ingen bestämd ordning vid lika sluttid | **Beslutat 9/12:** samma sluttid sorteras på id (regel L5). Inte byggt, koden behöver `ORDER BY end_time, id` | C7-10 (utforskande) | Ej åtgärdat |

C2 är Albins och Martins session. Loggen [C2.md](Testloggar/C2.md) finns på grenen `test/c2-registrering` och är inte inne på `main` än, så länken fungerar först när den grenen är sammanslagen. Orsaken är att valideringen i [UserEndpoints.cs](../SimpleAuctions/Endpoints/UserEndpoints.cs) använder `MailAddress.TryCreate`, som bara kontrollerar att adressen är syntaktiskt giltig. En domän utan punkt räknas som giltig, eftersom den kan vara ett namn i ett internt nät. Om gruppen beslutar att kräva punkt (alternativ A i fråga 12) bör kontrollen läggas i en regelklass, som `UserRules`, och testas med TDD: först ett rött test för en adress utan punkt, sedan rättningen.

---

## Analys av rättningen i `7ced936`

**R6, bud efter sluttid.** `BidRepository.Create` läser nu auktionens sluttid och nekar budet om `sluttid <= nu`, med 400 och meddelandet "Auction has ended.". Det stämmer med `regler.md` (exakt sluttid nekas) och med testmanus A8 (400).

**R4 vid samtidiga bud.** Läsning av högsta bud, kontroll och sparande ligger nu i en transaktion, och auktionsraden låses med `SELECT ... FOR UPDATE`. Ett andra bud på samma auktion måste då vänta tills det första är sparat, och läser därför det nya högsta budet. Det är alternativ A i fråga 10. Bud på olika auktioner påverkar inte varandra.

**Vad som är bra:** TF-B15 och TF-S3 fanns i Postman-samlingen redan i `dd5f2c2`, före rättningen. Testerna skrevs alltså innan koden ändrades, och bör ha varit röda i CI innan rättningen. Det är TDD-spåret på API-nivå. Det är inte kontrollerat här: se körningarna i fliken Actions på GitHub.

**Vad som saknas:**

- **Inget test på lägre nivå.** R6 ligger i `BidRepository`, inte i `BidRules`, så den kan inte enhetstestas som R1–R4. `BidRepositoryTest.cs` är tom, så det finns heller inget integrationstest.
- **Gränsvärdena är inte testade.** `regler.md` säger "1 sekund före godkänns, exakt sluttid nekas". TF-B15 budar bara på en auktion som slutade för länge sedan.
- **Samtidighetstestet körs en gång per CI-körning.** I C5 gick buggen igenom i 3 av 12 körningar, ungefär 25 %. Ett enda försök hade alltså missat buggen i 3 fall av 4. Med 20 försök i rad hade sannolikheten att missa den varit 0,75²⁰, ungefär 0,3 %. Andelen 25 % uppmättes lokalt med curl och kan vara en annan i CI. Testet bevisar därför bara något om det upprepas.
- **Besluten är inte dokumenterade.** Fråga 10 står som ej beslutad i C5, och R4 och R6 står som ⬜ i `regler.md`.

---

## Analys av testdatan: init, seed och reset

### Det som fungerar

- `reset.sql` raderar databasen och bygger upp den igen. Alla tester kan alltså börja från samma kända läge, vilket var lärdomen om testisolering i C4b.
- Alla tider räknas från när skriptet körs (`UTC_TIMESTAMP()`), så pågående auktioner är pågående och avslutade är avslutade direkt efter en återställning.
- Seed-datan täcker gränsfallen från C4b: auktion utan bud (3), auktioner med ett enda bud (4 och 8), flera bud och två lika höga bud (10).
- Seed-datan följer reglerna: alla bud ligger före auktionens sluttid, ingen säljare budar på sin egen auktion (R5) och alla belopp har högst två decimaler (R2). Det enda undantaget är auktion 10, som är ett avsiktligt brott mot R4.
- Seed-användarna har ingen riktig lösenordshash, så inga riktiga inloggningsuppgifter finns i repot.

### Problem

**1. Tre källor till testdata som inte stämmer med varandra**

| Fil | Används av | Användare | Auktioner | Bud |
|---|---|---|---|---|
| `SimpleAuctions/Database/init.sql` | Lokalt, README | – (bara tabeller) | – | – |
| `SimpleAuctions/Database/seed_testdata_simple_auctions.sql` | Lokalt, via `reset.sql` | 1–10 | 1–10 | 1–21 |
| `.github/database/init.sql` | CI | 1 (`luffy`, kan logga in) och 101–120 | 1 och 101–115 | 1001–1031 |

Följderna:

- **Postman-samlingen fungerar bara mot CI:s databas.** Den loggar in som `luffy` och budar på auktion 111, 106 och 113. Inget av det finns i den lokala seeden. Kör man samlingen lokalt efter `reset.sql` misslyckas inloggningen, och TF-B15 får 404 i stället för 400.
- **Testloggarna hänvisar till id som inte längre finns lokalt.** C4b och C5 använder auktion 107, 110, 113 och 115, som bara finns i CI:s databas.
- **Gränsfallet med lika höga bud skiljer sig.** Lokalt ligger det på en avslutad auktion (10), i CI på en pågående (110).
- **Schemat finns två gånger.** Ändras en tabell måste båda `init.sql` ändras, annars testar CI ett annat schema än det vi kör lokalt.

**Beslut (2026-12-16, gruppen):** CI behåller sin egen fil, `.github/database/init.sql`, och kör inte den lokala seeden. Postman-testerna bygger på de fasta id:na i CI-datan. Hur man kör testerna lokalt mot samma data står i [README](../README.md), *Köra testerna*. Båda `init.sql` måste fortfarande ändras samtidigt när en tabell ändras.

**2. Seed-skriptet kan inte alltid köras om.** Skriptet säger att det kan köras om, eftersom det bara raderar sina egna id. Men om någon har lagt bud via API:et på auktion 1–10, till exempel med Postman, pekar de buden (id 22 och uppåt) på seed-auktionerna. Då stoppar databasen raderingen av auktionerna med ett fel om främmande nyckel (foreign key). `reset.sql` har inte det problemet, eftersom den raderar hela databasen. Använd därför alltid `reset.sql` före en testkörning.

**3. Auktion 5 slutar tre timmar efter återställningen.** Den är bra för att testa tidsgränser, men ett test som räknar med att den pågår blir fel efter tre timmar. Återställ databasen direkt före en testkörning, inte i början av dagen.

**4. CI kör som `root`.** README säger att API:et ska köras med ett eget konto som bara får läsa och skriva data. CI använder `root`. Det gör ingen skada i en tillfällig databas, men CI testar då inte samma behörigheter som vi använder lokalt.

---

## Analys av Postman-testerna i CI

### Det som fungerar

- Inloggning (TF-L1–L8) och budregler (TF-B1–B9, TF-B15) har riktiga kontroller med `pm.expect`.
- Buden räknar ut beloppet från högsta budet före varje anrop (`bidAmount`), så testerna fungerar även när databasen har ändrats.
- TF-S3 skickar två bud samtidigt med `pm.sendRequest`, vilket var svårt i Postman i C5 och då krävde curl.

### Problem

**1. Testfallen för auktioner kontrollerar ingenting.** Mapparna *Testfall Skapa auktion* (C4a-01–C4a-05) och *Testfall Visa auktion* (C4b-01–C4b-04) har inga `pm.test`. Newman räknar dem då som godkända oavsett vilken statuskod som kommer tillbaka. Dessutom:

- C4a-03 *Ogiltigt datum* skickar ett giltigt datum.
- C4a-05 *`"name": null`* skickar ett giltigt namn.

Alla testfall, med förväntat resultat och vad som behöver åtgärdas, finns i avsnittet *Testfall i Postman* i [C4a](Testloggar/C4a.md) och [C4b](Testloggar/C4b.md).

Ett grönt CI betyder alltså inte att C4a-1 och C4a-2 är testade. Det är samma lärdom som fynd 3 i [Översikt](Testloggar/Oversikt.md): ett godkänt test säger bara något om det som faktiskt kontrolleras.

**2. Fel i testet från C4a finns kvar i samlingen.** *Get Auction* använder `POST /api/auctions/1` och ger 405, samma misstag som i C4a. *Delete login* använder `GET` i stället för `DELETE`. De ligger i utforskningsmapparna och påverkar inga kontroller, men de körs i CI.

**3. Ett datum är hårdkodat.** *Skapa auktion* i mappen *C5 Samtidiga bud* har sluttiden `2026-12-22T15:45:00+01:00`. Efter den 22 december 2026 nekas anropet med 400. Inget test kontrollerar svaret, så felet syns inte. Använd `{{futureTime}}`, som de andra anropen.

**4. Testerna beror på ordningen.** Sessionen följer med mellan mapparna, så vem som är inloggad när buden läggs beror på vilka mappar som kördes före. I CI:s databas är `luffy` säljare av auktion 1, som buden läggs på. Körs mappen *Bids* direkt efter inloggningen som `luffy` budar säljaren på sin egen auktion. Det godkänns i dag, men TF-B1–B7 slutar fungera när R5 byggs.

---

## Dokumentation som säger emot koden

| Var | Står | Stämmer i dag |
|---|---|---|
| `regler.md` | R4 och R6 ⬜ | Båda är byggda |
| C4b, C4b-2 | Ej åtgärdat | Åtgärdat i `7ced936` |
| C5, C5-1 | Ej åtgärdat | Åtgärdat i `7ced936`. C5.md uppdaterad 15/12 (#36) |
| C5, fråga 10 | Ej beslutat | Koden använder alternativ A, transaktion med lås. Beslutet inskrivet i C5.md 15/12 (#36) |
| Testplanen, inventeringen | R6 inte byggd, uppdaterad mot `4cd2d41` | Koden har ändrats sedan dess |
| Testplanen, rad 8 | "Skriver lite här." | Testtext från `2ee49da`, ska tas bort |
| README | `reset.sql` ger testdatan | CI och Postman använder en annan testdata |
| C4a-loggen på grenen `docs/testplan-c4a` | Fynd 10 och 11, och "fråga 5" om årsregeln | Fynden heter C4a-3 och C4a-4, och fråga 5 är redan frågan om startpris. Årsregeln behöver ett nytt nummer, till exempel fråga 19 |
| Testplanen, mallen för C7 | Seed-auktioner 101–115 | Den lokala seeden har auktion 1–10 sedan PR #7. Rättat i C7-loggen |
| Frågornas numrering | C7-mallen reserverade fråga 11 och framåt | C2 använder fråga 12 och 13. C7 fortsätter därför med fråga 14–18 efter fråga 11 |

Det här är samma problem som fynd 6 och 7 i Översikt: flera källor till sanning som glider isär. Det har hänt igen, nu mellan kod, CI och loggar.

---

## Automatisering av C4 (pågår 2026-12-07)

Ida och jag har börjat lägga till kontroller i Postman-testfallen för auktioner. Detaljerna finns i [C4a](Testloggar/C4a.md), avsnittet *Automatisering 2026-12-07*.

| Testfall | Kontroller | Resultat | Skrevs av |
|---|---|---|---|
| C4a-01 Giltig auktion | Auktionen skapas, namnet stämmer, säljaren är den inloggade användaren | 3 av 3 godkända | Ida |
| C4a-02 `sellerId` i bodyn ignoreras | Auktionen skapas, `sellerId` är inte bodyns 8 utan den inloggade användaren | 2 av 2 godkända | Ida och Gry, i en live-session |
| C4a-03 Ogiltigt datum (TF-C4a3) | Statuskod 400, och att ett felmeddelande finns | **Rött, som förväntat.** `"imorgon"` ger 500. Fyndet C4a-1 är bekräftat igen | Ida och Gry, i en live-session |
| C4a-04 Sluttid i det förflutna (TF-C4a4) | Statuskod 400, och att ett felmeddelande finns | Förväntat grönt enligt koden. Körningen är inte sparad | – |
| C4a-05 `"name": null` (TF-C4a5) | Statuskod 400, och att ett felmeddelande finns | Bodyn rättad 7/12, nu skickas värdet `null`. Förväntat grönt enligt koden, körningen är inte sparad | – |
| C4a-06 Skapa auktion utloggad (TF-C4a6) | Inga ännu | Raden som läser `Location` kraschar när svaret är 401 | – |
| TF-C4b1, TF-C4b2, TF-C4b3a, TF-C4b4 | Visa auktion: statuskod, fält och typer, UTC-format, 404 för okänt id, åtkomst som utloggad | Kontroller tillagda 7/12. Förväntat grönt, körningarna är inte sparade | – |

**Ett test kan bli grönt och ändå avsluta ett fynd.** TF-C4a5 skrevs för att återskapa C4a-2, att `"name": null` ger 500. Enligt koden ska det ge 400, eftersom endpointen kontrollerar `string.IsNullOrWhiteSpace(data.Name)`. Blir testet grönt har vi inte hittat felet igen, och C4a-2 kan avskrivas som ej återskapad. Det passar med att 500-felet i den utforskande sessionen inte gick att återskapa. Testet blir kvar som regressionstest.

**Albin och Martin har lagt in C2 i samlingen.** Mappen *Users → C2_Registrering* har 25 testfall för lösenord och e-post, alla med kontroller. C2-E11 förväntar 400 för `c2e11@localhost` och är alltså rött tills fråga 12 är besluten, på samma sätt som vår TF-C4a3.

**Vi kontrollerade att testerna kan bli röda.** I C4a-01 ändrade vi med flit namnet i bodyn till `"Test2"`. Då blev bara namnkontrollen röd, med `expected 'Test2' to deeply equal 'Test'`, medan de andra två fortfarande var gröna. Det är skillnaden mot testfallen före i dag: de kunde inte bli röda alls, så ett grönt resultat sa ingenting.

I C4a-02 blev vårt första försök fel: vi trodde att `sellerId` skulle vara `null` i svaret, men servern ersätter det med den inloggade användarens id. Felet låg alltså i testet, inte i koden, samma lärdom som i C4a. Vi gjorde sedan ett test som skulle misslyckas, och det gjorde det, med 8 mot 15 i felmeddelandet. Den slutliga kontrollen visar både att `sellerId` inte är bodyns 8 och att det är den inloggade användaren.

TF-C4a3 är det första testet vi skriver **rött med avsikt**: det beskriver hur API:et ska svara (400), inte hur det svarar i dag (500). Det bekräftar fyndet C4a-1 från den utforskande sessionen 2/12, nu som ett test som kan köras om. När koden rättas blir testet grönt. Det är spåret charter, observation, testfall, automatiserat test, som testplanen beskriver.

**Varför det blir 500, och hur det kan rättas.** Vår hypotes är att felet uppstår redan när bodyn läses, eftersom `"imorgon"` inte går att läsa in som ett datum. Endpointens validering, som ger 400, nås då aldrig. I Development-läge fångas felet av den allmänna felhanteraren, som svarar 500. Vi har två förslag på rättning: att felhanteraren svarar 400 på felaktig input, eller att vi tolkar datumet själva och svarar med ett eget meddelande. Detaljerna finns i [C4a](Testloggar/C4a.md). Testet ska ändras först: raden som letar efter `endTime` i felsvaret blir aldrig grön och ska tas bort innan koden rättas.

Det här är en del av punkten "Ändra koden med flit och visa att ett test hittar felet" i [Översikt](Testloggar/Oversikt.md). Vi ändrade testdatan, inte koden, så den punkten är inte helt klar.

---

## Enhetstester för AuctionRules (2026-12-08)

**Varför enhetstester här.** Valideringen av namn och sluttid låg direkt i endpointen i `AuctionEndpoints.cs`. Kod i en endpoint kan bara testas genom ett riktigt anrop. Årsregeln (sluttid före år 1000) gick därför inte att testa alls, eftersom framtidsregeln alltid nekar först. Vi flyttade valideringen till en egen klass, `AuctionRules`, på samma sätt som `BidRules` och `UserRules`.

**TDD.** Testerna skrevs först, och bygget blev rött eftersom `AuctionRules` inte fanns. Sedan skrevs regeln tills alla tester blev gröna. När gruppen beslutade om minsta och största längd (fråga 2 och 3) ändrades först ett test: det som godkände en sluttid om 1 sekund togs bort, eftersom det motsade den nya regeln. Sedan lades nya tester till, och sist koden.

**Gränsvärden.** Testerna ligger runt varje gräns: 0, 1, 199, 200 och 201 tecken för namnet, 1 dag minus 1 sekund och exakt 1 dag, och exakt 1 månad och 1 månad plus 1 sekund. Fallen från C4a, sluttid om 100 år och år 9999, finns också med, så att testerna kan spåras tillbaka till fynden.

**Fast "nu".** `Validate` får tiden "nu" som parameter i stället för att läsa datorns klocka. Testerna använder en fast tidpunkt och ger därför samma resultat varje gång, på varje dator och i CI.

**Vad testerna inte visar:**
- **Att API:et använder regeln.** Endpointen har kvar sin egen kontroll. Ett API-test som visar att en sluttid om 1 sekund ger 400 behövs när endpointen har ändrats.
- **Att årsregeln fungerar.** Med regeln om högst 1 månad kan en sluttid före år 1000 aldrig nå årsregeln. Testet för år 999 blir grönt, men det är någon av de andra reglerna som nekar. Ett grönt test visar alltså bara att *något* nekade, inte *vilken* regel. Gruppen bör ta ställning till om årsregeln ska tas bort. **Beslutat 2026-12-16:** regeln behålls (fråga 19 i [C4a](Testloggar/C4a.md)). Ordningen rättades i PR #24, så testet kontrollerar nu rätt regel.
- **Fel i datumformatet (C4a-1).** Det felet uppstår när JSON-bodyn läses in, innan någon valideringskod körs, och kan därför inte enhetstestas.

**Påverkan framåt.** När endpointen börjar använda `AuctionRules` ger Postman-anrop med sluttider långt fram, till exempel `2030-01-01`, 400 i stället för 201. Samma gäller det hårdkodade datumet i *C5 Samtidiga bud*. De behöver en sluttid mellan 1 dag och 1 månad från nu, till exempel räknad i ett pre-request script.

---

## Analys av C7: lista auktioner (2026-12-08)

C7 kördes i två delar: först mot `main`, sedan mot grenen `feature-listning` (PR #4), som lägger till `?sort=name` och `?sort=endTime`. 29 tester, detaljerna finns i [C7](Testloggar/C7.md).

**Det som fungerar:**
- Grundanropet ger 200 OK, tider i UTC, och fel metod ger 405.
- Sorteringen på namn och sluttid ger exakt den väntade ordningen.
- **Sorteringen är skyddad mot SQL-injektion.** Sorteringsordet sätts in direkt i SQL-texten, vilket annars är en klassisk risk. Men bara `name` och `endTime` översätts till en kolumn, allt annat blir `id`. `?sort=name;DROP TABLE auctions` gav vanlig id-ordning, och tabellen fanns kvar. Inte ens databasens riktiga kolumnnamn `end_time` släpps igenom.

**Det som inte uppfyller kravet:**
- **Listan visar alla auktioner, även avslutade** (C7-1). Projektuppgiften kräver att man kan lista *aktiva* auktioner.
- **Listan saknar status och pris** (C7-6). De finns bara när man hämtar en auktion i taget. Därför går det inte heller att sortera på pris eller filtrera på status, som kravet nämner.
- **Fallande ordning, kategori och filtrering finns inte** (C7-5).

**Det tydligaste mönstret: tyst ignorerade parametrar** (C7-2). `?status=active`, `?category=musik`, `?sort=Name`, `?sort=endtime`, `?sort=hack` och två `sort`-värden gav alla 200 OK och id-ordning. Ingen kraschade, vilket är bra, men användaren får ingen signal om att filtret eller sorteringen inte användes. Det är motsatsen till C4a, där felaktig input kraschade med 500. Här är problemet i stället att felaktig input *godkänns*. Båda delarna hör till fråga 15: ska ett okänt värde ge 400 eller tyst id-ordning?

**200 OK bevisar ingenting här.** Statuskoden var 200 i alla C7-tester utom fel metod. Det var ordningen och antalet i svaret som visade felen. Ett Postman-test för listningen måste därför kontrollera innehållet, inte bara statuskoden. Samma lärdom som de okontrollerade C4a- och C4b-testerna i CI.

**Svenska tecken (C7-3).** "Åra" och "Ärm" kom före "Bokhylla", och "Öga" mellan "Lampa" och "Retrokonsol". Databasen skapas med sorteringsregeln `utf8mb4_unicode_ci`, som behandlar Å och Ä som A och Ö som O. Felet syntes bara för att vi testade med svenska ord. Seed-datan har inga namn som börjar på å, ä eller ö. En rättning måste göras i båda versionerna av `init.sql`, annars testar CI med en annan sortering än den vi kör lokalt. Det är samma problem med flera källor till testdata som beskrivs ovan.

**Kvarvarande risk (C7-4).** Auktion 6, 7 och 9 har samma sluttid. De kom i id-ordning alla tre gångerna, men SQL-frågan bestämmer inte det. Ett Postman-test som kontrollerar exakt ordning kan bli instabilt. Förslag: `ORDER BY end_time, id`.

**Testmiljön.** Seed-datan laddades den 4/12. Vid sessionen hade därför 8 av 10 auktioner hunnit ta slut, mot 5 av 10 enligt seed-skriptet. Det gjorde C7-1 extra tydligt, men visar att testdata som räknas från "nu" åldras. Att få igång Postman tog också tid: inget valt environment, tomma värden för `baseUrl` och `userPassword` i det delade environment, och en Login-request med fast e-post. Värden i ett delat environment följer inte med till andra personer.

**Vad som borde automatiseras:**

| Test | Nivå | Varför |
|---|---|---|
| Sortering på namn och sluttid ger rätt ordning | Integrationstest + Postman | Sorteringen sker i SQL. Postman skyddar hela kedjan i CI |
| SQL-injektion via `sort` ger aldrig 500, och tabellen finns kvar | Postman | Regressionstest för ett positivt fynd, så att skyddet inte försvinner vid en ändring |
| Bara aktiva auktioner visas | Postman + integrationstest | När fråga 11 är beslutad, med TDD |

---

## Automatisering av C7 (2026-12-09)

Efter sessionen gick vi igenom varje request i C7 och skrev kontroller i Postman. För varje request fick gruppen ta ställning till hur API:et **ska** fungera, eftersom ett test behöver ett förväntat svar. Det ledde till sju beslut på en dag.

### Beslut

| Fråga | Beslut | Regel |
|---|---|---|
| 11 | En lista med alla auktioner, och en lista med bara aktiva (`?status=active`) | L1, L2 |
| 16, delvis | Auktioner ska ha kategori och kunna filtreras på den. Detaljerna är inte beslutade | L3 |
| – | Sortering på namn följer svenskt alfabet. C7-3 är därmed en bugg | L4 |
| – | Samma sluttid sorteras på id, lägst först. C7-4 är därmed beslutad | L5 |
| 15 | Stora och små bokstäver spelar ingen roll i `sort`. Okända värden ger 400 med meddelande. Tomt värde är som ingen sortering | L6, L7, L8 |
| 18 | Ingen fallande ordning. Sluttid sorteras bara stigande | L9 |

Kvar att besluta: fråga 14 (standardordningen), 17 (fälten i listan), detaljerna om kategori i fråga 16, och om L7 ska gälla fler parametrar än `sort`.

### Testerna

| Request | Kontrollerar | Förväntat i dag, och uppmätt 9/12 där det finns |
|---|---|---|
| C7-01 Lista alla | Status, lista, exakt fyra fält, UTC. Sparar första auktionen åt C7-05 | Grönt. **Uppmätt:** scriptfel i testet för UTC, rättat, ska köras om |
| C7-01b, C7-03 Lista aktiva | C7-01b: bara auktioner med sluttid efter nu (L2). C7-03: ingen avbruten auktion, och starttid saknas eller är före nu (L2) | Gröna sedan PR #32. 9/12 var C7-03 rött, `auktion 1 är avslutad` |
| C7-02, C7-10 Sortera på sluttid | Stigande sluttid, samma sluttid i id-ordning (L5) | Rött på `main`, grönt i `feature-listning`. **Uppmätt:** C7-02 rött på `main` |
| C7-04 Kategori | Bara kategorin `musik`, och minst en auktion (L3) | Rött med avsikt. **Uppmätt:** rött, `expected undefined to deeply equal 'musik'` |
| C7-05 Visa en auktion | Samma värden som i listan, fler fält, `ended` stämmer med sluttiden | Grönt. **Uppmätt:** grönt ensam, rött i Run folder på grund av fel URL, rättat |
| C7-06 Utloggad | Listan är öppen, och användaren är verkligen utloggad | **Uppmätt: grönt**, alla tre testerna |
| C7-07 Fel metod | 405, aldrig 500 | **Uppmätt: grönt** |
| C7-08 Utan sortering | id-ordning | Grönt. **Uppmätt:** fel URL från sessionen, rättat, ska köras om |
| C7-09 Sortera på namn | Svensk bokstavsordning (L4) | **Rött 9/12** mot `main` |
| C7-11, C7-12 Fel skiftläge | Sorterar ändå rätt (L6) | Rött med avsikt |
| C7-13, C7-14, C7-16, C7-18 Okända värden | 400 med meddelande (L7). C7-16 kontrollerar också att tabellen finns kvar | Rött med avsikt, utom att tabellen finns kvar |
| C7-15 Tomt värde | id-ordning (L8) | Grönt. Skyddar mot att tomt börjar ge 400 när L7 byggs |
| C7-17 Tabellen finns kvar | Dubblett av sista testet i C7-16, kvar som spår | Grönt |
| C7-19 `order=desc` | Aldrig fallande ordning (L9) | Rött på `main`, grönt i `feature-listning` |
| C7-20 Skapa auktion med Å, Ä eller Ö | 201, namnet sparas exakt, och svensk ordning med `?sort=name` (L4). Pre-request loggar in och räknar fram sluttiden | **Uppmätt:** grönt, alla tre testerna, efter att scriptfelet rättats. Testet för ordningen är **grönt av fel skäl**, se nedan |

**Två körningar med Run folder, 9/12.** Den första visade 8 gröna och 4 röda tester. Tre av de röda var röda med avsikt (C7-02, C7-03, C7-04), och det fjärde var ett fel i testet (C7-01). C7-03 är grönt sedan PR #32. Efter rättningarna av C7-01, C7-05, C7-08 och C7-20 gav den andra körningen 49 tester. Exakt **12 requester är röda, alla med avsikt**:
- **Sortering:** C7-02, C7-09, C7-10, C7-11, C7-12 och C7-19, eftersom API:et kör koden från `main`, där `sort` ignoreras.
- **Okända värden:** C7-13, C7-14, C7-16 och C7-18 ger 200 i stället för 400 (L7).
- **Filter:** C7-03 (status, grönt sedan PR #32) och C7-04 (kategori).

Alla andra är gröna. Det betyder att alla röda tester nu är röda av rätt skäl, och att de beskriver kod som inte är byggd. C7-01b lades till i samlingen 2026-12-15. Både C7-01b (sluttiden) och C7-03 (starttid och avbrutna) finns i Postman och är gröna.

### Vad som var lärorikt

**Testerna tvingade fram besluten.** Under sessionen kunde vi skriva "200 OK, id-ordning" och gå vidare. När vi skulle skriva ett test måste vi bestämma vad som är **rätt**, till exempel om `?sort=Name` ska ge 400 eller sortera på namn. Ett test kan inte skrivas mot ett krav som inte finns. Det är samma lärdom som C4a-3 och C4a-4 i går, men nu för sju frågor i rad.

**Tre sorters tester, beroende på om beslutet finns:**
- **Beslutat och byggt:** testet är grönt, till exempel C7-08 och C7-15.
- **Beslutat men inte byggt:** testet är **rött med avsikt**, till exempel C7-01b och C7-11. Det beskriver vad koden ska göra, och blir grönt när den byggs. Det är TDD på API-nivå.
- **Inte beslutat:** testet godtar flera svar, eller är bortkommenterat, till exempel C7-19 för `order` och fram till beslutet C7-04 för kategori. Det skyddar bara mot krasch.

**Ett test kan vara grönt av fel skäl.** Det hände fyra gånger:
- C7-20 kontrollerar att den nya auktionen med Å, Ä eller Ö hamnar rätt med `?sort=name`. Testet är grönt på `main`, fast `sort` ignoreras. Den nya auktionen får högst id och hamnar sist, och i svensk ordning kommer Å, Ä och Ö efter Z. Testet kontrollerar bara den nya auktionens plats, inte hela listan. Det är C7-09 som visar buggen C7-3.
- Kontrollen av samma sluttid i id-ordning är grön i dag, men bara för att databasen råkar ge id-ordning (C7-4).
- Ett test som går igenom en tom lista med `forEach` kontrollerar ingenting. C7-04 har därför också en kontroll av att listan inte är tom.
- C7-06 kontrollerar att användaren verkligen är utloggad. Annars kunde testet bli grönt fast det testade en inloggad användare.

**Testerna räknar inte med testdatan.** Inget test kräver ett visst antal auktioner eller vissa id:n. Sortering kontrolleras genom att jämföra varje auktion med den före. Det gör att testerna fungerar både lokalt och mot CI:s testdata, som har andra auktioner, vilket var problem 1 under *Analys av testdatan*.

**Tester som beror på varandra måste köras i ordning.** C7-05 hämtar auktionen som C7-01 sparat i miljön (`listAuctionId`). Först kraschade C7-05, eftersom C7-01 inte sparade något. Vi lät C7-01 spara variabeln och tog bort Pre-request-scriptet i C7-05. Lärdomen är att ett beroende mellan tester ska vara så enkelt som möjligt och stå i loggen. Run folder kör i mappens ordning, men den som kör C7-05 ensam måste köra C7-01 först.

**Första körningen hittade fel i testerna, inte i API:et.** Alla oväntade fel i Run folder låg i Postman:
- **C7-01:** `lista` användes i ett test innan raden som skapade den hade körts (`ReferenceError`).
- **C7-05 och C7-08:** URL:erna var kvar från den utforskande sessionen, `/api/auctions/2` och `/api/auctions/10`.
- **C7-20:** ett eget anrop med `pm.sendRequest` kontrollerade inte om det lyckades. Felet kastades utanför testet, så testet registrerades aldrig.

Det sista är det farligaste: **ett test som saknas syns inte som rött.** Körningen såg bara ut att ha ett test mindre. Lärdomen är att `pm.test` ska ligga inne i callbacken till `pm.sendRequest`, och att en request som återanvänds från en utforskande session måste kontrolleras innan den får automatiska tester. Det är samma lärdom som i C4a: ett misslyckat test kan lika gärna bero på testet som på koden.

**Säkerhet syns i testerna.** C7-13 och C7-16 skyddar mot att någon i framtiden skickar `sort` direkt till SQL. Om skyddet försvinner blir de röda.

---

## Rekommendationer

I prioritetsordning:

1. **Lägg till kontroller i Postman-testfallen för auktioner** och rätta bodyn i C4a-03 och C4a-05. C4a-03 och C4a-05 blir då röda tills C4a-1 och C4a-2 är rättade. Det är rött test först, och sedan rättning, som testplanen kräver. **Påbörjat 7/12** med C4a-01 och C4a-02.
2. **Gör Postman-testerna oberoende av testdatan.** Låt *Setup* skapa egen användare och auktion i stället för att använda `luffy`, auktion 1, 106, 111 och 113. Då fungerar samlingen både lokalt och i CI. Den avslutade auktionen till TF-B15 behöver fortfarande komma från seed.
3. ~~**En källa till testdata.** Låt CI köra `SimpleAuctions/Database/init.sql` och seed-skriptet, i stället för en egen kopia.~~ **Beslutat 2026-12-16:** görs inte. CI behåller bara `.github/database/init.sql`, se problem 1 under *Analys av testdatan*.
4. **Byt det hårdkodade datumet** i *Skapa auktion* mot `{{futureTime}}`.
5. **Integrationstester i `BidRepositoryTest.cs`:** R6 med gränsvärdena (1 sekund före och exakt sluttid) och samtidiga bud med `Task.WhenAll`, upprepat många gånger. **Samtidiga bud klart 15/12** (#36): 10 bud samtidigt, plus mutationstest som visar att testet blir rött utan `FOR UPDATE`.
6. **Uppdatera dokumentationen:** R4 och R6 i `regler.md`, status för C4b-2 och C5-1, beslut i fråga 10, och inventeringen i testplanen. **C5-1 och fråga 10 klart 15/12** (#36), R4 och R6 i `regler.md` i #41.
7. ~~**Genomför C7**, lista auktioner.~~ **Klart 8/12.** Det bekräftade att avslutade auktioner visas, se *Analys av C7*.
8. **Ta beslut i fråga 1 och 4–9**, så att C4a-5 kan byggas med TDD. Fråga 2 och 3 är beslutade 8/12.
9. **Låt endpointen använda `AuctionRules`**, och lägg till ett API-test som visar att en sluttid om 1 sekund ger 400. Uppdatera samtidigt Postman-anropen med sluttider långt fram, annars blir CI rött.
10. **Samla arbetet på en gren.** `AuctionRules` och dess tester ligger på `docs/testplan-c4a` med en äldre C4a-logg. Flytta in dem, och rätta numreringen till C4a-3, C4a-4 och fråga 19. **Påbörjat 9/12:** `main` är mergad in i `docs/testplan-c4a`, konflikten i C4a-loggen är löst och numreringen rättad. `docs/testplan-c4a` är också mergad in i `Listing-tester-C7`, så de två PR:erna inte krockar. Kvar: PR:erna till vårt eget repo. Den förra PR:en hamnade av misstag hos lärarens repo, som vårt är forkat från, och stängdes utan merge. Kontrollera alltid *base repository* när en PR skapas.
11. **Granska PR #4 (`feature-listning`) med C7-resultaten.** Sorteringen fungerar, men se C7-2, C7-3 och C7-4.
12. **Ta beslut i fråga 14 och 17** om listningen, detaljerna om kategori i fråga 16, och om L7 ska gälla fler parametrar än `sort`. Fråga 11, 15 och 18, och delvis 16, beslutades 9/12.
13. **Bygg koden för L2 och L4–L8** så att de röda C7-testerna blir gröna. Ordningen och stegen finns under *Kod att bygga i VS Code* i [C7](Testloggar/C7.md). Börja med L2, listan med aktiva, eftersom den bara kräver kod.
14. **Flytta C7-testerna till samlingen som körs i CI**, och exportera den till `.github/tests/`. I dag ligger de bara i den egna samlingen. Tänk på att flera är röda med avsikt, så CI blir rött tills koden är byggd. Bestäm i gruppen om det är okej, eller om de ska läggas till först när koden är klar.
