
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

Identičnost sadržaja izvornog koda u navedenim commitovima potvrđena je komandom `git diff --stat 32ba15e HEAD`.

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
