# Unit testovi i pokrivenost koda

Testovi koriste MSTest, EF Core InMemory i Moq. Testovi kontrolera i servisa
izolovani su od stvarne baze i vanjskih servisa. Testne klase su grupisane po
oblasti/funkcionalnosti; HTML izvještaj dodatno prikazuje pokrivenost po
produkcijskim klasama i metodama.

## Pokretanje testova

Iz ovog foldera pokrenuti:

```bash
dotnet test
```

## Izvještaj pokrivenosti

Potrebni su .NET 8 SDK, Coverlet paket (već je naveden u projektu) i alat
ReportGenerator. Ako alat nije instaliran:

```bash
dotnet tool install --global dotnet-reportgenerator-globaltool
```

Pokretanje cijelog skupa testova i generisanje HTML izvještaja:

```bash
./coverage.sh
```

Skripta prvo pokreće sve unit testove. Ako oni prođu, generiše:

- `coverage-report/index.html` — ukupnu pokrivenost te detalje za svaku klasu,
  metodu i liniju;
- `coverage-report/Summary.txt` — tekstualni sažetak za brzo čitanje.

U izvještaj ulazi sav produkcijski C# kod; Razor `.cshtml` prikazi su isključeni
jer se ne izvršavaju kroz ove unit testove. Procjena pokrivenosti odnosi se na
linije koda, a ne na broj klasa.

## TDD testovi

`PacijentControllerTddTests.cs` sadrži testove označene kategorijama `TDD-F1` i
`TDD-F2`. Oni pokrivaju sprečavanje duplog zahtjeva za obnovu terapije i
odgađanje večernje doze do dozvoljenog jutarnjeg termina. U opisu klase je
zabilježeno da se RED-GREEN-REFACTOR historija nalazi u Git historiji.

Pojedinačna TDD kategorija može se pokrenuti ovako:

```bash
dotnet test --filter "TestCategory=TDD-F1"
dotnet test --filter "TestCategory=TDD-F2"
```
