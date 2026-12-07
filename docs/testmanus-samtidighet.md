# Testmanus – Samtidighet (C5) Samt Automatisering

**Av:** Martin, 2026-12-03
**Bygger vidare på:** `docs/Testloggar/C5.md` (curl-utforskning av C5)
**Testat mot:** `main` `4eeee0e`, seed-auktion 106, inloggad som Luffy
**Postman:** `Auctions → C5 Samtidiga bud → Testfall samtidighet`

## Testfall

| ID | Testfall | Förväntat | Faktiskt | Status |
|---|---|---|---|---|
| TF-S2 | Samma e-post registreras samtidigt | 201 + 409 | 201 + 409 i alla körningar | ✅ OK |
| TF-S3 | Dubbelklick, samma köpare | 201 + 400 | 201 + 201 i 28 av 30 (Runner) | ❌ Bugg |
| TF-S5 | Dataeffekt: dubbletter i databasen? | inga | 10 par dubbletter (13 unika av 23) | ❌ Bugg |
| TF-S6 | Två bud samtidigt vid sluttid | båda nekas | kan testas först när R6 finns | ⬜ Idé |

## Viktigaste resultat
- **TF-S3:** första manuella körningen blev PASSED av tur. Först i Runner (10 iterationer) syntes buggen.
- **TF-S5:** `GET /api/auctions/106/bids` visade par som 1050/1051 (558 kr), sparade samma mikrosekund.
- **Kontrast i samma Runner:** TF-S2 PASSED, TF-S3 och TF-S5 FAILED. Registrering är skyddad, bud är inte.

## Automatisering
- Alla tre testfall (TF-S2, S3, S5) är automatiserade med `pm.test` i Postman.
- Samtidighet: två `pm.sendRequest` direkt efter varandra i Post-response. Svaren samlas
  i en lista och testas när båda kommit.
- Deterministiskt: TF-S3 räknar ut högsta bud + 1 varje körning, TF-S2 skapar ny e-post
  med `Date.now()`.
- Körs i Runner med 10 iterationer, eftersom en enda körning kan bli godkänd av tur.
- Efter fix ska TF-S3 och TF-S5 bli PASSED varje gång (regressionstest).

## Analys
Två bud som kommer exakt samtidigt sparas båda. Med lite fördröjning stoppas det andra.

Orsak: `BidRepository.Create` läser högsta budet och sparar sedan, utan lås. Båda buden
på 551 hinner jämföras mot 550 innan något av dem sparats, så båda godkänns.

Registrering skyddas av `UNIQUE` i databasen, därför fick den 409.

Enhetstest hittar inte felet, eftersom regeln är rätt. Felet syns bara när två anrop
körs samtidigt mot databasen.

## Förslag
- Transaktion med lås i `BidRepository.Create`.
- Lägg R6-kontrollen (sluttid, se TF-B15) i samma transaktion.
- Integrationstest i C# med `Task.WhenAll`.

## Övrigt
- Postmans AI föreslog "Remove failing uniqueness test", avböjt. Testet följer R4.
- API och databas hängde efter Runner, löst med `docker restart mysql-kurs`.

## Skärmdumpar
`TF-S2-postres.png`, `TF-S3-postres.png`, `TF-S3-runner-10-failed.png`,
`TF-S5-postres-failed-AI.png`, `TF-S-runner-kontrast.png`