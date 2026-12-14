# Analys – mitt arbete i testprojektet

Gry Holgersson · 2026-12-14

Den här analysen handlar om mitt eget arbete i gruppens testprojekt för Simple Auctions: vad jag har gjort, vilka problem jag har stött på och hur jag har upplevt arbetet. Själva testresultaten finns i testloggarna ([Översikt](Testloggar/Oversikt.md)) och reglerna i [regler.md](regler.md). Gruppens tekniska analys av testresultaten, med fynd, testdata och CI, finns i [Teknisk-analys.md](Teknisk-analys.md).

---

## Min roll

Gruppen delade upp arbetet efter testplanen. Ida och jag tog auktionerna (C4a, C4b, C5 och C7), och Albin och Martin tog användare, inloggning och bud.

Min internetanslutning är instabil, och jag delar internet från telefonen. Min dator klarar då inte att köra API:et, databasen och Postman samtidigt. Därför delade Ida och jag upp arbetet så här:

- **Ida** kodade och körde testerna på sin dator.
- **Vi båda** diskuterade vad som skulle testas och hur resultaten skulle tolkas.
- **Jag** skrev testplanen, testloggarna och reglerna, och höll reda på observationer, fynd, frågor till gruppen, beslut och lärdomar.

Det gör att Ida står som författare till många commitar med kod, fast arbetet var gemensamt. Mina egna bidrag syns främst i dokumentationen.

## Vad jag har gjort

