# Testlogg – översikt

Tester och fynd från före de utforskande sessionerna, och sådant som gäller hela projektet.

- Alla regler finns i [regler.md](../regler.md).
- Aktuella testmanus: [testmanus-bud.md](../testmanus-bud.md) och [testmanus-inloggning.md](../testmanus-inloggning.md). Det första testmanuset för bud (TF1–TF8) finns i [testmanus.md](../testmanus.md).
- Utforskande sessioner: [C1 – budläggning](C1.md), [C2 – registrering](C2.md), [C3 – inloggning](C3.md), [C4a – skapa auktioner](C4a.md), [C4b – visa auktioner](C4b.md), [C5 – samtidiga bud](C5.md), [C7 – lista auktioner](C7.md).

Senast uppdaterad: 2026-12-15

> Ögonblicksbild från 2026-12-09. Aktuellt läge finns i [docs/regler.md](../regler.md) och [README](../../README.md).

---

## Vad vi har testat

### Bud

| Regel | Exempel som nekas | Exempel som godkänns | Klar? |
|---|---|---|---|
| R1: Budet måste vara större än 0 | 0 kr, −100 kr | 0,01 kr, 100 kr | Ja |
| R2: Högst två decimaler | 100,555 kr | 100,01 kr | Ja |
| R4: Minst 1 kr högre än högsta budet | 100,99 kr när högsta är 100 kr | 101 kr när högsta är 100 kr | Ja |

**Hur vi testade:**
- **Automatiskt:** enhetstester i `BidRulesTest.cs`. Vi skrev testet först, såg det bli rött och fixade sedan koden.
- **Manuellt:** 8 testfall mot API:et (TF1–TF8 i testmanus.md). Alla godkända efter fixarna.

### Lösenord

| Regel | Exempel som nekas | Exempel som godkänns | Klar? |
|---|---|---|---|
| 8–128 tecken | 7 tecken, 129 tecken | 8 tecken, 128 tecken | Ja |
| Inte bara mellanslag | "        " | – | Ja |

**Hur vi testade:** enhetstester i `UserRulesTest.cs`, samma TDD-sätt som för bud.

### Auktioner

| Test | Vad det kontrollerar | Klar? |
|---|---|---|
| `GetById_UnknownId_ReturnsNull` | En auktion som inte finns ger inget svar | Ja |
| `Create_NewAuction_NewAuctionCreated` | En ny auktion sparas i databasen | Ja |
| `Create_EndTimeWithOffset_ReturnsSameInstantInUtc` | En sluttid med tidszon (`11:00+01:00`) läses tillbaka som samma tidpunkt, i UTC | Ja |

**Hur vi testade:** integrationstester i `AuctionRepositoryTest.cs` mot en testdatabas. Testet skapar en egen användare och auktion och tar bort dem efteråt, så att databasen blir som förut.

### Senaste körningen

2026-12-09: alla 43 tester godkända (40 enhetstester och 3 integrationstester mot testdatabasen).

**Varför sluttiden testas med integrationstest:** databasen sparar tiden utan tidszon, så omvandlingen till och från UTC syns först när värdet skrivs och läses på riktigt. Testet går direkt mot `AuctionRepository`. Det visar därför inte hur API:et tolkar tiden i JSON, och inte heller vad som händer med en tid utan tidszon (C4a-5).

### Avsiktlig feländring (2026-12-15)

**Syfte:** visa att testerna upptäcker om fungerande kod går sönder.

| Steg | Vad vi gjorde | Resultat |
|---|---|---|
| 1 | Tog tillfälligt bort 401-meddelandet "Du behöver vara inloggad." i `AuthEndpoints.cs` och `UserEndpoints.cs` med `git stash` | API:et svarade 401 utan felmeddelande |
| 2 | Körde TF-L14 (`GET /api/auth/login`) och TF-U1 (`GET /api/users/{id}`) utloggad i Postman | **Röda:** kontrollen *Felmeddelande* föll |
| 3 | Lade tillbaka koden och körde samma tester igen | **Gröna** |

**Slutsats:** testerna upptäcker om felmeddelandet försvinner. Statuskoden var 401 hela tiden, så ett test som bara kontrollerar den hade missat felet.

---

## Fynd

| # | Vad som var fel | Vad vi gjorde |
|---|---|---|
| 1 | Man kunde buda 0 kr eller minus | Lade till regel R1 |
| 2 | Man kunde buda lika mycket eller mindre än högsta budet | Lade till regel R4 |
| 3 | R4 fungerade i testet men inte i API:et, eftersom högsta budet aldrig hämtades | Fixade `BidRepository` så att högsta budet hämtas |
| 4 | Lösenordet "1" godkändes (säkerhetsrisk) | Kräver nu 8–128 tecken |
| 5 | Koden gick inte att bygga: `GetAll` såg olika ut i klassen och i interfacet | Gjorde dem lika |
| 6 | regler.md och README säger olika saker om startpris och admin | Projektuppgiften kräver båda. README ska uppdateras |
| 7 | regler.md säger att R4 inte är klar, men den är klar | Ska uppdateras i regler.md |

**Varför fynd 3 är viktigt:** ett godkänt enhetstest betyder inte att regeln används i API:et. Därför behövs tester på flera nivåer.

**Varför fynd 5–7 är viktiga:** kod och dokumentation hade glidit isär. Det är exempel på det uppgiften kallar "parallella källor till sanning".

---

## Lärdomar

- **Grenar:** en ändring finns bara i den gren där den sparades. Vi trodde att koden försvunnit, men den låg i en annan gren.
- **async Task:** tester som pratar med databasen ska skrivas som `async Task`, annars vet testverktyget inte när de är klara.

---

## Kvar att göra

### Dokumentation att uppdatera

- [ ] Fynd 6: README ska beskriva startpris och admin
- [ ] Fynd 7: markera R4 som klar i regler.md

### Tester att skriva

- [ ] Tester för sortering av auktionslistan
- [ ] Regler och tester för R3 (startpris), R5 (säljaren får inte buda) och R6 (inga bud efter sluttid)
- [ ] Integrationstester för bud (`BidRepositoryTest.cs` är tom)
- [ ] API-tester (filerna finns men är tomma)
- [ ] Enhetstester med mockning
- [x] Ändra koden med flit och visa att ett test hittar felet (2026-12-15, se *Avsiktlig feländring*)
