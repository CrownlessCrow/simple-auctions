# Kvarvarande risker

Läget 2026-12-16, gäller koden på `main` (`9c29fcf`).

Dokumentet samlar det som är känt men inte åtgärdat, och sådant som kan gå fel trots gröna tester. Underlaget är koden, [regler.md](regler.md), [PIPELINE.md](PIPELINE.md) och [Analys.md](Analys.md). Siffror och påståenden om kod är kontrollerade mot `main`. Sådant som bara är hämtat från äldre dokument är markerat.

**Skala:** Hög = kan ge fel resultat för användare eller stoppa leveransen. Medel = fel under vissa förhållanden. Låg = kvalitet eller underhåll.

## Sammanfattning

| # | Risk | Nivå | Åtgärd klar? |
|---|---|---|---|
| 1 | Säljaren kan buda på sin egen auktion (R5) | Hög | Nej |
| 2 | Minsta och längsta auktionstid (A3, A4) är inte inkopplade i endpointen | Hög | Nej |
| 3 | Inloggningsspärren går att använda mot andra användare och försvinner vid omstart | Hög | Nej |
| 4 | Sessioner ligger i serverns minne | Medel | Nej |
| 5 | Databasändringar görs för hand före deploy | Hög | Delvis (manuell kontroll) |
| 6 | Testdatabasen i CI och produktionsdatabasen kan glida isär | Medel | Nej |
| 7 | Auktionsdelen har tunnare skydd i CI än budgivningen | Medel | Oklart, se nedan |
| 8 | Dokumentationen säger emot koden på flera ställen | Medel | Nej |
| 9 | Inget skydd mot överbelastning eller automatiska anrop | Medel | Nej |
| 10 | Produktionsmiljön: gratisnivå och öppen databasserver | Medel | Nej |
| 11 | Admin kan bara skapas direkt i databasen | Låg | Nej |
| 12 | Tidsberoende testdata | Låg | Nej |

---

## Funktion och regler

### 1. Säljaren kan buda på sin egen auktion (R5)
- **Vad:** R5 är ⬜ i [regler.md](regler.md). `BidEndpoints.cs` och `BidRules.Validate` jämför aldrig köpare med säljare.
- **Konsekvens:** En säljare kan driva upp priset på sin egen vara. Det är den vanligaste fusken i en budgivning, och den syns inte i något test.
- **Åtgärd:** Hämta `seller_id` i samma transaktion som `FOR UPDATE`-frågan i `BidRepository` och neka med ett meddelande. Skriv testet först (rött), sedan koden.

### 2. A3 och A4 är inte inkopplade
- **Vad:** Reglerna om minst 1 dag och högst 1 månad är färdiga i `AuctionRules` och har enhetstester, men `POST /api/auctions` använder dem inte. Endpointen kontrollerar bara namn, att sluttiden ligger i framtiden och att året är minst 1000.
- **Konsekvens:** Enhetstesterna är gröna fast API:et inte följer beslutet. En auktion som slutar om 5 sekunder eller om 50 år går att skapa. Detta är samma sorts risk som i C4a: ett grönt test på en regel som ingen anropar.
- **Åtgärd:** Anropa reglerna från endpointen och lägg till Postman-test som skapar en auktion på varje sida av gränsen.

### 3. Inloggningsspärren
Spärren finns i `AuthEndpoints.cs` (`FailedAttempts`, 5 försök, svar 429). Den har tre svagheter:

- **Den kan användas som vapen.** Räknaren gäller e-postadressen, inte den som anropar. Den som känner till en annan användares e-post kan skicka 5 fel lösenord och därmed spärra kontot.
- **Den har ingen tidsgräns.** Spärren hävs bara av en lyckad inloggning, men den som är spärrad kan inte logga in. Det går alltså bara att ta bort den genom att starta om appen.
- **Den ligger i minnet.** Räknaren nollställs vid omstart och delas inte mellan flera instanser. På Render Free startar tjänsten om när den har sovit, så spärren räcker bara en kort stund.
- **Åtgärd:** Låt spärren gälla en begränsad tid (till exempel 15 minuter), räkna per e-post och IP-adress, och lagra den i databasen om tjänsten ska köras i flera instanser. Besluta i gruppen vilket beteende som ska gälla innan det byggs.

