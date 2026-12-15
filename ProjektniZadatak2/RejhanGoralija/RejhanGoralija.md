# Verifikacija i validacija softvera
## Projektni zadatak – II dio

**Student:** Rejhan Goralija  
**Broj indeksa:** 19739  
**Tim:** Grupa 2 – Tim 5  
**Aplikacija:** TimeForPill  
**Programski jezik:** C#  
**Klasa:** `DoseWorkflowService`  
**Metoda:** `QueueContactNotificationIfNeeded()`

---

## 1. McCabe metrika i kontrolni graf

### 1.1. Opis odabrane metode

Metoda `QueueContactNotificationIfNeeded()` služi za
pripremu obavijesti kontakt osobi pacijenta nakon svake
tri uzastopno propuštene doze terapije.

Metoda prima dva parametra:

- `missedStreak` – kolekcija uzastopno propuštenih doza;
- `emailJobs` – kolekcija obavijesti za naknadno slanje.

Metoda provjerava broj propuštenih doza, status prethodne
obavijesti i dostupnost email adrese kontakt osobe.

Ukoliko su ispunjeni potrebni uslovi, formira se obavijest
i dodaje u kolekciju za naknadno slanje. Ukoliko email
adresa nije dostupna, propuštene doze označavaju se kao
obrađene za potrebe obavještavanja.

Metoda je odabrana jer sadrži uslovne iskaze, logičke
operatore, petlju, operatore uslovnog pristupa i računsku
operaciju modulo, što je čini pogodnom za analizu,
white box testiranje, code tuning i refaktoring.

### 1.2. Početno stanje projekta

Prije izmjena izvršeno je kompajliranje aplikacije
i pokretanje postojećih unit testova.

Korišten je .NET SDK verzije 8.0.421.

| Parametar | Rezultat |
|---|---:|
| Broj grešaka pri kompajliranju | 0 |
| Broj upozorenja | 0 |
| Ukupan broj testova | 136 |
| Uspješni testovi | 135 |
| Neuspješni testovi | 1 |
| Preskočeni testovi | 0 |

Neuspješni test:

`ModelCandidateAndFormattingHelpers_ProduceDeterministicValues`

Test se nalazi u fajlu `PacijentSchedulingTests.cs`,
na liniji 48. Očekivana vrijednost je 1, dok je
dobijena vrijednost 20.

Neuspješan test evidentiran je prije početka izmjena
u okviru drugog projektnog zadatka. Postojeći test
i pripadajući programski kod nisu mijenjani.

### 1.3. Ručni izračun McCabe metrike

Ciklomatska kompleksnost predstavlja broj linearno
nezavisnih puteva kroz programski kod.

Analizom osnovnih kontrolnih struktura odabrane
metode identificirana su sljedeća grananja:

| Kontrolna struktura | Linija | Doprinos |
|---|---:|---:|
| Početna kompleksnost | - | 1 |
| Prvi `if` iskaz | 177 | 1 |
| Logički operator OR | 177 | 1 |
| Drugi `if` iskaz | 184 | 1 |
| Treći `if` iskaz | 192 | 1 |
| `foreach` petlja | 194 | 1 |
| Četvrti `if` iskaz | 203 | 1 |
| **Ukupno** | | **7** |

Osnovna ciklomatska kompleksnost iznosi:

$$
M = 1 + 4 + 1 + 1 = 7
$$

Logički operator OR predstavlja dodatno grananje
zbog kratkospojnog izvršavanja uslova.

Pored eksplicitnih kontrolnih struktura, metoda
sadrži i šest operatora uslovnog pristupa (`?.`).

Ovi operatori omogućavaju siguran pristup članovima
objekta kada postoji mogućnost da objekat ima
vrijednost `null`.

Njihov utjecaj na ciklomatsku kompleksnost detaljno
je analiziran u sekciji 1.6.

### 1.4. Kontrolni graf metode

Kontrolni graf prikazuje tok izvršavanja metode,
uključujući uslovne iskaze, grananja, petlju i
izlaze iz metode.

Graf je izrađen pomoću alata draw.io.

![Kontrolni graf metode](Slike/KontrolniGraf_RejhanGoralija.png)

*Slika 1. Pojednostavljeni kontrolni graf odabrane metode.*

Na osnovu prikazanog kontrolnog grafa:

- Broj čvorova (N): 14
- Broj grana (E): 19
- Broj povezanih komponenti (P): 1

McCabe metrika računa se prema formuli:

$$
M = E - N + 2P
$$

Gdje je:

- M – ciklomatska kompleksnost;
- E – broj grana kontrolnog grafa;
- N – broj čvorova kontrolnog grafa;
- P – broj povezanih komponenti.

Uvrštavanjem vrijednosti dobijamo:

$$
M = 19 - 14 + 2 \cdot 1 = 7
$$

Dobijena vrijednost odgovara prethodnom ručnom
izračunu ciklomatske kompleksnosti za pojednostavljeni
model kontrolnog toka.

U ovom grafu operatori uslovnog pristupa (`?.`)
nisu predstavljeni zasebnim grananjima.

### 1.5. Analiza pomoću Code Metrics alata

Automatska analiza metrika izvornog koda izvršena je
pomoću Code Metrics alata u razvojnom okruženju
Visual Studio 2026 na operativnom sistemu Windows 11.

Analiza je izvršena nad originalnom metodom
`QueueContactNotificationIfNeeded()` prije primjene
optimizacijskih tehnika i refaktoringa.

Dobijeni rezultati:

| Metrika | Vrijednost |
|---|---:|
| Maintainability Index | 55 |
| Cyclomatic Complexity | 13 |
| Depth of Inheritance | Nije primjenjivo |
| Class Coupling | 11 |
| Lines of Source Code | 43 |
| Lines of Executable Code | 14 |

![Rezultati Code Metrics analize](Slike/CodeMetrics_Prije_RejhanGoralija.png)

*Slika 2. Rezultati automatske analize originalne metode.*

### 1.6. Poređenje ručnog i automatskog izračuna

Ručnim izračunom pojednostavljenog kontrolnog grafa
dobijena je ciklomatska kompleksnost 7, dok je
Code Metrics alat izračunao vrijednost 13.

Razlika se može objasniti operatorima uslovnog
pristupa (`?.`), koji predstavljaju dodatna grananja
u toku izvršavanja metode.

Analizom izvornog koda identificirani su sljedeći
operatori uslovnog pristupa:

| Izraz | Linija | Dodatna grananja |
|---|---:|---:|
| `sample.Terapija?.Pacijent` | 190 | 1 |
| `pacijent?.KontaktOsoba?.Email` | 191 | 2 |
| `pacijent?.Ime` | 202 | 1 |
| `pacijent?.Prezime` | 202 | 1 |
| `sample.Terapija?.PacijentId` | 213 | 1 |
| **Ukupno** | | **6** |

Prošireni ručni izračun uključuje:

- Početnu kompleksnost: 1
- Četiri `if` iskaza: 4
- Jedan logički operator OR: 1
- Jednu `foreach` petlju: 1
- Šest operatora uslovnog pristupa: 6

$$
M = 1 + 4 + 1 + 1 + 6 = 13
$$

Poređenje rezultata:

| Način računanja | Ciklomatska kompleksnost |
|---|---:|
| Pojednostavljeni kontrolni graf | 7 |
| Osnovni ručni izračun | 7 |
| Prošireni ručni izračun | 13 |
| Code Metrics alat | 13 |

Prošireni ručni izračun odgovara rezultatu dobijenom
pomoću Code Metrics alata.

Odabrana metoda zadovoljava minimalni zahtjev
ciklomatske kompleksnosti definiran projektnim zadatkom.

#### Prošireni kontrolni graf

Radi potpunijeg prikaza toka izvršavanja metode izrađen
je prošireni kontrolni graf koji uključuje svih šest
dodatnih grananja operatora uslovnog pristupa (`?.`).

![Prošireni kontrolni graf](Slike/KontrolniGraf_Prosireni_RejhanGoralija.png)

*Slika 3. Prošireni kontrolni graf odabrane metode.*

Prošireni kontrolni graf sadrži:

- Broj čvorova (N): 29
- Broj grana (E): 40
- Broj povezanih komponenti (P): 1

Primjenom McCabe formule dobijamo:

$$
M = E - N + 2P
$$

$$
M = 40 - 29 + 2 = 13
$$

Ciklomatska kompleksnost proširenog kontrolnog grafa
odgovara vrijednosti dobijenoj pomoću Code Metrics alata.

Time je potvrđena usklađenost proširenog ručnog izračuna,
kontrolnog grafa i automatski izračunate kompleksnosti.

### 1.7. Diskusija o kvalitetu koda

**Cyclomatic Complexity**

Ciklomatska kompleksnost od 13 ukazuje na prisustvo
većeg broja grananja i potrebu za pažljivim testiranjem
različitih puteva izvršavanja metode.

Veća ciklomatska kompleksnost može otežati razumijevanje,
testiranje i održavanje programskog koda.

**Maintainability Index**

Indeks održavanja iznosi 55 na skali od 0 do 100.
Veće vrijednosti predstavljaju bolju održivost koda.

Iako metoda ima prihvatljiv indeks održavanja,
postoji prostor za unapređenje njene strukture,
čitljivosti i organizacije.

**Class Coupling**

Vrijednost metrike Class Coupling iznosi 11.
Ova metrika prikazuje povezanost metode s drugim
tipovima koji se koriste unutar njenog koda.

Smanjenje nepotrebnih zavisnosti može olakšati
testiranje i održavanje metode.

**Lines of Source Code**

Metoda sadrži 43 linije izvornog koda.

**Lines of Executable Code**

Code Metrics alat evidentirao je 14 linija
izvršnog koda.

**Zaključak analize**

Odabrana metoda zadovoljava zahtjev minimalne
ciklomatske kompleksnosti i predstavlja odgovarajućeg
kandidata za white box testiranje, code tuning
i refaktoring.

Dobijene početne metrike koristit će se kao osnova
za poređenje s rezultatima nakon primjene
optimizacijskih tehnika i refaktoringa.

---

## 2. White box testiranje

### 2.1. Priprema testnog okruženja

White box testiranje izvršeno je nad originalnom
metodom `QueueContactNotificationIfNeeded()`.

Testovi su implementirani u programskom jeziku C#
pomoću MSTest testnog frameworka.

Kreiran je novi fajl:

`Projekat/TimeForPill.Tests/DoseWorkflowWhiteBoxTests.cs`

Budući da je odabrana metoda privatna, za njeno
pozivanje korišten je Reflection, bez izmjene
originalnog izvornog koda.

Za izolaciju servisa za slanje emailova korišten
je Moq framework, dok je za pripremu konteksta
korištena postojeća InMemory testna infrastruktura.

### 2.2. Tehnike white box testiranja

Pri projektovanju testnih slučajeva razmatrane su
sljedeće tehnike:

| Tehnika | Primjena |
|---|---|
| Statement Coverage | Izvršavanje naredbi metode |
| Branch Coverage | Testiranje ishoda grananja |
| Condition Coverage | Testiranje pojedinačnih uslova |
| Multiple Condition Coverage | Analiza kombinacija logičkih uslova |
| Basis Path Testing | Testiranje nezavisnih puteva |
| Loop Testing | Testiranje različitog broja iteracija |
| Path Testing | Testiranje različitih izvodljivih puteva |

### 2.3. Testni slučajevi

| Testna metoda | Broj slučajeva | Namjena |
|---|---:|---|
| EmptyStreak_DoesNotQueueNotification | 1 | Prazna kolekcija |
| NonMultipleOfThree_DoesNotQueueNotification | 5 | Broj doza nije djeljiv sa tri |
| AlreadyNotified_DoesNotQueueDuplicate | 1 | Sprečavanje duplikata |
| ValidStreak_QueuesCorrectNotification | 3 | Ispravno formiranje obavijesti |
| MissingEmail_MarksAllDoses | 3 | Nedostajuća email adresa |
| MissingEmail_LoopMarksEveryDose | 4 | Testiranje petlje |
| MissingTherapy_MarksAllDoses | 1 | Nedostajuća terapija |
| MissingPatient_MarksAllDoses | 1 | Nedostajući pacijent |
| MissingContact_MarksAllDoses | 1 | Nedostajuća kontakt osoba |
| MissingPatientName_UsesFallbackName | 3 | Zamjenski naziv pacijenta |
| PartialPatientName_UsesAvailableName | 2 | Djelimično dostupno ime |
| EarlierDoseNotified_StillQueuesNotification | 1 | Prethodno označena doza |
| MissingPatientId_QueuesNotification | 1 | Nedostajući identifikator |
| QueuedNotification_PreservesDoseList | 1 | Očuvanje kopije kolekcije |
| **Ukupno** | **28** | |

Svaka testna metoda sadrži komentar koji opisuje
tehniku testiranja i odgovarajući testni slučaj.

### 2.4. Rezultati izvršavanja testova

