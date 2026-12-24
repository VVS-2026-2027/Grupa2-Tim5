# VVS projekat — drugi dio

**Student:** Faris Halilčević  
**Projekat:** TimeForPill, Grupa 2 — Tim 5  
**Odabrana metoda:** `LjekarController.ExtendTherapyAtEndAsync(Zahtjev zahtjev)`

## 1. Izbor metode i početna analiza

Metoda obnavlja terapiju: određuje broj doza obnove, nastavlja numeraciju i
raspored doza, izbjegava već zauzete termine i ažurira terapiju. Ima grananja,
petlju i izračunavanja, a nije među metodama koje su ranije dodijeljene drugim
članovima tima.

Početna McCabeova ciklomatska složenost je **7**. Ručni obračun je
`V(G) = 1 + 6`, gdje su predikati:

1. terapija ne postoji;
2. interval je neispravan;
3. historija doza je prazna pri izboru posljednjeg termina;
4. historija doza je prazna pri izboru sljedećeg rednog broja;
5. petlja prolazi kroz raspored;
6. broj doza po obnovi nije postavljen.

CFG početne metode:

```mermaid
flowchart TD
    A([Početak]) --> B{Terapija postoji?}
    B -- Ne --> Z([Kraj])
    B -- Da --> C{Interval <= 0?}
    C -- Da --> C1[Koristi 24 sata]
    C -- Ne --> C2[Koristi postavljeni interval]
    C1 --> D[Učitaj doze i izračunaj broj obnove]
    C2 --> D
    D --> E{Historija prazna?}
    E -- Da --> E1[Posljednji termin = kraj terapije]
    E -- Ne --> E2[Posljednji termin = maksimum termina]
    E1 --> F{Historija prazna?}
    E2 --> F
    F -- Da --> F1[Sljedeći redni broj = 1]
    F -- Ne --> F2[Sljedeći redni broj = maksimum + 1]
    F1 --> G[Izračunaj raspored]
    F2 --> G
    G --> H{Ima još doza u rasporedu?}
    H -- Da --> I[Dodaj dozu i ažuriraj kraj terapije]
    I --> H
    H -- Ne --> J{Broj doza po obnovi <= 0?}
    J -- Da --> K[Postavi podrazumijevani broj]
    J -- Ne --> L[Ažuriraj broj i status terapije]
    K --> L
    L --> Z
```

## 2. Bijelo-kutijsko testiranje

Dodani testovi u
[LjekarControllerWorkflowTests.cs](../../Projekat/TimeForPill.Tests/LjekarControllerWorkflowTests.cs)
pozivaju privatnu metodu refleksijom:

- **Gransko testiranje:** zahtjev bez terapije mora završiti bez dodavanja doza.
- **Granični slučaj i pokrivanje grana/petlje:** prazna historija, interval 0 i
  broj obnove 0 provjeravaju podrazumijevano ponašanje i jednu kreiranu dozu.
- **Testiranje toka podataka i petlje:** više postojećih doza provjerava
  nezavisno izračunavanje posljednjeg termina, rednog broja, broja čekajućih
  doza i rasporeda koji se pomjera zbog zauzetog termina.

Postojeći integracijski test `DoctorDecision_ExtendsTherapyUpdatesRequestAndNotifiesPatient`
provjerava i poziv metode kroz tok potvrđivanja zahtjeva.

## 3. Tuning i mjerenje

U [LjekarController.cs](../../Projekat/TimeForPill/Controllers/LjekarController.cs)
sačuvane su četiri uzastopne varijante koje koriste isti tok obrade:

| Verzija | Promjena |
|---|---|
| V0 | Polazni pristup: učitavanje i praćenje svih doza, uključujući sortiranje. |
| V1 | `AsNoTracking()` za historiju koja se samo čita. |
| V2 | Projekcija samo potrebnih kolona i uklanjanje nepotrebnog sortiranja. |
| V3 | Grupisani upit koji u bazi računa broj čekajućih doza, posljednji termin i najveći redni broj. |

Fiksirana su očekivanja za praznu historiju, podrazumijevani broj doza, broj
čekajućih doza i nastavak numeracije. Test mjerenja u
[ExtendTherapyAtEndPerformanceTests.cs](../../Projekat/TimeForPill.Tests/ExtendTherapyAtEndPerformanceTests.cs)
koristi historije od 3 i 300 doza, 1.000 zagrijavajućih poziva i pet mjerenja po
10.000 poziva. Ispisuje vrijeme i ukupnu alokaciju memorije, uključujući medijanu
i vrijednost po pozivu. Testovi su pokrenuti u Release konfiguraciji na .NET
SDK-u 8.0.428 i .NET runtimeu 8.0.34.

Rezultati medijane po 10.000 poziva:

