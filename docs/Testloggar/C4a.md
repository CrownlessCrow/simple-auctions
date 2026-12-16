# Testlogg C4a – skapa auktioner

- Alla regler finns i [regler.md](../regler.md).
- Nästa session: [C4b – visa auktioner](C4b.md).
- Tester och fynd från före sessionerna: [Översikt](Oversikt.md).

Senast uppdaterad: 2026-12-16

---

## Sammanfattning

Utforskande test i Postman, 2026-12-02, Ida + Gry. 44 tester körda.

| Resultat | Antal | Vad |
|---|---|---|
| OK | 30 | Inloggning, behörighet, namnregler, tidszoner med offset, tom body, fel Content-Type, SQL-injektion |
| Buggar | 2 | **C4a-1:** ogiltigt datum kraschar med 500 (6 tester). **C4a-2:** `"name": null` kraschar med 500 (ska bekräftas) |
| Saknade regler | 3 | **C4a-3** och **C4a-4:** ingen minsta eller största längd på en auktion. Beslutat 2026-12-08: minst 1 dag och högst 1 månad. Från 29–31 januari är gränsen sista dagen i februari. **C4a-5:** tid utan tidszon tolkas som serverns lokala tid |
| Fel i testet | 3 | Fel metod (405), ogiltig JSON med enkla citattecken (C4a-6), ett 500-fel som inte gick att återskapa |
| Frågor till gruppen | 8 | Fråga 1–6, 19 och 20. Fråga 2 och 3 beslutades 2026-12-08, fråga 20 2026-12-15, fråga 19 2026-12-16 |

**Viktigaste fynden:**
1. Ogiltig input kraschar programmet (500) i stället för att ge ett tydligt fel (400). Troligen en och samma fix för C4a-1 och C4a-2.
2. Tid utan tidszon tolkas som serverns lokala tid, så resultatet skiljer sig lokalt och i molnet (C4a-5).
3. Det saknades regler för hur kort och hur lång en auktion får vara (C4a-3 och C4a-4). Beslutat 2026-12-08: minst 1 dag och högst 1 månad, regel A3 och A4 i [regler.md](../regler.md).

**Att automatisera:**

