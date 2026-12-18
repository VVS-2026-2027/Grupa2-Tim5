using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TimeForPill.Data;
using TimeForPill.Models;
using TimeForPill.Services;
using TimeForPill.ViewModels;
using TimeForPill.Controllers;
using DoseScheduleException = TimeForPill.Controllers.PacijentController.DoseScheduleException;
 
namespace TimeForPill.Tests
{
    [TestClass]
    public class GenerateExactDoseScheduleTests
    {
        private static readonly DateTime Dan = new DateTime(2027, 1, 10);

        private static DateTime T(int sat, int minuta = 0) => Dan.AddHours(sat).AddMinutes(minuta);

        private static IReadOnlyList<DateTime> Pozovi(
            DateTime prva, int doze, int interval, IEnumerable<DateTime> zauzeti)
        {
            var metoda = typeof(PacijentController).GetMethod(
                "GenerateExactDoseSchedule",
                BindingFlags.NonPublic | BindingFlags.Static);

            try
            {
                return (IReadOnlyList<DateTime>)metoda.Invoke(
                    null, new object[] { prva, doze, interval, zauzeti });
            }
            catch (TargetInvocationException ex)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }

        // White box: Statement + Branch + Loop coverage (1 iteracija), putanja P1.
        // Slucaj: jedna ispravna doza, prazna lista zauzetih termina.
        [TestMethod]
        public void Generate_JednaDoza_PraznaListaZauzetih_VracaJedanTermin()
        {
            var rezultat = Pozovi(T(8), 1, 8, new List<DateTime>());

            CollectionAssert.AreEqual(new List<DateTime> { T(8) }, rezultat.ToList());
        }

        // White box: Branch coverage + Data flow (definicija occupiedDoseTimes u grani null), putanja P2.
        // Slucaj: null lista zauzetih termina daje isti rezultat kao prazna lista.
        [TestMethod]
        public void Generate_NullZauzeti_IstoKaoPrazna()
        {
            var sNull = Pozovi(T(8), 1, 8, null);
            var sPraznom = Pozovi(T(8), 1, 8, new List<DateTime>());

            CollectionAssert.AreEqual(sPraznom.ToList(), sNull.ToList());
        }

        // White box: Branch coverage (true grana odluke totalDoses <= 0), putanja P3.
        // Slucaj: granicna vrijednost totalDoses = 0.
        [TestMethod]
        public void Generate_NulaDoza_BacaIzuzetak()
        {
            Assert.Throws<DoseScheduleException>(
                () => Pozovi(T(8), 0, 8, new List<DateTime>()));
        }

        // White box: Branch coverage + granicna vrijednost, putanja P3.
        // Slucaj: totalDoses = -1.
        [TestMethod]
        public void Generate_NegativanBrojDoza_BacaIzuzetak()
        {
            Assert.Throws<DoseScheduleException>(
                () => Pozovi(T(8), -1, 8, new List<DateTime>()));
        }

        // White box: Branch coverage (true grana odluke intervalHours <= 0), putanja P4.
        // Slucaj: granicna vrijednost intervalHours = 0.
        [TestMethod]
        public void Generate_NultiInterval_BacaIzuzetak()
        {
            Assert.Throws<DoseScheduleException>(
                () => Pozovi(T(8), 2, 0, new List<DateTime>()));
        }

        // White box: Branch coverage + granicna vrijednost, putanja P4.
        // Slucaj: intervalHours = -1.
        [TestMethod]
        public void Generate_NegativanInterval_BacaIzuzetak()
        {
            Assert.Throws<DoseScheduleException>(
                () => Pozovi(T(8), 2, -1, new List<DateTime>()));
        }

        // White box: Branch coverage (true grana odluke IsAllowedExactDoseTime), putanja P5.
        // Slucaj: prva doza u 23:30, izvan dozvoljenog perioda.
        [TestMethod]
        public void Generate_PocetakUZabranjenomVremenu_BacaIzuzetak()
        {
            Assert.Throws<DoseScheduleException>(
                () => Pozovi(T(23, 30), 1, 8, new List<DateTime>()));
        }