| Verzija | Historija | Vrijeme | Vrijeme/poziv | Alokacija | Alokacija/poziv |
|---|---:|---:|---:|---:|---:|
| V0 | 3 | 3.412 s | 341.172 µs | 354,963,200 B | 35,496 B |
| V1 | 3 | 1.994 s | 199.409 µs | 338,715,256 B | 33,872 B |
| V2 | 3 | 2.395 s | 239.522 µs | 345,436,376 B | 34,544 B |
| V3 | 3 | 2.892 s | 289.224 µs | 410,359,368 B | 41,036 B |
| V0 | 300 | 23.144 s | 2,314.365 µs | 11,239,045,360 B | 1,123,905 B |
| V1 | 300 | 17.251 s | 1,725.055 µs | 9,073,646,456 B | 907,365 B |
| V2 | 300 | 15.617 s | 1,561.738 µs | 8,471,321,832 B | 847,132 B |
| V3 | 300 | 16.695 s | 1,669.457 µs | 8,273,982,352 B | 827,398 B |

Sa EF InMemory providerom V1 je najbrža za malu historiju, a V2 za historiju od
300 doza. V3 ima najmanje alokacija za 300 doza, ali je u ovom mjerenju sporija
od V2 i alocira više za malu historiju. Testovi potvrđuju ponašanje svih
varijanti, ne i da je V3 najbrža na produkcijskom SQL Serveru: InMemory provider
ne izvršava agregaciju u stvarnoj bazi niti uključuje mrežno/SQL izvršavanje.
Zato su ovi brojevi usporedni samo za navedeni testni provider; V3 agregacija
ostaje izbor radi smanjenja vraćenih redova u produkciji, što treba dodatno
izmjeriti na SQL Serveru.

Ponoviti svaku varijantu iz korijena repozitorija u PowerShellu:

```powershell
$env:EXTEND_THERAPY_VARIANT = "ExtendTherapyAtEndAsync0"
dotnet test .\Projekat\TimeForPill.Tests\TimeForPill.Tests.csproj -c Release --filter "FullyQualifiedName~MeasureExtendTherapyAtEnd"
```

Ponoviti komandu s vrijednostima `ExtendTherapyAtEndAsync1`,
`ExtendTherapyAtEndAsync2` i `ExtendTherapyAtEndAsync3`. Izlaz testa sadrži
vrijeme i alokacije za obje veličine historije.

## 4. Refaktorisanje i metrike

Primijenjen je **Extract Method**: zajednički tok je izdvojen u
`ExtendTherapyAtEndAsyncCore`, a učitavanje historije u odvojene funkcije.
Aktivni produkcijski poziv koristi V3. Razdvajanje omogućava poređenje strategija
učitavanja bez kopiranja logike za formiranje rasporeda i ažuriranje terapije.

Metrike su izračunate u Visual Studio Code Metrics. Početna metoda je mjerena na
`projekat-2`; nakon refaktorisanja su posebno zabilježeni wrapper i
`ExtendTherapyAtEndAsyncCore`, koji sadrži glavni tok obrade. Wrapper nije
upoređivan s početnom metodom kao da sadrži isti obim koda.

| Mjerena stavka | Grana | Cyclomatic Complexity | Maintainability Index | Depth of Inheritance | Class Coupling | Lines of Source Code | Lines of Executable Code |
|---|---|---:|---:|---:|---:|---:|---:|
| `ExtendTherapyAtEndAsync(Zahtjev)` | `projekat-2` | 7 | 48 | — | 23 | 61 | 23 |
| `ExtendTherapyAtEndAsync(Zahtjev)` (wrapper) | `Projekat2Faris` | 1 | 96 | — | 2 | 4 | 1 |
| `ExtendTherapyAtEndAsyncCore(...)` | `Projekat2Faris` | 6 | 52 | — | 17 | 54 | 17 |
| `LjekarController` | `projekat-2` | 102 | 62 | 3 | 68 | 691 | 232 |
| `LjekarController` | `Projekat2Faris` | 117 | 64 | 3 | 69 | 807 | 260 |

### 4.1. Code tuning po verzijama

Code tuning se primjenjuje na učitavanje historije doza, dok glavni tok obrade ostaje
u `ExtendTherapyAtEndAsyncCore`. Svaka sljedeća verzija čuva isto ponašanje i
introdukuje drugu optimizaciju.

