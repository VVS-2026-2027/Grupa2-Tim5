# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Eldar Bošnjaković
* **Broj indeksa:** 20071
* **Tim / Grupa:** Grupa 2 – Tim 5
* **Analizirana metoda:** `DoseWorkflowService.IncrementDailyStatisticsAsync()`

---

## 0. Proširenje metode

Proširenje metode nije bilo potrebno. Metoda `IncrementDailyStatisticsAsync()` ima ciklomatsku kompleksnost 7, što ispunjava traženi minimum, i sadrži `if` iskaze, petlju (`foreach`) i računanje (grupisanje i sabiranje broja doza po pacijentu i danu).

Metoda dnevno ažurira statistiku pacijenta (`PacijentDnevnaStatistika`): iz liste doza izdvaja doze koje imaju pacijenta, grupiše ih po pacijentu i datumu, za svaku grupu učitava (ili kreira) statistiku i povećava `BrojUzetih` ili `BrojPropustenih`.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `32ba15e`

Metoda je privatna, a poziva se iz `RefreshMissedDosesAsync()` sa statusom `Propusteno`.

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 7 | 7 | Identično |
| **Broj linija koda (LOC)** | - | 38 | Broj izvršnih linija: 12 |
| **Indeks održavanja (MI)** | - | 56 | - |
| **Dubina nasljeđivanja / Coupling** | - | N/P / 19 | Dubina nasljeđivanja nije primjenjiva na pojedinačnu metodu |

Ručni proračun ciklomatske kompleksnosti (broj tačaka odlučivanja + 1):

| Kontrolna struktura | Doprinos |
| :--- | :---: |
| Početna kompleksnost | 1 |
| Operator uslovnog pristupa `?.` u `d.Terapija?.PacijentId` | 1 |
| `foreach` petlja | 1 |
| Operator `&&` u `FirstOrDefaultAsync` | 1 |
| `if (statistic == null)` | 1 |
| `if (status == StatusDoze.Uzeto)` | 1 |
| `else if (status == StatusDoze.Propusteno)` | 1 |
| **Ukupno** | **7** |

$$
V(G)=1+6=7
$$

Kontrolni graf sadrži 14 čvorova i 19 grana:

$$
V(G)=E-N+2P=19-14+2\cdot 1=7
$$

Gdje je E broj grana, N broj čvorova, a P broj povezanih komponenti.

### 1.2. Kontrolni graf i IDE Code Metrics

Kontrolni graf (odluke su prikazane rombovima). Lambda izrazi u `Where` i `FirstOrDefaultAsync` prikazani su pojednostavljeno, po jednom, iako se izvršavaju za svaki element.

![Kontrolni graf](../../dodatak_izvjestaju/EldarBosnjakovic/KontrolniGraf.png)

Code Metrics prije tuninga (red `IncrementDailyStatisticsAsync`):

![Code Metrics prije tuninga](../../dodatak_izvjestaju/EldarBosnjakovic/CodeMetrics_Prije_Original.png)

### 1.3. Diskusija kvaliteta koda

Ručno izračunata kompleksnost (7) jednaka je vrijednosti iz Code Metrics alata, što znači da alat `?.` i `&&` broji kao zasebna grananja. Vrijednost 7 je umjerena i ispod uobičajene granice od 10. Indeks održavanja 56 je u zelenoj zoni, ali nije visok za metodu od samo 38 linija. Class Coupling je 19, što je visoko za tako malu metodu i posljedica je korištenja mnogo tipova (Entity Framework, LINQ, modeli). Metoda ima više odgovornosti (grupisanje doza, upit prema bazi, kreiranje statistike i povećanje brojača), a upit prema bazi izvršava se za svaku grupu posebno, što je dobar kandidat za optimizaciju.

---

## 2. White-box testiranje

Metoda je `private`, pa je testovi pozivaju refleksijom (`BindingFlags.NonPublic`). Grana `status == Uzeto` ne može se doseći putem javne metode, jer `RefreshMissedDosesAsync()` metodu poziva samo sa statusom `Propusteno`, zato je direktno pozivanje potrebno.

