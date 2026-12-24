# Izvještaj - Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Ajnur Hakanović
* **Broj indeksa:** 20069
* **Tim / Grupa:** Grupa 2 / Tim 5
* **Projekat:** TimeForPill
* **Analizirana metoda:** `DoseWorkflowService.SendDueReminderEmailsAsync()`
* **Lokacija:** `Projekat/TimeForPill/Services/DoseWorkflowService.cs`

## 0. Proširenje metode

Originalna metoda ima ciklomatsku kompleksnost 16, što zadovoljava zahtijevani minimum od 7. Sadrži LINQ predikat s više uslova, petlju, provjere povezanih objekata i računanje vremenskih granica, pa nije bilo potrebe za dodatnim proširenjem prije početka analize.

Metoda odabire najviše 25 najranijih odgovarajućih terapijskih doza, ispravlja vrijeme podsjetnika, priprema email poruke i poziva servis za slanje. U slučaju nepostojeće email adrese doza se označava kao obrađena bez slanja poruke; nakon pokušaja slanja čuvaju se promjene u bazi. Uspješno poslane poruke označavaju se kao poslane, dok neuspjelo slanje ostavlja mogućnost ponovnog pokušaja.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `2111ef9888a3b764d5e9fd490be607fcdd99c2ed`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 16 | 16 | Poklapanje rezultata |
| **Broj linija izvornog koda (LOC)** | — | 70 | Početni screenshot prije tuninga |
| **Broj izvršivih linija koda** | — | 22 | Visual Studio |
| **Indeks održavanja (MI)** | — | 47 | Visual Studio |
| **Class Coupling** | — | 22 | Zavisnost metode od drugih tipova |

U kasnijem zajedničkom mjerenju neizmijenjene funkcionalne verzije V0 prikazano je 51 linija izvornog koda. Za poređenje s ostalim verzijama u završnoj tabeli koriste se vrijednosti iz istog završnog prikaza (51 linija za V0); početna mjera od 70 prikazana je izvorno i nije retroaktivno zamijenjena. Metrike CC, MI i Class Coupling ostale su identične.

Za povezani kontrolni graf s jednim izlazom vrijedi $V(G)=E-N+2P$, gdje su $E$ broj grana, $N$ broj čvorova i $P$ broj povezanih komponenti. U korištenom modelu su označene 15 binarnih odluka (D1–D15), pa ekvivalentni proračun iz broja odluka daje:

$$V(G)=D+1=15+1=16$$

Graf prikazuje predikat LINQ upita na nivou pojedinačne doze i zatim obradu izabrane liste; odabir vrijednosti operatorom `??` u D5 sažet je unutar vremenskog uslova. Graf ne razlaže internu implementaciju Entity Frameworka, sortiranja, asinhronog izvršavanja ili pomoćne metode za slanje emailova. Poklapanje s IDE metrikom odnosi se na ovaj nivo apstrakcije.

### 1.2. Kontrolni graf i IDE Code Metrics

**Rukom nacrtan kontrolni graf (CFG):**

![Rukom nacrtan CFG](dodatak_izvjestaju/ajnur_hakanovic/cfg_rucno.webp)

*Dostavljena fotografija ručnog CFG-a ima odsječen donji dio. Kompletnu strukturu i preostale grane dopunjava digitalni prikaz ispod, a oznake svih odluka su navedene u tabeli.*

![Kompletan kontrolni graf – digitalni prikaz](dodatak_izvjestaju/ajnur_hakanovic/cfg_kompletan.webp)

**Screenshot početnih IDE Code Metrics rezultata:**

![Početne Code Metrics](dodatak_izvjestaju/ajnur_hakanovic/metrike_baseline.webp)

#### Oznake odluka u kontrolnom grafu

| Odluka | Uslov |
| :---: | :--- |
| D1 | `d.Status == StatusDoze.Cekanje` |
| D2 | `!d.EmailPodsjetnikPoslan` |
| D3 | `d.VrijemePodsjetnika <= now` |
| D4 | `d.VrijemeUzimanja <= now.AddMinutes(5)` |
| D5 | `(d.OriginalnoVrijemeUzimanja ?? d.VrijemeUzimanja) > now.AddHours(-1)` |
| D6 | Postoji li još jedna odabrana doza za obradu (`foreach`)? |
| D7 | `doza.VrijemePodsjetnika != expectedReminderTime` |
| D8 | `doza.Terapija != null` pri dohvatu pacijenta |
| D9 | `pacijent != null` pri dohvatu email adrese |
| D10 | `string.IsNullOrWhiteSpace(email)` |
| D11 | `doza.Terapija != null` pri dohvatu naziva lijeka |
| D12 | `doza.Terapija.Lijek != null` |
| D13 | `doza.Terapija.Lijek.Naziv != null` |
| D14 | `doza.Terapija != null` pri odabiru rezervnog naziva terapije |
| D15 | `doza.Terapija.Naziv != null` |