| Verzija / tehnika tuninga | Promjena | 3 doze: vrijeme / poziv | 300 doza: vrijeme / poziv | 3 doze: alokacija / poziv | 300 doza: alokacija / poziv | McCabe metode učitavanja historije | IDE MI |
|---|---|---:|---:|---:|---:|---:|---:|
| V0 — polazna implementacija | Sortira sve doze i izračunava sve statistike u memoriji | 341.172 µs | 2,314.365 µs | 35,496 B | 1,123,905 B | 3 u `LoadDoseHistory0Async` | 48 prije refaktoringa |
| V1 — `AsNoTracking()` | Uklanja praćenje entiteta za istoriju koju ne treba mijenjati | 199.409 µs | 1,725.055 µs | 33,872 B | 907,365 B | 3 u `LoadDoseHistory1Async` | Nije posebno izmjereno za V1 |
| V2 — projekcija | Učitava samo Status, VrijemeUzimanja i RedniBroj; uklanja sortiranje | 239.522 µs | 1,561.738 µs | 34,544 B | 847,132 B | 3 u `LoadDoseHistory2Async` | Nije posebno izmjereno za V2 |
| V3 — SQL agregacija | SQL računa pending count, posljednji termin i najveći redni broj | 289.224 µs | 1,669.457 µs | 41,036 B | 827,398 B | 2 u `LoadDoseHistory3Async` | Nije posebno izmjereno za V3 |

McCabe vrijednosti učitavanja historije su obračunate iz izvornog koda; početna
cjelina `projekat-2` ima McCabe 7, a završni `Core` McCabe 6 i MI 52. MI pojedinačnih
V1–V3 metoda nije imao zaseban stabilni screenshot u dostavljenoj evidenciji, pa
nije nagađan. V0 se povezuje sa početnim mjerenjem MI 48 prije refaktoringa.

Najbrži InMemory tuning za malu historiju je V1, dok je za 300 doza najbrži V2;
V3 ima najmanju alokaciju za 300 doza. Proizvodna SQL vrijednost može se razlikovati
jer InMemory EF provider ne prenosi agregirani upit u bazu.

### 4.2. Poređenje prije i poslije refaktoringa

| Stavka | Prije | Poslije |
|---|---:|---:|
| McCabe | 7 | 6 |
| Maintainability Index | 48 | 52 |
| Lines of Source Code | 61 | 54 |
| Lines of Executable Code | 23 | 17 |
| Class Coupling | 23 | 17 |

### 4.3. Refaktoring po checklisti

| # | Stavka iz checklist-e | Izvedena promjena | Uticaj na metrike |
|---|---|---|---|
| 1 | Routine Level Refactorings — `Extract a routine` | Tok obrade izdvojen je iz početne metode u `ExtendTherapyAtEndAsyncCore`; glavni raspored i ažuriranje ostali su u jednom jasnom toku | McCabe se smanjuje sa 7 na 6, MI raste sa 48 na 52, LOC sa 61 na 54, executable LOC sa 23 na 17 i coupling sa 23 na 17 |
| 2 | Routine Level Refactorings — `Extract a routine` | Učitavanje historije izdvojeno je u `LoadDoseHistory0Async`–`LoadDoseHistory3Async`, uz zajednički `DoseHistorySummary` i delegat učitavanja | Uklanja duplicirani kod i omogućava zamjenu tunerske strategije bez promjene glavnog toka rasporeda |

Wrapper `ExtendTherapyAtEndAsync` samo prosleđuje poziv aktivnoj V3 verziji i ima
McCabe 1. Zbog toga se ne poredi kao ekvivalent početnoj implementaciji, nego se
mjeri `ExtendTherapyAtEndAsyncCore` kao cijeli refaktorisani tok.

Klasa `LjekarController` ima više koda nakon refaktorisanja, stoga se njene
ukupne metrike ne tumače kao metrike samo izdvojene metode. Poređenje metode je
`ExtendTherapyAtEndAsync` početne verzije prema `ExtendTherapyAtEndAsyncCore`
refaktorisane verzije. Screenshotovi Code Metrics rezultata:

- Početna metoda na `projekat-2` — ![Code Metrics početne metode](../../dodatak_izvjestaju/FarisHalilcevic/projekat-2_ExtendTherapyAtEndAsync_CodeMetrics.PNG)
- `LjekarController` na `projekat-2` — ![Code Metrics LjekarController, početna grana](../../dodatak_izvjestaju/FarisHalilcevic/projekat-2_LjekarController_CodeMetrics.PNG)
- `LjekarController` na `Projekat2Faris` — ![Code Metrics LjekarController, refaktorisana grana](../../dodatak_izvjestaju/FarisHalilcevic/Projekat2Faris_LjekarController_CodeMetrics.PNG)
- Wrapper i `ExtendTherapyAtEndAsyncCore` na `Projekat2Faris` — ![Code Metrics Core i wrapper](../../dodatak_izvjestaju/FarisHalilcevic/Projekat2Faris_ExtendTherapyAtEndAsyncCore_CodeMetrics.PNG)

Mjerenje na stvarnom SQL Serveru nije izvršeno.

Svih 167 funkcionalnih testova, svih osam benchmark slučajeva i 11 fokusiranih
workflow testova su prošli. `git diff --check` i VS Code dijagnostika također su
čisti.
