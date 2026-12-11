# Testmanus – Inloggning, utloggning och session

Område: `POST`, `GET` och `DELETE` på `/api/auth/login`, samt åtkomst till skyddade endpoints.
Underlag: charter C3 i `docs/utforskande/C3.md`.
Ansvarig: Martin.

## Förutsättningar

- API:et igång (`dotnet run --project SimpleAuctions`), MySQL-containern i Docker igång.
- Testat mot `main`, commit `4eeee0e`.
- Postman: collection "Auction API", `{{baseUrl}}` = `http://localhost:5000`.
- En registrerad användare: `luffy@onepiece.test` / `MonkeyD123` (seed-användarna kan inte logga in).
- Body skickas som raw JSON (`Content-Type: application/json`).

## Testfall

Teknik: **EK** = ekvivalensklass, **GV** = gränsvärde, **Neg** = negativt test, **Beh** = behörighet, **Säk** = säkerhet.

| ID | Vad testas | Teknik | Steg och testdata | Förväntat | Faktiskt (3/12) | Status | Automatiseras som |
|---|---|---|---|---|---|---|---|
| TF-L1 | Rätt inloggning | EK giltig | POST login, luffy + rätt lösenord | 200, `user.email` = luffy | 200 | ✅ | API |
| TF-L2 | Fel lösenord | Neg | POST login, luffy + `FelLosen123` | 401, tom body | 401 | ✅ | API |
| TF-L3 | Okänd e-post | Neg, Säk | POST login, `zoro@finnsinte.test` | 401, samma svar som TF-L2 | 401, 102 B, identiskt | ✅ | API |
| TF-L4 | Tom e-post | GV | POST login, `"email": ""` | 400 "Email and password are required." | 400 | ✅ | API |
| TF-L5 | Stora bokstäver i e-post | EK giltig | POST login, `LUFFY@onepiece.test` | 200, e-post i små bokstäver | 200 | ✅ | API |
| TF-L6 | Vem är inloggad | Beh | inloggad → GET login | 200, `authenticated: true` | 200 | ✅ | API |
| TF-L7 | Utloggning | Beh | inloggad → DELETE login → GET login | 204, sedan 401 | 204, 401 | ✅ | API |
| TF-L8 | Nekad åtkomst utloggad | Beh | utloggad → POST /api/auctions | 401 | 401 | ✅ | API |
| TF-L9 | Trasig JSON | Neg | POST login, `{ "email": luffy, ... }` | 400 | 500 (3/12, 7/12) → **400 efter fix** (8/12) | ✅ Fixad | API (rött → grönt) |
| TF-L10 | Inloggningsbegränsning | Säk | 5 fel lösenord (Pre-request), sedan ett 6:e | 429 | 401 (7/12) → **429 efter fix** (8/12) | ✅ Fixad | Enhet (`LoginRulesTest`) + API (rött → grönt) |
| TF-L11 | Sessionsrotation | Säk | logga in två gånger, jämför cookie-värdet | nytt värde | **samma värde** | ❌ Säkerhetsrisk | API (rött först) |
| TF-L12 | Timeout | Beh | logga in, vänta 31 min utan aktivitet, GET login | 401 | 401 efter 38 min | ✅ | Manuellt |


## Spår: från charter till automatiserat test

| Observation i C3 | Blev testfall | Automatiserat test |
|---|---|---|
| #1 rätt inloggning | TF-L1 | `pm.test` |
| #2 fel lösenord, #12 okänd e-post | TF-L2, TF-L3 | `pm.test` (samma statuskod och storlek) |
| #7 tom e-post | TF-L4 | `pm.test` |
| #13 stora bokstäver | TF-L5 | `pm.test` |
| #3, #4, #5 GET före och efter utloggning | TF-L6, TF-L7 | `pm.test` |
| #6 skapa auktion utloggad | TF-L8 | `pm.test` |
| #8 trasig JSON → 500 | TF-L9 | `pm.test`, rött → grönt efter fix (`ThrowOnBadRequest = false` i Program.cs) |
| #10 brute force | TF-L10 | `LoginRulesTest` + `pm.test`, rött → grönt efter spärren (PR #16) |
| #11 samma cookie | TF-L11 | rött `pm.test` som jämför cookie före och efter |
| #9 timeout | TF-L12 | manuellt (se nedan) |





## Val av testnivå och motivering

| Testfall | Nivå | Varför |
|---|---|---|
| TF-L1–L8 | **API** | Inloggningen bygger på session och cookie. Det finns ingen egen regelklass att enhetstesta, kontrollerna ligger direkt i `AuthEndpoints.cs`. Felen kan bara uppstå i hela kedjan HTTP → endpoint → session → databas. |
| TF-L9 | **API** | Felet uppstår när JSON tolkas, **innan** vår kod körs. Samma bugg som TF-B12 för bud, alltså ett generellt fel. |
| TF-L10, TF-L11 | **API** | Säkerhetsbrister i hur sessionen hanteras. Syns bara genom att skicka riktiga requests och titta på svar och cookies. |
| TF-L12 | **Manuellt** | Tidsberoende: kräver 30 minuters väntan. För långsamt för CI. Kan automatiseras om timeouten görs inställbar (t.ex. 1 minut i testmiljön). |

## Öppna frågor

- Ska ett misslyckat inloggningsförsök logga ut den som redan är inloggad? (C3 #3, låg prioritet, krav saknas)
- Hur många felaktiga försök innan spärr, och hur länge? (TF-L10)
- Ska sessionen få ett nytt id vid inloggning? (TF-L11, README nämner det som en känd begränsning)

## Automatisering (3/12)
Ansvarig: Martin

- TF-L1–L8 automatiserade som `pm.test` i Postman, mappen `Auth → Testfall inloggning`.
- Collection Runner: **9 passed, 0 failed**, 1,6 s (TF-L7 har två tester: 204 vid utloggning, och 401 på GET login efteråt).
- Ordning i Runnern: L1, L5, L6, L2, L3, L4, L7, L8. Inloggade tester först, utloggningen (L7) och nekad åtkomst (L8) sist.
- TF-L7 använder `pm.sendRequest` i Post-response för att bevisa att utloggningen faktiskt fungerade, inte bara att den svarade 204 (dataeffekt).
- TF-L3 kontrollerar också att svaret är tomt, så att API:et inte avslöjar om e-posten finns.
- Skärmbild: `PM-Runner-testfall-inloggning-9-passed.png`
- Kvar: TF-L9–L11 som röda tester när gruppen bestämt åtgärderna. TF-L12 manuellt.

### Tillägg 7/12: röda tester för buggarna
- **TF-L9:** `expected 500 to equal 400`. Trasig JSON kraschar servern. Bekräftat med Docker igång (svar på 4 ms), alltså fel i koden, inte i miljön.
- **TF-L10:** Pre-request skickar 5 fel lösenord, sedan ett 6:e. `expected 401 to equal 429`. Ingen spärr finns. Påhittad e-post (`tf-l10@test.se`) så att Luffy aldrig spärras i andra tester.
- **TF-L11** (sessionsrotation) är inte automatiserad, eftersom cookie-jämförelse är svår i Postman. Fyndet finns i C3.md (#11).
- Felanalys: TF-L10 gav först 500 eftersom Docker inte var igång (miljö). Efter start: 401 (rätt).
- Postmans AI föreslog "Fix the failing status code assertion" och "Fix JSON body email value", båda avböjda.