#### Raspisane putanje u kontrolnom grafu

`D1T` označava `true` ishod odluke D1, `D1F` označava `false` ishod, a oznaka `× n` znači da se sekvenca ponavlja n puta. START, sortiranje i ograničenje `Take(25)`, slanje emailova, `SaveChangesAsync()` i KRAJ podrazumijevaju se i nisu ponavljani u svakoj putanji. Znak `;` razdvaja evaluaciju predikata od iteracija obrade. Kada je D3T, D4 se ne evaluira zbog kratkog spoja operatora `||`.

| Putanja | Tok kroz graf | Napomena |
| :---: | :--- | :--- |
| P1 | D6F | Nula doza u bazi; predikat se ne evaluira. |
| P2 | D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T → D6F | Regularna obrada jedne doze. |
| P3 | D1T → D2T → D3F → D4T → D5T → D6T → D7T → D8T → D9T → D10F → D11T → D12T → D13T → D6F | Korekcija pogrešnog vremena podsjetnika. |
| P4 | D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10T → D6F | Pacijent ima praznu/nepostojeću email adresu. |
| P5 | D1F → D6F | Doza nije na čekanju. |
| P6 | D1T → D2F → D6F | Podsjetnik je već poslan. |
| P7 | D1T → D2T → D3F → D4F → D6F | Doza je prerano za obradu. |
| P8 | D1T → D2T → D3T → D5F → D6F | Prestaro originalno ili rezervno vrijeme. |
| P9 | D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9F → D10T → D6F | Terapija nema povezanog pacijenta. |
| P10 | D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10F → D11T → D12F → D14T → D15T → D6F | Lijek ne postoji; koristi se naziv terapije. |
| P11 | (D1T → D2T → D3T → D5T) × 2; D6T → D7F → D8T → D9T → D10T → D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T → D6F | Dvije doze; nakon `continue` slijedi druga iteracija. |
| P12 | (D1T → D2T → D3T → D5T) × n; (D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T) × min(n, 25) → D6F | Granični scenariji n = 24, 25 i 26. |
| P13 | D1T → D2T → D3T → D5T → D6T → D7T → D8T → D9T → D10F → D11T → D12T → D13T → D6F | Dospio podsjetnik iako je doza planirana kasnije od 5 minuta. |

Prikazane su karakteristične izvršive putanje pokrivene dizajniranim testovima, a ne tvrdnja o potpunom skupu svih matematički nezavisnih putanja. D11F i D14F su neizvodljive u regularnom toku jer nedostatak terapije dovodi do D10T i `continue`; neke ostale formalne grane nisu testirane (vidjeti 2.1). Broj putanja zavisi i od kombinacija podataka kroz petlju.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** Ciklomatska kompleksnost 16 pokazuje da metoda ima veliki broj tačaka odlučivanja, što otežava dizajniranje testova i održavanje. Indeks održavanja 47 i Class Coupling 22 ukazuju da metoda objedinjuje znatan broj operacija i zavisnosti: filtriranje doza, korekciju vremena, validaciju emaila, odabir naziva lijeka i pripremu poruka. Zbog toga je pogodna za optimizaciju ponavljanih operacija i izdvajanje logičkih cjelina u pomoćne metode.

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `246ac39bce31ae10a9749c1d855ae1c92de0e130`