### 4. Sessioner i serverns minne
- **Vad:** `Program.cs` använder `AddDistributedMemoryCache()`. Alla sessioner försvinner vid omstart och deploy, och en andra instans skulle inte känna igen en inloggad användare.
- **Konsekvens:** Användare loggas ut vid varje deploy och när Render väcker tjänsten. Det går inte att skala ut till fler instanser utan att byta lagring.
- **Åtgärd:** Behåll som det är så länge det bara finns en instans, och skriv ner begränsningen. Annars används en databasbaserad eller Redis-baserad cache.

### 11. Admin skapas bara i databasen
- **Vad:** Det finns ingen endpoint för att göra en användare till admin. `is_admin` sätts direkt i databasen.
- **Konsekvens:** Avbrytning av auktioner (403 för andra) går att testa lokalt, men i produktion kräver det ett manuellt SQL-kommando av någon med databasåtkomst. Det är rätt ur säkerhetssynpunkt, men det saknas en beskrivning av hur det görs.
- **Åtgärd:** Dokumentera det i README eller PIPELINE.md.

---

## Leverans och drift

### 5. Databasändringar görs för hand före deploy
- **Vad:** CI bygger en ny databas från `init.sql` vid varje körning. Produktionsdatabasen ändras aldrig av pipelinen ([PIPELINE.md](PIPELINE.md), *Varför manuellt godkännande*). Nya kolumner, till exempel `is_admin`, `cancelled` och `start_price`, måste läggas in för hand.
- **Konsekvens:** Glöms det bort svarar API:et 500 efter deploy, och CI har ändå varit grönt. Det har redan hänt i liten skala: CI-databasen saknade `start_price` i `7ea9d4d`.
- **Skydd i dag:** Checklistan för den som godkänner deploy, och kontrollen av `/api/auctions` efter deploy (som fångar fel i den frågan men inte i övriga).
- **Åtgärd:** Databasmigreringar i pipelinen. Tills dess: lägg ändringens SQL i PR-beskrivningen och kryssa av den i checklistan.

### 6. CI-databasen och produktionsdatabasen kan glida isär
- **Vad:** CI använder MySQL 8.4 i en container. Produktionen använder skolans MySQL 8.0-server. Sorteringen `utf8mb4_sv_0900_ai_ci` (L4) och `FOR UPDATE` (R4) beror på databasversion och inställningar.
- **Konsekvens:** Ett test som är grönt i CI behöver inte bete sig likadant i produktionen, särskilt för svensk sortering och samtidiga bud.
- **Åtgärd:** Kör en rökprovning mot produktionen efter deploy: sortera på namn med Å, Ä och Ö, och kontrollera att `init.sql` gäller även där.

### 10. Produktionsmiljön
Från [PIPELINE.md](PIPELINE.md), *Avvägningar*:
- **Render Free** somnar efter ungefär 15 minuter, och första anropet tar upp till en minut. Det kan se ut som ett fel under en demo. Det gör också att minnesbaserade sessioner och inloggningsspärren nollställs (risk 3 och 4).
- **Skolans MySQL-server är öppen mot internet.** Skyddet är lösenord och SSL. Lösenordet finns bara som miljövariabel i Render, men ett läckt lösenord ger direkt åtkomst till all data.
- **`secrets: inherit`** ger deploy-jobbet tillgång till alla secrets, inte bara de två som behövs.
- **Ingen DAST.** Vi har kodanalys (CodeQL) men ingenting som angriper det körande API:et.

### 9. Ingen begränsning av anrop
- **Vad:** Det finns ingen rate limiting. Registrering (`POST /api/users`), budgivning och listning kan anropas obegränsat.
- **Konsekvens:** Någon kan skapa tusentals konton eller auktioner, eller belasta en liten gratisserver tills den inte svarar. Lösenordshashning är dessutom dyr, så många registreringar och inloggningar ger hög CPU-last.
- **Åtgärd:** Använd `AddRateLimiter` i ASP.NET Core, åtminstone på registrering och inloggning.

