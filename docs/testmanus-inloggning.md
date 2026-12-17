# Testmanus – Inloggning, utloggning och session

Område: `POST`, `GET` och `DELETE` på `/api/auth/login`, samt åtkomst till skyddade endpoints.
Underlag: charter C3 i `docs/Testloggar/C3.md`.
Ansvarig: Martin.

## Förutsättningar

- API:et igång (`dotnet run --project SimpleAuctions`), MySQL-containern i Docker igång.
- Testat mot `main`, commit `4eeee0e`.
- Automatisering körd igen 14/12 mot main `657e5b2`: 11 passed.
- Meddelandet i TF-L4 är på svenska sedan #30 (15/12).
- Postman: collection "Testfall Auction API", `{{baseUrl}}` = `http://localhost:5000`.
- En registrerad användare: `luffy@onepiece.test` / `MonkeyD123` (seed-användarna kan inte logga in).
- Body skickas som raw JSON (`Content-Type: application/json`).

## Testfall

Teknik: **EK** = ekvivalensklass, **GV** = gränsvärde, **Neg** = negativt test, **Beh** = behörighet, **Säk** = säkerhet.

| ID | Vad testas | Teknik | Steg och testdata | Förväntat | Faktiskt (3/12) | Status | Automatiseras som |
|---|---|---|---|---|---|---|---|
| TF-L1 | Rätt inloggning | EK giltig | POST login, luffy + rätt lösenord | 200, `user.email` = luffy | 200 | ✅ | API |
| TF-L2 | Fel lösenord | Neg | POST login, luffy + `FelLosen123` | 401 "Fel e-post eller lösenord." (tom body före #43) | 401 | ✅ (meddelande sedan #43, 16/12) | API |
| TF-L3 | Okänd e-post | Neg, Säk | POST login, `zoro@finnsinte.test` | 401 "Fel e-post eller lösenord.", samma svar som TF-L2 | 401, 102 B, identiskt | ✅ (meddelande sedan #43, 16/12) | API |
| TF-L4 | Tom e-post | GV | POST login, `"email": ""` | 400 "E-post och lösenord krävs." | 400 | ✅ | API |
| TF-L5 | Stora bokstäver i e-post | EK giltig | POST login, `LUFFY@onepiece.test` | 200, e-post i små bokstäver | 200 | ✅ | API |
| TF-L6 | Vem är inloggad | Beh | inloggad → GET login | 200, `authenticated: true` | 200 | ✅ | API |
| TF-L7 ("Logga ut" i Postman) | Utloggning | Beh | inloggad → DELETE login | 204 (401 efteråt kontrolleras av TF-L14) | 204 | ✅ | API |
| TF-L8 (TF-C4a6 "Skapa auktion utloggad" i Postman) | Nekad åtkomst utloggad | Beh | utloggad → POST /api/auctions | 401 "Du behöver vara inloggad." | 401 | ✅ (meddelande sedan #31, 15/12) | API |
| TF-L9 ("Trasig JSON ger 400" i Postman) | Trasig JSON | Neg | POST login, `{ "email": luffy, ... }` | 400 | 500 (3/12, 7/12) → **400 efter fix** (8/12) | ✅ Fixad | API (rött → grönt) |
| TF-L10 ("Spärr efter 5 fel i lösenord" i Postman) | Inloggningsbegränsning | Säk | 5 fel lösenord (Pre-request), sedan ett 6:e | 429 | 401 (7/12) → **429 efter fix** (8/12) | ✅ Fixad | Enhet (`LoginRulesTest`) + API (rött → grönt) |
| TF-L11 | Räknaren nollställs vid rätt lösenord | Beh | 4 fel → rätt lösenord → 1 fel (Pre-request), sedan rätt lösenord → inte spärrad | 200 | 200 | ✅ Fixad i #16 | API |
| TF-L12 | Timeout | Beh | logga in, vänta 31 min utan aktivitet, GET login | 401 | 401 efter 38 min | ✅ | Manuellt |
| TF-L13 | Sessionsrotation | Säk | logga in två gånger, jämför cookie-värdet | nytt värde | **samma värde** | ❌ Säkerhetsrisk | Ej automatiserad (manuellt, se nedan) |
| TF-L14 ("Kolla inloggning när utloggad (401)" i Postman) | Vem är inloggad, utloggad | Beh | utloggad → GET login | 401 "Du behöver vara inloggad." | 401 utan meddelande → **401 med meddelande efter fix i #43** (15/12) | ✅ Fixad | API (rött → grönt) |
| TF-U1 ("Hämta användare utloggad (401)" i Postman) | Hämta användare utloggad | Beh | utloggad → GET /api/users/{id} (id 1 i Postman) | 401 "Du behöver vara inloggad." | 401 utan meddelande → **401 med meddelande efter fix i #43** (15/12) | ✅ Fixad | API (rött → grönt) |
| TF-U2 ("Hämta annan användare (403)" i Postman) | Hämta någon annans uppgifter | Säk | inloggad → GET /api/users/{id} med en annan användares id | 403 | 403 (17/12) | ✅ | API |
| TF-U3 ("Hämta egna uppgifter (200)" i Postman) | Hämta egna uppgifter | EK giltig | inloggad → GET /api/users/{id} med eget id | 200, eget id och egen e-post | 200 (17/12) | ✅ | API |


## Spår: från charter till automatiserat test

| Observation i C3 | Blev testfall | Automatiserat test |
|---|---|---|
| #1 rätt inloggning | TF-L1 | `pm.test` |
| #2 fel lösenord, #12 okänd e-post | TF-L2, TF-L3 | `pm.test` (samma statuskod och samma felmeddelande) |
| #7 tom e-post | TF-L4 | `pm.test` |
| #13 stora bokstäver | TF-L5 | `pm.test` |
| #3, #4, #5 GET före och efter utloggning | TF-L6, TF-L7, TF-L14 | `pm.test` (TF-L14 ersätter `pm.sendRequest` i TF-L7) |
| #6 skapa auktion utloggad | TF-L8 (TF-C4a6) | `pm.test` |
| #8 trasig JSON → 500 | TF-L9 | `pm.test`, rött → grönt efter fix (`ThrowOnBadRequest = false` i Program.cs) |
| #10 brute force | TF-L10, TF-L11 | `LoginRulesTest` + `pm.test`, rött → grönt efter spärren (PR #16) |
| #11 samma cookie | TF-L13 | Ej automatiserad. Cookie-jämförelse är svår i Postman, testas manuellt |
| #9 timeout | TF-L12 | manuellt (se nedan) |


## Val av testnivå och motivering

| Testfall | Nivå | Varför |
|---|---|---|
| TF-L1–L8 | **API** | Inloggningen bygger på session och cookie. Det finns ingen egen regelklass att enhetstesta, kontrollerna ligger direkt i `AuthEndpoints.cs`. Felen kan bara uppstå i hela kedjan HTTP → endpoint → session → databas. |
| TF-L9 | **API** | Felet uppstår när JSON tolkas, **innan** vår kod körs. Samma bugg som TF-B12 för bud, alltså ett generellt fel. |
| TF-L10, TF-L11, TF-L13 | **API** | Säkerhetsbrister i hur sessionen hanteras. Syns bara genom att skicka riktiga requests och titta på svar och cookies. Regeln för spärren (TF-L10) testas också med enhetstest i `LoginRulesTest`. |
| TF-L12 | **Manuellt** | Tidsberoende: kräver 30 minuters väntan. För långsamt för CI. Kan automatiseras om timeouten görs inställbar (t.ex. 1 minut i testmiljön). |

## Öppna frågor

- Ska ett misslyckat inloggningsförsök logga ut den som redan är inloggad? (C3 #3, låg prioritet, krav saknas)
- Hur länge ska spärren gälla? Idag ligger den i minnet och nollställs först vid omstart. (TF-L10)
- Ska sessionen få ett nytt id vid inloggning? (TF-L13, README nämner det som en känd begränsning)

## Automatisering (3/12)
Ansvarig: Martin

- TF-L1–L8 automatiserade som `pm.test` i Postman.
- Collection Runner: **9 passed, 0 failed**, 1,6 s (TF-L7 har två tester: 204 vid utloggning, och 401 på GET login efteråt).
- Ordning i Runnern: L1, L5, L6, L2, L3, L4, L7, L8. Inloggade tester först, utloggningen (L7) och nekad åtkomst (L8) sist.
- TF-L7 kontrollerar bara att utloggningen svarar 204. TF-L14 bevisar att utloggningen faktiskt fungerade (dataeffekt): GET login ger 401. Till #43 gjordes det med `pm.sendRequest` i TF-L7.
- TF-L3 kontrollerar också att felmeddelandet är samma som i TF-L2, "Fel e-post eller lösenord.", så att API:et inte avslöjar om e-posten finns. Till #43 kontrollerades att svaret var tomt.

### Tillägg 7/12: röda tester för buggarna
- **TF-L9:** `expected 500 to equal 400`. Trasig JSON kraschar servern. Bekräftat med Docker igång (svar på 4 ms), alltså fel i koden, inte i miljön.
- **TF-L10:** Pre-request skickar 5 fel lösenord, sedan ett 6:e. `expected 401 to equal 429`. Ingen spärr finns. Påhittad e-post (`tf-l10@test.se`) så att Luffy aldrig spärras i andra tester.
- **TF-L13** (sessionsrotation) är inte automatiserad, eftersom cookie-jämförelse är svår i Postman. Fyndet finns i C3.md (#11).
- Felanalys: TF-L10 gav först 500 eftersom Docker inte var igång (miljö). Efter start: 401 (rätt).
- Postmans AI föreslog "Fix the failing status code assertion" och "Fix JSON body email value", båda avböjda.

### Tillägg 14/12: körning efter fixarna
- Collection "Testfall Auction API", mappen "Testfall inloggning", mot main `657e5b2`.
- Collection Runner: **11 passed, 0 failed**. TF-L9 (#22) och TF-L10 (#16) har gått från rött till grönt och ligger nu i den vanliga mappen, så CI stoppar en merge om de går sönder igen (regressionsskydd).
- Skärmbild: `docs/bilder/PM-Runner-testfall-inloggning.png`
- Kvar: TF-L13 (sessionsrotation) är en känd säkerhetsrisk som inte är åtgärdad. TF-L12 körs manuellt.

### Tillägg 17/12: testmanuset stämmer med Postman (Trello #23)
- **Varför:** Postman-samlingen och koden hade ändrats i #31 och #43, men inte testmanuset. Postman-samlingen i repot och koden är facit. Postman-jobbet i CI är grönt på `main` `61d00ac`.
- **Ändrat:** TF-L2, TF-L3 och TF-L8 har felmeddelanden. TF-L7 kontrollerar bara 204. TF-L11 förväntar 200, eftersom det sista anropet i Postman har rätt lösenord.
- **Nytt:** TF-L14 och TF-U1–TF-U3, och namnen i Postman där de skiljer sig.
- **Ordning i Postman:** L1, L5, L6, U2, U3, L2, L3, L4, L10, L9, L11 i mappen *Testfall inloggning*. TF-L7, TF-C4a6, TF-L14 och TF-U1 ligger i mappen *Utloggad*.
- **Användare:** där det står luffy i tabellen använder Postman en ny användare från *Setup*.