| Testfall-id | Test | Nivå | Varför | Status |
|---|---|---|---|---|
| TF-C4a1 | Giltig auktion skapas (201) | API-test | Grundfallet. Kontrollerar sparade värden, inte bara statuskod | Klart 7/12 |
| TF-C4a2 | `sellerId` i bodyn ignoreras, säljaren tas från sessionen | API-test | Beslutat. Kräver inloggning och sessionen | Klart 7/12 |
| TF-C4a3 | Ogiltigt datum ger 400 (C4a-1) | API-test | Regressionstest när buggen är rättad. Kan inte enhetstestas, eftersom felet uppstår när JSON:en läses in, innan någon valideringskod körs | Skrivet 7/12, rött tills C4a-1 är rättad |
| TF-C4a4 | Sluttid i det förflutna ger 400 | API-test | Regeln "sluttiden måste vara i framtiden" | Skrivet 7/12 |
| TF-C4a5 | `"name": null` ger 400 (C4a-2) | API-test | Regressionstest när buggen är rättad | Skrivet 7/12 |
| TF-C4a6 | Skapa auktion utan inloggning ger 401 med felmeddelande | API-test | Behörighet kan bara testas genom ett riktigt anrop. Kravet på felmeddelande står i [regler.md](../regler.md#behörighet) | Skrivet 9/12, rött 9/12 tills 401 har felmeddelande |
| – | Tidszoner sparas som samma UTC-tid | API-test | Kontrollerar sparat värde, inte bara statuskod. Inget testfall-id än | Delvis: integrationstest 8/12 |
| – | Gränsvärden för namn: tomt, bara mellanslag, `null`, 1, 199, 200, 201 tecken, 200 tecken med mellanslag runt om | Enhetstest | Snabbt och isolerat | Skrivet 2026-12-08 i `AuctionRulesTest` |
| – | Sluttid i framtiden: precis nu och 1 sekund sedan nekas | Enhetstest | Testet bestämmer själv vad "nu" är, så resultatet blir samma varje gång | Skrivet 2026-12-08 i `AuctionRulesTest` |
| – | Sluttid före år 1000 nekas | Enhetstest | Kan bara nås i ett enhetstest där "nu" sätts långt bak i tiden. Se fråga 19 | Skrivet 2026-12-08 i `AuctionRulesTest` |
| – | Minsta och största längd på en auktion (C4a-3, C4a-4) | Enhetstest | Byggs med TDD nu när gruppen har beslutat gränserna | Skrivet 2026-12-08 i `AuctionRulesTest` |
| – | Sluttid om 1 sekund och om 100 år ger 400 | API-test | Skulle visa om endpointen använder `AuctionRules`. I dag har `POST /api/auctions` egna kontroller i `AuctionEndpoints` och anropar inte `AuctionRules.Validate` | Ej skrivet |

**Delvis automatiserat (2026-12-08):** att en sluttid med tidszon sparas som samma tidpunkt i UTC testas nu i `Create_EndTimeWithOffset_ReturnsSameInstantInUtc` (integrationstest, `+01:00`). API-testet i tabellen återstår, eftersom integrationstestet inte går via JSON och endpointen.

API-testerna TF-C4a1–TF-C4a6 och enhetstesterna är skrivna. Övriga API-tester är förslag som gruppen behöver godkänna.

---

## Testfall i Postman

Testfallen ligger i mappen *Testfall Skapa auktion*. C4a-03 (TF-C4a3) ligger i den mappen, och C4a-06 (TF-C4a6) ligger i mappen *Utloggad*. Båda körs som vanliga tester i CI. (Tidigare låg de i mappen *Kända fel*, som körs i ett eget steg i CI som får misslyckas. TF-C4a3 flyttades därifrån i PR #22 och TF-C4a6 i PR #31.) Samlingen är `.github/tests/SimpleAuctions.postman_collection.json` och körs med Newman i CI. Läget gäller main 2026-12-15.

**Obs:** testfallen har id med två siffror (C4a-01), fynden har en siffra (C4a-1). Kolumnen *Testar* visar vilket fynd ett testfall hör till.

| Testfall | Anrop | Testdata | Förväntat | Testar | Kontroll i dag | Att åtgärda | Status |
|---|---|---|---|---|---|---|---|
| C4a-01 Giltig auktion (TF-C4a1) | `POST /api/auctions`, inloggad | `"name": "Test"`, `endTime` om 24 timmar | 201 Created, `Location` pekar på `/api/auctions/{id}` | Grundfallet | 3 kontroller: auktionen skapas, namnet stämmer, `sellerId` är den inloggade användaren. Se *Automatisering 2026-12-07* | Kontrollera också `Location` | Grönt 7/12 (3 av 3). Rött med flit i felkontrollen |
| C4a-02 `sellerId` i bodyn ignoreras (TF-C4a2) | `POST /api/auctions`, inloggad | Som C4a-01, plus `"sellerId": 8` (en seed-användare, inte vi) | 201 Created, `sellerId` i svaret är den inloggade användarens id, inte 8 | Observation om `sellerId`, beslutad att automatisera | 2 kontroller: auktionen skapas, `sellerId` är inte 8 och är den inloggade användaren. Se *Automatisering 2026-12-07* | – | Grönt 7/12 (2 av 2). Rött med flit i felkontrollen |
| C4a-03 Ogiltigt datum (TF-C4a3) | `POST /api/auctions`, inloggad | `"endTime": "imorgon"` | 400 Bad Request med ett felmeddelande | Fynd C4a-1 | 2 kontroller: statuskod 400, och att `message` finns. Se *TF-C4a3* nedan | Lägg till fler ogiltiga datum, t.ex. `"2030-13-01T12:00:00Z"` | **Rött 7/12, som förväntat:** 500 i stället för 400. C4a-1 är bekräftat igen |
| C4a-04 Sluttid i det förflutna (TF-C4a4) | `POST /api/auctions`, inloggad | `"endTime": "2026-12-02T15:45:00+01:00"` | 400 Bad Request med ett felmeddelande | Validering av sluttid, som var OK i den utforskande sessionen | 2 kontroller: statuskod 400, och att `message` finns. Se *TF-C4a4* nedan | – | Förväntat grönt enligt koden. Körningen är inte sparad |
| C4a-05 `"name": null` (TF-C4a5) | `POST /api/auctions`, inloggad | `"name": null`, giltig `endTime` | 400 Bad Request med meddelande om att namn måste anges | Fynd C4a-2 | 2 kontroller: statuskod 400, och att `message` finns. Se *TF-C4a5* nedan | – (bodyn rättad 7/12, nu värdet `null` utan citattecken) | Förväntat grönt enligt koden. Körningen är inte sparad. Blir det grönt kan C4a-2 avskrivas som ej återskapad |
| C4a-06 Skapa auktion utloggad (TF-C4a6) | `POST /api/auctions`, efter utloggning | Som C4a-01 | 401 Unauthorized, ingen auktion skapas | Behörighet | 2 kontroller: statuskod 401, och att `message` finns och inte är tom. Se *TF-C4a6* nedan | Koden: 401 ska ge ett felmeddelande (gruppens beslut 9/12) | Rött 9/12, som förväntat: 401 utan felmeddelande. Grönt när koden ändras (TDD) |

Fram till 2026-12-07 hade inget testfall en `pm.test`, så Newman räknade alla som godkända oavsett svar. C4a-01 är det första som har kontroller.

### Automatisering 2026-12-07

Ida + Gry. Ida körde API:et och databasen på sin dator. Vi bestämde tillsammans vad som skulle kontrolleras, och jag dokumenterade.

| Testfall | Skrevs av |
|---|---|
| TF-C4a1 (C4a-01) | Ida |
| TF-C4a2 (C4a-02) | Ida och Gry tillsammans, i en live-session i Postman |

**Nya namn i Postman:** testfallen döptes om under dagen, från `C4a-01` till `TF-C4a1` och så vidare, i samma stil som `TF-B1` för bud. Då krockar de inte med fyndens id (C4a-1). Loggen använder de gamla id:na i tabellerna, med det nya namnet inom parentes. Mellanslaget i `TF -C4a3` och `TF -C4a4` är borttaget (rättat 7/12), så nu går alla namn att söka på.

#### TF-C4a1 Giltig auktion (C4a-01)

**Testfall:** C4a-01 Giltig auktion, `POST /api/auctions` som inloggad användare.

**Vad vi kontrollerar:** inloggning, användare och namn.

| Kontroll (`pm.test`) | Vad den visar | Resultat |
|---|---|---|
| Auktionen skapades korrekt | En inloggad användare kan skapa en auktion | Godkänd |
| Auktionens namn är korrekt | Namnet i svaret är samma som namnet vi skickade | Godkänd |
| SellerId är samma som userId | Säljaren är den inloggade användaren | Godkänd |

**Sparad version (Post-response i Postman):**

```javascript
pm.environment.set("auctionId", pm.response.headers.get("Location").split("/").pop());

pm.test("Auktionen skapades korrekt", function () {
    pm.response.to.have.status(201)});
pm.test("Auktionens namn är korrekt", function () {
    pm.expect(pm.response.json().name).to.eql("Test")});
pm.test("SellerId är samma som userId", function() {
    pm.expect(pm.response.json().sellerId).to.eql(pm.environment.get("userId"))});
```

**Kontroll av att testet kan bli rött:** efter den gröna körningen ändrade vi med flit namnet i bodyn till `"Test2"`, medan kontrollen fortfarande väntade sig `"Test"`. Resultatet:

| Kontroll | Resultat |
|---|---|
| Auktionen skapades korrekt | Godkänd |
| Auktionens namn är korrekt | **Underkänd:** `AssertionError: expected 'Test2' to deeply equal 'Test'` |
| SellerId är samma som userId | Godkänd |

Bara namnkontrollen blev röd, och felmeddelandet visar både vad som kom tillbaka (`Test2`) och vad som förväntades (`Test`). Testet upptäcker alltså ett fel namn, och de andra kontrollerna påverkas inte. Efter kontrollen ändrade vi tillbaka.

**Varför vi gjorde så:** ett test som aldrig kan bli rött bevisar ingenting. Det var just problemet med testfallen före i dag: de godkändes alltid. Genom att framkalla felet med flit vet vi att kontrollen faktiskt kontrollerar något.

**Begränsning:** vi ändrade testdatan, inte koden. Testet visar att det upptäcker ett namn som inte stämmer med det vi skickade. Ett test där koden ändras med flit, till exempel så att namnet inte trimmas, återstår.

#### TF-C4a2 SellerId i bodyn ignoreras (C4a-02)

**Testfall:** `POST /api/auctions` som inloggad användare, med ett `sellerId` i bodyn som inte är vårt eget:

```json
{ "name": "Test", "endTime": "{{futureTime}}", "sellerId": 8 }
```

Användare 8 är en seed-användare. Vi valde ett id som säkert inte är vårt, annars kan testet bli grönt av fel anledning. Vår inloggade användare hade id 15 (`userId` i Postman-miljön).

**Hur testet växte fram:**

| Steg | Kontroll | Resultat | Vad vi lärde oss |
|---|---|---|---|
| 1 | `sellerId` i svaret ska vara `null` | Fungerade inte. Svaret hade `sellerId` 15, inte `null` | Testet var fel, inte koden. Servern tar inte bort `sellerId`, den sätter det till den inloggade användaren. Det vi ville bevisa är att säljaren blir **den inloggade**, inte 8 |
| 2 | Ett test som vi ville skulle misslyckas | Underkänt, som vi trodde. Felmeddelandet visade att det stod 8 men att testet ville ha 15 | Testet kan bli rött, och felmeddelandet visar båda värdena |
| 3 | `sellerId` är inte 8 (`to.not.eql(8)`), och `sellerId` är samma som `userId` (`to.eql(...)`) | Godkänt | Servern ignorerar `sellerId` i bodyn och använder sessionen |

**Slutlig version (Post-response i Postman):**

```javascript
pm.environment.set("auctionId", pm.response.headers.get("Location").split("/").pop());

pm.test("Auktionen skapades korrekt", function () {
    pm.response.to.have.status(201);
});
pm.test("SäljarId i bodyn ignoreras", function () {
    pm.expect(pm.response.json().sellerId).to.not.eql(8);
    pm.expect(pm.response.json().sellerId).to.eql(pm.environment.get("userId"));
});
```

| Kontroll (`pm.test`) | Resultat |
|---|---|
| Auktionen skapades korrekt | Godkänd, 201 Created |
| SäljarId i bodyn ignoreras | Godkänd |

**Varför två rader i samma kontroll:** `to.not.eql(8)` visar att servern inte använde bodyns värde. `to.eql(userId)` visar att den använde sessionen. Den första raden ensam hade godkänts även om säljaren blev någon helt annan.

**Kvarvarande risk:** testet förutsätter att den inloggade användaren aldrig har id 8. Mot CI:s databas och efter `reset.sql` får egna användare id över 10, så det håller där.

#### TF-C4a3 Ogiltigt datum (C4a-03)

**Testfall:** `POST /api/auctions` med texten `"imorgon"` som sluttid:

```json
{ "name": "Test", "endTime": "imorgon" }
```

**Resultat:** programmet kraschar och svarar **500 Internal Server Error**:

```json
{
    "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
    "title": "An error occurred while processing your request.",
    "status": 500,
    "traceId": "00-88f2445b1984124c398504c0363b8843-d525452670f07fa1-00"
}
```

**Det här är fyndet C4a-1, bekräftat igen.** Vi hittade det först i den utforskande sessionen 2/12, med sex olika ogiltiga datum. Nu har vi återskapat det med ett testfall i Postman, och testet är **rött**, som det ska vara. Koden är inte rättad. När den rättas och svarar 400 blir testet grönt och fungerar sedan som regressionstest. Det är rött test först, enligt testplanen.

**Bra att se:** svaret avslöjar ingen intern information, som en stackspårning eller sökvägar i koden. Det är bara ett allmänt felmeddelande. Felet är alltså att API:et kraschar på felaktig input, inte att det läcker information.

**Kontrollerna, sparad version (Post-response):**

```javascript
pm.test("Auktionen skapades inte", function () {
    pm.expect(pm.response.code).to.eql(400)});
pm.test("Datumet är ogiltigt", function() {
    pm.expect(pm.response.json().message).to.be.a("string").and.not.to.be.empty;
});
```

| Kontroll | Resultat i dag | Varför |
|---|---|---|
| Auktionen skapades inte | Underkänd | Svaret är 500, inte 400 |
| Datumet är ogiltigt | Underkänd | Felsvaret har inget `message` |

**Så ändrades kontrollen under dagen.** Den första versionen, som syns på skärmbilden, såg ut så här:

```javascript
pm.test("Datumet är ogiltigt", function() {
    pm.expect(pm.response.json().endTime).to.include("Datumet är ogiltigt");
    pm.expect(pm.response.json().message).to.equal("Datumet måste ha formatet YYYY-MM-DDT00:00:00");
});
```

Den hade två problem, och båda är rättade i den sparade versionen:

- **Raden med `endTime` kontrollerade fel sak.** Ett felsvar innehåller ingen auktion, så `endTime` finns aldrig där. Raden hade blivit röd även när koden var rättad, och då hade vi inte vetat om ett rött test berodde på koden eller på testet. Raden är borttagen.
- **Kontrollen krävde en exakt text som inte är bestämd.** Det finns inget sådant felmeddelande i koden, och texten är inte beslutad i `regler.md`. Formatet i texten saknade dessutom tidszon, som fråga 1 (C4a-5) handlar om. Nu kontrollerar testet bara att det finns ett felmeddelande (`message` är en text som inte är tom). Testet blir grönt oavsett hur meddelandet formuleras.

Raden som sparade `auctionId` från `Location` är också borttagen. Den hade kraschat, eftersom ett felsvar inte har någon `Location`-header.

**Varför det blir 500 (hypotes, inte testad):** `endTime` är en `DateTimeOffset` i `CreateAuctionDto`. Texten `"imorgon"` går inte att läsa in som ett datum, så felet uppstår redan när bodyn läses, innan koden i endpointen körs. Valideringen som ger 400 nås aldrig. API:et körs i Development-läge, både lokalt och i CI. Där kastas sådana fel vidare och fångas av `UseExceptionHandler()` i `Program.cs`, som svarar 500.

Så prövar vi hypotesen: kör API:et med `ASPNETCORE_ENVIRONMENT=Production` och skicka samma anrop. Blir svaret 400 stämmer den.

**Två sätt att rätta koden:**
| Alternativ | Hur | Fördel | Nackdel |
|---|---|---|---|
| A | Låt felhanteraren i `Program.cs` svara 400 när bodyn inte går att läsa | En liten ändring som rättar alla sådana fel på en gång | Felsvaret får standardformatet med `title` och `detail`, inget `message`. Kontrollen "Datumet är ogiltigt" förblir då röd |
| B | Ta emot `endTime` som text och tolka den själva med `DateTimeOffset.TryParse`. Svara 400 med `message` om det misslyckas | Svaret får samma form som övriga valideringsfel i endpointen, med `message`. Tolkningen kan flyttas till `AuctionRules` och enhetstestas | Mer kod |

Förslag: alternativ B, eftersom testet och övriga felsvar använder `message`. Beslutet tas av gruppen.

**Ordning:** 1) ~~ta bort raden med `endTime` i testet~~ klart 7/12, 2) ~~kontrollera bara att ett meddelande finns~~ klart 7/12, 3) rätta koden, 4) kör testet och se det bli grönt.