[Izvorni kod testova](../../Projekat/TimeForPill.Tests/IncrementDailyStatisticsWhiteBoxTests.cs)

### 2.1. Primijenjene tehnike

| Tehnika | Primjena na metodu |
| :--- | :--- |
| **Statement coverage** | Svaki iskaz izvršen barem jednom (testovi 4, 5, 7) |
| **Branch (decision) coverage** | Obje ishoda za `?.`, `foreach`, `statistic == null`, `status == Uzeto` i `status == Propusteno` |
| **Condition coverage** | Uslovi `IsNullOrWhiteSpace` i `s.PacijentId == ... && s.Datum == ...` testirani s tačnom i netačnom vrijednošću |
| **MC/DC** | Složeni uslov `PacijentId == X && Datum == Y`: svaki uslov nezavisno određuje ishod |
| **Basis path testing** | 7 nezavisnih putanja (jednako $V(G)$) |
| **Loop coverage** | 0, 1, 2 i više (5) iteracija petlje |
| **Data flow coverage** | Varijabla `statistic` definisana upitom ili `new`, korištena u granama `Uzeto` i `Propusteno` |

Pokrivenost je određena analitički, preko kontrolnog grafa i tabele ispod. Alat za mjerenje pokrivenosti nije korišten.

#### Nezavisne putanje

| Putanja | Opis | Test |
| :---: | :--- | :--- |
| 1 | Nema grupa (prazna lista) | `PraznaLista_NeKreiraStatistiku` |
| 2 | Doza bez terapije (`?.` je null) | `DozaBezTerapije_SePreskace` |
| 3 | Nova statistika, status `Uzeto` | `NovaStatistika_Uzeto_PovecavaBrojUzetih` |
| 4 | Nova statistika, status `Propusteno` | `NovaStatistika_Propusteno_PovecavaBrojPropustenih` |
| 5 | Nova statistika, drugi status | `DrugiStatus_NeMijenjaBrojace` |
| 6 | Postojeća statistika, status `Uzeto` | `PostojecaStatistika_SeAzurira` |
| 7 | Isti datum, drugi pacijent (`&&`, prvi uslov netačan) | `DrugiPacijent_IstiDatum_KreiraNovuStatistiku` |

#### MC/DC za uslov `PacijentId == X && Datum == Y`

| Test | PacijentId jednak | Datum jednak | Ishod |
| :--- | :---: | :---: | :---: |
| `PostojecaStatistika_SeAzurira` | T | T | T |
| `DrugiPacijent_IstiDatum_KreiraNovuStatistiku` | F | T | F |
| `IstiPacijent_DrugiDatum_KreiraNovuStatistiku` | T | F | F |

#### Loop coverage

| Broj iteracija | Test |
| :---: | :--- |
| 0 | `PraznaLista_NeKreiraStatistiku` |
| 1 | `NovaStatistika_Uzeto_PovecavaBrojUzetih` |
| 2 | `DvijeGrupe_KreiraDvijeStatistike` |
| više (5) | `PetGrupa_KreiraPetStatistika` |

#### Data flow coverage

| Definicija `statistic` | Upotreba | Test |
| :--- | :--- | :--- |
| `new PacijentDnevnaStatistika` | `BrojUzetih +=` | `NovaStatistika_Uzeto_...` |
| `new PacijentDnevnaStatistika` | `BrojPropustenih +=` | `NovaStatistika_Propusteno_...` |
| Upit iz baze | `BrojUzetih +=` | `PostojecaStatistika_SeAzurira` |

### 2.2. Dizajnirani testni slučajevi (pregled)

