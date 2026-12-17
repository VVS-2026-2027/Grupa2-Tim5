
# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Rejhan Goralija
* **Broj indeksa:** 19739
* **Tim / Grupa:** Grupa 2 – Tim 5
* **Analizirana metoda:** `DoseWorkflowService.QueueContactNotificationIfNeeded()`

---

## 0. Proširenje metode

Proširenje metode nije bilo potrebno jer početna ciklomatska kompleksnost iznosi 13, odnosno 7 prema pojednostavljenom kontrolnom grafu bez prikaza zasebnih grananja operatora uslovnog pristupa (`?.`).

Aplikacija se uspješno kompajlira korištenjem .NET 8 SDK-a.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `32ba15e`

**Početni commit ponovne realizacije:** `d5bbec0`

Identičnost sadržaja izvornog koda u navedenim commitovima potvrđena je komandom `git diff --stat 32ba15e d5bbec0`.

Prije ponovne realizacije projekta izvršeno je kompajliranje aplikacije i pokretanje svih postojećih testova u Release konfiguraciji na Windows 11.

| Parametar | Rezultat |
| :--- | :---: |
| Kompajliranje | Uspješno |
| Ukupan broj testova | 136 |
| Uspješni testovi | 136 |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 13 | 13 | Identično nakon uključivanja šest operatora uslovnog pristupa |
| **Broj linija koda (LOC)** | - | 43 | Broj izvršnih linija: 14 |
| **Indeks održavanja (MI)** | - | 55 | - |
| **Dubina nasljeđivanja / Coupling** | - | N/P / 11 | Dubina nasljeđivanja nije primjenjiva na pojedinačnu metodu |

Ručni proračun ciklomatske kompleksnosti:

| Kontrolna struktura | Doprinos |
| :--- | :---: |
| Početna kompleksnost | 1 |
| Četiri `if` iskaza | 4 |
| Logički operator OR | 1 |
| `foreach` petlja | 1 |
| Šest operatora uslovnog pristupa `?.` | 6 |
| **Ukupno** | **13** |

$$
V(G)=1+4+1+1+6=13
$$

Pojednostavljeni kontrolni graf sadrži 14 čvorova i 19 grana:

$$
V(G)=E-N+2P=19-14+2=7
$$

Prošireni kontrolni graf sadrži 29 čvorova i 40 grana:

$$
V(G)=E-N+2P=40-29+2=13
$$

Gdje je:

- E – broj grana kontrolnog grafa;
- N – broj čvorova kontrolnog grafa;
- P – broj povezanih komponenti.

### 1.2. Kontrolni graf i IDE Code Metrics

* **Rukom nacrtan kontrolni graf (CFG):**

![Rukom nacrtani kontrolni graf](../../dodatak_izvjestaju/RejhanGoralija/KontrolniGraf_Rucni_RejhanGoralija.webp)

*Slika 1. Rukom nacrtani prošireni kontrolni graf metode.*

* **Pojednostavljeni digitalni kontrolni graf:**

![Pojednostavljeni kontrolni graf](../../dodatak_izvjestaju/RejhanGoralija/KontrolniGraf_RejhanGoralija.png)

*Slika 2. Pojednostavljeni kontrolni graf kompleksnosti 7.*

* **Prošireni digitalni kontrolni graf:**

![Prošireni kontrolni graf](../../dodatak_izvjestaju/RejhanGoralija/KontrolniGraf_Prosireni_RejhanGoralija.png)

*Slika 3. Prošireni kontrolni graf kompleksnosti 13.*

* **Screenshot IDE Code Metrics alata:**

![Code Metrics prije izmjena](../../dodatak_izvjestaju/RejhanGoralija/CodeMetrics_Prije_RejhanGoralija.png)

*Slika 4. Rezultati ranije izvršene automatske analize originalne metode u Visual Studiju, prije optimizacije.*