Testovi se nalaze u `Projekat/TimeForPill.Tests/SendDueReminderEmailsWhiteBoxTests.cs`. Koristi se MSTest, Entity Framework Core InMemory za kontrolisane podatke i Moq za simulaciju `IEmailService`, bez stvarnog slanja poruka. Osnovna klasa sadrži 16 testnih metoda, odnosno 21 testni slučaj zbog parametrizovanih testova TC-04, TC-05 i TC-14. Preko nasljeđivanja i virtualne metode `ExecuteReminderAsync()` iste provjere izvršavaju se i nad V1–V4.

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje / ograničenje pokrivenosti | Testni slučajevi (nazivi metoda u 2.2) |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | Izvršavanje naredbi glavne metode; završni IDE rezultat prikazuje 100% pokrivenost linija, što nije isto što i zasebno mjerenje statement coverage. | TC-01, TC-02, TC-03, TC-04, TC-10, TC-11, TC-13 |
| **Branch (Decision) coverage** | Da | Oba ishoda D1–D7, D9, D10 i D12; nepokriveni ishodi D8F, D11F, D13F, D14F i D15F. | TC-01–TC-16 |
| **Condition coverage** | Da | Oba ishoda atomarnih uslova glavnog LINQ predikata D1–D5; D4 se preskače kad je D3T. | TC-02, TC-03, TC-05–TC-09, TC-15, TC-16 |
| **MC/DC coverage** | Da | Za složeni LINQ predikat parovi pokazuju nezavisan utjecaj D1 (TC-02/05), D2 (TC-02/06), D3 (TC-07/15), D4 (TC-03/07) i D5 (TC-02/08), uz logičke vrijednosti preostalih uslova iz ulaznih podataka. | TC-02, TC-03, TC-05–TC-08, TC-15 |
| **Multiple condition coverage** | Da | Za OR izraz D3/D4 postoje kombinacije TT, FT, FF i TF prema ulaznim vrijednostima; D4 se pri D3T ne izvršava. Nije testiran cjelokupan kartezijanski produkt svih uslova glavnog predikata. | TC-02, TC-03, TC-07, TC-15 |
| **Loop coverage** | Da | Nula, jedna, dvije i više iteracija; 24/25/26 ulaznih doza, s maksimalno 25 iteracija obrade. | TC-01, TC-02, TC-13, TC-14 |
| **Data flow coverage** | Da | Odabrani def-use scenariji: `expectedReminderTime`, `email`, `naziv`, `emailJobs`, `EmailPodsjetnikPoslan` i izbor originalnog/rezervnog vremena. Nije izračunata potpuna all-defs/all-uses pokrivenost. | TC-03, TC-04, TC-08–TC-13, TC-16 |
| **Path coverage / Basis Path Testing** | Da | Pokrivene karakteristične izvršive putanje P1–P13, uključujući više iteracija; potpuna pokrivenost svih putanja nije dokazana. | TC-01–TC-16 |
| **Boundary Value Testing** (dopunska tehnika) | Da | Granica veličine jedne obrade: 24, 25 i 26 doza. | TC-14 |
| **Error Handling Testing** (dopunska tehnika) | Da | Simulira se izuzetak email servisa; doza ostaje neoznačena kao poslana. | TC-12 |

**Ručno procijenjena pokrivenost formalnih ishoda odluka (prema CFG-u):**

| Odluke | True | False |
| :--- | :---: | :---: |
| D1–D7 | Da | Da |
| D8 | Da | Ne |
| D9–D10 | Da | Da |
| D11 | Da | Ne |
| D12 | Da | Da |
| D13–D15 | Da | Ne |

Pokriveno je 25 od 30 formalno prikazanih ishoda odluka (83,33% uključujući sve formalne grane u nazivniku). D11F i D14F nisu izvodljive nakon ranijeg `continue` kada terapija/pacijent ili email nedostaju; D8F, D13F i D15F nisu ostvarene u pripremljenim testovima ispravnih entiteta, pri čemu je strani ključ doze prema terapiji obavezan, a nazivi lijeka i terapije obavezna polja modela. Ovaj procenat je ručna procjena prema korištenom CFG-u, a ne automatski rezultat branch coverage alata. Izmjerena pokrivenost linija u završnom Code Coverage izvještaju iznosi 100% za svaku od pet glavnih metoda; ona ne podrazumijeva 100% pokrivenost grana, uslova ili putanja.

### 2.2. Dizajnirani testni slučajevi (Pregled)

