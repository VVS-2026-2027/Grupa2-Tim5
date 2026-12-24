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

Direktni bijelo-kutijski testovi u
[LjekarControllerWorkflowTests.cs](../../Projekat/TimeForPill.Tests/LjekarControllerWorkflowTests.cs)
pozivaju odabranu privatnu metodu ili pomoćne metode refleksijom:

| Test | Bijelo-kutijska tehnika | Konkretan slučaj i provjerena putanja |
|---|---|---|
| `ExtendTherapyAtEndAsync_MissingTherapy_DoesNotCreateDoses` | Gransko testiranje / testiranje putanje | `Terapija == null`: metoda izlazi bez učitavanja doza i bez promjene baze. |
| `ExtendTherapyAtEndAsync_NoExistingDoses_UsesDefaultsAndSchedulesRenewal` | Gransko, granično i pokrivanje petlje | Prazna historija, `IntervalSati == 0` i nula konfigurisanih doza. Provjerava fallback interval pri računanju, prazan agregat, prvu sekvencu i jednu iteraciju dodavanja doze. |
| `ExtendTherapyAtEndAsync_ExistingDoseHistory_PreservesPendingCountAndSequence` | Gransko, testiranje toka podataka i pokrivanje petlje | Neprazna historija i pozitivan interval. Provjerava posljednji termin, najveći redni broj, broj čekajućih doza i dvije iteracije uz zauzet termin. |
| `GetRenewalDoseCount_ZeroConfiguredDoses_ReturnsOneDose` | Granično testiranje pomoćnog proračuna | Nula konfigurisanih i nula ukupnih doza aktiviraju minimalni fallback od jedne doze. |
| `DoctorDecision_ExtendsTherapyUpdatesRequestAndNotifiesPatient` | Integracijski test toka odluke | Potvrda zahtjeva poziva obnovu i provjerava kreirane doze, status zahtjeva i terapije. Nije direktni unit test odabrane metode. |

Testovi zajedno pokrivaju obje strane uslova za postojanje terapije, interval,
praznu/nepraznu historiju i podrazumijevani/postavljeni broj obnove. Petlja za
kreiranje doza izvršava se jednom i više puta. Nulti broj iteracija te petlje
nije dostižan kroz validan tok jer `GetRenewalDoseCount` vraća najmanje jednu
dozu, a raspored kreira traženi broj doza. Ne tvrdimo potpunu enumeraciju svih
putanja niti 100% path coverage; prikazujemo primjenjive granske, granične,
tok-podataka i loop slučajeve.

Pomoćni testovi rasporeda dodatno provjeravaju normalizaciju večernjeg termina,
očuvanje intervala i pomjeranje jutarnjeg termina na 06:00.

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

Za ostale verzije ponoviti svaku varijantu iz korijena repozitorija u PowerShellu:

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
| `ExtendTherapyAtEndAsync(Zahtjev)` (aktivni wrapper) | `Projekat2Faris` | 1 | 96 | — | 2 | 4 | 1 |
| `ExtendTherapyAtEndAsyncCore(...)` (zajednički tok, V3) | `Projekat2Faris` | 6 | 52 | — | 17 | 54 | 17 |
| `LjekarController` | `projekat-2` | 102 | 62 | 3 | 68 | 691 | 232 |
| `LjekarController` | `Projekat2Faris` | 117 | 64 | 3 | 69 | 807 | 260 |

### 4.1. Code tuning po verzijama

Tuning strategije su implementirane kao četiri loader metode koje zajednički
poziva `ExtendTherapyAtEndAsyncCore`. Zato Code Metrics za `LoadDoseHistoryNAsync`
mjeri samo odgovarajući loader, a ne cijelu putanju poziva. Brojevi ispod su
prepisani iz Code Metrics prikaza završne grane; vrijeme i alokacije su zasebna
medijana iz benchmarka.

