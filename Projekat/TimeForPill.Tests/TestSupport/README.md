# TestSupport

Ovaj folder sadrži pomoćne klase koje koriste MSTest testovi. Ovdje nije
produkcijski kod aplikacije i klase iz ovog foldera se ne testiraju kao poslovna
funkcionalnost. Njihova svrha je da testne klase ostanu kratke, čitljive i
fokusirane na jednu provjeru.

## Sadržaj

- `TestInfrastructure.cs` — kreira izolovanu EF Core InMemory bazu, testne
  modele (`Pacijent`, `Terapija`, `TerapijskaDoza`), mock zavisnosti i
  pripremljene scenarije za kontrolere.
- `TestDataLoader.cs` — učitava testne slučajeve iz CSV i XML datoteka za
  MSTest atribut `[DynamicData]`.
- `ValidationTestHelper.cs` — pokreće Data Annotation validaciju modela i
  vraća pronađene greške, kako se isti pomoćni kod ne bi ponavljao u svakom
  testu.

## Pravilo korištenja

Test treba koristiti pomoćnu klasu samo za **Arrange** dio. U samom testu treba
pozvati jednu produkcijsku metodu i provjeriti jednu jasnu poslovnu posljedicu.