U tabeli je `t` referentno trenutno vrijeme pri pripremi podataka. Za doze kojima nisu eksplicitno promijenjeni podaci, status je `Cekanje`, podsjetnik nije poslan, originalno vrijeme je jednako planiranom, vrijeme podsjetnika je 5 minuta prije doze i postoji ispravna povezanost terapije, pacijenta i lijeka.

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Putanja prema CFG-u |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `SendDue_remindersEmpty_DoesNotSendEmail` | Prazna baza | 0 emailova | P1: D6F |
| **TC-02** | `SendDue_ValidDose_SendsAndMarksReminder` | 1 doza, planirano t+3 min | 1 email, ispravan primalac/naslov/naziv lijeka, `EmailPodsjetnikPoslan=true` | P2: D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T → D6F |
| **TC-03** | `SendDue_IncorrectReminderTime_CorrectsAndSends` | Doza t+3 min; vrijeme podsjetnika t+15 min | Vrijeme korigovano na planirano −5 min, 1 email, označeno `true` | P3: D1T → D2T → D3F → D4T → D5T → D6T → D7T → D8T → D9T → D10F → D11T → D12T → D13T → D6F |
| **TC-04** | `SendDue_MissingEmail_MarksWithoutSending` | Doza t+3 min, email `null`, `""` ili `"   "` (3 slučaja) | 0 emailova, označeno `true` radi izbjegavanja ponovne obrade | P4: D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10T → D6F |
| **TC-05** | `SendDue_NonWaitingDose_IsExcluded` | Doza t+3 min, status `Uzeto` ili `Propusteno` (2 slučaja) | 0 emailova, status nepromijenjen, označeno `false` | P5: D1F → D6F |
| **TC-06** | `SendDue_AlreadySent_DoesNotSendAgain` | Doza t+3 min, `EmailPodsjetnikPoslan=true` | 0 novih poruka, stanje ostaje `true` | P6: D1T → D2F → D6F |
| **TC-07** | `SendDue_FutureDose_IsExcluded` | Doza t+20 min, podsjetnik t+15 min | 0 emailova, označeno `false` | P7: D1T → D2T → D3F → D4F → D6F |
| **TC-08** | `SendDue_ExpiredOriginalTime_IsExcluded` | Planirano t+3 min, originalno t−90 min | 0 emailova zbog prestare originalne vrijednosti, označeno `false` | P8: D1T → D2T → D3T → D5F → D6F |
| **TC-09** | `SendDue_NullOriginalTime_UsesScheduledTime` | Planirano t+3 min, originalno `null` | Koristi se planirano vrijeme, 1 email, originalno ostaje `null`, označeno `true` | P2: D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T → D6F |
| **TC-10** | `SendDue_NoPatient_MarksWithoutSending` | Doza t+3 min, `Terapija.Pacijent=null` | 0 emailova, označeno `true` | P9: D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9F → D10T → D6F |
| **TC-11** | `SendDue_NoMedicine_UsesTherapyName` | Doza t+3 min, lijek `null`, naziv terapije `Test terapija` | 1 email s nazivom terapije, označeno `true` | P10: D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10F → D11T → D12F → D14T → D15T → D6F |
| **TC-12** | `SendDue_EmailFailure_LeavesReminderUnsent` | Doza t+3 min, mock email servis baca izuzetak | 1 pokušaj slanja; nakon greške označeno `false` | P2: D1T → D2T → D3T → D5T → D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T → D6F; greška u pomoćnoj metodi za slanje |
| **TC-13** | `SendDue_TwoDoses_ContinuesAfterMissingEmail` | Prva doza t+1 min bez emaila, druga t+3 min s emailom | Obje doze označene `true`, poslan samo email druge doze | P11: (D1T → D2T → D3T → D5T) × 2; D6T → D7F → D8T → D9T → D10T → D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T → D6F |
| **TC-14** | `SendDue_BatchLimit_ProcessesEarliest25` | 24, 25 ili 26 doza, termini od t−10 min s razmakom sekunde, unos obrnutim redoslijedom (3 slučaja) | 24/25/25 emailova, označene najranije `min(n,25)` doze; 26. doza ostaje neobrađena | P12: (D1T → D2T → D3T → D5T) × n; (D6T → D7F → D8T → D9T → D10F → D11T → D12T → D13T) × min(n,25) → D6F |
| **TC-15** | `SendDue_EarlyReminderWithFutureDose_IsProcessed` | Planirano t+20 min, podsjetnik t−2 min | Doza se obrađuje zbog dospjelog podsjetnika; vrijeme ispravljeno, 1 email, označeno `true` | P13: D1T → D2T → D3T → D5T → D6T → D7T → D8T → D9T → D10F → D11T → D12T → D13T → D6F |
| **TC-16** | `SendDue_NullOriginalAndExpiredDose_IsExcluded` | Planirano t−90 min, originalno `null` | 0 emailova, originalno ostaje `null`, označeno `false` | P8: D1T → D2T → D3T → D5F → D6F |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runnera – originalna metoda (21/21):**

![White-box testiranje V0](dodatak_izvjestaju/ajnur_hakanovic/testiranje_baseline.webp)

Tokom kumulativnih izmjena u istom skupu testova ostvareni su rezultati:

| Verzija | Broj slučajeva po verziji | Ukupno uspješnih na do tada implementiranim verzijama |
| :--- | :---: | :---: |
| V0 | 21 | 21/21 |
| V1 | 21 | [42/42](dodatak_izvjestaju/ajnur_hakanovic/testiranje_v1.webp) |
| V2 | 21 | [63/63](dodatak_izvjestaju/ajnur_hakanovic/testiranje_v2.webp) |
| V3 | 21 | [84/84](dodatak_izvjestaju/ajnur_hakanovic/testiranje_v3.webp) |
| V4 | 21 | 105/105 |