#### TF-C4a4 Sluttid i det förflutna (C4a-04)

**Testfall:** `POST /api/auctions` med en sluttid som redan har passerat:

```json
{ "name": "Test", "endTime": "2026-12-02T15:45:00+01:00" }
```

**Kontroller:** samma två som TF-C4a3: statuskoden är 400, och svaret har ett felmeddelande (`message`).

**Förväntat resultat:** grönt. Koden nekar redan en sluttid i det förflutna med 400 och meddelandet "Namn (1–200 tecken) och en sluttid i framtiden krävs.". Det stämmer med den utforskande sessionen 2/12. Testet är alltså ett regressionstest: det ska fånga om regeln går sönder senare. Resultatet av körningen är inte sparat i Postman, så det är inte bekräftat här.

**Bra val:** sluttiden är ett fast datum som redan har passerat. Det kommer alltid att ligga i det förflutna, så testet ger samma resultat varje gång. Ett datum som ligger nära i tiden hade kunnat ge olika resultat beroende på när testet körs.

#### TF-C4a5 `"name": null` (C4a-05)

**Testfall enligt planen:** `POST /api/auctions` med `"name": null`, för att återskapa fyndet C4a-2 (500 i stället för 400).

**Läget i den sparade samlingen 7/12:**

```json
{ "name": "null", "endTime": "{{futureTime}}" }
```

