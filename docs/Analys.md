# Analys av testarbetet – läget 2026-12-07

Gry Holgersson · gren `Gry` · gäller koden på `main` (`2ee49da`)

Analysen sammanfattar vad gruppen har testat fram till i dag, vad testerna faktiskt visar och vad som återstår. Underlaget är testplanen, testloggarna C4a–C7, seed- och SQL-skripten, Postman-samlingen som körs i CI och koden på `main`.

- Testplan: [Testplan – inledande testning](Testplan%20–%20inledande%20testning.md)
- Testloggar: [Översikt](Testloggar/Oversikt.md), [C4a](Testloggar/C4a.md), [C4b](Testloggar/C4b.md), [C5](Testloggar/C5.md), [C7](Testloggar/C7.md)
- Regler: [regler.md](regler.md)

---

## Sammanfattning

1. **De två allvarligaste fynden är åtgärdade i koden.** Bud efter sluttid (C4b-2, R6) och samtidiga lika höga bud (C5-1, R4) rättades i `7ced936`. Båda täcks av Postman-tester i CI. De saknar fortfarande tester på lägre nivå.
2. **Auktionsdelen skyddas inte av CI.** Postman-samlingen har 22 kontroller (`pm.test`). Ingen av dem gäller att skapa eller visa auktioner. Testfallen C4a-01 till C4b-04 körs, men de godkänns alltid, eftersom de inte kontrollerar något. Under dagen har vi börjat rätta det: C4a-01 och C4a-02 har nu kontroller, se *Automatisering av C4* nedan.
3. **Testdatan finns i tre versioner som inte stämmer med varandra.** Postman-testerna fungerar bara mot CI:s egen databas, inte mot den seed vi kör lokalt.
4. **Dokumentationen har inte hunnit med koden.** Testloggarna och `regler.md` säger att C4b-2, C5-1 och R6 inte är åtgärdade, och fråga 10 står som ej beslutad, fast koden redan har valt en lösning.
5. **Fem buggar och saknade regler från C4a är fortfarande öppna** (C4a-1 till C4a-5), liksom R3, R5 och fråga 1–9. C7 (lista auktioner) är inte påbörjad.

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
| `AuctionApiTest`, `AuthApiTest`, `BidApiTest`, `BidRepositoryTest`, `UserApiTest`, `UserRepositoryTest` | 0, filerna är tomma | – |
| Postman-samlingen (CI) | 22 kontroller: inloggning 9, bud 10, samtidighet 3 | API |

---

## Testnivåer: vad täcks var

| Område | Enhet | Integration | API (Postman i CI) | Utforskande |
|---|---|---|---|---|
| Budregler R1, R2, R4 | Ja | Nej | Ja (TF-B1–B7) | Ja (TF1–TF8) |
| R4 vid samtidiga bud (C5-1) | Går inte | Nej | Ja, en körning (TF-S3, TF-S5) | Ja (C5) |
| R6 bud efter sluttid (C4b-2) | Nej | Nej | Ja (TF-B15) | Ja (C4b) |
| Lösenord | Ja | Nej | Nej | Delvis |
| Inloggning och session | – | – | Ja (TF-L1–L8) | Delvis (C3) |
| Skapa auktion (C4a) | Nej | Ja, bara att den sparas | Påbörjat 7/12: C4a-01 kontrollerar inloggning, namn och säljare. C4a-02 kontrollerar att `sellerId` i bodyn ignoreras. Övriga saknar kontroll | Ja (C4a) |
| Visa auktion, vinnare och pris (C4b) | Nej | Bara okänt id | **Körs men kontrolleras inte** | Ja (C4b) |
| Lista auktioner (C7) | Nej | Nej | Nej | Nej |

**Mönstret:** budreglerna testas på flera nivåer. Auktionsdelen, som vårt par ansvarar för, är grundligt utforskad men saknar nästan helt automatiska tester. Det vi lärde oss i C4a och C4b skyddas alltså inte mot att gå sönder igen.

---