**Screenshot završnog regresijskog testiranja (105/105):**

![Završno testiranje](dodatak_izvjestaju/ajnur_hakanovic/testiranje_final.webp)

**Screenshot Code Coverage rezultata glavnih produkcijskih metoda:**

![Code Coverage za V0–V4](dodatak_izvjestaju/ajnur_hakanovic/code_coverage.webp)

Na završnom prikazu svih pet glavnih metoda ima 100% line coverage; u odabranom regresijskom skupu prošlo je 105 od 105 testnih slučajeva. Uspješni testovi daju dokaz očuvanja očekivanog ponašanja za testirane ulaze, ne dokaz potpune funkcionalne ekvivalencije za sve moguće ulaze.

---

## 3. Code Tuning (Optimizacija performansi)

**Alati:** BenchmarkDotNet v0.15.8 (`MemoryDiagnoser`, Release, .NET 8.0.34, 5 warmup i 15 mjernih iteracija); Microsoft Entity Framework Core InMemory 8.0.26; Visual Studio Code Metrics.

**Git commit hash sa implementiranim benchmarkom:** `1a141c29869737bf90beb505acbf47a88f6da285`

Benchmark projekat: `Projekat/TimeForPill.ReminderBenchmarks/SendDueReminderEmailsBenchmarks.cs`. U kontrolisanom okruženju koristi se Windows 11, AMD Ryzen 7 7445HS (6 fizičkih i 12 logičkih jezgri). Prije svake iteracije priprema se 400 nezavisnih scenarija s po 40 doza (30 za obradu, 5 budućih i 5 s već poslanim podsjetnikom); za svaku obradu očekuje se 20 simuliranih emailova i ukupno 30 označenih doza, što se provjerava u `IterationCleanup`. `OperationsPerInvoke = RunsPerIteration` i `RunsPerIteration = 400` daju 6.000 planiranih mjerenih izvršavanja po verziji (15 × 400), uz odvojeno zagrijavanje. `Mean` je vrijeme po operaciji, a `Allocated` upravljana alocirana memorija po operaciji, ne ukupna potrošnja procesa. Ovi rezultati predstavljaju InMemory okruženje i simulirano slanje emaila, a ne mjerenje produkcijskog SQL Servera ili SMTP mrežne komunikacije.

Pokretanje iz korijena repozitorija:

```powershell
dotnet build Projekat/TimeForPill.ReminderBenchmarks -c Release
dotnet run -c Release --project Projekat/TimeForPill.ReminderBenchmarks
```

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Tehnike se primjenjuju kumulativno. Svaka verzija zadržava prethodne optimizacije i ima zasebnu metodu prema zahtjevu projektnog zadatka.