- **Testplanen** med inventering, charters C1–C7 och val av testnivå.
- **Testloggarna C4a, C4b, C5 och C7**, från de utforskande sessionerna till de automatiska testerna.
- **regler.md**: auktionsreglerna A1–A5 och listningsreglerna L1–L9, som bygger på gruppens beslut.
- **Postman-tester för C7**, som jag skrev själv efter att vi hittade Postmans live-samarbete den 7/12. Jag skrev också tester tillsammans med Ida för C4a.
- **Egen kod:**
  - sorteringen av listan på namn och sluttid (PR #4, mergad 14/12)
  - ett 401-svar får felmeddelandet "Du behöver vara inloggad." (TF-C4a6 och TF-B8)
  - en PR som gör alla felmeddelanden i API:et svenska (fråga 20)
  - listan med bara aktiva auktioner, `?status=active` (regel L2), med TDD: först röda enhets- och integrationstester, sedan koden
- **Granskning av PR:er**, bland annat #3, #7 och #8, och rättning av Idas granskning av min PR #24.
- **Analys och frågor till gruppen.** Många av gruppens beslut, till exempel fråga 2, 3, 11, 15 och 18, kom från frågor jag skrev upp i loggarna.

## Problem som uppstod för mig

### Tekniken runt mig

Det största hindret var att jag inte kunde köra hela systemet själv. Fram till den 7/12 kunde jag bara förklara för Ida vad hon skulle skriva. Det tog längre tid, och det var svårt att visa vad jag själv bidrog med.

När vi hittade live-samarbetet i Postman ändrades det. Jag kunde skriva testskript själv utan att det hackade, medan API:et och databasen kördes hos Ida. Det var vändpunkten för mig i projektet.

Ett mindre men irriterande problem var att repot ligger i OneDrive. OneDrive låser filer, så git ibland inte kunde ta bort mappar och frågade om och om igen.

### Git och GitHub

Git har varit det svåraste för mig:

- **PR:er hamnade hos läraren.** Vårt repo är forkat från lärarens, och GitHub föreslår då lärarens repo som mål. Både C4a- och C7-PR:en skickades dit av misstag. Det hände igen den 14/12 med två PR:er, trots att jag visste om det, eftersom jag klickade på GitHubs gula förslag i stället för att använda länken till vårt repo. Jag lärde mig att alltid kontrollera *base repository* innan jag skapar en PR.
- **Merge-konflikter i testloggarna.** Alla i gruppen uppdaterade samma loggar, som C4a.md och regler.md, samtidigt på olika grenar. När PR:erna skulle mergas krockade texten. Vi löste det genom att dela upp: Ida tog #24, Albin #25 och jag #18.
- **En push kom efter mergen.** Efter Idas granskning av #24 rättade jag och pushade, men PR:en hade redan mergats. Min sista commit kom därför aldrig in i `main`, och jag märkte det först efteråt.
- **En trasig push.** Min första rättning efter granskningen tog bort en regel och gav två testmetoder med samma namn, så bygget gick sönder. Jag hade inte kört testerna innan jag pushade.
- **En gren som aldrig pushades.** Min rättning av 401-meddelandet låg bara på min dator i tre dagar. Ingen i gruppen kunde se den, och jag hade glömt bort den tills jag gick igenom vilka PR:er som saknades.

### Testerna själva

Jag lärde mig att ett test kan ha fel lika ofta som koden. När vi körde C7-mappen första gången låg alla oväntade fel i testerna: en variabel användes innan den skapades, URL:er var kvar från den utforskande sessionen, och ett eget anrop i C7-20 gjorde att testet aldrig registrerades. Det sista var svårast att upptäcka. Ett test som saknas syns inte som rött, körningen ser bara ut att ha ett test mindre.

Jag hittade också tester som var **gröna av fel skäl**. Testet för Å, Ä och Ö i C7-20 blev grönt fast sorteringen inte fungerar, eftersom den nya auktionen råkade hamna sist ändå. Efter det litar jag inte på ett grönt test förrän jag vet *varför* det är grönt.

### Grönt i testerna, men inte i API:et

När jag byggde L2 med TDD blev både enhetstesterna för `TryParseStatus` och integrationstestet för `GetAll(activeOnly: true)` gröna. Vid granskningen syntes ändå att endpointen inte läser `status` och inte skickar vidare `activeOnly`, så `?status=active` ger fortfarande alla auktioner. Dessutom råkade felmeddelandet för ett okänt `sort`-värde bytas mot meddelandet för `status`. Testerna testade delarna var för sig, men inget test gick hela vägen från anropet. Jag rättade endpointen samma dag, så att den läser både `sort` och `status`. Första försöket blev fel: jag lade till en ny listning i stället för att ersätta den gamla, och skrev över blocket som visar en enskild auktion. Två endpoints på samma adress hade gett 500, och visningen av en auktion hade försvunnit. Enhetstesterna var gröna även då, så felet syntes bara när koden lästes igenom. Den slutliga rättningen ligger i PR:en för `feature/lista-aktiva`. Det är samma lärdom som med `AuctionRules`, som också är klar och grön men inte används av endpointen: det är C7-03 i Postman som visar om funktionen faktiskt fungerar.

### Ett beslut som berör alla

När jag skrev min första kodrättning valde jag ett svenskt felmeddelande. Då märkte jag att resten av API:et svarar på engelska, medan `AuctionRules` och all dokumentation är på svenska. Jag förordade svenska i fråga 20 och gjorde en PR som översätter alla 14 meddelanden. Det visade sig vara mer än en översättning: 21 kontroller i Postman och ett integrationstest kontrollerar den exakta texten, och koden hör till delar som andra i gruppen har skrivit. Jag lärde mig att en liten ändring i en sträng kan bryta någon annans tester, och att den måste göras tillsammans med testerna och förankras i gruppen.

### Dokumentationen hann inte med

Koden ändrades snabbare än jag hann dokumentera. Flera gånger stod det "ej åtgärdat" i en logg, fast fyndet redan var rättat på `main`. På slutet mergades sex PR:er på två dagar, och min analys från 9/12 var inaktuell redan efter ett dygn. Att hålla dokumentationen sann var en egen uppgift, inte något som blev klart en gång.

## Hur jag har upplevt arbetet

<!-- Gry: läs igenom och ändra så att det stämmer med hur du själv har upplevt det. -->

I början kände jag mig utanför den tekniska delen, eftersom jag inte kunde köra något själv. Det var frustrerande att bara kunna beskriva och förklara. Samtidigt märkte jag att dokumentationen är där testarbetet hänger ihop: en observation blir ett fynd, sedan en fråga, ett beslut, en regel och till sist ett test. Den kedjan höll jag ihop.

Samarbetet med Ida har fungerat bra. Vi har kompletterat varandra, och hennes granskning av min PR fick mig att se fel jag själv hade missat. Live-sessionerna i Postman var den roligaste delen, eftersom vi då skrev testerna tillsammans i stället för att jag förklarade.

Det mest frustrerande var git. Flera gånger trodde jag att något var klart, men det hade hamnat i fel repo, krockat med någon annans ändringar eller kommit efter mergen. Det kändes som att lägga lika mycket tid på att få in arbetet som på själva arbetet.

Jag har använt AI som stöd, både Claude och Postmans inbyggda AI. Det hjälpte mig att förstå felmeddelanden och skriva testskript. Men jag lärde mig att kontrollera svaren. Postmans AI beskrev till exempel en ändring i C7-20 felaktigt, och påståendet stämde inte med vad jag faktiskt hade gjort.

## Vad jag tar med mig

1. **Tester tvingar fram beslut.** Jag kunde inte skriva ett test för `?sort=Name` förrän gruppen bestämt vad som är rätt. Sju beslut om listningen kom till på en dag för att testerna krävde dem.
2. **Rött med avsikt är ett verktyg.** Ett test som beskriver kod som inte finns än är ett krav, inte ett misslyckande.
3. **Ett grönt test bevisar bara något om det kan bli rött.** Vi ändrade med flit testdatan i C4a-01 för att se att testet faktiskt slog till.
4. **Kör testerna innan jag pushar, och kontrollera vart jag pushar.**
5. **Små PR:er och korta grenar.** Ju längre en gren lever, desto mer krockar den.
6. **Gröna enhetstester räcker inte.** En funktion är klar först när ett test som går genom API:et är grönt.

## Vad jag skulle göra annorlunda

- **Dela upp dokumentationen** så att två personer inte skriver i samma fil samtidigt, till exempel en loggfil per person eller charter, och en person som ansvarar för de gemensamma filerna.
- **Merga oftare.** Hellre en liten PR om dagen än flera stora på slutet.
- **Leta efter samarbetsverktyg tidigare.** Hade vi hittat live-samarbetet i Postman första veckan hade jag kunnat skriva tester själv från början.
- **Kolla `main` innan jag skriver analysen**, så att det jag beskriver stämmer med koden just då.