## Fynd och status

Statusen nedan gäller koden på `main` i dag. Den skiljer sig från testloggarna, som skrevs före rättningen den 5/12.

| # | Fynd | Status i koden | Test som visar det | Status i loggen |
|---|---|---|---|---|
| C2-1 | E-post med domän utan punkt, till exempel `a@localhost`, godkänns och ger 201 | Öppen, väntar på fråga 12 | C2-E11 (API, Albin och Martin): `c2e11@localhost` ger 201 | Ej åtgärdat |
| C4a-1 | Ogiltigt datum ger 500 | Öppen. **Bekräftad igen 7/12** | TF-C4a3 (API), rött som förväntat: `"imorgon"` ger 500 | Ej åtgärdat |
| C4a-2 | `"name": null` ger 500 | Öppen, ska bekräftas | TF-C4a5 (API), rättat 7/12. Förväntat grönt enligt koden, så fyndet kan avskrivas om körningen bekräftar det | Ej åtgärdat |
| C4a-3, C4a-4 | Ingen minsta eller största längd på en auktion | Öppen, väntar på fråga 2 och 3 | – | Ej åtgärdat |
| C4a-5 | Tid utan tidszon tolkas som serverns lokala tid | Öppen, väntar på fråga 1 | – | Ej åtgärdat |
| C4b-1 | Två lika höga bud i testdatan | Avsiktligt gränsfall i seed (auktion 10) | – | Ej åtgärdat |
| C4b-2 | Bud på avslutad auktion godkänns och byter vinnare | **Åtgärdat i `7ced936`** | TF-B15 (API) | Ej åtgärdat, behöver uppdateras |
| C5-1 | Samtidiga lika höga bud godkänns båda | **Åtgärdat i `7ced936`** | TF-S3 och TF-S5 (API) | Ej åtgärdat, behöver uppdateras |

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
| C5, C5-1 | Ej åtgärdat | Åtgärdat i `7ced936` |
| C5, fråga 10 | Ej beslutat | Koden använder alternativ A, transaktion med lås |
| Testplanen, inventeringen | R6 inte byggd, uppdaterad mot `4cd2d41` | Koden har ändrats sedan dess |
| Testplanen, rad 8 | "Skriver lite här." | Testtext från `2ee49da`, ska tas bort |
| README | `reset.sql` ger testdatan | CI och Postman använder en annan testdata |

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

## Rekommendationer

I prioritetsordning:

1. **Lägg till kontroller i Postman-testfallen för auktioner** och rätta bodyn i C4a-03 och C4a-05. C4a-03 och C4a-05 blir då röda tills C4a-1 och C4a-2 är rättade. Det är rött test först, och sedan rättning, som testplanen kräver. **Påbörjat 7/12** med C4a-01 och C4a-02.
2. **Gör Postman-testerna oberoende av testdatan.** Låt *Setup* skapa egen användare och auktion i stället för att använda `luffy`, auktion 1, 106, 111 och 113. Då fungerar samlingen både lokalt och i CI. Den avslutade auktionen till TF-B15 behöver fortfarande komma från seed.
3. **En källa till testdata.** Låt CI köra `SimpleAuctions/Database/init.sql` och seed-skriptet, i stället för en egen kopia.
4. **Byt det hårdkodade datumet** i *Skapa auktion* mot `{{futureTime}}`.
5. **Integrationstester i `BidRepositoryTest.cs`:** R6 med gränsvärdena (1 sekund före och exakt sluttid) och samtidiga bud med `Task.WhenAll`, upprepat många gånger.
6. **Uppdatera dokumentationen:** R4 och R6 i `regler.md`, status för C4b-2 och C5-1, beslut i fråga 10, och inventeringen i testplanen.
7. **Genomför C7**, lista auktioner. Projektuppgiften kräver att man kan lista *aktiva* auktioner, men enligt koden visas även avslutade.
8. **Ta beslut i fråga 1–9**, så att C4a-3, C4a-4 och C4a-5 kan byggas med TDD.