---

## Test och dokumentation

### 7. Skyddet av auktionsdelen i CI
- **Vad:** [Analys.md](Analys.md) (2026-12-09) visade att Postman-samlingen inte hade några kontroller för att skapa eller visa auktioner, och att testfallen C4a-01 till C4b-04 godkändes alltid. Sedan dess har tester för listning, egna auktioner, startpris och avbrytning lagts till.
- **Osäkert:** Jag har inte räknat om samlingen i dag, så det går inte att säga hur mycket som återstår av det ursprungliga hålet.
- **Åtgärd:** Gå igenom alla testfall i C4a och C4b och kontrollera att varje har minst en kontroll som kan bli röd. Gör avsiktliga feländringar, som gruppen gjorde 2026-12-15 för 401-meddelandet.

### 8. Dokumentationen säger emot koden
Exempel som kontrollerats mot `main`:
- [regler.md](regler.md) L2: statusen säger att filtret på avbrutna auktioner "inte är byggt", men `AuctionRepository.cs` har redan `cancelled = 0` i frågan för `?status=active`.
- [regler.md](regler.md): rubriken "Auktionstyp" står som *Väntar på gruppens godkännande*, fast hela koden och alla tester bygger på engelsk auktion.
- A3 och A4 står som 🟡 med texten "används inte av endpointen än". Det stämmer, men de räknas som klara i enhetstester (risk 2).
- [Testloggar/Oversikt.md](Testloggar/Oversikt.md) är senast uppdaterad 15 december och redovisar 43 tester från körningen 9 december. Sedan dess har många tester tillkommit (R3, avbrytning, egna auktioner), så siffran är sannolikt föråldrad.
- **Konsekvens:** Den som läser dokumenten drar fel slutsats om vad som är klart. Det är så risken att tro att A3 och A4 gäller uppstår.
- **Åtgärd:** En person går igenom dokumenten före inlämning. Ett test per regel i tabellen bör nämnas med namn, så att det går att kontrollera automatiskt.

### 12. Tidsberoende testdata
- **Vad:** Seed-datan räknar alla tider från när skriptet körs. Auktion 5 slutar tre timmar efter återställningen ([Analys.md](Analys.md)).
- **Konsekvens:** Ett test som kräver att auktion 5 pågår blir rött tre timmar efter återställningen, utan att något är fel i koden.
- **Åtgärd:** Återställ databasen direkt före en körning, eller låt testerna skapa sina egna auktioner. Seed-användarna kan inte logga in, så riktiga tester ska registrera egna konton.
- **Dessutom:** `seed_testdata_simple_auctions.sql` rensar användare med id 1–10. Körs den mot en databas som redan har riktiga användare raderas deras auktioner och bud. [PIPELINE.md](PIPELINE.md) varnar för det, men inget i skriptet stoppar det.

---

## Det som inte är en risk längre

Följande var öppna tidigare och är åtgärdade och testade på `main`:
- Bud efter sluttid (R6) och samtidiga lika höga bud (R4). `BidRepository` låser auktionsraden med `FOR UPDATE`, och det finns integrationstest och mutationstest.
- Startpris (R3), med `start_price` i databasen, enhetstester, integrationstester och Postman-test.
- Sortering på namn och sluttid är skyddad mot SQL-injektion. Bara `name` och `endTime` översätts till kolumner.
- 401-svar utan meddelande, och trasig JSON, ger nu ett `message`.

## Förslag på ordning

1. R5 (risk 1) och inkoppling av A3 och A4 (risk 2). Det är regler gruppen redan har beslutat och som kunder skulle märka.
2. Besluta hur inloggningsspärren ska fungera (risk 3).
3. Städa dokumentationen (risk 8) och dokumentera adminrutinen (risk 11).
4. Om tid finns: databasmigreringar (risk 5), rate limiting (risk 9) och DAST.
