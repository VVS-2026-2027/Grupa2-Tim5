# Izvještaj - Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Elmas Hamidović
* **Broj indeksa:** 20059
* **Tim / Grupa:** Grupa 2/Tim 5
* **Analizirana metoda:** `PacijentController.GenerateExactDoseSchedule()` 

## 0. Proširenje metode

Originalna metoda `GenerateExactDoseSchedule` ima ciklomatsku složenost 5, što je ispod zahtijevanog minimuma od 7, pa je prije početka rada proširena s tri provjere ulaznih parametara. Provjerava se da `occupiedDoseTimes` nije `null` (u tom slučaju se tretira kao prazna lista, umjesto da LINQ baci nejasan izuzetak), da je `totalDoses` veći od nule (terapija bez doza nema smisla) i da je `intervalHours` veći od nule (nulti ili negativan interval daje besmislen raspored). Svaka provjera dodaje jednu tačku odlučivanja, pa složenost raste na 8. Za ispravne ulaze ponašanje metode je nepromijenjeno, a metoda se kompajlira. 

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** f903f7829d0b143289574ec9d62c4216c234ad96

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `8` | `8` | `[npr. Identično / Razlika zbog...]` |
| **Broj linija koda (LOC)** | - | `53` | - |
| **Indeks održavanja (MI)** | - | `50` | - |
| **Dubina nasljeđivanja / Coupling** | - | `1` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
  ![Kontrolni graf](dodatak_izvjestaju/elmas_hamidovic/20261218_211948.jpg)
* **Screenshot IDE Code Metrics alata:**
  ![Screenshot](dodatak_izvjestaju/elmas_hamidovic/slika.png)
* **Raspisane putanje u kontrolom grafu:** 

  | Putanja | Tok kroz graf | Napomena |
  | :---: | :--- | :--- |
  | **P1** | 1->3->5->7->8->9->11->13->15->8->16->17 | jedna doza, bez greške |
  | **P2** | 1->2->3->5->7->8->9->11->13->15->8->16->17 | `occupiedDoseTimes == null` |
  | **P3** | 1->3->4->17 | `totalDoses <= 0` |
  | **P4** | 1->3->5->6->17 | `intervalHours <= 0` |
  | **P5** | 1->3->5->7->8->9->11->12->17 | prva doza u zabranjenom vremenu |
  | **P6** | 1->3->5->7->8->9->11->13->14->17 | prva doza u punom terminu |
  | **P7** | 1->3->5->7->8->9->11->13->15->8->9->10->11->13->15->8->16->17 | dvije ili više doza |
  | **P8** | 1->3->5->7->8->16->17 | **neizvodljiva**: petlja bez iteracija je nemoguća jer validacija odbija `totalDoses <= 0` |
  | **P9** | 1->3->5->7->8->9->11->13->15->8->9->10->11->12->17 | druga doza u zabranjenom vremenu |
  | **P10** | 1->3->5->7->8->9->11->13->15->8->9->10->11->13->14->17 | druga doza u punom terminu |
 
  P1 do P7 su bazni skup izvodljivih nezavisnih putanja (osma, P8, je neizvodljiva), a P9 i P10 su dodane radi pokrivanja grešaka u kasnijim iteracijama petlje.

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** Ciklomatska složenost 8 je u prihvatljivoj granici do 10, ali zahtijeva najmanje 8 nezavisnih putanja, od kojih je jedna neizvodljiva, pa je metoda testabilna, ali već na granici jednostavnosti. Indeks održavanja 45 je u zelenoj zoni (iznad praga od 20), ali daleko od maksimuma od 100, jer metoda s 50 linija miješa više odgovornosti (validacija ulaza, gradnja mape zauzeća, računanje termina i provjere) i koristi LINQ lanac s lambdama. To ostavlja prostora za poboljšanje.

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `a93040e05ba028efa85c99f7dc8271de4460311d`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | TC-01, TC-03, TC-07, TC-08, TC-10, TC-12 (zajedno izvršavaju sve naredbe) |
| **Branch (Decision) coverage** | Da | / | TC-01 do TC-13 (svaka od 7 odluka ima true i false ishod) |
| **Condition coverage** | Da | Svi uslovi su atomarni , pa se poklapa s branch coverage | isti testovi kao za branch coverage |
| **MCDC coverage** | Ne | Nema složenih uslova, pa nema uslova koji nezavisno utiče na ishod odluke | / |
| **Loop coverage** | Da | Nula iteracija je neizvodljiva (validacija ulaza), pa se testiraju 1, 2 i više iteracija | TC-01 (1 iteracija), TC-10 (2), TC-11 (3) |
| **Data flow coverage** | Da | / | TC-02 (`occupiedDoseTimes`), TC-11 (`current`, `occupancy`, `currentOccupancy`), TC-09 |
| **Path coverage** | Da | Potpuna pokrivenost nije moguća (P8 neizvodljiva, a broj putanja ovisi o `totalDoses`), pa se pokriva bazni skup P1 do P7 i dodatno P9, P10 | TC-01 do TC-13 |


### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `Generate_JednaDoza_PraznaListaZauzetih_VracaJedanTermin` | prva 08:00, 1 doza, interval 8, prazna lista | `[08:00]` | P1: 1->3->5->7->8->9->11->13->15->8->16->17 |
| **TC-02** | `Generate_NullZauzeti_IstoKaoPrazna` | prva 08:00, 1 doza, interval 8, `null` | `[08:00]` | P2: 1->2->3->...->17 |
| **TC-03** | `Generate_NulaDoza_BacaIzuzetak` | prva 08:00, 0 doza, interval 8 | `DoseScheduleException` | P3: 1->3->4->17 |
| **TC-04** | `Generate_NegativanBrojDoza_BacaIzuzetak` | prva 08:00, -1 doza, interval 8 | `DoseScheduleException` | P3: 1->3->4->17 |
| **TC-05** | `Generate_NultiInterval_BacaIzuzetak` | prva 08:00, 2 doze, interval 0 | `DoseScheduleException` | P4: 1->3->5->6->17 |
| **TC-06** | `Generate_NegativanInterval_BacaIzuzetak` | prva 08:00, 2 doze, interval -1 | `DoseScheduleException` | P4: 1->3->5->6->17 |
| **TC-07** | `Generate_PocetakUZabranjenomVremenu_BacaIzuzetak` | prva 23:30, 1 doza, interval 8 | `DoseScheduleException` | P5: ...->11->12->17 |
| **TC-08** | `Generate_PrviTerminPun_BacaIzuzetak` | prva 08:00, 1 doza, zauzeto 2x 08:00 | `DoseScheduleException` | P6: ...->13->14->17 |
| **TC-09** | `Generate_TerminDjelimicnoZauzet_Dozvoljen` | prva 08:00, 1 doza, zauzeto 1x 08:00 | `[08:00]` (granica: zauzeće = max - 1) | P1 |
| **TC-10** | `Generate_DvijeDoze_VracaDvaTermina` | prva 08:00, 2 doze, interval 4 | `[08:00, 12:00]` | P7 (2 iteracije) |
| **TC-11** | `Generate_ViseDoza_VracaTermineURazmaku` | prva 08:00, 3 doze, interval 4 | `[08:00, 12:00, 16:00]` | P7 (3 iteracije) |
| **TC-12** | `Generate_DrugaDozaUZabranjenomVremenu_BacaIzuzetak` | prva 20:00, 2 doze, interval 4 | `DoseScheduleException` (00:00 je zabranjeno) | P9 |
| **TC-13** | `Generate_DrugaDozaUPunomTerminu_BacaIzuzetak` | prva 08:00, 2 doze, interval 4, zauzeto 2x 12:00 | `DoseScheduleException` | P10 |
| **TC-14** | `Generate_GraniceDozvoljenogVremena_Dozvoljeno`, `Generate_GraniceDozvoljenogVremena_Zabranjeno` | prva 06:00 i 22:59 (dozvoljeno), 05:59 i 23:00 (zabranjeno) | prva dva vraćaju termin, druga dva bacaju izuzetak | granične vrijednosti uslova u čvoru 11 |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  ![ScreenshotCoverate](dodatak_izvjestaju/elmas_hamidovic/testiranje.png)
  ![ScreenshotPokrivenosti](dodatak_izvjestaju/elmas_hamidovic/pokrivenost.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** BenchmarkDotNet v0.15.8 (MemoryDiagnoser, Release, automatski warmup, 15 mjernih iteracija po scenariju); McCabe i MI: Roslyn analizatori CA1502 i CA1505 (.NET SDK)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `f903f7829d0b143289574ec9d62c4216c234ad96` | Početno stanje metode | 1,709 ms | 1211,76 KB | 8 | 50 |
| **1. Zamjena LINQ lanca foreach petljom** | `2a6f5946ee86e67a94503dcf30e364c87fa8ea45` | Gradnja mape zauzetosti pomoću `Select`/`GroupBy`/`ToDictionary` zamijenjena je običnom `foreach` petljom s `TryGetValue`. | 776,2 µs | 449,13 KB | 9 | 49 |
| **2. Predalokacija kapaciteta liste** | `25aeb6efd10cbab5ef19817a9b12d3dbf00fd3ae` | Lista termina se kreira s unaprijed zadanim kapacitetom `new List<DateTime>(totalDoses)`. | 782,5 µs | 443,85 KB | 9 | 49 |
| **3. Direktni TryGetValue umjesto GetOccupancyCount** | `5a6e4ba9f69e9d3ea418d9eed6c4889aac21379d` | Poziv pomoćne metode `GetOccupancyCount` zamijenjen je direktnim `occupancy.TryGetValue`. | 772,7 µs | 443,85 KB | 9 | 49 |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `5a6e4ba9f69e9d3ea418d9eed6c4889aac21379d`
 **Kratka analiza (maksimalno 4 rečenice):** Najveći učinak dala je prva tehnika: zamjena LINQ lanca petljom smanjila je vrijeme s 1,686 ms na 0,776 ms (oko 2,2 puta) i alokacije s 1211,76 KB na 449,13 KB (oko 63%), jer se pri gradnji mape od 10000 termina izbjegavaju međuobjekti i delegati. Predalokacija liste i direktni `TryGetValue` donijeli su samo zanemarive promjene (oko 5 KB manje memorije, vrijeme unutar nekoliko postotaka, a V2 je u dva scenarija čak malo sporiji od V1), pa se ne mogu smatrati stvarnim ubrzanjem. McCabe je porastao s 8 na 9 jer `foreach` petlja dodaje jednu tačku grananja koju LINQ lanac nije imao, a V2 i V3 ne dodaju grananja pa ostaje 9. Indeks održavanja je pao s 50 na 49 jer je kod nešto duži, a tuning performansi ne popravlja čitljivost.

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `ecdc83dde4dfeba7eac7465c506a9dbf26b32395`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level Refactorings: *Extract a routine* (slajdovi 24-25) | Validacija ulaznih parametara izdvojena u `ValidateScheduleInput`. |
| **2.** | Extract Method | Routine Level Refactorings: *Extract a routine* (slajdovi 24-25) | Gradnja mape zauzetosti (uključujući provjeru `null`) izdvojena u `BuildOccupancyMap`. |
| **3.** | Extract Method | Routine Level Refactorings: *Extract a routine* (slajdovi 24-25) | Provjera dozvoljenog vremena izdvojena u `EnsureDoseTimeAllowed`. |
| **4.** | Extract Method | Routine Level Refactorings: *Extract a routine* (slajdovi 24-25) | Provjera slobodnog termina izdvojena u `EnsureSlotAvailable`. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 9 | 3 | -6 |
| **Broj linija koda (LOC)** | 53 | 25 | -28 |
| **Indeks održavanja (MI)** | 49 | 59 | +10 |
 **Screenshot finalnog stanja Code Metrics alata:**
  ![MetrikeRefaktoringa](dodatak_izvjestaju/elmas_hamidovic/refaktoring.png)
  Izlaz Roslyn analizatora CA1502 (ciklomatska kompleksnost) i CA1505 (indeks održavanja) za refaktorisane metode, jer Visual Studio nije korišten.

### 4.3. Zaključak o refaktoringu
**Kratka analiza (maksimalno 3 rečenice):** Extract Method je razbio metodu na kratke metode s jednom odgovornošću: glavna metoda ima McCabe 3 umjesto 9, 25 umjesto 53 linije i MI 59 umjesto 49, a pomoćne metode imaju MI od 65 do 84. Ukupna kompleksnost se nije smanjila (zbir svih pet metoda je 13), nego je raspoređena, pa je svaku provjeru lakše pročitati i testirati zasebno. Performanse nisu bile cilj, ali V4 u benchmarku nije sporiji od V3 (714,7 µs naspram 772,7 µs).