Sadržaj metode pri ponovnoj realizaciji identičan je prethodno analiziranoj originalnoj implementaciji.

* **Raspisane putanje u kontrolom grafu:**

Putanje su raspisane prema numeraciji proširenog kontrolnog grafa.

Oznaka A predstavlja zajednički početni dio putanje:

`A = 1 → 2 → 3 → 4 → 5 → 6`

Oznaka L predstavlja ponavljanje čvorova `15 → 14` ukupno n puta, gdje je n broj iteracija petlje, n = 3k, k ≥ 1.

| Putanja | Čvorovi kontrolnog grafa | Uslov |
| :--- | :--- | :--- |
| P1 | 1 → 2 → 29 | Prazna kolekcija |
| P2 | 1 → 2 → 3 → 29 | Broj doza nije djeljiv sa tri |
| P3 | 1 → 2 → 3 → 4 → 5 → 29 | Posljednja doza već označena |
| P4 | A → 7 → 9 → 10 → 13 → 14 → L → 29 | Terapija ne postoji |
| P5 | A → 8 → 9 → 10 → 13 → 14 → L → 29 | Pacijent ne postoji |
| P6 | A → 8 → 9 → 11 → 10 → 13 → 14 → L → 29 | Kontakt osoba ne postoji |
| P7 | A → 8 → 9 → 11 → 12 → 13 → 14 → L → 29 | Email nedostaje |
| P8 | A → 8 → 9 → 11 → 12 → 13 → 16 → 18 → 19 → 21 → 22 → 23 → 25 → 27 → 28 → 29 | Validni podaci i dostupno ime |
| P9 | A → 8 → 9 → 11 → 12 → 13 → 16 → 18 → 19 → 21 → 22 → 23 → 24 → 25 → 27 → 28 → 29 | Validan email, ali prazno ime |

Grane `16 → 17`, `19 → 20` i `25 → 26` nisu izvodljive uz pretpostavku nepromijenjenih ulaznih objekata, jer nedostajuća terapija ili pacijent prethodno uzrokuju izlazak iz metode.

Zbog petlje nije moguće konačno nabrojati sve konkretne putanje, pa su prikazane porodice izvodljivih putanja P1–P9.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** Ciklomatska kompleksnost od 13 ukazuje na potrebu za testiranjem većeg broja grananja i putanja. Indeks održavanja od 55 i Class Coupling od 11 ukazuju na prostor za poboljšanje organizacije i održivosti metode. Identificirane su tri redundantne provjere koje predstavljaju priliku za optimizaciju.


---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `0abde1cbaa7fe352eb87d1888b0fdd9f913f6218`

White-box testiranje implementirano je korištenjem MSTest okvira u klasi `DoseWorkflowWhiteBoxTests`.

[Izvorni kod implementiranih testova](../../Projekat/TimeForPill.Tests/DoseWorkflowWhiteBoxTests.cs)

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | Ostvarena pokrivenost svih izvršnih linija metode. | `ValidStreak_QueuesCorrectNotification`, `MissingEmail_MarksAllDoses`, `MissingPatientName_UsesFallbackName` |
| **Branch (Decision) coverage** | Da | Izmjereno 87,5% pokrivenosti grana; tri grane analizirane su kao neizvodljive. | TC-01 do TC-10 |
| **Condition coverage** | Da | Provjerene istinite i neistinite vrijednosti pojedinačnih uslova. | `EmptyStreak_DoesNotQueueNotification`, `NonMultipleOfThree_DoesNotQueueNotification`, `ValidStreak_QueuesCorrectNotification` |
| **MCDC coverage** | Da | Analiziran nezavisan utjecaj pojedinačnih uslova složene OR odluke, uz uvažavanje short-circuit evaluacije. | `EmptyStreak_DoesNotQueueNotification`, `NonMultipleOfThree_DoesNotQueueNotification`, `ValidStreak_QueuesCorrectNotification` |
| **Loop coverage** | Da | Testirano za 3, 6, 9 i 30 iteracija, kao i slučaj zaobilaženja petlje. | `MissingEmail_LoopMarksEveryDose`, `EmptyStreak_DoesNotQueueNotification` |
| **Data flow coverage** | Da | Ručno analizirane i testirane karakteristične definition-use veze. | `ValidStreak_QueuesCorrectNotification`, `MissingEmail_MarksAllDoses`, `MissingPatientName_UsesFallbackName`, `MissingPatientId_QueuesNotification`, `QueuedNotification_PreservesDoseList` |
| **Path coverage** | Da | Obuhvaćene porodice izvodljivih putanja P1–P9. Potpuna pokrivenost svih konkretnih putanja nije moguća zbog petlje. | TC-01 do TC-14 |