**Fel i testet:** `"null"` med citattecken är **texten** null, fyra bokstäver, inte värdet `null`. Det är ett giltigt namn, så API:et skapar en auktion som heter "null" och svarar 201. Testet testar alltså inte C4a-2. Det är samma slags fel i testet som C4a-6, där enkla citattecken gjorde JSON:en ogiltig.

Rätt body, utan citattecken runt `null`:

```json
{ "name": null, "endTime": "{{futureTime}}" }
```

**Övrigt:** testfallet saknar kontroller och har kvar raden som sparar `auctionId` från `Location`. Den raden kraschar när auktionen inte skapas. Ta bort den och lägg till samma två kontroller som i TF-C4a3: statuskod 400 och ett felmeddelande. Testet blir då rött tills C4a-2 är rättat, eller tills vi har bekräftat att `null` redan ger 400.

**Rättat 7/12.** Den sparade samlingen har nu rätt body och två kontroller, samma som TF-C4a3. `Location`-raden är borttagen.

```json
{ "name": null, "endTime": "{{futureTime}}" }
```

```javascript
pm.test("Auktionen skapades inte", function () {
    pm.expect(pm.response.code).to.eql(400)});
pm.test("Saknar namn", function() {
    pm.expect(pm.response.json().message).to.be.a("string").and.not.to.be.empty;
});
```