Testiranje je izvršeno u razvojnom okruženju
Visual Studio 2026 na operativnom sistemu Windows 11.

| Parametar | Rezultat |
|---|---:|
| Ukupno novih testova | 28 |
| Uspješni testovi | 28 |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |
| Uspješnost | 100% |

![Rezultati white box testiranja](Slike/WhiteBoxTestovi_RejhanGoralija.png)

*Slika 4. Rezultati izvršavanja novih testova.*

Nakon pojedinačnog testiranja pokrenuti su svi
testovi projekta.

| Parametar | Rezultat |
|---|---:|
| Ukupno testova | 164 |
| Uspješni testovi | 164 |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |

![Rezultati svih testova](Slike/SviTestovi_RejhanGoralija.png)

*Slika 5. Rezultati izvršavanja svih testova projekta.*

Test koji nije prolazio pri početnom testiranju
na macOS operativnom sistemu uspješno je prošao
na Windows operativnom sistemu.

Tačan uzrok razlike između okruženja nije utvrđen.

### 2.5. Analiza pokrivenosti koda

Pokrivenost izvornog koda izmjerena je pomoću
XPlat Code Coverage alata.

Analiza je izvršena isključivo nad novom testnom
klasom `DoseWorkflowWhiteBoxTests`.

Rezultati za odabranu metodu:

| Metrika | Vrijednost |
|---|---:|
| Line Coverage | 100% |
| Branch Coverage | 87,5% |
| Ukupan broj grana | 24 |
| Pokrivene grane | 21 |
| Nepokrivene grane | 3 |

![Rezultati pokrivenosti koda](Slike/CodeCoverage_RejhanGoralija.png)

*Slika 6. Pokrivenost koda odabrane metode.*

Pokrivenost grana izračunava se prema formuli:

$$
BC = \frac{21}{24} \cdot 100 = 87,5\%
$$

### 2.6. Analiza nepokrivenih grana

Nepokrivene grane evidentirane su na sljedećim
linijama izvornog koda:

| Linija | Pokrivene grane | Nepokrivene grane |
|---:|---:|---:|
| 202 | 2/4 | 2 |
| 208 | 1/2 | 1 |

Na liniji 202 koriste se operatori uslovnog pristupa:

`pacijent?.Ime`

`pacijent?.Prezime`

Ukoliko pacijent ne postoji, prethodna provjera
email adrese uzrokuje raniji završetak metode.
Zbog toga grane u kojima je pacijent null nisu
izvodljive pri normalnom izvršavanju ove naredbe.

Treća nepokrivena grana pripada izrazu:

`sample.Terapija?.PacijentId`

Ovaj izraz nalazi se unutar naredbe koja počinje
na liniji 208.

Ukoliko terapija ne postoji, metoda također
ranije završava izvršavanje zbog nedostajuće
email adrese.

Prema analizi kontrolnog toka, uz pretpostavku
nepromijenjenih ulaznih objekata, sve tri
nepokrivene grane su neizvodljive.

Pokrivenost izvodljivih grana prema ovoj analizi
iznosi:

$$
BC_{izvodljive} = \frac{21}{24-3} \cdot 100 = 100\%
$$

Ova vrijednost predstavlja analitički rezultat,
dok izmjerena Branch Coverage metrika ostaje 87,5%.

### 2.7. Ograničenja testiranja

Petlja se izvršava samo kada je broj propuštenih
doza pozitivan i djeljiv sa tri.

Zbog toga jedna i dvije iteracije petlje nisu
izvodljive. Testirani su slučajevi sa 3, 6, 9
i 30 iteracija.

Kod složenog OR uslova drugi operand ne izvršava
se kada je prvi operand tačan, zbog kratkospojnog
izvršavanja.

Potpuna pokrivenost svih teoretski mogućih puteva
nije dokaziva ovim konačnim skupom testova,
posebno zbog prisustva petlje.

### 2.8. Zaključak

Implementirano je 28 testnih slučajeva koji su
uspješno izvršeni.

Ostvarena je stopostotna pokrivenost linija koda
i pokrivenost grana od 87,5%.

Analizom kontrolnog toka obrazložena je
neizvodljivost tri nepokrivene grane.

Svi postojeći i novi testovi uspješno prolaze
na Windows operativnom sistemu.

Napisani testovi koristit će se za provjeru
očuvanja funkcionalnosti tokom optimizacije
i refaktoringa odabrane metode.

---

## 3. Code tuning

### 3.1. Metodologija mjerenja performansi

Prije primjene optimizacijskih tehnika izvršeno je
mjerenje performansi originalne metode
`QueueContactNotificationIfNeeded()`.

Za mjerenje je kreirana posebna testna klasa:

`Projekat/TimeForPill.Tests/DoseWorkflowPerformanceTests.cs`

Za mjerenje vremena korištena je klasa `Stopwatch`,
dok je za mjerenje alocirane memorije korištena
metoda `GC.GetAllocatedBytesForCurrentThread()`.

Parametri mjerenja:

- Operativni sistem: Windows 11
- Razvojno okruženje: Visual Studio 2026
- Ciljni framework: .NET 8
- Konfiguracija: Release
- Broj poziva po mjerenju: 100.000
- Broj poziva za zagrijavanje: 10.000
- Broj ponavljanja: 5
- Konačni rezultat: medijan
- Veličine ulazne kolekcije: 3, 30 i 300 doza

Priprema testnih podataka i kreiranje delegata
izvršeni su izvan mjerenog dijela programa.

Mjerenje obuhvata pozivanje metode preko delegata
i pražnjenje izlazne kolekcije nakon svakog poziva.

Mjeri se količina alocirane memorije, a ne ukupna
zauzetost radne memorije računara.

### 3.2. Performanse prije optimizacije

| Parametar | 3 doze | 30 doza | 300 doza |
|---|---:|---:|---:|
| Broj poziva | 100000 | 100000 | 100000 |
| Medijan vremena (ms) | 28.260 | 29.372 | 36.991 |
| Vrijeme po pozivu (ns) | 282.60 | 293.72 | 369.91 |
| Ukupno alociranih bajtova | 40000536 | 61601072 | 277600536 |
| Alocirani bajtovi po pozivu | 400.01 | 616.01 | 2776.01 |

![Početno mjerenje performansi - prvi dio](Slike/Performanse_Prije_1_RejhanGoralija.png)

*Slika 7. Mjerenje performansi originalne metode.*

![Početno mjerenje performansi - drugi dio](Slike/Performanse_Prije_2_RejhanGoralija.png)

