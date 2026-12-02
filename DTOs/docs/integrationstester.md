# Arbetsflöde: integrationstest mot databas (xUnit, C#)

Exempel: testa att `AuctionRepository.Create` sparar en auktion.

## 1. Förberedelser
- Använd en **testdatabas**.
- Anslutningen läses från miljövariabeln `TEST_AUCTION_DB`. Checka aldrig in lösenord.
- Läs metoden som ska testas: vilka värden tar den emot och vad returnerar den?
- Titta på tabellerna. En `FOREIGN KEY` visar vilken data som måste finnas först
  (en auktion kräver en användare).
- Kör ett befintligt test för att se att miljön fungerar.

## 2. Skriv testet
- Namnmönster: `Metod_Situation_FörväntatResultat`
- Ett test med `[Fact]` är `async Task` (när det använder `await`) och har inga parametrar.
- Lägg gemensam kod i hjälpmetoder, till exempel `CreateConfiguration()`.

**Arrange (förbered)**
- Skapa repositoryn.
- Skapa den data som krävs (en användare).
- Gör unika värden unika: `$"{Guid.NewGuid()}@testmail.se"`
- Välj en sluttid i framtiden: `DateTimeOffset.UtcNow.AddDays(3)`

**Act (utför)**
- Anropa metoden: `var auction = await repository.Create(name, endTime, user.Id);`
- Läs tillbaka från databasen: `await repository.GetById(auction.Id)`

**Assert (kontrollera)**
- `Assert.NotNull(savedAuction);`
- `Assert.Equal(förväntat, faktiskt);`
- Kontrollera det **sparade** objektet. `Create` bygger sitt svar av indata
  (bara `Id` kommer från databasen).

## 3. Städa testdatan
- Samla raderingen i en hjälpmetod (`DeleteTestData`).
- Ta bort i rätt ordning: det som **pekar på** något tas bort först
  (auktionen före användaren).
- Använd alltid `WHERE` i `DELETE`, och parametrar som `@id`.
- Förbered kommandot **och** kör det: `await command.ExecuteNonQueryAsync();`
- Anropa städningen i `finally`, så att den körs även om en `Assert` misslyckas:

```csharp
// skapa testdata här
try
{
    // läs tillbaka och kontrollera
}
finally
{
    // städa
}
```

Obs: kod före `try` täcks inte. Om något misslyckas där kan testdata bli kvar.

## 4. Kör testerna
- Testpanelen i VS Code (provröret), eller:

```bash
dotnet test
dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~AuctionRepositoryTest"
```

- Grönt betyder bara att **de kontroller jag skrivit** gick igenom.
  Fundera på om jag kontrollerar rätt saker.

## 5. Commit

```bash
git status
git add <fil>
git status                      # filen under "Changes to be committed"
git commit -m "Kort rubrik" -m "Detaljer om ändringen"
git push                        # laddar upp till GitHub
```

## Felsökning
| Problem | Att prova |
|---|---|
| `Missing TEST_AUCTION_DB.` | Variabeln saknas i miljön där testet körs |
| Testpanelen är tom | Ctrl+Shift+P, välj **Developer: Reload Window** |
| Ändringen verkar inte läsas in | Spara med Ctrl+S |
| Rörigt indrag | Shift+Alt+F |