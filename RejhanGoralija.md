# Verifikacija i validacija softvera
## Projektni zadatak – II dio

**Student:** Rejhan Goralija  
**Broj indeksa:** 19739  
**Tim:** Grupa 2 – Tim 5  
**Aplikacija:** TimeForPill  
**Programski jezik:** C#  
**Klasa:** DoseWorkflowService  
**Metoda:** QueueContactNotificationIfNeeded

## 1. McCabe metrika i kontrolni graf

### 1.1. Opis odabrane metode

Metoda QueueContactNotificationIfNeeded služi za
pripremu obavijesti kontakt osobi pacijenta nakon
svake tri uzastopno propuštene doze terapije.

Metoda sadrži uslovne iskaze, logičke operatore,
petlju i računsku operaciju modulo.

### 1.2. Početno stanje projekta

Prije izmjena izvršeno je kompajliranje aplikacije
i pokretanje postojećih unit testova.

- Broj grešaka pri kompajliranju: 0
- Broj upozorenja: 0
- Ukupan broj testova: 136
- Uspješni testovi: 135
- Neuspješni testovi: 1

Neuspješni test:
ModelCandidateAndFormattingHelpers_ProduceDeterministicValues.

Neuspješan test evidentiran je prije početka izmjena
u okviru drugog projektnog zadatka.

### 1.3. Ručni izračun McCabe metrike
Ciklomatska kompleksnost predstavlja broj linearno
nezavisnih puteva kroz programski kod.

Analizom odabrane metode identificirane su sljedeće
kontrolne strukture:

| Kontrolna struktura | Linija | Doprinos |
|---|---:|---:|
| Početna kompleksnost | - | 1 |
| Prvi if iskaz | 177 | 1 |
| Logički operator OR | 177 | 1 |
| Drugi if iskaz | 184 | 1 |
| Treći if iskaz | 192 | 1 |
| foreach petlja | 194 | 1 |
| Četvrti if iskaz | 203 | 1 |
| **Ukupno** | | **7** |

Osnovna ciklomatska kompleksnost iznosi:

$$
M = 1 + 4 + 1 + 1 = 7
$$

Metoda prema ovom načinu računanja zadovoljava
minimalni zahtjev ciklomatske kompleksnosti.

Operatori uslovnog pristupa (?.) nisu zasebno
računati u ovom pojednostavljenom modelu.
Njihov utjecaj bit će razmotren pri poređenju
s rezultatima Code Metrics alata.

### 1.4. Kontrolni graf metode

Kontrolni graf prikazuje tok izvrsavanja metode,
ukljucujuci grananja, petlju i izlaze iz metode.

```mermaid
flowchart TD
    N1(["1. Pocetak i missedCount"]) --> N2{"2. missedCount <= 0?"}
    N2 -->|DA| N14
    N2 -->|NE| N3{"3. missedCount % 3 != 0?"}
    N3 -->|DA| N14
    N3 -->|NE| N4["4. Dohvati posljednju dozu"]
    N4 --> N5{"5. Obavijest vec poslana?"}
    N5 -->|DA| N14
    N5 -->|NE| N6["6. Dohvati kontakt email"]
    N6 --> N7{"7. Email nedostaje?"}
    N7 -->|DA| N8{"8. Postoji jos doza?"}
    N8 -->|DA| N9["9. Oznaci dozu"]
    N9 --> N8
    N8 -->|NE| N14
    N7 -->|NE| N10["10. Formiraj ime i prezime"]
    N10 --> N11{"11. Prazno ime?"}
    N11 -->|DA| N12["12. Ime = Pacijent"]
    N12 --> N13
    N11 -->|NE| N13["13. Dodaj email obavijest"]
    N13 --> N14(["14. Kraj"])
```

Na osnovu prikazanog kontrolnog grafa:

- Broj cvorova (N): 14
- Broj grana (E): 19
- Broj povezanih komponenti (P): 1

McCabe metrika racuna se prema formuli:

$$
M = E - N + 2P
$$

Uvrstavanjem vrijednosti dobijamo:

$$
M = 19 - 14 + 2 = 7
$$

Dobijena vrijednost odgovara prethodnom rucnom
izracunu ciklomatske kompleksnosti za pojednostavljeni
model kontrolnog toka, bez zasebnog prikaza operatora
uslovnog pristupa (?.).

### 1.5. Analiza pomocu Code Metrics alata