| Verzija / tehnika tuninga | Loader metoda | Promjena | McCabe | MI | Coupling | Source LOC | Executable LOC | 3 doze: vrijeme / poziv | 300 doza: vrijeme / poziv | 3 doze: alokacija / poziv | 300 doza: alokacija / poziv |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| V0 — baseline strategije učitavanja | `LoadDoseHistory0Async` | Učitava i prati sve doze te ih sortira. | 3 | 64 | 18 | 17 | 7 | 341.172 µs | 2,314.365 µs | 35,496 B | 1,123,905 B |
| V1 — `AsNoTracking()` | `LoadDoseHistory1Async` | Isključuje praćenje za pročitane, neizmijenjene entitete. | 3 | 64 | 18 | 18 | 7 | 199.409 µs | 1,725.055 µs | 33,872 B | 907,365 B |
| V2 — projekcija | `LoadDoseHistory2Async` | Učitava samo potrebne kolone i uklanja sortiranje. | 3 | 64 | 17 | 23 | 7 | 239.522 µs | 1,561.738 µs | 34,544 B | 847,132 B |
| V3 — agregacija | `LoadDoseHistory3Async` | Izračunava broj čekajućih doza, zadnji termin i maksimum rednog broja agregacijom. | 2 | 62 | 17 | 23 | 8 | 289.224 µs | 1,669.457 µs | 41,036 B | 827,398 B |

U završnom Code Metrics prikazu svaki numerisani `ExtendTherapyAtEndAsyncN`
wrapper ima CC 1 i MI 93 jer samo predaje loader zajedničkom `Core` toku.
Relevantni metrički rezultat aktivne pune obrade je zato `Core` (CC 6, MI 52),
a ne wrapper samostalno. U odnosu na početnu metodu (CC 7, MI 48), završno
stanje smanjuje ciklomatsku složenost za 1 i povećava MI za 4. To je poređenje
početnog i završnog stanja nakon tuninga i ekstrakcije; ne pripisuje cijelu
promjenu samo tuningu.

Na nivou loadera, V1 zadržava CC/MI V0 uz manje alokacija; V2 zadržava CC/MI,
smanjuje coupling za 1 i najbrži je za 300 doza; V3 smanjuje CC za 1 u odnosu
na V2 i ima najmanje alokacija za 300 doza, ali MI mu je za 2 boda niži, a
vrijeme sporije od V2 u tom scenariju.

Najbrži InMemory tuning za malu historiju je V1, dok je za 300 doza najbrži V2;
V3 ima najmanju alokaciju za 300 doza. Proizvodna SQL vrijednost može se razlikovati
jer InMemory EF provider ne prenosi agregirani upit u bazu.

### 4.2. Poređenje početne i završne verzije

Ovo poređenje obuhvata završnu kombinaciju V3 tuninga i ekstrakcije u `Core`;
ne predstavlja izolovano mjerenje refaktorisanja.

| Stavka | Prije | Poslije |
|---|---:|---:|
| McCabe | 7 | 6 |
| Maintainability Index | 48 | 52 |
| Lines of Source Code | 61 | 54 |
| Lines of Executable Code | 23 | 17 |
| Class Coupling | 23 | 17 |

### 4.3. Refaktoring po checklisti

Checklist referenca: **Predavanje 8-1, Routine Level Refactorings,
`Extract a routine` (slajdovi 24–25)**. Izdvajanje zajedničkog toka i loadera
predstavlja jednu primjenu ove stavke, ne dvije nezavisno izmjerene refaktorske
iteracije.

| Checklist stavka | Provjera | Promjena | Izmjereni uticaj |
|---|---|---|---|
| Routine Level Refactorings — `Extract a routine` | Izdvojeni blok ima jasno ime i odgovornost; pozivni wrapper delegira, a postojeća poslovna pravila i raspored ostaju u zajedničkom toku. | Izvučen je `ExtendTherapyAtEndAsyncCore`; učitavanje historije izolovano je u loader metode, a rezultat je grupisan u `DoseHistorySummary`. | Početna metoda → završni `Core`: CC 7→6, MI 48→52, coupling 23→17, source LOC 61→54 i executable LOC 23→17. Metrike predstavljaju ukupno završno stanje tuninga i ekstrakcije, ne izolovan doprinos svake linije refaktorisanja. |
| Provjera očuvanja ponašanja | Fokusirani i kompletni funkcionalni testovi prolaze nakon izdvajanja. | Testovi za praznu/nepraznu historiju, fallback, redni broj i zauzete termine ostaju prolazni. | 167 funkcionalnih testova prolazi; metrike se mjere statički i same ne dokazuju očuvanje ponašanja. |

Tuning i refaktorisanje su implementirani u istoj završnoj grani, a nije sačuvan
zaseban Code Metrics izvještaj za stanje „poslije tuninga, prije Extract a
routine“. Zbog toga se navedene vrijednosti ne predstavljaju kao izolovani
učinak same checklist stavke. Loader metrike po verziji iz prethodne tabele
omogućavaju zasebnu usporedbu V0–V3 na nivou strategije učitavanja.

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