**Förväntat resultat:** grönt, enligt koden. Endpointen kontrollerar `string.IsNullOrWhiteSpace(data.Name)` och svarar 400 med meddelandet "Namn (1–200 tecken) och en sluttid i framtiden krävs." när namnet är `null`. Ett `null` i bodyn borde alltså inte krascha. Det stämmer med att 500-felet i den utforskande sessionen inte gick att återskapa. Om testet blir grönt kan C4a-2 avskrivas som ej återskapad, och testet blir kvar som regressionstest. Om det blir rött med 500 är C4a-2 bekräftad. Resultatet av körningen är inte sparat i Postman.

#### TF-C4a6 Skapa auktion utloggad (C4a-06)

**Testfall:** mappen *Kända fel*. `POST /api/auctions` med en giltig body, utloggad (efter `DELETE /api/auth/login`).

**Kontroller:** två, och ingen rad som läser `Location`.

| Kontroll (`pm.test`) | Vad den visar |
|---|---|
| Auktionen skapas inte ger 401 | Utloggad får inte skapa en auktion |
| Felmeddelande | Svaret har ett `message` som är en text som inte är tom. Kravet står i [regler.md](../regler.md#behörighet) |

**Sparad version (Post-response i Postman):**

```javascript
pm.test("TF-C4a6: Auktionen skapas inte ger 401", () =>
    {pm.response.to.have.status(401)});

pm.test("TF-C4a6: Felmeddelande", () => {
    const json = pm.response.json();
    pm.expect(json.message).to.be.a("string").and.not.to.be.empty
    });
```

**Resultat 9/12, som förväntat:** kontroll 1 grön, kontroll 2 röd. API:et svarar i dag 401 utan body. Då kan `pm.response.json()` inte läsa något, och kontrollen faller med ett fel om JSON i stället för ett vanligt assert-fel. Det är ändå rött av rätt anledning: felmeddelandet saknas.

**Avsiktligt rött test enligt TDD:** testet skrevs före koden, efter gruppens beslut 9/12 att ett 401-svar ska ha ett felmeddelande. Det blir grönt när koden ändras, och är sedan ett regressionstest.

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
- **Beslut (2026-12-08):** högst **1 månad**, räknat som en kalendermånad (från 1 januari till 1 februari). Från 29–31 januari är gränsen sista dagen i februari. Exakt 1 månad godkänns, 1 månad plus 1 sekund nekas. Regel A4 i [regler.md](../regler.md).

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

- **Bakgrund:** i PR #24 flyttades årsregeln (A5) före framtidsregeln (A2) i `AuctionRules`, så den nås nu och enhetstestet för år 999 kontrollerar rätt felmeddelande. I API:et är "nu" alltid i dag, så en sluttid före år 1000 skulle ändå nekas av A2. Regeln påverkar alltså bara vilket felmeddelande som visas.
- **Alternativ A:** ta bort årsregeln och dess test. Mindre kod.
- **Alternativ B:** behåll den som ett extra skydd.
- **Beslut (2026-12-16):** alternativ B, regeln **behålls som den är i koden**. Den är ett extra skydd och har redan ett enhetstest. Regel A5 i [regler.md](../regler.md).

### Fråga 20: Vilket språk ska felmeddelandena ha?

- **Bakgrund:** `AuctionRules` har felmeddelanden på svenska, medan resten av API:et svarar på engelska. Det märks när endpointen börjar använda `AuctionRules`. Påpekat av Ida i granskningen av PR #24.
- **Alternativ A:** engelska i hela API:et. `AuctionRules` och dess tester ändras.
- **Alternativ B:** svenska i hela API:et. Övriga meddelanden och testerna som kontrollerar dem ändras.
- **Gry förordar alternativ B (2026-12-14).** Dokumentationen, reglerna och `AuctionRules` är redan på svenska. Grenen `fix/tf-c4a6-tf-b8-felmeddelande` följer redan B: ett 401-svar får meddelandet "Du behöver vara inloggad.".
- **Det här berördes av alternativ B. Genomfört i #30.** Tabellen visar de engelska texterna som de var på `main` 2026-12-14, före bytet:

  | Fil | Meddelanden på engelska | Ansvarig del |
  |---|---|---|
  | `BidRules.cs` | "Amount must be greater than zero.", "Amount must have at most two decimal places.", "Amount must be at least 1 higher than the current highest bid" | Bud |
  | `BidRepository.cs` | "Auction not found.", "Auction has ended." | Bud |
  | `UserRules.cs` | "A valid email is required.", "Password must be at least 8 characters.", "Password must be at most 128 characters." | Användare |
  | `UserEndpoints.cs` | "A valid email and password (1–128 characters) are required.", "Email is already registered." | Användare |
  | `AuthEndpoints.cs` | "Email and password are required.", "Too many failed login attempts." | Inloggning |
  | `AuctionEndpoints.cs` | "Unknown sort value. Allowed values: name, endTime.", "Name (1–200 characters) and a future endTime are required." | Auktioner |
  | `Program.cs` | "Invalid request body." | Gemensamt |

  Tester som kontrollerar den exakta texten och måste ändras samtidigt:
  - **Postman-samlingen i CI** (`.github/tests/SimpleAuctions.postman_collection.json`): 8 av meddelandena, sammanlagt 21 kontroller. "A valid email is required." ensamt 10 gånger.
  - **`BidRepositoryTest.cs`**: kontrollerar budmeddelandena.

  Felmeddelandena i `InvalidOperationException` för en saknad databasanslutning visas aldrig för användaren och berörs inte.
- **Att tänka på:** ändras ett meddelande utan att testet ändras samtidigt blir CI rött. Bytet bör därför göras i en egen PR, med kod och tester tillsammans, när de öppna PR:erna som rör samma filer är mergade.
- **Beslut (2026-12-15):** alternativ B, **svenska** felmeddelanden i hela API:et. Genomfört i #30, med kod och tester tillsammans.

### Beslut som är tagna

- **Längden på en auktion ska begränsas** (C4a-3, C4a-4). Beslutat 2026-12-08: minst 1 dag och högst 1 månad, se fråga 2 och 3.
- **Felmeddelandena ska vara på svenska** i hela API:et. Beslutat 2026-12-15: alternativ B, se fråga 20.
- **Årsregeln (A5) behålls** som den är i koden. Beslutat 2026-12-16: alternativ B, se fråga 19.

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

Skrivna med TDD, som uppföljning av sessionen. Valideringen låg tidigare direkt i endpointen i `AuctionEndpoints.cs` och kunde därför inte enhetstestas. Den har kopierats till en egen klass, `AuctionRules` (endpointen anropar ännu inte klassen, se *Kvar att göra*, *Tester att skriva*), på samma sätt som `BidRules` och `UserRules`. Testerna ligger i `AuctionRulesTest.cs`.

| Regel | Exempel som nekas | Exempel som godkänns | Testtyp |
|---|---|---|---|
| A1: Namn 1–200 tecken efter trimning | tomt, bara mellanslag, `null`, 201 tecken | 1, 199, 200 tecken, 200 tecken med mellanslag runt om | `[Theory]` + `[Fact]` |
| A2: Sluttiden ska ligga i framtiden | precis nu, 1 sekund sedan | – | `[Theory]` |
| A3: Minst 1 dag (C4a-3) | 1 sekund, 1 timme, 1 dag minus 1 sekund | exakt 1 dag | `[Theory]` + `[Fact]` |
| A4: Högst 1 månad (C4a-4) | 1 månad plus 1 sekund, om 100 år, år 9999, 31 januari till 28 februari plus 1 sekund | exakt 1 månad, 31 januari till 28 februari | `[Fact]` |
| A5: Inte före år 1000 | år 999 | – | `[Fact]`, se fråga 19 |

**Hur vi testade:**
- **Fast "nu":** `Validate` får tiden "nu" som parameter i stället för att läsa datorns klocka. Testerna använder en fast tidpunkt (2030-01-01 12:00 UTC), så att de ger samma resultat varje gång, på varje dator och i pipelinen.
- **Rött (2026-12-08):** testerna skrevs först. Bygget misslyckades med *"The name 'AuctionRules' does not exist in the current context"*.
- **Grönt (2026-12-08):** `AuctionRules.Validate` skrevs med reglerna A1, A2 och A5 från endpointen, och A3 och A4 lades till efter beslutet. Alla 19 testfall i `AuctionRulesTest` godkända.
- **Efter granskning (2026-12-09, PR #24):** alla feltester kontrollerar nu exakt felmeddelande med `Assert.Equal` i stället för `Assert.NotNull`, och två gränsfallstester för 31 januari lades till för regel A4. Nu 21 testfall.
- **Ändrat test:** testet som godkände en sluttid om 1 sekund togs bort när regel A3 beslutades. Ett test som stämde med den gamla regeln blir fel när regeln ändras, så testet ändras först.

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
- **Ett test kan se ut att testa något det inte testar:** årsregeln låg tidigare sist i `AuctionRules`, så en sluttid före år 1000 nådde den aldrig. Testet för år 999 satte "nu" till år 500 och blev grönt, men det var regeln om högst 1 månad som nekade, inte årsregeln. Ett grönt test bevisade alltså bara att *något* nekade, inte *vilken* regel. Det upptäcktes vid granskning och rättades i PR #24: årsregeln flyttades före framtidsregeln, och testet kontrollerar nu med `Assert.Equal` exakt vilket felmeddelande som kommer tillbaka. Se fråga 19.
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
- [x] `AuctionRules`: A3 och A4 tillagda, alla 19 testfall gröna (2026-12-08), 21 efter PR #24 (2026-12-09)
- [ ] Endpointen `POST /api/auctions` ska anropa `AuctionRules.Validate` i stället för sin egen kontroll (refaktorering). Kör C4a i Postman igen efteråt
- [ ] Uppdatera Postman-testerna med sluttider mellan 1 dag och 1 månad fram (se ovan)
- [ ] Automatiserade API-tester enligt tabellen **Att automatisera** i sammanfattningen
