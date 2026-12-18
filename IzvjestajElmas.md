# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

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
| **Broj linija koda (LOC)** | - | `55` | - |
| **Indeks održavanja (MI)** | - | `45` | - |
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
 **Kratka analiza (maksimalno 3 rečenice):** Ciklomatska složenost 8 je u prihvatljivoj granici do 10, ali zahtijeva najmanje 8 nezavisnih putanja, od kojih je jedna neizvodljiva, pa je metoda testabilna, ali već na granici jednostavnosti. Indeks održavanja 45 je u zelenoj zoni (iznad praga od 20), ali daleko od maksimuma od 100, jer metoda s 55 linija miješa više odgovornosti (validacija ulaza, gradnja mape zauzeća, računanje termina i provjere) i koristi LINQ lanac s lambdama. To ostavlja prostora za poboljšanje.

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[unijeti hash]`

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

 **Alat korišten za mjerenje:** `[npr. BenchmarkDotNet / Stopwatch (navesti broj iteracija)]`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `[hash]` | Početno stanje metode | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **1. [Naziv tehnike 1]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **2. [Naziv tehnike 2]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **3. [Naziv tehnike 3]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[unijeti hash]`
 **Kratka analiza (maksimalno 4 rečenice):** `[Prokomentarisati utjecaj tuninga na brzinu/memoriju i objasniti zašto je došlo do promjene McCabe metrike i Indeksa održavanja.]`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `[npr. Extract Method]` | `[npr. Stavka 4 - Preduga metoda]` | `[Izdvojen blok za validaciju u zasebnu metodu]` |
| **2.** | `[npr. Replace Magic Number]` | `[npr. Stavka 12 - Magični brojevi]` | `[Uvedene konstante za koeficijente]` |
| **3.** | `[...]` | `[...]` | `[...]` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `[broj]` | `[broj]` | `[npr. -4]` |
| **Broj linija koda (LOC)** | `[broj]` | `[broj]` | `[npr. -12]` |
| **Indeks održavanja (MI)** | `[broj]` | `[broj]` | `[npr. +15]` |

 **Screenshot finalnog stanja Code Metrics alata:**
  `(slika)`

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Kako je refaktoring utjecao na čitljivost i metrike?]`