*Slika 8. Nastavak rezultata mjerenja performansi.*

Sva tri scenarija mjerenja uspješno su izvršena.

Povećanjem broja doza povećava se vrijeme izvršavanja
i količina alocirane memorije u ovom mjerenju.

Rezultati predstavljaju početne vrijednosti za
poređenje sa optimiziranom verzijom metode.

Mjerenja obuhvataju scenarij uspješnog formiranja
obavijesti. Rezultati se ne mogu automatski
generalizirati na sve puteve izvršavanja metode.

### 3.3. Primjena tehnika code tuning-a

Primijenjene su i eksperimentalno ispitane tri
različite tehnike optimizacije programskog koda.

Izmjene su primjenjivane iterativno. Svaka naredna
verzija uključuje prethodno primijenjene optimizacije.

#### 3.3.1. Eliminacija redundantnih provjera

Prva tehnika odnosi se na eliminaciju nepotrebnih
provjera null vrijednosti.

Originalni kod:

```csharp
var imePrezime = $"{pacijent?.Ime} {pacijent?.Prezime}".Trim();
```

Optimizirani kod:

```csharp
var imePrezime = $"{pacijent!.Ime} {pacijent.Prezime}".Trim();
```

Također je izraz:

```csharp
sample.Terapija?.PacijentId
```

zamijenjen izrazom:

```csharp
sample.Terapija!.PacijentId
```

Prethodna analiza kontrolnog toka pokazala je
da su ove tri provjere redundantne, uz pretpostavku
da se ulazni objekti ne mijenjaju tokom izvršavanja
metode.

Operator `!` služi za potiskivanje upozorenja
kompajlera vezanih za nullable reference.
On sam po sebi ne izvršava provjeru null vrijednosti.

Eliminacijom redundantnih provjera smanjuje se
broj grananja i pojednostavljuje kontrolni tok.

Svih 28 white box testnih slučajeva uspješno
je izvršeno nakon primjene prve tehnike.

![Prva optimizacija - prvi dio](Slike/Performanse_Opt1_1_RejhanGoralija.png)

![Prva optimizacija - drugi dio](Slike/Performanse_Opt1_2_RejhanGoralija.png)

#### 3.3.2. Optimizacija pristupa podacima

Druga tehnika odnosi se na ponovno korištenje
reference na objekat terapije.

Originalni kod:

```csharp
var sample = markerDose;
var pacijent = sample.Terapija?.Pacijent;
```

Optimizirani kod:

```csharp
var terapija = markerDose.Terapija;
var pacijent = terapija?.Pacijent;
```

Pri formiranju obavijesti koristi se:

```csharp
terapija!.PacijentId
```

Na ovaj način izbjegava se ponovno pristupanje
svojstvu Terapija i koristi se prethodno
dohvaćena referenca.

Svih 28 white box testnih slučajeva uspješno
je izvršeno nakon primjene druge tehnike.

![Druga optimizacija - prvi dio](Slike/Performanse_Opt2_1_RejhanGoralija.png)

![Druga optimizacija - drugi dio](Slike/Performanse_Opt2_2_RejhanGoralija.png)

#### 3.3.3. Optimizacija rada sa stringovima

Treća tehnika odnosi se na pokušaj smanjenja
nepotrebnih operacija pri formiranju imena
i prezimena pacijenta.

Eksperimentalna implementacija:

```csharp
var ime = pacijent!.Ime;
var prezime = pacijent.Prezime;

string imePrezime;

if (string.IsNullOrWhiteSpace(ime))
{
    imePrezime = string.IsNullOrWhiteSpace(prezime)
        ? "Pacijent"
        : prezime.Trim();
}
else if (string.IsNullOrWhiteSpace(prezime))
{
    imePrezime = ime.Trim();
}
else
{
    imePrezime = string.Concat(ime, " ", prezime).Trim();
}
```

Cilj ove tehnike bio je izbjeći nepotrebno
spajanje stringova kada ime ili prezime
pacijenta nije dostupno.

Svih 28 white box testnih slučajeva uspješno
je izvršeno nakon primjene treće tehnike.

![Treca optimizacija - prvi dio](Slike/Performanse_Opt3_1_RejhanGoralija.png)

![Treca optimizacija - drugi dio](Slike/Performanse_Opt3_2_RejhanGoralija.png)

Zbog značajnih odstupanja u rezultatima
izvršeno je dodatno mjerenje.

![Ponovljeno mjerenje - prvi dio](Slike/Performanse_Opt3_Ponovljeno_1_RejhanGoralija.png)

![Ponovljeno mjerenje - drugi dio](Slike/Performanse_Opt3_Ponovljeno_2_RejhanGoralija.png)

Treća tehnika nije pokazala pouzdano poboljšanje
performansi u izmjerenim scenarijima, a povećala
je broj grananja i složenost implementacije.

Mjerenje nije obuhvatilo scenarije nedostajućeg
imena ili prezimena, tako da potencijalna korist
u tim scenarijima nije eksperimentalno potvrđena.

Zbog navedenih razloga treća tehnika nije
zadržana u aktivnoj verziji metode.

Eksperimentalna implementacija je ipak sačuvana
kao numerisana verzija metode radi reprodukcije mjerenja.

### 3.4. Poređenje pojedinačnih optimizacija

Vrijeme izvršavanja po jednom pozivu metode,
izraženo u nanosekundama:

| Verzija | 3 doze | 30 doza | 300 doza |
|---|---:|---:|---:|
| Originalna | 282.60 | 293.72 | 369.91 |
| Optimizacija 1 | 305.44 | 239.39 | 328.86 |
| Optimizacije 1 i 2 | 221.59 | 237.78 | 380.84 |
| Optimizacije 1, 2 i 3 | 529.56 | 142.25 | 428.94 |
| Ponovljeno mjerenje svih triju | 227.80 | 415.77 | 405.68 |
| Konačna optimizirana verzija | 229.95 | 217.82 | 328.79 |

Rezultati mjerenja vremena i alocirane memorije
nakon pojedinačnih optimizacija prikazani su i na
pripadajućim slikama u sekciji 3.3.

Na osnovu analize odlučeno je zadržati prve
dvije tehnike optimizacije.

Treća tehnika eksperimentalno je ispitana,
ali nije zadržana u aktivnoj implementaciji.

### 3.5. Performanse nakon optimizacije

