# Pipeline (CI/CD)

Filer: `.github/workflows/test.yml` (CI) och `.github/workflows/deploy.yml` (deploy, anropas från `test.yml`).

## Översikt

```
PR mot main, push till main eller schemalagt (måndagar 06:00 UTC)
  │
  ├─► Secret Scan (Gitleaks)        ┐
  ├─► Dependency Scan               ┘ parallellt
  │         │
  │         ▼
  ├─► SAST (CodeQL)
  │         │
  │         ├─► Run Unit Tests   (enhets- och integrationstester, MySQL i CI)  ┐
  │         └─► Run Postman Tests (API-tester med Newman mot startat API)      ┘ parallellt
  │                   │
  │                   ▼
  ├─► Overview (sammanfattning, körs alltid)
  │
  └─► Deploy to Render  (bara vid push till main, alla jobb gröna)
            │
            ⏸ manuellt godkännande (GitHub Environment "production")
            │
            ▼
        1. Starta Render-deploy för exakt den commit som testades
        2. Vänta tills Render visar "live"
        3. GET /health          → 200 (appen svarar)
        4. GET /api/auctions    → 200 (appen når databasen)
```

## Jobben

| Jobb | Vad det gör | Stoppar om |
|---|---|---|
| **Secret Scan** | Gitleaks söker igenom hela git-historiken efter lösenord och nycklar | Något hemligt hittas |
| **Dependency Scan** | `dotnet restore` med varningarna NU1900–NU1905 som fel | Ett NuGet-paket har en känd sårbarhet (låg till kritisk), eller sårbarhetsdata saknas |
| **SAST (CodeQL)** | Statisk kodanalys av C#-koden | Det finns en öppen code scanning-varning |
| **Run Unit Tests** | xUnit: enhetstester (regler, mock med NSubstitute) och integrationstester mot en MySQL 8.4-container | Något test blir rött |
| **Run Postman Tests** | Startar API:t, kör Postman-samlingen med Newman, mapp för mapp | Ett test i de vanliga mapparna blir rött |
| **Overview** | Samlar resultaten i en sammanfattning (`report.py`) | Stoppar inget, körs alltid |
| **Deploy to Render** | Se nedan | Ett steg i verifieringen misslyckas |

**Dependency gate, regeln i klartext:** en leverans stoppas om något NuGet-beroende har en känd sårbarhet, oavsett allvarlighetsgrad, eller om kontrollen inte kunde göras.

#### Varför stoppar gaten hela kedjan och inte bara deploy?

Jobben i `test.yml` körs inte i valfri ordning. Varje jobb säger med `needs:` vilka jobb som måste vara gröna innan det får starta:

```yaml
sast:
  needs: [ secret-scan, dependency-scan ]   # startar bara om båda är gröna
unit-tests:
  needs: sast                               # väntar på SAST
api-tests:
  needs: sast                               # väntar på SAST
deploy:
  needs: [ secret-scan, dependency-scan, sast, unit-tests, api-tests ]
```

Blir Dependency Scan röd startar alltså SAST aldrig. Enhetstesterna och Postman-testerna väntar på SAST, så de startar inte heller. Deploy kräver att alla fem är gröna och hoppas därför också över. Ett enda rött säkerhetsjobb stoppar allt som kommer efter.

**Vad det betyder i praktiken:**

1. **Ett sårbart beroende når aldrig produktion.** Det finns ingen väg runt gaten: varken en PR eller en push till main kan deployas så länge paketet finns kvar.
2. **Felet syns tidigt och tydligt.** Säkerhetskontrollerna körs först, eftersom de är snabbast (Dependency Scan tog 17 sekunder). Den som har gjort ändringen får svar direkt och behöver inte vänta på att alla tester har kört klart.
3. **CI slösar inte tid.** Det är ingen idé att köra enhets- och API-tester på kod som ändå inte får levereras. Först åtgärdas beroendet, sedan testas resten.

**Begränsning:** gaten kontrollerar bara sårbarheter som är kända *när* CI kör. Upptäcks en ny sårbarhet i ett paket som redan är deployat, märks det först vid nästa körning. Därför körs hela kedjan också schemalagt varje måndag kl 06:00 UTC (`schedule`, `cron: '0 6 * * 1'` i `test.yml`), så att nya sårbarheter i beroenden och nya CodeQL-regler fångas även när ingen pushar. Deploy körs inte vid schemalagd körning, eftersom deploy-jobbet bara körs vid push till main.

**Städning:** testbranchen var aldrig tänkt att mergas. PR:en stängdes utan merge och branchen togs bort, så paketet har aldrig funnits i main.

![Dependency Scan rött, SAST, tester och deploy hoppas över](bilder/dependency-gate-ci-rott.png)

![CI-loggen: error NU1903, Newtonsoft.Json 12.0.3 har en känd high-sårbarhet](bilder/dependency-gate-ci-logg.png)



### Kända fel