#### Condition i MC/DC analiza

Analizirani složeni uslov:

```csharp
missedCount <= 0 || missedCount % 3 != 0
```

Pojedinačni uslovi:

- A: `missedCount <= 0`
- B: `missedCount % 3 != 0`
- D: `A || B`

| Broj doza | A | B (logička vrijednost) | D | Test |
| :---: | :---: | :---: | :---: | :--- |
| 0 | True | False* | True | TC-01 |
| 1 | False | True | True | TC-02 |
| 3 | False | False | False | TC-04 |

\* Uslov B se pri izvršavanju ne evaluira kada je A istinit zbog short-circuit ponašanja operatora `||`.

Poređenjem ulaza 0 i 3 analiziran je nezavisan logički utjecaj uslova A, dok je poređenjem ulaza 1 i 3 potvrđen nezavisan utjecaj uslova B na rezultat odluke.

MC/DC pokrivenost analizirana je ručno i nije zasebno izmjerena alatom za pokrivenost.

#### Loop coverage

| Broj iteracija | Očekivano ponašanje | Rezultat |
| :---: | :--- | :---: |
| 0 | Petlja se ne izvršava | Uspješno |
| 1 | Nije izvodljivo zbog prethodne provjere | N/P |
| 2 | Nije izvodljivo zbog prethodne provjere | N/P |
| 3 | Označene sve tri doze | Uspješno |
| 6 | Označeno svih šest doza | Uspješno |
| 9 | Označeno svih devet doza | Uspješno |
| 30 | Označeno svih trideset doza | Uspješno |

Minimalan broj iteracija pri ulasku u petlju iznosi tri, jer metoda prethodno zahtijeva pozitivan broj doza djeljiv sa tri.

#### Data flow coverage

| Podatak | Definicija | Upotreba | Test |
| :--- | :--- | :--- | :--- |
| `missedCount` | Broj elemenata kolekcije | Provjera uslova i formiranje obavijesti | TC-01, TC-02, TC-04 |
| Kontakt email | Dohvatanje email adrese | Provjera dostupnosti i kreiranje obavijesti | TC-04, TC-05 |
| Ime pacijenta | Formiranje imena i prezimena | Zamjensko ime i sadržaj obavijesti | TC-10, TC-11 |
| Oznaka obavještavanja | Postojeće stanje doze | Provjera i ažuriranje oznake | TC-03, TC-06, TC-12 |
| ID pacijenta | Dohvatanje identifikatora | Kreiranje obavijesti | TC-04, TC-13 |
| Kolekcija doza | Ulazna kolekcija | Kreiranje nezavisne kopije | TC-14 |