| Parametar | 3 doze | 30 doza | 300 doza |
|---|---:|---:|---:|
| Broj poziva | 100000 | 100000 | 100000 |
| Medijan vremena (ms) | 22.995 | 21.782 | 32.879 |
| Vrijeme po pozivu (ns) | 229.95 | 217.82 | 328.79 |
| Ukupno alociranih bajtova | 40001072 | 61600536 | 277601072 |
| Alocirani bajtovi po pozivu | 400.01 | 616.01 | 2776.01 |

![Zavrsno mjerenje - prvi dio](Slike/Performanse_Poslije_1_RejhanGoralija.png)

![Zavrsno mjerenje - drugi dio](Slike/Performanse_Poslije_2_RejhanGoralija.png)

Smanjenje vremena izvršavanja izračunava se
prema formuli:

$$
P = \frac{T_{prije}-T_{poslije}}{T_{prije}}
\cdot 100
$$

| Broj doza | Prije (ns) | Poslije (ns) | Smanjenje vremena |
|---:|---:|---:|---:|
| 3 | 282.60 | 229.95 | 18.63% |
| 30 | 293.72 | 217.82 | 25.84% |
| 300 | 369.91 | 328.79 | 11.12% |

U završnom mjerenju zabilježeno je kraće
vrijeme izvršavanja u sva tri scenarija.

Količina alocirane memorije praktično je
ostala nepromijenjena.

Zbog varijabilnosti mjerenja nije moguće
sa sigurnošću pripisati cjelokupno izmjereno
ubrzanje isključivo primijenjenim optimizacijama.

### 3.6. Ponovna Code Metrics analiza

Nakon optimizacije ponovo je izvršena analiza
pomoću Code Metrics alata.

| Metrika | Prije | Poslije |
|---|---:|---:|
| Maintainability Index | 55 | 55 |
| Cyclomatic Complexity | 13 | 10 |
| Class Coupling | 11 | 11 |
| Lines of Source Code | 43 | 50 |
| Lines of Executable Code | 14 | 14 |

![Code Metrics nakon optimizacije](Slike/CodeMetrics_Poslije_RejhanGoralija.png)

Smanjenje ciklomatske kompleksnosti iznosi:

$$
\frac{13-10}{13}\cdot 100 = 23.08\%
$$

Broj izvršnih linija ostao je nepromijenjen.

Povećanje broja linija izvornog koda posljedica
je dodatnih komentara i formatiranja koda.

### 3.7. Ponovna analiza pokrivenosti koda

Nakon optimizacije ponovo je izmjerena
pokrivenost pomoću XPlat Code Coverage alata.

Korištena je ista testna klasa
`DoseWorkflowWhiteBoxTests`.

| Metrika | Prije | Poslije |
|---|---:|---:|
| Line Coverage | 100% | 100% |
| Branch Coverage | 87.5% | 100% |

![Pokrivenost nakon optimizacije](Slike/CodeCoverage_Poslije_RejhanGoralija.png)

Eliminacijom tri redundantna grananja ostvarena
je potpuna pokrivenost grana odabrane metode
postojećim white box testovima.

### 3.8. Provjera funkcionalnosti

Nakon odabira konačne optimizirane verzije
pokrenuti su svi testovi projekta u Release konfiguraciji.

| Parametar | Rezultat |
|---|---:|
| Postojeći testovi | 136 |
| Novi white box testovi | 28 |
| Testovi performansi | 3 |
| Ukupno testova | 167 |
| Uspješni testovi | 167 |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |

![Testovi nakon optimizacije](Slike/SviTestovi_NakonOptimizacije_RejhanGoralija.png)

Svi testni slučajevi uspješno su izvršeni,
čime je potvrđeno očuvanje funkcionalnosti
obuhvaćene testovima.

### 3.9. Zaključak

Eksperimentalno su ispitane tri različite
tehnike code tuning-a.

Prve dvije tehnike zadržane su u aktivnoj
implementaciji, dok treća nije zadržana zbog
nedovoljno uvjerljivih rezultata mjerenja
i povećanja složenosti koda.

Ostvareni rezultati:

- Smanjenje ciklomatske kompleksnosti sa 13 na 10.
- Smanjenje kompleksnosti za 23.08%.
- Line Coverage od 100%.
- Povećanje Branch Coverage sa 87.5% na 100%.
- Kraće izmjereno vrijeme izvršavanja u sva tri završna scenarija.
- Praktično nepromijenjena alocirana memorija.
- Uspješno izvršavanje svih 167 testnih slučajeva.

Optimizirana metoda predstavlja polaznu verziju
za narednu fazu projekta, odnosno refaktoring.

### 3.10. Numerisane verzije metode i ponovljivost mjerenja

U skladu sa zahtjevima projektnog zadatka, pojedinačne
faze optimizacije sačuvane su kao zasebne numerisane
metode unutar klase `DoseWorkflowService`.

Lokacija izvornog koda:

`Projekat/TimeForPill/Services/DoseWorkflowService.cs`

| Metoda | Opis implementacije |
|---|---|
| `QueueContactNotificationIfNeeded0()` | Originalna metoda, bez optimizacija |
| `QueueContactNotificationIfNeeded1()` | Prva tehnika – eliminacija redundantnih provjera |
| `QueueContactNotificationIfNeeded2()` | Prva i druga tehnika – ponovno korištenje reference na terapiju |
| `QueueContactNotificationIfNeeded3()` | Sve tri tehnike – uključujući optimizaciju stringova |
| `QueueContactNotificationIfNeeded()` | Aktivna refaktorisana metoda sa zadržane prve dvije optimizacije |

Verzije su kumulativne, što znači da svaka sljedeća
numerisana verzija uključuje prethodno primijenjene
optimizacije.

Numerisane verzije grupisane su pomoću direktive
`#region`, radi lakše organizacije izvornog koda.

Metode sa numeričkim sufiksima služe za reprodukciju
eksperimenata i pojedinačno mjerenje performansi.

Redovni tok aplikacije koristi konačnu refaktorisanu
metodu bez numeričkog sufiksa.

Treća tehnika sačuvana je u verziji 3 iako nije
prihvaćena u aktivnoj implementaciji.

#### Odabir verzije za mjerenje performansi

Testna klasa `DoseWorkflowPerformanceTests` prilagođena
je tako da omogućava izbor metode pomoću varijable
okruženja `DOSE_WORKFLOW_VARIANT`.

Izbor metode vrši se pomoću Reflection mehanizma,
dok se delegat priprema prije početka mjerenja.

Ako varijabla nije postavljena, podrazumijevano se
mjeri konačna refaktorisana metoda.

#### Pokretanje originalne verzije