| # | Test | Tehnika / slučaj |
| :---: | :--- | :--- |
| 1 | `PraznaLista_NeKreiraStatistiku` | Loop (0 iteracija), putanja 1 |
| 2 | `DozaBezTerapije_SePreskace` | Branch (`?.` null), putanja 2 |
| 3 | `PrazanPacijentId_SePreskace` | Condition (`IsNullOrWhiteSpace`) |
| 4 | `NovaStatistika_Uzeto_PovecavaBrojUzetih` | Statement, branch, loop (1), data flow, putanja 3 |
| 5 | `NovaStatistika_Propusteno_PovecavaBrojPropustenih` | Branch, data flow, putanja 4 |
| 6 | `DrugiStatus_NeMijenjaBrojace` | Branch (obje netačne), putanja 5 |
| 7 | `PostojecaStatistika_SeAzurira` | Branch (`statistic != null`), MC/DC (T,T), data flow, putanja 6 |
| 8 | `DrugiPacijent_IstiDatum_KreiraNovuStatistiku` | Condition, MC/DC (F,T), putanja 7 |
| 9 | `IstiPacijent_DrugiDatum_KreiraNovuStatistiku` | Condition, MC/DC (T,F) |
| 10 | `DvijeGrupe_KreiraDvijeStatistike` | Loop (2 iteracije) |
| 11 | `PetGrupa_KreiraPetStatistika` | Loop (više iteracija) |

Iznad svakog testa u izvornom kodu u komentaru je navedena white box tehnika i slučaj koji se testira.

### 2.3. Dokaz izvršavanja

Svih 11 testova nad originalnom metodom je prošlo:

![11 testova](../../dodatak_izvjestaju/EldarBosnjakovic/WhiteBox_11_testova.png)

Nakon code tuninga testovi su parametrizirani (`DataRow`) i izvršavaju se nad svim verzijama metode (original, `1`, `2`, `3`), ukupno 44 slučaja, svi uspješni:

![44 testa](../../dodatak_izvjestaju/EldarBosnjakovic/WhiteBox_44_testa.png)

Nakon refaktoringa dodana je verzija `4`, ukupno 55 slučajeva, svi uspješni:

![55 testova](../../dodatak_izvjestaju/EldarBosnjakovic/WhiteBox_55_testova.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Git commit hash-evi:** tehnika 1: `04f56711`, tehnike 2 i 3: `ef7d4f67`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Svaka izmjena napravljena je kao nova metoda koja nadograđuje prethodnu, a originalna metoda je ostala nepromijenjena.

| Metoda | Primijenjene tehnike |
| :--- | :--- |
| `IncrementDailyStatisticsAsync()` | Original |
| `IncrementDailyStatisticsAsync1()` | Tehnika 1: `Where` + `GroupBy` s anonimnim tipom zamijenjeni ručnim prolazom i rječnikom (`Dictionary`) |
| `IncrementDailyStatisticsAsync2()` | Tehnika 1 + 2: izvlačenje izraza koji se ne mijenjaju iz petlje (`status == Uzeto`, `status == Propusteno`, pristup `DbSet`-u) |
| `IncrementDailyStatisticsAsync3()` | Tehnike 1 + 2 + 3: jedan upit prema bazi umjesto upita za svaku grupu |

**Okruženje mjerenja:** Release konfiguracija, .NET 8, Entity Framework InMemory baza, 600 doza (20 pacijenata × 10 dana × 3 doze), 200 grupa, 500 pokretanja (nakon 20 zagrijavanja). Vrijeme se mjeri pomoću `Stopwatch`, a alocirana memorija pomoću `GC.GetAllocatedBytesForCurrentThread()`. Polovina statistika je unaprijed upisana u bazu, tako da se testiraju i grana kreiranja i grana ažuriranja.

[Izvorni kod mjerenja](../../Projekat/TimeForPill.Tests/IncrementDailyStatisticsPerformanceTests.cs)

#### Rezultati (isto pokretanje, završno mjerenje)

| Verzija | Vrijeme (ms) | Memorija (KB) | Promjena vremena | Promjena memorije |
| :--- | :---: | :---: | :---: | :---: |
| Original | 14,135 | 3686,3 | - | - |
| `Async1` | 8,742 | 3342,6 | −38,2 % | −9,3 % |
| `Async2` | 8,813 | 3342,6 | −37,7 % | −9,3 % |
| `Async3` | 0,809 | 345,3 | −94,3 % | −90,6 % |

Rezultati iz pojedinačnih mjerenja nakon svake tehnike (originalna metoda u različitim pokretanjima: 13,380 do 14,135 ms, odnosno oko 5 % varijacije):

| Mjerenje | Original (ms / KB) | Nova verzija (ms / KB) |
| :--- | :---: | :---: |
| Baseline | 13,380 / 3686,1 | - |
| Nakon tehnike 1 | 13,747 / 3701,9 | `Async1`: 9,121 / 3358,3 |
| Nakon tehnike 2 | 13,755 / 3686,2 | `Async2`: 9,109 / 3342,6 |
| Nakon tehnike 3 | 13,891 / 3686,3 | `Async3`: 0,826 / 345,3 |

#### Dokazi mjerenja

Baseline:

![Baseline](../../dodatak_izvjestaju/EldarBosnjakovic/Perf_Baseline.png)

Tehnika 1:

![Tehnika 1](../../dodatak_izvjestaju/EldarBosnjakovic/Perf_Tehnika1.png)

Tehnika 2:

![Tehnika 2](../../dodatak_izvjestaju/EldarBosnjakovic/Perf_Tehnika2.png)

Tehnika 3:

![Tehnika 3](../../dodatak_izvjestaju/EldarBosnjakovic/Perf_Tehnika3.png)

#### Poređenje Code Metrics rezultata

| Metoda | Indeks održavanja | Ciklomatska kompleksnost | Class Coupling | Linije koda | Izvršne linije |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Original | 56 | 7 | 19 | 38 | 12 |
| `Async1` | 51 | 9 | 19 | 51 | 20 |
| `Async2` | 49 | 9 | 19 | 55 | 23 |
| `Async3` | 46 | 11 | 24 | 66 | 29 |

![Code Metrics nakon tuninga](../../dodatak_izvjestaju/EldarBosnjakovic/CodeMetrics_NakonTuninga.png)

[Izvorni kod analiziranih metoda](../../Projekat/TimeForPill/Services/DoseWorkflowService.cs)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Kratka analiza:** Tehnika 1 (rječnik umjesto `GroupBy`) smanjila je vrijeme za oko 38 % i memoriju za oko 9 %, jer se izbjegavaju pomoćni objekti LINQ upita. Tehnika 2 nema mjerljiv učinak (razlika 0,8 % je u granicama šuma, a memorija je identična), jer su izrazi koje izvlači iz petlje jeftini, pa je ostavljena radi potpunosti, uz zaključak da nije isplativa. Tehnika 3 daje daleko najveći dobitak (oko 17 puta brže, oko 10 puta manje memorije) jer umjesto 200 upita šalje jedan, a na pravoj SQL bazi dobitak bi bio veći zbog mrežnih poziva, dok InMemory provajder taj trošak potcjenjuje. Cijena je pogoršanje metrika: kompleksnost raste sa 7 na 11, indeks održavanja pada sa 56 na 46, a coupling raste sa 19 na 24, što se ispravlja refaktoringom.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `ba8ca512`

Refaktoring je primijenjen na najbržu verziju (`Async3`) i rezultat je nova metoda `IncrementDailyStatisticsAsync4()`.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level Refactorings – Extract a routine (slajdovi 24–25) | Brojanje doza po pacijentu i danu izdvojeno u `PrebrojiDozePoPacijentuIDanu()`. |
| **2.** | Extract Method | Routine Level Refactorings – Extract a routine (slajdovi 24–25) | Jedinstveni upit prema bazi izdvojen u `UcitajPostojeceStatistikeAsync()`. |
| **3.** | Extract Method | Routine Level Refactorings – Extract a routine (slajdovi 24–25) | Dohvaćanje ili kreiranje statistike izdvojeno u `DohvatiIliKreirajStatistiku()`. |
| **4.** | Extract Method | Routine Level Refactorings – Extract a routine (slajdovi 24–25) | Povećanje brojača prema statusu izdvojeno u `PrimijeniBrojDoza()`. |
| **5.** | Replace a traditional record with a data class | Data Level Refactorings – Replace a traditional record with a data class (slajd 20) | Tuple `(PacijentId, Datum)` zamijenjen tipom `DnevniKljuc`. |
| **6.** | Return as soon as you know the answer | Statement Level Refactorings – Return as soon as you know the answer (slajd 23) | `DohvatiIliKreirajStatistiku()` i glavna metoda vraćaju rezultat čim je poznat. |
| **7.** | Rename a variable | Data Level Refactorings – Rename a variable with a clearer or more informative name (slajd 19) | `brojaci` je preimenovano u `brojDozaPoDanu`, `mapa` u `statistikePoDanu`. |

Glavna metoda nakon refaktoringa:

```csharp
private async Task IncrementDailyStatisticsAsync4(
    IReadOnlyList<TerapijskaDoza> doze,
    StatusDoze status)
{
    var brojDozaPoDanu = PrebrojiDozePoPacijentuIDanu(doze);

    if (brojDozaPoDanu.Count == 0)
    {
        return;
    }

    var statistikePoDanu = await UcitajPostojeceStatistikeAsync(brojDozaPoDanu.Keys);

    foreach (var (kljuc, brojDoza) in brojDozaPoDanu)
    {
        var statistika = DohvatiIliKreirajStatistiku(statistikePoDanu, kljuc);
        PrimijeniBrojDoza(statistika, status, brojDoza);
    }
}
```

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Original | Poslije Code Tuninga (`Async3`) | Poslije Refaktoringa (`Async4`) | Promjena ($\Delta$) u odnosu na `Async3` |
| :--- | :---: | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 7 | 11 | 3 | -8 |
| **Broj linija koda (LOC)** | 38 | 66 | 19 | -47 |
| **Indeks održavanja (MI)** | 56 | 46 | 68 | +22 |
| **Class Coupling** | 19 | 24 | 11 | -13 |
| **Broj izvršnih linija** | 12 | 29 | 6 | -23 |

![Code Metrics nakon refaktoringa](../../dodatak_izvjestaju/EldarBosnjakovic/CodeMetrics_NakonRefaktoringa.png)

#### Metrike izdvojenih pomoćnih metoda

| Metoda | McCabe | Indeks održavanja (MI) | Class Coupling |
| :--- | :---: | :---: | :---: |
| `PrebrojiDozePoPacijentuIDanu()` | 4 | 63 | 6 |
| `UcitajPostojeceStatistikeAsync()` | 3 | 60 | 16 |
| `DohvatiIliKreirajStatistiku()` | 2 | 70 | 7 |
| `PrimijeniBrojDoza()` | 3 | 74 | 2 |

#### Performanse nakon refaktoringa

| Verzija | Vrijeme (ms) | Memorija (KB) |
| :--- | :---: | :---: |
| Original | 14,135 | 3686,3 |
| `Async3` (poslije tuninga) | 0,809 | 345,3 |
| `Async4` (poslije refaktoringa) | 0,830 | 345,3 |

![Performanse nakon refaktoringa](../../dodatak_izvjestaju/EldarBosnjakovic/Perf_NakonRefaktoringa.png)

#### Završno testiranje

Svih 55 white box slučajeva (11 testova × 5 verzija metode) je uspješno, uključujući refaktorisanu `Async4` (vidi sliku u poglavlju 2.3).

#### Git historija

![Git historija](../../dodatak_izvjestaju/EldarBosnjakovic/GitHistorija.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza:** Primjenom tehnike Extract Method glavna metoda je smanjena sa 66 na 19 linija, ciklomatska kompleksnost sa 11 na 3, a indeks održavanja je porastao sa 46 na 68, što je bolje i od originala (56). Kompleksnost nije uklonjena nego raspoređena na četiri pomoćne metode (ukupno 3 + 4 + 3 + 2 + 3 = 15), od kojih je svaka jednostavna i ima jednu odgovornost. Performanse su ostale praktično iste kao nakon tuninga (0,830 prema 0,809 ms, razlika je u granicama šuma), pa je postignuto ubrzanje od oko 17 puta uz čitljiviji kod. Numerisane verzije metode ostavljene su u izvornom kodu radi ponovljivosti mjerenja, a ponašanje svih verzija potvrđeno je istim testovima.