| Faza / Tehnika tuninga | Git commit hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja (µs) | Alocirana memorija (KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline – `SendDueReminderEmailsAsync()`** | `2111ef9888a3b764d5e9fd490be607fcdd99c2ed` | Početna implementacija; benchmark infrastruktura u C1b. | 486,3 | 369,10 | 16 | 47 |
| **1. Predalokacija kapaciteta liste – `SendDueReminderEmailsAsync1()`** | `9e0cad3a194ebcc9858a92d21949548f004d0d50` | `emailJobs` dobija unaprijed poznatu gornju granicu kapaciteta `reminders.Count` radi smanjenja proširenja liste. | 467,5 | 368,48 | 16 | 47 |
| **2. Kompajlirani LINQ upit – `SendDueReminderEmailsAsync2()`** | `f0f1739a7fa2a27d9c5feb914cef4ac35f490c8b` | Uz V1, koristi se `EF.CompileAsyncQuery()` za ponovljeno izvršavanje parametrizovanog upita i asinhrono prikupljanje rezultata. | 393,8 | 349,12 | 12 | 50 |
| **3. Precomputation – `SendDueReminderEmailsAsync3()`** | `e8bd0a8a02fbe91407ad717c61fd1f59c0386fb1` | Uz V1 i V2, nepromjenjivi HTML link `ReminderLoginLinkHtml` priprema se jednom i koristi u `BuildDoseReminderBody3()`. | 394,5 | 348,80 | 12 | 50 |

Vrijednosti u prethodnoj tabeli zabilježene su nakon svake pojedinačne faze. Za poređenje poboljšanja koriste se mjerenja iz istog pokretanja benchmarka, jer se ponovljena mjerenja početne metode međusobno razlikuju.

**Dokazi mjerenja i primijenjenih tehnika:**

* Baseline (nakon podešavanja benchmarka):

  ![Baseline benchmark](dodatak_izvjestaju/ajnur_hakanovic/benchmark_baseline.webp)

* V1 – prealokacija kapaciteta liste:

  ![Benchmark V0 i V1](dodatak_izvjestaju/ajnur_hakanovic/benchmark_v1.png)

  [Code Metrics V0 i V1](dodatak_izvjestaju/ajnur_hakanovic/metrike_v1.webp)

* V2 – kompajlirani upit:

  ![Benchmark V0–V2](dodatak_izvjestaju/ajnur_hakanovic/benchmark_v2.webp)

  [Code Metrics V0–V2 i izdvojeni upit](dodatak_izvjestaju/ajnur_hakanovic/metrike_v2.webp)

* V3 – prethodno izračunavanje nepromjenjivog HTML linka:

  ![Benchmark V0–V3](dodatak_izvjestaju/ajnur_hakanovic/benchmark_v3.webp)

  [Code Metrics V0–V3 i statički HTML link](dodatak_izvjestaju/ajnur_hakanovic/metrike_v3.webp)

**Obrazloženje implementiranih tehnika:**

1. Predalokacija: `new List<DoseReminderEmail>(reminders.Count)` izbjegava ponovljeno proširenje liste kada se priprema veći broj emailova. Veličina je kapacitet, a ne broj elemenata; doze bez emaila i dalje se ne dodaju.
2. Kompajlirani upit: `DueReminderQuery` čuva delegat, a ne rezultate prethodnog upita, prima `DbContext` i vremenske granice pri svakom pozivu i zadržava originalno filtriranje, `OrderBy` i `Take(25)`. EF Core već ima interni keš običnih upita; eksplicitno kompajliranje izbjegava dio troška pripreme/pronalaska upita. Rezultati se najprije materijalizuju pomoću `await foreach`, kao i ranije prije obrade; praćenje entiteta ostaje zadržano radi spremanja promjena.
3. Precomputation: HTML link za prijavu zavisi od konstante `EmailSettings.PublicAppUrl`. Statičko `readonly` polje sadrži pripremljeni HTML fragment, pa se isti link ne kodira i ne sastavlja za svaku poruku; HTML kodiranje promjenjivog naziva lijeka ostaje prisutno. Ne keširaju se podaci pacijenta niti sadržaj cijele poruke.

**Zajedničko mjerenje nakon treće tehnike (C4):**

| Verzija | Mean (µs) | Error (µs) | StdDev (µs) | Ratio | Allocated (KB) | Alloc Ratio |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| V0 – Baseline | 474,6 | 11,84 | 11,08 | 1,00 | 368,86 | 1,00 |
| V1 – Tuning1 | 471,8 | 15,58 | 14,58 | 0,99 | 368,65 | 1,00 |
| V2 – Tuning2 | 397,1 | 6,93 | 6,14 | 0,84 | 349,12 | 0,95 |
| V3 – Tuning3 | 394,5 | 9,36 | 7,30 | 0,83 | 348,80 | 0,95 |

Procentualna razlika računa se kao $(M_{staro}-M_{novo})/M_{staro}\cdot100\%$.

| Tehnika | Smanjenje Mean u odnosu na prethodnu verziju | Smanjenje Allocated u odnosu na prethodnu verziju |
| :--- | ---: | ---: |
| V1 prema V0 | 0,59% | 0,06% |
| V2 prema V1 | 15,83% | 5,30% |
| V3 prema V2 | 0,65% | 0,09% |
| **V3 prema V0** | **16,88%** | **5,44%** |

BenchmarkDotNet je u ovom pokretanju uklonio jednu ekstremnu vrijednost za V2 i tri za V3; male razlike u Mean za V1 i V3 ne treba tumačiti kao pouzdano ubrzanje bez dodatnih mjerenja.

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `e8bd0a8a02fbe91407ad717c61fd1f59c0386fb1`

**Kratka analiza (maksimalno 4 rečenice):** Najveći učinak pokazala je druga tehnika, koja smanjuje trošak pripreme LINQ upita i u zajedničkom mjerenju smanjuje Mean s 471,8 na 397,1 µs. Predalokacija liste i prethodno izračunavanje linka pokazuju male uštede memorije, dok njihove razlike u vremenu nisu dovoljno veće od varijabilnosti da bi se smatrale dokazanim ubrzanjem. Zajedno, V3 u odnosu na V0 u C4 pokretanju ima 16,88% kraće izmjereno vrijeme i 5,44% manje alocirane memorije. McCabe glavne metode smanjio se sa 16 na 12, a MI porastao sa 47 na 50, pri čemu su odluke LINQ predikata premještene u izdvojeni `DueReminderQuery` (CC 5, MI 61), a nisu eliminisane.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `57284096c834d9e2cc4ad46274284e1363858e6e`

### 4.1. Pregled refaktoring koraka po checklisti

Refaktoring je izveden nad V3, uz očuvanje sve tri tehnike Code Tuninga i prethodnih verzija radi uporedne analize. Stavke su povezane s dostavljenim predavanjem **Predavanje 8-1**, slajdovi 18–19 (Data Level), 21–23 (Statement Level), 24 (Routine Level) i 29 (Refactoring Safely).

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Replace Magic Numbers with Named Constants | Data Level Refactorings: *Replace a magic number with a named constant* | Uvedene konstante `ReminderMinutesBeforeDose`, `MaxHoursSinceOriginalDoseTime` i `MaxDosesPerReminderBatch` (5, 1 i 25). |
| **2.** | Rename Variable | Data Level Refactorings: *Rename a variable with a clearer or more informative name* | Opisni nazivi novih vremenskih varijabli `currentTime`, `latestDoseTimeForReminder`, `originalDoseTimeCutoff` i `correctReminderTime`. |
| **3.** | Extract Method | Routine Level Refactorings: *Extract a routine* | Dohvaćanje odabranih doza izdvojeno u `GetDosesDueForReminderAsync()`. |
| **4.** | Extract Method | Routine Level Refactorings: *Extract a routine* | Ispravljanje vremena podsjetnika izdvojeno u `CorrectReminderTimeIfNeeded()`. |
| **5.** | Extract Method | Routine Level Refactorings: *Extract a routine* | Rezolucija naziva lijeka/terapije izdvojena u `GetMedicineNameForReminder()`. |
| **6.** | Extract Method | Routine Level Refactorings: *Extract a routine* | Kreiranje email posla i obrada nepostojećeg emaila izdvojeni u `CreateReminderEmailJobOrMarkProcessed()`. |
| **7.** | Introduce Intermediate Variable | Data Level Refactorings: *Introduce an intermediate variable* | Lokalna varijabla `terapija` smanjuje ponovljeno pristupanje objektu i jasnije izražava namjenu. |
| **8.** | Guard Clause (rani povratak) | Statement Level Refactorings: *Return as soon as you know the answer instead of assigning a return value within nested if-then-else statements* | Ako email nije dostupan, doza se označava kao obrađena i pomoćna metoda vraća `null`, čuvajući smisao originalnog `continue`; ovo je primjena principa ranog izlaska, ne uklanjanje postojećeg ugniježđenog `else`. |
| **9.** | Extract Method | Routine Level Refactorings: *Extract a routine* | Iteracija i priprema liste email poslova izdvojeni u `PrepareReminderEmailJobs()`. |
| **10.** | Separate Query from Modification | Routine Level Refactorings: *Separate query operations from modification operations* | Dohvat doza odvojen od korekcije vremena, označavanja i pripreme poslova; glavna metoda koordinira redoslijed. |

**Finalna glavna metoda:**

```csharp
public async Task SendDueReminderEmailsAsync4()
{
    var reminders =
        await GetDosesDueForReminderAsync(DateTime.Now);

    var emailJobs =
        PrepareReminderEmailJobs(reminders);

    await SendDoseReminderEmailsAsync(emailJobs);

    await _context.SaveChangesAsync();
}
```

Za glavnu metodu bez eksplicitnih odluka, na nivou poziva pomoćnih metoda, kontrolni graf ima 6 čvorova, 5 grana i jednu povezanu komponentu: $V(G)=5-6+2=1$. Interna grananja pomoćnih metoda i dalje postoje. Čuvanje prethodnih verzija u Gitu i ponovno izvršavanje istog skupa testova predstavljaju primjenu principa sigurnog refaktoringa iz predavanja 8-1 (slajd 29).

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (V3) | Poslije Refaktoringa (V4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 12 | 1 | −11 |
| **Broj linija izvornog koda (LOC)** | 59 | 13 | −46 |
| **Indeks održavanja (MI)** | 50 | 74 | +24 |
| **Class Coupling** | 14 | 9 | −5 |
| **Izvršive linije koda** | 20 | 4 | −16 |

Za poređenje LOC koristi se završni zajednički Code Metrics screenshot svih verzija, gdje V3 ima 59 linija (raniji screenshot V3 prikazuje 56). CC, MI, Coupling i izvršive linije V3 ostali su isti; različite vrijednosti LOC u odvojenim screenshotovima nisu tretirane kao dokaz dodatne optimizacije.

**Metrike svih verzija (završni zajednički prikaz):**

| Verzija | McCabe | MI | Class Coupling | LOC | Izvršive linije |
| :--- | ---: | ---: | ---: | ---: | ---: |
| V0 | 16 | 47 | 22 | 51 | 22 |
| V1 | 16 | 47 | 22 | 52 | 22 |
| V2 | 12 | 50 | 14 | 59 | 20 |
| V3 | 12 | 50 | 14 | 59 | 20 |
| **V4** | **1** | **74** | **9** | **13** | **4** |

**Metrike izdvojenih pomoćnih metoda:**

| Metoda | McCabe | MI | Class Coupling | LOC | Izvršive linije |
| :--- | ---: | ---: | ---: | ---: | ---: |
| `GetDosesDueForReminderAsync` | 2 | 68 | 7 | 27 | 6 |
| `CorrectReminderTimeIfNeeded` | 2 | 77 | 2 | 15 | 3 |
| `GetMedicineNameForReminder` | 6 | 88 | 2 | 9 | 1 |
| `CreateReminderEmailJobOrMarkProcessed` | 4 | 65 | 5 | 25 | 7 |
| `PrepareReminderEmailJobs` | 3 | 68 | 4 | 24 | 7 |

**Screenshot finalnog stanja Code Metrics alata:**

![Metrike nakon refaktoringa](dodatak_izvjestaju/ajnur_hakanovic/metrike_refaktoring.webp)

Sve izdvojene pomoćne metode imaju CC između 2 i 6 i MI između 65 i 88. Smanjenje CC, LOC i coupling glavne metode ne znači da je uklonjena ukupna logika ili da je smanjena ukupna količina koda: određene odgovornosti i grananja su raspoređeni u pomoćne metode i ranije izdvojeni kompajlirani upit. Zbir metrika pojedinačnih članova nije McCabe metrika jednog kontrolnog grafa.

**Završno zajedničko mjerenje V0–V4:**

| Verzija | Mean (µs) | Error (µs) | StdDev (µs) | Ratio | RatioSD | Gen0 | Allocated (KB) | Alloc Ratio |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| V0 – Baseline | 483,6 | 12,75 | 11,93 | 1,00 | 0,03 | 2,5000 | 368,79 | 1,00 |
| V1 – Tuning1 | 489,8 | 13,66 | 12,78 | 1,01 | 0,03 | 2,5000 | 368,60 | 1,00 |
| V2 – Tuning2 | 406,0 | 6,51 | 6,09 | 0,84 | 0,02 | 2,5000 | 349,12 | 0,95 |
| V3 – Tuning3 | 407,8 | 7,46 | 6,98 | 0,84 | 0,02 | 2,5000 | 348,80 | 0,95 |
| **V4 – Refactored** | **404,9** | 9,08 | 8,50 | 0,84 | 0,03 | 2,5000 | **348,91** | 0,95 |

![Završni benchmark V0–V4](dodatak_izvjestaju/ajnur_hakanovic/benchmark_final.webp)

U odnosu na baseline iz istog pokretanja, finalna metoda ima 16,27% kraće izmjereno vrijeme i 5,39% manje alocirane memorije. V4 u odnosu na V3 ima 0,71% kraće izmjereno vrijeme i 0,03% veću alokaciju; tako male razlike ne daju osnov za zaključak o stvarnom ubrzanju ili regresiji. Na završnom prikazu V1 je neznatno sporija od V0, a V3 neznatno sporija od V2, što dodatno potvrđuje da su njihova vremenska poboljšanja mala u odnosu na šum mjerenja. Završni screenshot prikazuje tabelu rezultata i naslov `Warnings`, ali ne i sadržaj eventualnih upozorenja ispod tabele.

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Refaktoring je glavnu metodu razdvojio na pregledne logičke cjeline, čime je McCabe smanjen sa 12 na 1, MI povećan sa 50 na 74, a LOC glavne metode sa 59 na 13. Odluke nisu u potpunosti uklonjene, nego su raspoređene u pomoćne metode s CC od 2 do 6, dok 105/105 uspješnih regresijskih testova i 100% pokrivenost linija glavnih metoda potvrđuju očekivano ponašanje u testiranim scenarijima. Završna metoda V4 zadržava postignute performanse V3 u kontrolisanom benchmark okruženju (404,9 naspram 407,8 µs i 348,91 naspram 348,80 KB), uz značajno bolju strukturu glavne metode.

**Napomena o integraciji:** V0–V4 su zadržane kao zasebne verzije radi reprodukcije testova i poređenja performansi; završni izvještaj ne tvrdi da su postojeći produkcijski pozivi preusmjereni na V4. Radni commitovi su evidentirani na individualnoj grani `projekat2Ajnur`; prema zahtjevu projektnog zadatka tim treba objediniti individualne izvještaje i izmjene na grani `projekat-2`.