```powershell
$env:DOSE_WORKFLOW_VARIANT = "QueueContactNotificationIfNeeded0"

dotnet test Projekat/TimeForPill.Tests/TimeForPill.Tests.csproj -c Release --filter "TestCategory=Performance" --logger "console;verbosity=detailed"
```

#### Pokretanje prve optimizacije

```powershell
$env:DOSE_WORKFLOW_VARIANT = "QueueContactNotificationIfNeeded1"

dotnet test Projekat/TimeForPill.Tests/TimeForPill.Tests.csproj -c Release --filter "TestCategory=Performance" --logger "console;verbosity=detailed"
```

#### Pokretanje druge optimizacije

```powershell
$env:DOSE_WORKFLOW_VARIANT = "QueueContactNotificationIfNeeded2"

dotnet test Projekat/TimeForPill.Tests/TimeForPill.Tests.csproj -c Release --filter "TestCategory=Performance" --logger "console;verbosity=detailed"
```

#### Pokretanje treće optimizacije

```powershell
$env:DOSE_WORKFLOW_VARIANT = "QueueContactNotificationIfNeeded3"

dotnet test Projekat/TimeForPill.Tests/TimeForPill.Tests.csproj -c Release --filter "TestCategory=Performance" --logger "console;verbosity=detailed"
```

#### Pokretanje konačne refaktorisane metode

```powershell
Remove-Item Env:DOSE_WORKFLOW_VARIANT -ErrorAction SilentlyContinue

dotnet test Projekat/TimeForPill.Tests/TimeForPill.Tests.csproj -c Release --filter "TestCategory=Performance" --logger "console;verbosity=detailed"
```

#### Rezultati ponovljenog testiranja svih verzija

Nakon uvođenja numerisanih metoda izvršeno je
ponovljeno mjerenje svih pet implementacija.

Za svaku verziju korištena su tri scenarija:

- 3 propuštene doze;
- 30 propuštenih doza;
- 300 propuštenih doza.

| Verzija | Ukupno scenarija | Uspješni | Neuspješni |
|---|---:|---:|---:|
| Originalna – 0 | 3 | 3 | 0 |
| Prva optimizacija – 1 | 3 | 3 | 0 |
| Druga optimizacija – 2 | 3 | 3 | 0 |
| Treća optimizacija – 3 | 3 | 3 | 0 |
| Konačna refaktorisana metoda | 3 | 3 | 0 |
| **Ukupno kroz pet pokretanja** | **15** | **15** | **0** |

Riječ je o 15 izvršavanja tri postojeća parametrizirana
scenarija mjerenja, a ne o 15 novih unit testova.

Primjer ponovljenog mjerenja originalne verzije:

| Broj doza | Medijan vremena (ms) | Vrijeme po pozivu (ns) | Alocirana memorija po pozivu (B) |
|---:|---:|---:|---:|
| 3 | 46.665 | 466.65 | 400.01 |
| 30 | 50.989 | 509.89 | 640.01 |
| 300 | 74.852 | 748.52 | 2776.01 |

Rezultati predstavljaju dodatno mjerenje nakon
uvođenja numerisanih verzija. Ne zamjenjuju prethodno
zabilježene rezultate originalne metode.

Za poređenje pojedinačnih optimizacija koriste se
prethodno zabilježena mjerenja i pripadajuće slike
u sekcijama 3.2–3.5.

Numeričke vrijednosti ostalih ponovljenih mjerenja
nisu prikazane u ovoj dodatnoj tabeli.

Prolazak performance testova potvrđuje da je mjerenje
izvršeno i da je za testirane ulaze formirana jedna
obavijest. Ne predstavlja dokaz ubrzanja niti zamjenjuje
zasebno white box testiranje.

Ranije izmjerene Code Metrics i Code Coverage vrijednosti
odnose se na tadašnju aktivnu implementaciju odabrane
metode i njene pomoćne metode, a ne na ukupnu klasu nakon
dodavanja numerisanih verzija.

---

## 4. Refaktoring

### 4.1. Cilj refaktoringa

Cilj refaktoringa je unapređenje unutrašnje strukture,
čitljivosti i održavanja programskog koda bez promjene
njegove funkcionalnosti.

Refaktoring je izvršen nad metodom
`QueueContactNotificationIfNeeded()` nakon prethodno
primijenjenih tehnika code tuning-a.

### 4.2. Primijenjena tehnika refaktoringa

Primijenjena je tehnika Extract Method, koja
podrazumijeva izdvajanje logičkih cjelina postojeće
metode u manje pomoćne metode.

Prije refaktoringa glavna metoda bila je odgovorna za:

- Provjeru broja propuštenih doza.
- Provjeru statusa prethodne obavijesti.
- Dohvatanje pacijenta i email adrese kontakt osobe.
- Označavanje propuštenih doza.
- Formiranje imena i prezimena pacijenta.
- Kreiranje objekta obavijesti.

Nakon refaktoringa izdvojene su tri pomoćne metode:

| Metoda | Odgovornost |
|---|---|
| QueueContactNotificationIfNeeded | Upravljanje tokom izvršavanja |
| MarkDosesAsNotified | Označavanje propuštenih doza |
| FormatPatientName | Formiranje imena i prezimena |
| BuildContactNotification | Kreiranje objekta obavijesti |

#### 4.2.1. MarkDosesAsNotified

```csharp
private static void MarkDosesAsNotified(
    IReadOnlyList<TerapijskaDoza> missedStreak)
{
    foreach (var doza in missedStreak)
    {
        doza.KontaktObavijestPoslana = true;
    }
}
```

Metoda izdvaja logiku označavanja propuštenih
doza iz glavne metode.

#### 4.2.2. FormatPatientName

```csharp
private static string FormatPatientName(Pacijent pacijent)
{
    var imePrezime =
        $"{pacijent.Ime} {pacijent.Prezime}".Trim();

    if (string.IsNullOrWhiteSpace(imePrezime))
    {
        imePrezime = "Pacijent";
    }

    return imePrezime;
}
```

Metoda je odgovorna za formiranje imena pacijenta
i dodjeljivanje podrazumijevane vrijednosti kada
ime i prezime nisu dostupni.

#### 4.2.3. BuildContactNotification

```csharp
private static ContactEmailNotification BuildContactNotification(
    IReadOnlyList<TerapijskaDoza> missedStreak,
    string kontaktEmail,
    string imePrezime,
    int missedCount,
    Terapija terapija)
{
    return new ContactEmailNotification(
        missedStreak.ToList(),
        kontaktEmail,
        "Upozorenje o terapiji",
        $"Pacijent {imePrezime} je propustio {missedCount} uzastopnih doza terapije. Molimo provjerite njegovo stanje.",
        terapija.PacijentId);
}
```