Postman-testerna körs i två steg. Mappen **"Kända fel"** har `continue-on-error: true`. Där ligger tester som är röda med avsikt, för buggar som är hittade men inte fixade. De syns i varje körning men stoppar inte. När buggen fixas flyttas testet till en vanlig mapp, och då skyddar det mot att felet kommer tillbaka (regressionstest). Exempel: TF-L9 (trasig JSON, fixad i #22) och TF-L10 (inloggningsspärr, fixad i #16).

### Testresultat

Varje jobb laddar upp sin rapport som artifact (Actions → körningen → Artifacts längst ner), även när jobbet misslyckas (`if: always()`). Unit-testerna ger `.trx`, Postman ger JUnit-XML.

## Skydd av main

- Ruleset "Skydda main": ändringar bara via PR, minst 1 godkännande, och dessa checks måste vara gröna: Run Unit Tests, Run Postman Tests, SAST (CodeQL).
- Ingen kan pusha direkt till main (infördes 10/12 efter en direkt-push).

## Deploy

| Var | Vad |
|---|---|
| GitHub Environment `production` | Required reviewers: Martin, Ida, Gry. Bara grenen `main` får deploya |
| Environment secrets | `RENDER_DEPLOY_HOOK_URL`, `RENDER_API_KEY` |
| Environment variables | `RENDER_SERVICE_ID`, `API_HEALTH_URL` |
| Repository secret | `DB_PASSWORD` (bara testdatabasen i CI) |
| Render | Docker, Auto-Deploy av. Connection string i Render Environment (`ConnectionStrings__AuctionDatabase`) |

- `test.yml` anropar `deploy.yml` med `secrets: inherit`. Utan den raden kom secrets inte fram (felet "Bad hostname" 14/12).
- `concurrency: render-production` gör att bara en deploy körs åt gången. Nästa väntar i kö.
- Auto-Deploy i Render är avstängt. Annars skulle Render deploya vid varje push, innan testerna är klara.

### Varför manuellt godkännande?

CI-testerna kör mot en ny testdatabas som byggs från `init.sql` varje gång. Den riktiga databasen ändras inte automatiskt. Om en PR kräver nya kolumner (till exempel `is_admin` och `cancelled` för admin) måste de läggas in i den riktiga databasen **före** deploy, annars svarar API:t 500. Pausen ger oss den chansen. Nackdelen är att det går långsammare. I ett större projekt skulle automatiska databasmigreringar lösa det.

`CREATE TABLE IF NOT EXISTS` i `init.sql` lägger inte till kolumner i en tabell som redan finns. Starttiden (S1 i [regler.md](regler.md)) kräver därför att den här satsen körs i produktionsdatabasen före deploy, och i varje lokal databas:

```sql
ALTER TABLE auctions
  ADD COLUMN start_time DATETIME(6) NULL COMMENT 'UTC, NULL = startar direkt' AFTER end_time;
```

### Checklista för den som godkänner

1. Alla jobb gröna? Inga nya röda tester i "Kända fel"?
2. Rätt commit (står i körningen)?
3. Kräver ändringen något i databasen eller i Render först?
4. Pågår ingen demo just nu?
5. Skriv en kommentar: vilken PR/commit och varför det är okej.

## Testdata i produktion

Produktionen (Render) använder skolans MySQL 8.0-server, i gruppens databas på servern. Tabellerna finns redan. Pipelinen skapar eller ändrar inget i den databasen.

- **Testdatan läggs in manuellt, en gång:** kör `SimpleAuctions/Database/seed_testdata_simple_auctions.sql` i DBeaver mot produktionsdatabasen. Ändra först raden `USE simple_auctions;` till gruppens databasnamn. Utan ändringen ger servern `Access denied` (fel 1044). Kör den bara mot en tom databas: rensningen tar bort användare med id 1–10 och deras auktioner och bud, och i produktion får de första riktiga användarna just de id:na.
- **Kör aldrig `reset.sql` mot produktion.** Den är bara till för lokal databas och CI.
- **Anslutningssträngen** finns bara som miljövariabel i Render. Den står inte i repot eller i dokumentationen.

## Avvägningar

| Val | Varför | Nackdel |
|---|---|---|
| Säkerhetsjobben först | Billiga och snabba. Ingen idé att köra tester på kod som läcker lösenord | Testerna startar någon minut senare |
| Unit och Postman parallellt | Kortare total tid | Två MySQL-containrar |
| `secrets: inherit` | Environment-secrets kan bara läsas så när deploy är ett återanvänt workflow | Deploy-jobbet får tillgång till alla secrets, inte bara de två det behöver |
| Render Free | Gratis och enkelt för .NET med Docker | Somnar efter ~15 min, första anropet tar upp till en minut |
| Skolans MySQL-server | Render har ingen MySQL | Öppen mot internet. Skyddet är lösenord och SSL |

## Inte med (möjliga förbättringar)

- **DAST** (till exempel OWASP ZAP mot den driftsatta URL:en). Vi har SAST, som läser koden, men inget som angriper det körande API:t.
- **Databasmigreringar** i pipelinen i stället för manuell ändring före deploy.
- **Testcontainers** i integrationstesterna, så att samma testdatabas går att köra lokalt och i CI.