Analiza definition-use veza izvedena je ručno, bez posebnog alata za automatsko mjerenje data flow pokrivenosti.

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Grana / putanja CFG-a |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `EmptyStreak_DoesNotQueueNotification` | 0 doza | Ne kreira se obavijest | P1 |
| **TC-02** | `NonMultipleOfThree_DoesNotQueueNotification` | 1, 2, 4, 5 ili 7 doza | Ne kreira se obavijest | P2 |
| **TC-03** | `AlreadyNotified_DoesNotQueueDuplicate` | 3 doze, posljednja već označena | Ne kreira se duplikat obavijesti | P3 |
| **TC-04** | `ValidStreak_QueuesCorrectNotification` | 3, 6 ili 9 doza i validni podaci | Kreira se jedna ispravna obavijest, doze ostaju neoznačene i kolekcija se kopira | P8 |
| **TC-05** | `MissingEmail_MarksAllDoses` | 3 doze, email null, prazan ili whitespace | Označavaju se sve doze bez kreiranja obavijesti | P7 |
| **TC-06** | `MissingEmail_LoopMarksEveryDose` | 3, 6, 9 ili 30 doza, nedostaje email | Svaka doza se označava | P7, petlja L |
| **TC-07** | `MissingTherapy_MarksAllDoses` | Posljednja doza nema terapiju | Označavaju se sve doze bez obavijesti | P4 |
| **TC-08** | `MissingPatient_MarksAllDoses` | Terapija nema pacijenta | Označavaju se sve doze bez obavijesti | P5 |
| **TC-09** | `MissingContact_MarksAllDoses` | Pacijent nema kontakt osobu | Označavaju se sve doze bez obavijesti | P6 |
| **TC-10** | `MissingPatientName_UsesFallbackName` | Nedostaju ime i prezime ili su prazni | Koristi se zamjensko ime „Pacijent“ | P9 |
| **TC-11** | `PartialPatientName_UsesAvailableName` | Dostupno samo ime ili prezime | Koristi se dostupni dio imena | P8 |
| **TC-12** | `EarlierDoseNotified_StillQueuesNotification` | 6 doza, ranija označena, posljednja nije označena | Kreira se jedna obavijest | P8 |
| **TC-13** | `MissingPatientId_QueuesNotification` | Validan kontakt, ID pacijenta null | Kreira se obavijest sa null identifikatorom | P8, čvor 27 |
| **TC-14** | `QueuedNotification_PreservesDoseList` | 3 doze, ulazna kolekcija se naknadno prazni | Obavijest zadržava originalne tri doze | P8, čvor 28 |

Putanje P1–P9 definirane su u sekciji 1.2 i koriste numeraciju proširenog kontrolnog grafa.

Implementirano je 14 unit test metoda koje, uključujući parametrizirane testove, predstavljaju ukupno 28 testnih slučajeva.

### 2.3. Dokaz izvršavanja i pokrivenosti

**Rezultati ponovljenog izvršavanja testova:**

| Parametar | Rezultat |
| :--- | :---: |
| White-box testni slučajevi | 28 |
| Uspješni white-box testovi | 28 |
| Ukupan broj testova projekta | 164 |
| Uspješni testovi projekta | 164 |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |
| Line Coverage analizirane metode | 100% |
| Branch Coverage analizirane metode | 87,5% |

Testovi su ponovljeni korištenjem .NET 8 SDK-a u Release konfiguraciji.

```bash
dotnet test Projekat/TimeForPill.Tests/TimeForPill.Tests.csproj -c Release
```

Za mjerenje pokrivenosti korišten je XPlat Code Coverage (Coverlet).

**Screenshot Test Runner-a – white-box testovi:**

![White-box testovi](../../dodatak_izvjestaju/RejhanGoralija/WhiteBoxTestovi_RejhanGoralija.png)

*Slika 5. Rezultati prethodnog izvršavanja white-box testova.*

**Screenshot Test Runner-a – svi testovi projekta:**

![Svi testovi projekta](../../dodatak_izvjestaju/RejhanGoralija/SviTestovi_RejhanGoralija.png)

*Slika 6. Rezultati prethodnog izvršavanja svih testova.*

**Screenshot Code Coverage alata:**

![Code Coverage](../../dodatak_izvjestaju/RejhanGoralija/CodeCoverage_RejhanGoralija.png)

*Slika 7. Pokrivenost analizirane metode prije optimizacije.*