Metoda izdvaja odgovornost kreiranja objekta
obavijesti iz glavne metode.

Izdvajanjem navedenih metoda glavna metoda
postaje preglednija i jednostavnija za održavanje.

#### 4.2.4. Povezivanje izmjena sa kriterijima checkliste za refaktoring

Primijenjene promjene mogu se povezati sa sljedećim
uobičajenim kriterijima pregleda i refaktoringa koda:

| Kriterij refaktoringa | Primijenjena promjena | Efekat |
|---|---|---|
| Duga ili složena metoda – Extract Method | Izdvajanje `MarkDosesAsNotified()` | Izdvajanje logike petlje iz glavne metode |
| Više odgovornosti – Extract Method | Izdvajanje `FormatPatientName()` | Odvajanje logike formatiranja imena |
| Izdvajanje samostalne logičke cjeline – Extract Method | Izdvajanje `BuildContactNotification()` | Odvajanje logike kreiranja obavijesti |

Povezanost izdvojenih metoda sa izmjerenim metrikama:

| Promjena | Cyclomatic Complexity izdvojene metode | Maintainability Index | Class Coupling |
|---|---:|---:|---:|
| MarkDosesAsNotified | 2 | 86 | 2 |
| FormatPatientName | 2 | 75 | 1 |
| BuildContactNotification | 1 | 88 | 7 |

Zajednički utjecaj svih primijenjenih promjena
na glavnu metodu:

| Metrika | Prije refaktoringa | Nakon refaktoringa |
|---|---:|---:|
| Cyclomatic Complexity | 10 | 8 |
| Maintainability Index | 55 | 59 |
| Class Coupling | 11 | 8 |
| Lines of Source Code | 50 | 37 |
| Lines of Executable Code | 14 | 10 |

Metrike su izmjerene nakon svih triju izdvajanja.

Pojedinačni utjecaj svakog izdvajanja na glavnu
metodu nije zasebno mjeren, pa se prikazano poboljšanje
glavne metode posmatra kao zajednički rezultat
primijenjenih promjena.

Navedeni kriteriji predstavljaju opisna povezivanja
s uobičajenim pravilima refaktoringa, a ne doslovne
nazive ili brojeve stavki predmetne checkliste.

### 4.3. Code Metrics analiza nakon refaktoringa

Nakon refaktoringa ponovo je izvršena analiza
pomoću Code Metrics alata u Visual Studiju.

| Metrika glavne metode | Original | Code tuning | Refaktoring |
|---|---:|---:|---:|
| Cyclomatic Complexity | 13 | 10 | 8 |
| Maintainability Index | 55 | 55 | 59 |
| Class Coupling | 11 | 11 | 8 |
| Lines of Source Code | 43 | 50 | 37 |
| Lines of Executable Code | 14 | 14 | 10 |

![Code Metrics nakon refaktoringa](Slike/CodeMetrics_NakonRefaktoringa_RejhanGoralija.png)

Metrike izdvojenih pomoćnih metoda:

| Metoda | Cyclomatic Complexity | Maintainability Index | Class Coupling |
|---|---:|---:|---:|
| MarkDosesAsNotified | 2 | 86 | 2 |
| FormatPatientName | 2 | 75 | 1 |
| BuildContactNotification | 1 | 88 | 7 |

Ukupno smanjenje ciklomatske kompleksnosti
glavne metode u odnosu na originalnu verziju:

$$
\frac{13-8}{13}\cdot100 = 38.46\%
$$

Refaktoringom je ciklomatska kompleksnost glavne
metode smanjena sa 10 na 8, odnosno za 20%.

Potrebno je naglasiti da dio kompleksnosti nije
eliminisan, nego je raspoređen u pomoćne metode.

Zbir ciklomatskih kompleksnosti glavne metode
i tri pomoćne metode iznosi:

$$
M = 8 + 2 + 2 + 1 = 13
$$

Svaka pomoćna metoda ima vlastitu početnu
kompleksnost 1.

Broj odluka u cjelokupnoj implementaciji nije
dodatno smanjen refaktoringom, nego su postojeće
odluke raspoređene u manje logičke cjeline.

### 4.4. Code Coverage analiza nakon refaktoringa

Ponovo je izvršena analiza pokrivenosti koda
pomoću XPlat Code Coverage alata.

Korištena je postojeća testna klasa
`DoseWorkflowWhiteBoxTests`.

| Metoda | Line Coverage | Branch Coverage |
|---|---:|---:|
| QueueContactNotificationIfNeeded | 100% | 100% |
| MarkDosesAsNotified | 100% | 100% |
| FormatPatientName | 100% | 100% |
| BuildContactNotification | 100% | Nije primjenjivo |

![Code Coverage nakon refaktoringa](Slike/CodeCoverage_NakonRefaktoringa_RejhanGoralija.png)

Sve četiri analizirane metode ostvaruju 100%
pokrivenost linija programskog koda.

Metode koje sadrže grananja ostvaruju
100% pokrivenost grana.

Metoda BuildContactNotification ne sadrži
uslovna grananja.

Navedene vrijednosti odnose se na aktivnu
refaktorisanu implementaciju i tri pomoćne metode,
a ne na ukupnu pokrivenost klase nakon dodavanja
numerisanih eksperimentalnih verzija.

### 4.5. Performanse nakon refaktoringa

Mjerenje performansi izvršeno je korištenjem
iste metodologije kao u prethodnom zadatku.

| Parametar | 3 doze | 30 doza | 300 doza |
|---|---:|---:|---:|
| Broj poziva | 100000 | 100000 | 100000 |
| Medijan vremena (ms) | 33.321 | 42.360 | 35.189 |
| Vrijeme po pozivu (ns) | 333.21 | 423.60 | 351.89 |
| Ukupno alociranih bajtova | 40001072 | 61601072 | 277601072 |
| Alocirani bajtovi po pozivu | 400.01 | 616.01 | 2776.01 |

![Performanse nakon refaktoringa - prvi dio](Slike/Performanse_NakonRefaktoringa_1_RejhanGoralija.png)

![Performanse nakon refaktoringa - drugi dio](Slike/Performanse_NakonRefaktoringa_2_RejhanGoralija.png)

Poređenje vremena izvršavanja po pozivu:

| Verzija | 3 doze (ns) | 30 doza (ns) | 300 doza (ns) |
|---|---:|---:|---:|
| Originalna metoda | 282.60 | 293.72 | 369.91 |
| Nakon code tuning-a | 229.95 | 217.82 | 328.79 |
| Nakon refaktoringa | 333.21 | 423.60 | 351.89 |