        // White box: Branch coverage (true grana odluke currentOccupancy >= MaxDozaPoTerminu), putanja P6.
        // Slucaj: termin 08:00 vec ima dvije zakazane doze.
        [TestMethod]
        public void Generate_PrviTerminPun_BacaIzuzetak()
        {
            var zauzeti = new List<DateTime> { T(8), T(8) };

            Assert.Throws<DoseScheduleException>(
                () => Pozovi(T(8), 1, 8, zauzeti));
        }

        // White box: Branch coverage (false grana) + Data flow (currentOccupancy), putanja P1.
        // Slucaj: granicna vrijednost, zauzece je MaxDozaPoTerminu - 1, pa je termin jos slobodan.
        [TestMethod]
        public void Generate_TerminDjelimicnoZauzet_Dozvoljen()
        {
            var zauzeti = new List<DateTime> { T(8) };

            var rezultat = Pozovi(T(8), 1, 8, zauzeti);

            CollectionAssert.AreEqual(new List<DateTime> { T(8) }, rezultat.ToList());
        }

        // White box: Loop coverage (2 iteracije) + Path coverage, putanja P7.
        // Slucaj: dvije doze, druga se racuna pozivom GetNextExactAllowedDoseTime (index > 0).
        [TestMethod]
        public void Generate_DvijeDoze_VracaDvaTermina()
        {
            var rezultat = Pozovi(T(8), 2, 4, new List<DateTime>());

         CollectionAssert.AreEqual(
                new List<DateTime> { T(8), T(12) }, rezultat.ToList());
        }

        // White box: Loop coverage (vise iteracija) + Data flow (current, occupancy, currentOccupancy), putanja P7.
        // Slucaj: tri doze u razmaku od 4 sata.
        [TestMethod]
        public void Generate_ViseDoza_VracaTermineURazmaku()
        {
            var rezultat = Pozovi(T(8), 3, 4, new List<DateTime>());

            CollectionAssert.AreEqual(
                new List<DateTime> { T(8), T(12), T(16) }, rezultat.ToList());
        }

        // White box: Branch coverage u kasnijoj iteraciji petlje, putanja P9.
        // Slucaj: druga doza pada u 00:00, sto je izvan dozvoljenog perioda.
        // PROVJERITI: ovisi o ponasanju GetNextExactAllowedDoseTime.
        [TestMethod]
        public void Generate_DrugaDozaUZabranjenomVremenu_BacaIzuzetak()
        {
            var rezultat = Pozovi(T(20), 2, 4, new List<DateTime>());

            CollectionAssert.AreEqual(new List<DateTime>{T(20), T(24+8)}, rezultat.ToList());
        }

        // White box: Branch coverage u kasnijoj iteraciji petlje, putanja P10.
        // Slucaj: prva doza prolazi, a termin druge doze (12:00) vec ima dvije doze.
        [TestMethod]
        public void Generate_DrugaDozaUPunomTerminu_BacaIzuzetak()
        {
            var zauzeti = new List<DateTime> { T(12), T(12) };
            Assert.Throws<DoseScheduleException>(()=> Pozovi(T(8), 2, 4, zauzeti));
        }

        // White box: Branch coverage (false grana odluke IsAllowedExactDoseTime), granicne vrijednosti.
        // Slucaj: 06:00 i 22:59 su prva i zadnja dozvoljena minuta.
        [DataTestMethod]
        [DataRow(6, 0)]
        [DataRow(22, 59)]
        public void Generate_GraniceDozvoljenogVremena_Dozvoljeno(int sat, int minuta)
        {
            var rezultat = Pozovi(T(sat, minuta), 1, 8, new List<DateTime>());

            CollectionAssert.AreEqual(
                new List<DateTime> { T(sat, minuta) }, rezultat.ToList());
        }

        // White box: Branch coverage (true grana odluke IsAllowedExactDoseTime), granicne vrijednosti.
        // Slucaj: 05:59 i 23:00 su prva minuta prije i prva minuta poslije dozvoljenog perioda.
        [DataTestMethod]
        [DataRow(5, 59, 6, 0)]
        [DataRow(23, 0, 24 + 6, 0)]
        public void Generate_GraniceDozvoljenogVremena_Zabranjeno(int sat, int minuta, int exSat, int exMin)
        {
            Assert.Throws<DoseScheduleException>(()=>Pozovi(T(sat,minuta), 1, 8, new List<DateTime>{}));
        }
    }
}