**Izvještaj pokrivenosti iz ponovljenog mjerenja:**

[Preuzimanje Cobertura XML izvještaja](../../dodatak_izvjestaju/RejhanGoralija/Coverage_WhiteBox_RejhanGoralija.cobertura.xml)

Iz XML izvještaja za metodu `QueueContactNotificationIfNeeded` potvrđene su vrijednosti:

- `line-rate = 1`
- `branch-rate = 0.875`

Pokrivenost grana iznosi 87,5%, zbog redundantnih provjera koje odgovaraju granama 16 → 17, 19 → 20 i 25 → 26 proširenog kontrolnog grafa.

Navedene grane nisu izvodljive uz pretpostavku nepromijenjenih ulaznih objekata, jer prethodne provjere uzrokuju završetak izvršavanja metode kada nedostaju potrebni podaci.

Ručnom analizom utvrđeno je da su obuhvaćene sve identificirane izvodljive grane i porodice putanja, dok automatski izmjerena pokrivenost grana ostaje 87,5%.


---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`.

Mjerenja su izvršena u Release konfiguraciji korištenjem MSTest okvira i .NET 8 SDK-a na operativnom sistemu Windows 11.

Za svako mjerenje korišteno je:

- 10.000 poziva za zagrijavanje.
- 100.000 mjerenih poziva metode.
- Pet ponavljanja.
- Tri scenarija: 3, 30 i 300 propuštenih doza.
- Medijan vremena izvršavanja i alocirane memorije.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Rezultati vremena i memorije prikazani su redom za scenarije sa 3, 30 i 300 propuštenih doza, za ukupno 100.000 poziva metode.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja (ms) | Alocirana memorija (B) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `b9f3169` | Početna implementacija metode bez optimizacija. | 29,166 / 30,454 / 52,704 | 40000536 / 61601072 / 277600536 | 13 | 55 |
| **1. Eliminacija redundantnih provjera** | `de3d73e` | Uklonjene tri redundantne null provjere nakon provjere dostupnosti email adrese. | 39,613 / 16,030 / 34,442 | 40000536 / 61601072 / 277601072 | 10 | 55 |
| **2. Optimizacija pristupa podacima** | `5c2f28c` | Referenca na objekat terapije pohranjena je u lokalnu varijablu radi ponovnog korištenja. | 23,301 / 22,630 / 31,587 | 40000536 / 61601072 / 277601072 | 10 | 55 |
| **3. Optimizacija rada sa stringovima** | `0452184` | Uvedena je uslovna obrada imena i prezimena radi smanjenja nepotrebnih operacija spajanja stringova. | 36,102 / 50,932 / 36,269 | 40001072 / 64001072 / 277601072 | 12 | 52 |
| **4. Konačna optimizirana implementacija** | `e67b19b` | Zadržane su prve dvije optimizacije, dok je treća odbačena. | 31,380 / 34,160 / 34,198 | 40001072 / 61601072 / 277601072 | 10 | 55 |

Optimizacije su primjenjivane iterativno, pri čemu svaka naredna eksperimentalna verzija uključuje prethodne optimizacije.

#### Poređenje Code Metrics rezultata

| Metrika | Baseline | Optimizacija 1 | Optimizacija 2 | Optimizacija 3 | Konačna optimizacija |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Ciklomatska kompleksnost | 13 | 10 | 10 | 12 | 10 |
| Indeks održavanja | 55 | 55 | 55 | 52 | 55 |
| Lines of Source Code | 43 | 43 | 43 | 57 | 43 |
| Lines of Executable Code | 14 | 14 | 14 | 18 | 14 |
| Class Coupling | 11 | 11 | 11 | 11 | 11 |

Vrijednosti za pojedinačne optimizacije potvrđene su ponovljenim mjerenjem Code Metrics alatom nakon vraćanja odgovarajućih Git verzija metode.

#### Dokazi mjerenja – Baseline

[Novi tekstualni log mjerenja početne implementacije](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Baseline_RejhanGoralija.txt)

![Performanse prije optimizacije 1](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Prije_1_RejhanGoralija.png)

![Performanse prije optimizacije 2](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Prije_2_RejhanGoralija.png)

#### Dokazi mjerenja – Optimizacija 1

[Novi tekstualni log mjerenja prve optimizacije](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt1_RejhanGoralija.txt)

![Performanse prve optimizacije 1](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt1_1_RejhanGoralija.png)

![Performanse prve optimizacije 2](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt1_2_RejhanGoralija.png)

![Code Metrics prve optimizacije](../../dodatak_izvjestaju/RejhanGoralija/CodeMetrics_Opt1_RejhanGoralija.png)

#### Dokazi mjerenja – Optimizacija 2

[Novi tekstualni log mjerenja druge optimizacije](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt2_RejhanGoralija.txt)

![Performanse druge optimizacije 1](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt2_1_RejhanGoralija.png)

![Performanse druge optimizacije 2](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt2_2_RejhanGoralija.png)

![Code Metrics druge optimizacije](../../dodatak_izvjestaju/RejhanGoralija/CodeMetrics_Opt2_RejhanGoralija.png)

#### Dokazi mjerenja – Optimizacija 3

[Novi tekstualni log mjerenja treće optimizacije](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt3_RejhanGoralija.txt)

![Performanse treće optimizacije 1](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt3_1_RejhanGoralija.png)

![Performanse treće optimizacije 2](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt3_2_RejhanGoralija.png)

![Prethodno ponovljeno mjerenje treće optimizacije 1](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt3_Ponovljeno_1_RejhanGoralija.png)

![Prethodno ponovljeno mjerenje treće optimizacije 2](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Opt3_Ponovljeno_2_RejhanGoralija.png)

![Code Metrics treće optimizacije](../../dodatak_izvjestaju/RejhanGoralija/CodeMetrics_Opt3_RejhanGoralija.png)

#### Konačna optimizirana implementacija

Za konačnu implementaciju zadržane su prve dvije optimizacije zbog jednostavnijeg kontrolnog toka i povoljnijih rezultata u odnosu na treću eksperimentalnu verziju.

| Parametar | 3 doze | 30 doza | 300 doza |
| :--- | :---: | :---: | :---: |
| Početno vrijeme izvršavanja (ms) | 29,166 | 30,454 | 52,704 |
| Konačno vrijeme izvršavanja (ms) | 31,380 | 34,160 | 34,198 |
| Promjena vremena izvršavanja | +7,59% | +12,17% | -35,11% |
| Alocirana memorija nakon optimizacije (B) | 40001072 | 61601072 | 277601072 |

[Novi tekstualni log konačne optimizacije](../../dodatak_izvjestaju/RejhanGoralija/Performanse_KonacnaOptimizacija_RejhanGoralija.txt)

![Performanse nakon optimizacije 1](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Poslije_1_RejhanGoralija.png)

![Performanse nakon optimizacije 2](../../dodatak_izvjestaju/RejhanGoralija/Performanse_Poslije_2_RejhanGoralija.png)

![Prethodno mjerenje Code Metrics nakon optimizacije](../../dodatak_izvjestaju/RejhanGoralija/CodeMetrics_Poslije_RejhanGoralija.png)

![Code Coverage nakon optimizacije](../../dodatak_izvjestaju/RejhanGoralija/CodeCoverage_Poslije_RejhanGoralija.png)

![Svi testovi nakon optimizacije](../../dodatak_izvjestaju/RejhanGoralija/SviTestovi_NakonOptimizacije_RejhanGoralija.png)

Screenshotovi performansi predstavljaju dokaze prethodne realizacije, dok tekstualni logovi sadrže rezultate ponovljenih mjerenja korištenih u glavnim tabelama izvještaja.

Vrijednosti LOC u tabeli zasnovane su na novom mjerenju druge optimizacije, koje iznosi 43 linije; prethodna verzija imala je drugačije formatiranje.

#### Numerisane verzije analizirane metode

| Metoda | Implementacija | Git hash odgovarajuće faze |
| :--- | :--- | :---: |
| `QueueContactNotificationIfNeeded0()` | Originalna implementacija | `b9f3169` |
| `QueueContactNotificationIfNeeded1()` | Prva optimizacija | `de3d73e` |
| `QueueContactNotificationIfNeeded2()` | Prva i druga optimizacija | `5c2f28c` |
| `QueueContactNotificationIfNeeded3()` | Sve tri optimizacije | `0452184` |
| `QueueContactNotificationIfNeeded()` | Aktivna refaktorisana implementacija | `56f99c2` |

Numerisane verzije sačuvane su u konačnom izvornom kodu radi ponovljivosti mjerenja korištenjem varijable okruženja `DOSE_WORKFLOW_VARIANT`.

Sve četiri numerisane verzije i aktivna metoda uspješno su prošle po tri scenarija mjerenja performansi, što predstavlja ukupno 15 uspješnih izvršavanja parametriziranih scenarija.

[Izvorni kod analiziranih metoda](../../Projekat/TimeForPill/Services/DoseWorkflowService.cs)

[Izvorni kod testova performansi](../../Projekat/TimeForPill.Tests/DoseWorkflowPerformanceTests.cs)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `e67b19bfa73a508b3ab9b9d58f12e02f25250347`

**Kratka analiza (maksimalno 4 rečenice):** U završnom mjerenju prve dvije zadržane optimizacije ostvarile su smanjenje vremena izvršavanja od 35,11% za 300 doza, dok je za 3 i 30 doza zabilježeno povećanje vremena od 7,59% i 12,17%, uz praktično nepromijenjenu alociranu memoriju. Eliminacijom redundantnih provjera ciklomatska kompleksnost smanjena je sa 13 na 10, dok je indeks održavanja ostao 55. Treća optimizacija nije zadržana jer je pokazala lošije rezultate u odnosu na drugu optimizaciju, povećala ciklomatsku kompleksnost na 12 i smanjila indeks održavanja na 52. Zbog varijabilnosti ponovljenih mjerenja nije moguće zaključiti da je ubrzanje ostvareno za sve testirane scenarije niti ga isključivo pripisati promjenama implementacije.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `56f99c262ff417867e7f24b1c7736c8cdf42fac4`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level Refactorings – Extract a routine (slajdovi 24–25) | Petlja za označavanje propuštenih doza izdvojena je u pomoćnu metodu `MarkDosesAsNotified()`. |
| **2.** | Extract Method | Routine Level Refactorings – Extract a routine (slajdovi 24–25) | Formatiranje imena pacijenta i dodjela zamjenskog imena izdvojeni su u metodu `FormatPatientName()`. |
| **3.** | Extract Method | Routine Level Refactorings – Extract a routine (slajdovi 24–25) | Kreiranje objekta email obavijesti izdvojeno je u metodu `BuildContactNotification()`. |

Refaktoringom su izdvojene tri logičke cjeline iz glavne metode, pri čemu je primijenjena ista tehnika Extract Method na tri različita dijela implementacije.

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 10 | 8 | -2 |
| **Broj linija koda (LOC)** | 43 | 37 | -6 |
| **Indeks održavanja (MI)** | 55 | 59 | +4 |
| **Class Coupling** | 11 | 8 | -3 |
| **Broj izvršnih linija** | 14 | 10 | -4 |

Metrike se odnose na aktivnu metodu `QueueContactNotificationIfNeeded()`, a ne na kompletnu klasu sa dodatnim numerisanim verzijama.

Vrijednosti prije refaktoringa potvrđene su novim mjerenjem druge optimizacije, dok su vrijednosti nakon refaktoringa preuzete iz prethodno izvršenog mjerenja iste refaktorisane implementacije.

**Screenshot finalnog stanja Code Metrics alata:**

![Code Metrics nakon refaktoringa](../../dodatak_izvjestaju/RejhanGoralija/CodeMetrics_NakonRefaktoringa_RejhanGoralija.png)

#### Metrike izdvojenih pomoćnih metoda

| Metoda | McCabe | Indeks održavanja (MI) | Class Coupling |
| :--- | :---: | :---: | :---: |
| `MarkDosesAsNotified()` | 2 | 86 | 2 |
| `FormatPatientName()` | 2 | 75 | 1 |
| `BuildContactNotification()` | 1 | 88 | 7 |

#### Code Coverage nakon refaktoringa

![Code Coverage nakon refaktoringa](../../dodatak_izvjestaju/RejhanGoralija/CodeCoverage_NakonRefaktoringa_RejhanGoralija.png)

| Metoda | Line Coverage | Branch Coverage |
| :--- | :---: | :---: |
| `QueueContactNotificationIfNeeded()` | 100% | 100% |
| `MarkDosesAsNotified()` | 100% | 100% |
| `FormatPatientName()` | 100% | 100% |
| `BuildContactNotification()` | 100% | Nije primjenjivo |

Prikazane vrijednosti pokrivenosti predstavljaju rezultate prethodnog mjerenja iste aktivne refaktorisane implementacije i njenih pomoćnih metoda.

#### Performanse nakon refaktoringa

| Parametar | 3 doze | 30 doza | 300 doza |
| :--- | :---: | :---: | :---: |
| Vrijeme poslije Code Tuninga (ms) | 31,380 | 34,160 | 34,198 |
| Vrijeme poslije refaktoringa (ms) | 21,527 | 20,570 | 27,068 |
| Vrijeme po pozivu nakon refaktoringa (ns) | 215,27 | 205,70 | 270,68 |
| Alocirana memorija nakon refaktoringa (B) | 40000536 | 61601072 | 277601072 |

[Novi tekstualni log mjerenja nakon refaktoringa](../../dodatak_izvjestaju/RejhanGoralija/Performanse_NakonRefaktoringa_RejhanGoralija.txt)

![Performanse nakon refaktoringa 1](../../dodatak_izvjestaju/RejhanGoralija/Performanse_NakonRefaktoringa_1_RejhanGoralija.png)

![Performanse nakon refaktoringa 2](../../dodatak_izvjestaju/RejhanGoralija/Performanse_NakonRefaktoringa_2_RejhanGoralija.png)

#### Završno testiranje

![Svi testovi nakon refaktoringa](../../dodatak_izvjestaju/RejhanGoralija/SviTestovi_NakonRefaktoringa_RejhanGoralija.png)

| Parametar | Rezultat |
| :--- | :---: |
| Postojeći testovi projekta | 136 |
| Novi white-box testni slučajevi | 28 |
| Parametrizirani scenariji mjerenja performansi | 3 |
| **Ukupan broj testova** | **167** |
| **Uspješni testovi** | **167** |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |

Završno testiranje ponovljeno je i nakon vraćanja numerisanih verzija metode, pri čemu je svih 167 testova uspješno izvršeno.

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Primjenom tehnike Extract Method glavna metoda postala je kraća i čitljivija, uz smanjenje ciklomatske kompleksnosti sa 10 na 8, smanjenje broja linija koda sa 43 na 37 i povećanje indeksa održavanja sa 55 na 59. Dio kompleksnosti raspoređen je u tri pomoćne metode, dok su posljednja mjerenja pokazala kraće vrijeme izvršavanja u sva tri scenarija, uz ograničenje zbog ranije uočene varijabilnosti rezultata. Prethodno mjerenje pokrivenosti pokazalo je 100% pokrivenosti linija i svih primjenjivih grana aktivnih analiziranih metoda, a ponovljenim testiranjem potvrđeno je uspješno izvršavanje svih 167 testnih slučajeva.
