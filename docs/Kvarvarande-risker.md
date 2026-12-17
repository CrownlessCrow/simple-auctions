# Kvarvarande risker

Läget 2026-12-17, gäller koden på `main` (`4b718a7`).

Dokumentet samlar det som är känt men inte åtgärdat, och sådant som kan gå fel trots gröna tester. Underlaget är koden, [regler.md](regler.md), [PIPELINE.md](PIPELINE.md) och [Analys.md](Analys.md). Siffror och påståenden om kod är kontrollerade mot `main`. Sådant som bara är hämtat från äldre dokument är markerat.

**Skala:** Prioritet = sannolikhet × konsekvens (båda 1–3): 1–2 Låg, 3–4 Medel, 6–9 Hög. Skalorna för sannolikhet och konsekvens står ovanför tabellen.

## Sammanfattning

Varje risk som inte är åtgärdad har en sannolikhet (1 = osannolik, 2 = möjlig, 3 = trolig) och en konsekvens (1 = liten, 2 = märkbar, 3 = allvarlig). Prioriteten är sannolikhet × konsekvens: 1–2 är Låg, 3–4 Medel och 6–9 Hög.

| # | Risk | Sannolikhet | Konsekvens | Prioritet | Koppling | Åtgärd klar? |
|---|---|---|---|---|---|---|
| 1 | (Åtgärdad, se nedan) | – | – | – | – | Ja (PR #44) |
| 2 | Minsta och längsta auktionstid (A3, A4) är inte inkopplade i endpointen | 3 | 2 | 6 Hög | C4a-3, C4a-4 (A3, A4), [C4a.md](Testloggar/C4a.md) | Nej |
| 3 | Inloggningsspärren går att använda mot andra användare och försvinner vid omstart | 2 | 2 | 4 Medel | [C3.md](Testloggar/C3.md) | Nej |
| 4 | Sessioner ligger i serverns minne | 3 | 1 | 3 Medel | – | Nej |
| 5 | Admin kan bara skapas direkt i databasen | 2 | 1 | 2 Låg | – | Nej |
| 6 | 403 för annans användaruppgifter testas inte i Postman | 2 | 3 | 6 Hög | TF-U1 (testar bara 401) | Nej |
| 7 | Kategori (L3) saknas | 1 | 2 | 2 Låg | L3 ([regler.md](regler.md)), C7-04 | Beslutat: byggs inte (kategori 14/12). Sortering på pris och budstatus avvaktades 16/12 men byggdes 17/12 (L12, L13, #59) |
| 8 | Databasändringar görs för hand före deploy | 3 | 3 | 9 Hög | – | Delvis (manuell kontroll) |
| 9 | Testdatabasen i CI och produktionsdatabasen kan glida isär | 2 | 2 | 4 Medel | L4, R4 (C5-1) | Nej |
| 10 | Produktionsmiljön: gratisnivå och öppen databasserver | 2 | 2 | 4 Medel | – | Nej |
| 11 | Inget skydd mot överbelastning eller automatiska anrop | 2 | 2 | 4 Medel | [C3.md](Testloggar/C3.md) | Nej |
| 12 | Auktionsdelen har tunnare skydd i CI än budgivningen | 2 | 2 | 4 Medel | [C4a.md](Testloggar/C4a.md), [C4b.md](Testloggar/C4b.md) | Oklart, se nedan |
| 13 | Dokumentationen säger emot koden på flera ställen | 3 | 1 | 3 Medel | C7-4 | Nej |
| 14 | Tidsberoende testdata | 3 | 1 | 3 Medel | [C1.md](Testloggar/C1.md) | Nej |
| 15 | Testluckor: R6 gränsvärden, avbrutna i `?status=active`, C2-1, mutationstest, C7-4 | 2 | 2 | 4 Medel | C2-1, C7-4, R6, S3, L2 | Nej |
| 16 | Containern kör som root (Dockerfile) | 1 | 2 | 2 Låg | – | Nej |
| 17 | Id i fel format ger 404 i stället för 400 | 2 | 1 | 2 Låg | fråga 9 i [C4b.md](Testloggar/C4b.md) | Beslutat: ändras inte nu |
| 18 | R7 saknas: en köpare kan buda över sitt eget ledande bud | 3 | 1 | 3 Medel | R7 ([regler.md](regler.md)) | Nej (prioriterat bort före inlämningen) |

---

## Funktion och regler

### 2. A3 och A4 är inte inkopplade
- **Vad:** Reglerna om minst 1 dag och högst 1 månad är färdiga i `AuctionRules` och har enhetstester, men `POST /api/auctions` använder dem inte. Endpointen kontrollerar namn, startpris, starttid, beskrivningens längd, att sluttiden ligger i framtiden och att året är minst 1000, men inte hur länge auktionen pågår.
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

### 5. Admin skapas bara i databasen
- **Vad:** Det finns ingen endpoint för att göra en användare till admin. `is_admin` sätts direkt i databasen.
- **Konsekvens:** Avbrytning av auktioner (403 för andra) går att testa lokalt, men i produktion kräver det ett manuellt SQL-kommando av någon med databasåtkomst. Det är rätt ur säkerhetssynpunkt, men det saknas en beskrivning av hur det görs.
- **Åtgärd:** Dokumentera det i README eller PIPELINE.md.

### 6. 403 för annans användaruppgifter testas inte i Postman
- **Vad:** `GET /api/users/{id}` finns i `UserEndpoints.cs`. Det finns inget Postman-test som kontrollerar att en inloggad användare får 403 när hen hämtar någon annans uppgifter (kontrollerat i Postman-samlingen: bara TF-U1, utloggad med 401, anropar endpointen).
- **Konsekvens:** Åtkomstkontrollen kan tas bort eller brytas utan att CI blir rött. Det är en säkerhetsregel, så felet skulle visa sig först när någon utnyttjar det.
- **Åtgärd:** Lägg till ett test som loggar in som användare A och hämtar användare B:s id, och förväntar 403. Kontrollera också att den egna användaren ger 200.

### 7. Saknade funktioner: kategori (sortering åtgärdad 2026-12-17)
- **Kategori (L3):** Auktioner har ingen kategori och listan kan inte filtreras på `?category=`. Gruppen beslutade 2026-12-14 att inte bygga det (⛔ i [regler.md](regler.md)), och det är en känd begränsning. C7-04 kördes manuellt och finns inte i samlingen i repot.
- **Uppdatering 2026-12-17:** sortering på pris (`?sort=price`, L12) och budstatus (`?sort=bids`, L13) är byggd i #59 med TDD, så sortering är inte längre en risk.
- **Konsekvens:** Kategori är en beslutad avgränsning. Listan kan sorteras på namn, sluttid, pris och budstatus (L4–L13), så en användare kan få de billigaste auktionerna, eller de med flest bud, först.
- **Åtgärd:** Ingen. Det enda som är kvar som risk i den här punkten är kategori.


### 17. Id i fel format ger 404 i stället för 400
- **Vad:** `AuctionEndpoints.cs`, `BidEndpoints.cs` och `UserEndpoints.cs` använder route-villkoret `{id:int}`. Ett id som inte är ett heltal, till exempel text, ett decimaltal eller 2147483648 (större än `int`), matchar inte routen och ger 404 Not Found i stället för 400 Bad Request. Se testerna med 2147483648 och fråga 9 i [C4b.md](Testloggar/C4b.md).
- **Konsekvens:** Klienten kan inte skilja på "auktionen finns inte" och "du skickade ett ogiltigt id". Det ger ingen krasch och är ingen säkerhetsrisk.
- **Åtgärd:** Ingen nu. Gruppen har beslutat att inte ändra det, eftersom det kräver ändringar i alla endpoints som tar ett id. Det är en känd begränsning.

### 18. R7: en köpare kan buda över sitt eget ledande bud
- **Vad:** R7 i [regler.md](regler.md) säger att en köpare inte får buda över sitt eget ledande bud. Regeln är inte implementerad, så `POST /api/auctions/{id}/bids` godkänner ett bud från den som redan har det högsta budet.
- **Konsekvens:** En köpare kan driva upp sitt eget pris. Det drabbar bara köparens egen plånbok och ingen annan skadas, därför nivån Medel.
- **Varför den inte är åtgärdad:** Gruppen har prioriterat bort den inför inlämningen 18/12.
- **Åtgärd:** Ingen före inlämningen. Det är en känd begränsning.

---

## Leverans och drift

### 8. Databasändringar görs för hand före deploy
- **Vad:** CI bygger en ny databas från `init.sql` vid varje körning. Produktionsdatabasen ändras aldrig av pipelinen ([PIPELINE.md](PIPELINE.md), *Varför manuellt godkännande*). Nya kolumner, till exempel `is_admin`, `cancelled`, `start_price`, `start_time` (PR #54) och `description` (PR #53), båda mergade 2026-12-16, måste läggas in för hand.
- **Konsekvens:** Glöms det bort svarar API:et 500 efter deploy, och CI har ändå varit grönt. Det har redan hänt i liten skala: CI-databasen saknade `start_price` i `7ea9d4d`.
- **Skydd i dag:** Checklistan för den som godkänner deploy, och kontrollen av `/api/auctions` efter deploy (som fångar fel i den frågan men inte i övriga).
- **Åtgärd:** Databasmigreringar i pipelinen. Tills dess: lägg ändringens SQL i PR-beskrivningen och kryssa av den i checklistan.

### 9. CI-databasen och produktionsdatabasen kan glida isär
- **Vad:** CI använder MySQL 8.4 i en container. Produktionen använder skolans MySQL-server, version 8.0.46 (kontrollerat 2026-12-16 med `SELECT VERSION();`). Sorteringen `utf8mb4_sv_0900_ai_ci` (L4) och `FOR UPDATE` (R4) beror på databasversion och inställningar.
- **Konsekvens:** Ett test som är grönt i CI behöver inte bete sig likadant i produktionen, särskilt för svensk sortering och samtidiga bud.
- **Åtgärd:** Kör en rökprovning mot produktionen efter deploy: sortera på namn med Å, Ä och Ö, och kontrollera att `init.sql` gäller även där.

### 10. Produktionsmiljön
Från [PIPELINE.md](PIPELINE.md), *Avvägningar*:
- **Render Free** somnar efter ungefär 15 minuter, och första anropet tar upp till en minut. Det kan se ut som ett fel under en demo. Det gör också att minnesbaserade sessioner och inloggningsspärren nollställs (risk 3 och 4).
- **Skolans MySQL-server är öppen mot internet.** Skyddet är lösenord och SSL. Lösenordet finns bara som miljövariabel i Render, men ett läckt lösenord ger direkt åtkomst till all data.
- **`secrets: inherit`** ger deploy-jobbet tillgång till alla secrets, inte bara de två som behövs.
- **Ingen DAST.** Vi har kodanalys (CodeQL) men ingenting som angriper det körande API:et.

### 11. Ingen begränsning av anrop
- **Vad:** Det finns ingen rate limiting. Registrering (`POST /api/users`), budgivning och listning kan anropas obegränsat.
- **Konsekvens:** Någon kan skapa tusentals konton eller auktioner, eller belasta en liten gratisserver tills den inte svarar. Lösenordshashning är dessutom dyr, så många registreringar och inloggningar ger hög CPU-last.
- **Åtgärd:** Använd `AddRateLimiter` i ASP.NET Core, åtminstone på registrering och inloggning.

### 16. Containern kör som root
- **Vad:** `Dockerfile` bygger på `mcr.microsoft.com/dotnet/aspnet:10.0` och har ingen `USER`-instruktion, så processen i containern kör som root.
- **Konsekvens:** Om någon hittar en sårbarhet i API:et får angriparen root-rättigheter i containern, vilket gör det lättare att gå vidare.
- **Åtgärd:** Lägg till `USER $APP_UID` (eller `USER app`) i `Dockerfile` före `CMD`. Aspnet-imagen har sedan .NET 8 redan en användare som inte är root. Porten (`PORT`, standard 10000) är över 1024, så den ska gå att binda utan root. Kontrollera ändå att tjänsten startar på Render efter ändringen.

---

## Test och dokumentation

### 12. Skyddet av auktionsdelen i CI
- **Vad:** [Analys.md](Analys.md) (2026-12-09) visade att Postman-samlingen inte hade några kontroller för att skapa eller visa auktioner, och att testfallen C4a-01 till C4b-04 godkändes alltid. Sedan dess har tester för listning, egna auktioner, startpris och avbrytning lagts till.
- **Osäkert:** Jag har inte räknat om samlingen i dag, så det går inte att säga hur mycket som återstår av det ursprungliga hålet.
- **Åtgärd:** Gå igenom alla testfall i C4a och C4b och kontrollera att varje har minst en kontroll som kan bli röd. Gör avsiktliga feländringar, som gruppen gjorde 2026-12-15 för 401-meddelandet.

### 13. Dokumentationen säger emot koden
Exempel som kontrollerats mot `main`:
- [regler.md](regler.md): rubriken "Auktionstyp" står som *Väntar på gruppens godkännande*, fast hela koden och alla tester bygger på engelsk auktion.
- [Testloggar/Oversikt.md](Testloggar/Oversikt.md) är senast uppdaterad 15 december och redovisar 43 tester från körningen 9 december. Sedan dess har många tester tillkommit (R3, avbrytning, egna auktioner), så siffran är sannolikt föråldrad.
- [Analys.md](Analys.md) C7-4: raden säger "Inte byggt" och "Ej åtgärdat", men `AuctionRepository.cs` sorterar redan på `end_time, id`, och L5 i regler.md är ✅.
- **Konsekvens:** Den som läser dokumenten drar fel slutsats om vad som är klart.
- **Åtgärd:** En person går igenom dokumenten före inlämning. Ett test per regel i tabellen bör nämnas med namn, så att det går att kontrollera automatiskt.

### 14. Tidsberoende testdata
- **Vad:** Seed-datan räknar alla tider från när skriptet körs. Auktion 5 slutar tre timmar efter återställningen ([Analys.md](Analys.md)).
- **Konsekvens:** Ett test som kräver att auktion 5 pågår blir rött tre timmar efter återställningen, utan att något är fel i koden.
- **Åtgärd:** Återställ databasen direkt före en körning, eller låt testerna skapa sina egna auktioner. Seed-användarna kan inte logga in, så riktiga tester ska registrera egna konton.
- **Dessutom:** `seed_testdata_simple_auctions.sql` rensar användare med id 1–10. Körs den mot en databas som redan har riktiga användare raderas deras auktioner och bud. [PIPELINE.md](PIPELINE.md) varnar för det, men inget i skriptet stoppar det.

---

### 15. Testluckor
Kontrollerade mot koden och testerna på `main`:
- **R6, gränsvärden:** `BidRepositoryTest.Create_EndedAuction_IsRejected` sätter sluttiden en timme bakåt (`EndAuction`). Inget test kontrollerar att ett bud 1 sekund före sluttid godkänns, eller att exakt sluttid nekas, fast regeln i [regler.md](regler.md) och punkt 5 i [Analys.md](Analys.md) kräver det. En ändring från `<=` till `<` i `BidRepository` skulle inte göra något test rött. R6 är alltså bara delvis testad.
- **S3, gränsvärde:** `BidRepositoryTest.Create_AuctionNotStarted_IsRejected` sätter starttiden en dag framåt. Inget test kontrollerar att ett bud exakt på starttiden godkänns, och regeln S3 i [regler.md](regler.md) säger inte vad som gäller då. En ändring från `>` till `>=` i `BidRepository` skulle inte göra något test rött. Gränsen är svår att testa eftersom `BidRepository` läser klockan själv med `DateTimeOffset.UtcNow`. Om klockan skickades in (till exempel med `TimeProvider`) skulle ett test kunna sätta tiden exakt på starttiden.
- **L2, avbrutna auktioner:** Koden har `cancelled = 0` i filtret (`AuctionRepository.cs`), men inget test avbryter en auktion och kontrollerar listan. `GetAll_ActiveOnly_*` och C7-01b/C7-03 skapar inga avbrutna auktioner. Om `AND cancelled = 0` tas bort blir inget test rött. Punkten står som en uttrycklig uppgift i [C7.md](Testloggar/C7.md) (skriv ett rött integrationstest först).
- **C2-1 (`a@localhost`):** Valideringen släpper igenom domäner utan punkt. Fråga 12 är obesluten, och C2-E11 ligger i *Kända fel* (rött med avsikt). Så länge är det ett känt fel som CI inte stoppar på.
- **Mutationstestet för C5:** Det visades lokalt 15/12 (#36), enligt [C5.md](Testloggar/C5.md) och [Analys.md](Analys.md). Det finns inte i `.github/` och körs inte i CI. Om någon senare ändrar `FOR UPDATE` är det samtidighetstestet som fångar det, inte mutationstestet.
- **C7-4 i Analys.md:** Raden är inaktuell (se risk 13). Den kan få någon att tro att sorteringen vid lika sluttid är obestämd.
- **`GetAll_WithoutSort_OrderedById` förutsätter seed-data:** Testet förutsätter att det redan finns auktioner i databasen (`Assert.NotEmpty`) och skapar ingen egen data. Mot en tom testdatabas blir testet rött fast koden fungerar. Åtgärd: testet bör skapa en egen auktion i Arrange. README-avsnittet Köra testerna (#49) anger att testdatabasen ska ha seed-data. Hittat av Gry i granskningen av #49.
- **Åtgärd:** Skriv de röda testen för R6, S3 och L2 först, och rätta sedan C7-4-raden. Flytta C2-E11 när fråga 12 är besluten.

---

## Säkerhetsåtgärder som är gjorda

- **Lösenord:** måste vara 8–128 tecken, annars nekas registreringen. Det var ett säkerhetsfynd, eftersom lösenordet "1" godkändes, och rättades med TDD (PR #2, `Rules/UserRules.cs`). Lösenorden sparas aldrig i klartext, utan hashas med ASP.NET Cores `PasswordHasher` (registreras i `Program.cs`, används i `UserEndpoints.cs`).
- **Inloggningsspärr:** efter 5 misslyckade försök svarar API:et 429, så att det blir svårare att gissa lösenord (PR #16, `Rules/LoginRules.cs` och `AuthEndpoints.cs`). Räknaren nollställs vid rätt lösenord. Spärrens svagheter finns i risk 3.
- **Samma felmeddelande vid fel inloggning:** svaret är 401 med "Fel e-post eller lösenord.", oavsett om e-posten saknas eller lösenordet är fel (PR #43, `AuthEndpoints.cs`). Det gör det svårare att ta reda på vilka e-postadresser som finns. Registreringen avslöjar det fortfarande, eftersom en upptagen e-post ger 409 med "E-postadressen är redan registrerad."
- **Sessionscookie:** har `HttpOnly`, så att skript i webbläsaren inte kan läsa den, `SameSite=Strict`, så att den inte skickas med från andra webbplatser, och `Secure` utanför utvecklingsmiljön, så att den bara skickas över HTTPS. Sessionen upphör efter 30 minuters inaktivitet (`Program.cs`). Var sessionerna lagras beskrivs i risk 4.
- **Behörighet:** den som är utloggad får 401 med ett meddelande, och den som hämtar någon annans användaruppgifter får 403 (`UserEndpoints.cs`). Bara admin (`is_admin`) får avbryta en auktion (PR #33, `Rules/AdminRules.cs` och `AuctionEndpoints.cs`). Säljaren får inte buda på sin egen auktion (PR #44, `BidRepository.cs`).
- **Skydd mot SQL-injektion:** `sort` översätts till fasta kolumnnamn i en `switch` i `AuctionRepository.GetAll`, så text från användaren kommer aldrig in i SQL-frågan. Värden från anropet, till exempel id, namn och belopp, skickas som parametrar i alla repositories.
- **Hemligheter utanför källkoden:** lösenordet till testdatabasen i CI ligger i GitHub Secrets (PR #21, `test.yml`). Render-nycklarna `RENDER_DEPLOY_HOOK_URL` och `RENDER_API_KEY` ligger också där och når deploy-workflowen med `secrets: inherit` (PR #34, `test.yml` och `deploy.yml`). Produktionsdatabasens anslutningssträng finns bara som miljövariabel i Render.
- **Kontroller i pipelinen:** Gitleaks söker efter läckta hemligheter i hela git-historiken, CodeQL gör statisk kodanalys, och dependency gaten (NU1900–NU1905) stoppar leveransen om ett paket har en känd sårbarhet eller om kontrollen inte kunde göras (`test.yml`). Att gaten stoppar hela kedjan är bevisat i PR #58. Se [PIPELINE.md](PIPELINE.md).

Det som inte är åtgärdat inom säkerhet finns i risk 3, 4, 10, 11 och 16.

---

## Det som inte är en risk längre

Följande var öppna tidigare och är åtgärdade och testade på `main`:
- Säljaren kan inte längre buda på sin egen auktion (R5, tidigare risk 1). `BidRepository` jämför köparen med `seller_id` och nekar med `BidRules.OwnAuctionError`, som ger 403. Mergad 2026-12-16 (PR #44), med integrationstestet `Create_SellerBidsOnOwnAuction_IsRejected` och TF-B10 i Postman.
- Samtidiga lika höga bud (R4). `BidRepository` låser auktionsraden med `FOR UPDATE`, och det finns integrationstest. Mutationstestet kördes lokalt och körs inte i CI (se risk 15).
- Startpris (R3), med `start_price` i databasen, enhetstester, integrationstester och Postman-test.
- Sortering på namn, sluttid, pris och budstatus är skyddad mot SQL-injektion. Bara `name`, `endTime`, `price` och `bids` översätts, och de blir fasta SQL-uttryck i koden.
- 401-svar utan meddelande, och trasig JSON, ger nu ett `message`.

## Om projektet fortsatte

1. **Koppla in A3 och A4 (risk 2).** Det är regler gruppen redan har beslutat, och de går att kringgå i dag på ett sätt som en användare märker direkt.
2. **Fyll testluckorna och rätta dokumentationen (risk 15, 6 och 13).** De kostar lite att göra, och utan dem kan en regel gå sönder utan att något test blir rött, eller läsas som klar fast den inte är det.
3. **Besluta hur inloggningsspärren ska fungera (risk 3).** Den kan i dag användas för att spärra någon annans konto, och ändringen kräver ett gruppbeslut innan den kan byggas.
4. **Databasmigreringar i pipelinen (risk 8), sedan rate limiting (risk 11).** Den manuella databasändringen före deploy är den risk som oftast ger ett fel i produktion trots grön CI, och rate limiting hör till när tjänsten får riktiga användare.