Poređenje alocirane memorije po pozivu:

| Verzija | 3 doze (B) | 30 doza (B) | 300 doza (B) |
|---|---:|---:|---:|
| Originalna metoda | 400.01 | 616.01 | 2776.01 |
| Nakon code tuning-a | 400.01 | 616.01 | 2776.01 |
| Nakon refaktoringa | 400.01 | 616.01 | 2776.01 |

Nakon refaktoringa izmjereno je duže vrijeme
izvršavanja u odnosu na verziju nakon code tuning-a.

Alocirana memorija praktično je nepromijenjena.

Zbog varijabilnosti prethodnih mjerenja nije
moguće pouzdano pripisati izmjereno povećanje
vremena izvršavanja isključivo refaktoringu.

Primarni cilj refaktoringa bio je unapređenje
strukture i održavanja programskog koda,
a ne povećanje brzine izvršavanja.

### 4.6. Završna provjera funkcionalnosti

Nakon refaktoringa pokrenuti su svi testovi
projekta u Release konfiguraciji.

| Parametar | Rezultat |
|---|---:|
| Ukupan broj testova | 167 |
| Uspješni testovi | 167 |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |

![Zavrsno testiranje](Slike/SviTestovi_NakonRefaktoringa_RejhanGoralija.png)

Svi testni slučajevi uspješno su izvršeni,
čime je potvrđeno očuvanje funkcionalnosti
obuhvaćene postojećim testovima.

Nakon dodavanja numerisanih verzija metoda i
prilagođavanja performance testova izvršeno je
dodatno završno testiranje.

Prije pokretanja svih testova uklonjena je varijabla
okruženja koja služi za pojedinačni izbor metode.

Korištene su sljedeće komande:

```powershell
Remove-Item Env:DOSE_WORKFLOW_VARIANT -ErrorAction SilentlyContinue

dotnet test Projekat/TimeForPill.Tests/TimeForPill.Tests.csproj -c Release
```

Rezultati ponovljenog završnog testiranja:

| Parametar | Rezultat |
|---|---:|
| Postojeći testovi projekta | 136 |
| Novi white box testovi | 28 |
| Testovi performansi | 3 |
| **Ukupan broj testova** | **167** |
| **Uspješni testovi** | **167** |
| Neuspješni testovi | 0 |
| Uspješnost | 100% |

Ponovljenim završnim testiranjem potvrđeno je da
dodavanje numerisanih verzija i prilagođavanje
performance testova nije narušilo funkcionalnost
obuhvaćenu postojećim testovima.

### 4.7. Zaključak refaktoringa

Primjenom Extract Method tehnike ostvarena je
bolja organizacija programskog koda i jasnija
podjela odgovornosti između metoda.

Ostvareni rezultati:

- Smanjenje kompleksnosti glavne metode sa 10 na 8.
- Povećanje indeksa održavanja sa 55 na 59.
- Smanjenje Class Coupling metrike glavne metode sa 11 na 8.
- Izdvajanje tri pomoćne metode.
- Potpuna pokrivenost linija svih analiziranih metoda.
- Potpuna pokrivenost grana metoda koje sadrže grananja.
- Uspješno izvršavanje svih 167 testnih slučajeva.

---

## 5. Završni zaključak projekta

U okviru drugog projektnog zadatka izvršena je
analiza metode QueueContactNotificationIfNeeded
iz klase DoseWorkflowService aplikacije TimeForPill.

Realizirane su četiri cjeline:

1. Izračun McCabe metrike i izrada kontrolnog grafa.
2. White box testiranje.
3. Code tuning.
4. Refaktoring.

### 5.1. Završno poređenje rezultata

| Metrika glavne metode | Original | Code tuning | Refaktoring |
|---|---:|---:|---:|
| Cyclomatic Complexity | 13 | 10 | 8 |
| Maintainability Index | 55 | 55 | 59 |
| Class Coupling | 11 | 11 | 8 |
| Lines of Source Code | 43 | 50 | 37 |
| Lines of Executable Code | 14 | 14 | 10 |
| Line Coverage | 100% | 100% | 100% |
| Branch Coverage | 87.5% | 100% | 100% |

Ukupno smanjenje ciklomatske kompleksnosti glavne
metode iznosi:

$$
\frac{13-8}{13}\cdot100 = 38.46\%
$$

Povećanje Maintainability Index metrike iznosi
četiri indeksna boda, sa 55 na 59.

Pokrivenost grana povećana je sa 87,5% na 100%,
odnosno za 12,5 procentnih poena.

### 5.2. Organizacija implementacije i dokumentacije

Izvorni kod analizirane metode i njenih numerisanih
verzija nalazi se u fajlu:

`Projekat/TimeForPill/Services/DoseWorkflowService.cs`

White box testovi nalaze se u fajlu:

`Projekat/TimeForPill.Tests/DoseWorkflowWhiteBoxTests.cs`

Testovi performansi nalaze se u fajlu:

`Projekat/TimeForPill.Tests/DoseWorkflowPerformanceTests.cs`

Individualna dokumentacija organizirana je na sljedeći način:

```text
ProjektniZadatak2/
└── RejhanGoralija/
    ├── RejhanGoralija.md
    └── Slike/
```

Folder `Slike` sadrži 26 slika kontrolnih grafova,
rezultata Code Metrics analize, white box testiranja,
Code Coverage analize i mjerenja performansi.

Sve slike povezane su sa dokumentacijom pomoću
relativnih putanja.

Izmjene su organizirane na Git grani:

`projekat-2`

### 5.3. Konačni rezultati

Ukupno je dodano:

- 28 white box testnih slučajeva.
- Tri parametrizirana scenarija mjerenja performansi.
- Četiri zasebne numerisane verzije analizirane metode.
- Tri pomoćne metode izdvojene refaktoringom.

Sve četiri numerisane verzije i konačna refaktorisana
metoda uspješno su prošle po tri scenarija mjerenja
performansi.

Završnim testiranjem potvrđeno je uspješno
izvršavanje svih 167 testnih slučajeva.

Analizom su identificirane redundantne provjere,
ispitane tri tehnike optimizacije i izvršena
podjela odgovornosti primjenom refaktoringa.

Konačna implementacija ima jednostavniju glavnu
metodu, bolju organizaciju i potpunu izmjerenu
pokrivenost analiziranih aktivnih metoda, uz očuvanje
funkcionalnosti obuhvaćenih testovima.