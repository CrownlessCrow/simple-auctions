# Testmanus – Lägga bud

> Första versionen av testmanuset för bud (TF1–TF8, 2/12). Det aktuella testmanuset är [testmanus-bud.md](testmanus-bud.md). Filen finns kvar för spårbarhet.

Testfallen är härledda från Use Caset nedan och reglerna R1–R6 i `regler.md`.
Teknik: ekvivalensklasser och gränsvärden.

## Use Case: Lägga bud

**Aktör:** Inloggad användare
**Syfte:** Lägga ett bud på en pågående auktion.

**Huvudflöde:** Användaren anger ett belopp → systemet kontrollerar reglerna → budet sparas → 201 Created.

**Alternativa flöden:**
- A1 – Inte inloggad → 401 Unauthorized
- A2 – Auktionen finns inte → 404 Not Found
- A3 – Beloppet är 0 kr eller mindre (R1) → 400 Bad Request
- A4 – Beloppet har fler än två decimaler (R2) → 400 Bad Request
- A5 – Första budet är lägre än startpriset (R3) → 400 Bad Request
- A6 – Budet är inte minst 1 kr högre än högsta budet (R4) → 400 Bad Request
- A7 – Användaren budar på sin egen auktion (R5) → 403 Forbidden
- A8 – Auktionen har nått sluttiden (R6) → 400 Bad Request

## Förutsättningar
- API:et körs lokalt (`dotnet run`).
- Användaren är inloggad via `POST /api/auth/login` (utom TF7).
- Auktion 1 finns och är aktiv.

## Steg
`POST /api/auctions/{id}/bids` med body `{ "amount": <belopp> }`

## Testfall

| ID | Flöde | Testdata | Förväntat | Faktiskt | Status |
|---|---|---|---|---|---|
| TF1 | Huvudflöde | Auktion 1, belopp högre än högsta budet | 201 Created | 201 Created (28/11) | ✅ |
| TF2 | A3, gränsvärde | Auktion 1, 0 kr | 400 Bad Request | 201 före fix, 400 efter fix (28/11) | ✅ |
| TF3 | A3, ogiltig klass | Auktion 1, −10 kr | 400 Bad Request | 201 före fix, 400 efter fix (29/11) | ✅ |
| TF4 | A4 | Auktion 1, 100,555 kr | 400 Bad Request | 400 Bad Request (29/11) | ✅ |
| TF5 | A6, gränsvärde | Auktion 1, samma belopp som högsta budet (100 kr) | 400 Bad Request | 201 före fix (28/11), 400 efter fix (29/11) | ✅ |
| TF6 | A6, ogiltig klass | Auktion 1, 90 kr när högsta budet är 100 kr | 400 Bad Request | 201 före fix, 400 efter fix (29/11) | ✅ |
| TF7 | A1 | Ej inloggad, auktion 1, 100 kr | 401 Unauthorized | 401 Unauthorized (29/11) | ✅ |
| TF8 | A2 | Auktion 0 (finns inte), 100 kr | 404 Not Found | 404 Not Found (28/11, med id 101, som inte fanns då. Finns i CI-databasen i dag, därför id 0) | ✅ |

## Avvikelser
- **TF5 och TF6:** Bud som är lika höga eller lägre än högsta budet godkänns. Trello-kort: "1. Lägre bud godkänns". Åtgärdas med TDD.

## Ej täckt ännu
A5 (R3), A7 (R5) och A8 (R6) får testfall när reglerna implementeras.