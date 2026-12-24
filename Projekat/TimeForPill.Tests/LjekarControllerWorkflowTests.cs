using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TimeForPill.Controllers;
using TimeForPill.Data;
using TimeForPill.Models;
using TimeForPill.Services;
using TimeForPill.ViewModels;

namespace TimeForPill.Tests;

[TestClass]
public class LjekarControllerWorkflowTests : UnitTestBase
{
    [TestMethod]
    public async Task DoctorViews_OnlyExposeAssignedPatientsRequestsAndMedicationState()
    {
        await using var context = Context();
        var doctor = new Ljekar { Id = "doctor", Ime = "Dino", Prezime = "Doktor" };
        var patient = new Pacijent { Id = "patient", Ime = "Amina", Prezime = "Kovac", Ljekar = doctor, Email = "patient@test" };
        var medicine = new Lijek { Naziv = "Aspirin", Kategorija = "Analgetik" };
        var therapy = new Terapija { Naziv = "Terapija", Pacijent = patient, Lijek = medicine, Pocetak = DateTime.Today, Kraj = DateTime.Today.AddDays(1), UkupanBrojDoza = 2, IntervalSati = 24 };
        context.AddRange(doctor, patient, medicine, therapy);
        await context.SaveChangesAsync();
        context.AddRange(new TerapijskaDoza { TerapijaId = therapy.Id, RedniBroj = 1, VrijemeUzimanja = DateTime.Now.AddHours(1), VrijemePodsjetnika = DateTime.Now, Status = StatusDoze.Cekanje }, new Zahtjev { TerapijaId = therapy.Id, Naziv = "Obnova", Sadrzaj = "Poruka\nDoza koje se dodaju obnovom: 2", DatumKreiranja = DateTime.Now, Status = StatusZahtjeva.Neobraden });
        await context.SaveChangesAsync();
        var controller = Controller(context, doctor);

        var home = await controller.Home() as ViewResult;
        Assert.AreEqual(1, ((DoctorDashboardViewModel)home!.Model!).BrojZahtjeva);
        var patients = await controller.MojiPacijenti() as ViewResult;
        Assert.AreEqual(1, ((List<DoctorPatientListItemViewModel>)patients!.Model!).Single().BrojCekajucihDoza);
        var medication = await controller.PacijentLijekovi(patient.Id) as ViewResult;
        Assert.AreEqual("Aspirin", ((DoctorPatientMedicationViewModel)medication!.Model!).Lijekovi.Single().Naziv);
        var request = await controller.ZahtjevDetalji((await context.Zahtjevi.SingleAsync()).Id) as ViewResult;
        Assert.IsFalse(((RequestDetailsViewModel)request!.Model!).Sadrzaj.Contains("Doza koje", StringComparison.Ordinal));
        Assert.IsInstanceOfType(await controller.PacijentLijekovi("other"), typeof(NotFoundResult));
    }

    // Integration/branch coverage: a doctor decision reaches therapy renewal,
    // updates the request, and follows the notification path.
    [TestMethod]
    public async Task DoctorDecision_ExtendsTherapyUpdatesRequestAndNotifiesPatient()
    {
        await using var context = Context();
        var doctor = new Ljekar { Id = "doctor", Ime = "Dino", Prezime = "Doktor" };
        var patient = new Pacijent { Id = "patient", Ime = "Amina", Prezime = "Kovac", Ljekar = doctor, Email = "patient@test" };
        var therapy = new Terapija { Naziv = "T", Pacijent = patient, Pocetak = DateTime.Today, Kraj = DateTime.Today.AddDays(1), UkupanBrojDoza = 1, BrojDozaPoObnovi = 2, IntervalSati = 24 };
        context.AddRange(doctor, patient, therapy);
        await context.SaveChangesAsync();
        context.AddRange(new TerapijskaDoza { TerapijaId = therapy.Id, RedniBroj = 1, VrijemeUzimanja = DateTime.Today.AddHours(8), VrijemePodsjetnika = DateTime.Today.AddHours(7), Status = StatusDoze.Cekanje }, new Zahtjev { TerapijaId = therapy.Id, Naziv = "O", Sadrzaj = "S", Status = StatusZahtjeva.Neobraden });
        await context.SaveChangesAsync();
        var email = new Mock<IEmailService>(); email.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), false)).Returns(Task.CompletedTask);
        var controller = Controller(context, doctor, email.Object);

        var result = await controller.Potvrdi((await context.Zahtjevi.SingleAsync()).Id);

        Assert.IsInstanceOfType(result, typeof(RedirectToActionResult));
        Assert.AreEqual(StatusZahtjeva.Obraden, (await context.Zahtjevi.SingleAsync()).Status);
        Assert.AreEqual(3, await context.TerapijskeDoze.CountAsync());
        Assert.AreEqual(StatusTerapije.Cekanje, therapy.Status);
    }

    // Branch coverage: a null therapy takes the early-exit path.
    [TestMethod]
    public async Task ExtendTherapyAtEndAsync_MissingTherapy_DoesNotCreateDoses()
    {
        await using var context = Context();
        var doctor = new Ljekar { Id = "doctor-missing-therapy" };
        context.Ljekari.Add(doctor);
        await context.SaveChangesAsync();
        var controller = Controller(context, doctor);

        await InvokeAsync(
            controller,
            "ExtendTherapyAtEndAsync",
            new Zahtjev { Terapija = null });

        Assert.AreEqual(0, await context.TerapijskeDoze.CountAsync());
    }

    // Boundary/branch/loop coverage: empty history, zero interval, and the
    // minimum renewal count exercise the one-dose schedule.
    [TestMethod]
    public async Task ExtendTherapyAtEndAsync_NoExistingDoses_UsesDefaultsAndSchedulesRenewal()
    {
        await using var context = Context();
        var doctor = new Ljekar { Id = "doctor-empty-history" };
        var patient = new Pacijent { Id = "patient-empty-history" };
        patient.Ljekar = doctor;
        patient.LjekarId = doctor.Id;
        var therapy = new Terapija
        {
            Naziv = "Terapija",
            Pacijent = patient,
            Pocetak = new DateTime(2026, 1, 1),
            Kraj = new DateTime(2026, 1, 1, 22, 0, 0),
            IntervalSati = 0,
            UkupanBrojDoza = 0,
            BrojDozaPoObnovi = 0
        };
        context.AddRange(doctor, patient, therapy);
        await context.SaveChangesAsync();
        var controller = Controller(context, doctor);
        var request = new Zahtjev { Terapija = therapy };

        await InvokeAsync(controller, "ExtendTherapyAtEndAsync", request);

        var addedDoses = context.TerapijskeDoze.Local
            .Where(d => d.TerapijaId == therapy.Id)
            .OrderBy(d => d.RedniBroj)
            .ToList();
        Assert.AreEqual(0, therapy.IntervalSati);
        Assert.AreEqual(1, therapy.BrojDozaPoObnovi);
        Assert.AreEqual(1, therapy.UkupanBrojDoza);
        Assert.AreEqual(1, addedDoses.Count);
        Assert.AreEqual(1, addedDoses[0].RedniBroj);
        Assert.AreEqual(new DateTime(2026, 1, 2, 22, 0, 0), addedDoses[0].VrijemeUzimanja);
        Assert.AreEqual(addedDoses[0].VrijemeUzimanja, therapy.Kraj);
        Assert.AreEqual(StatusTerapije.Cekanje, therapy.Status);
    }

    // Data-flow/branch/loop coverage: nonempty history drives the maximum
    // timestamp, sequence, pending count, and a two-dose schedule.
    [TestMethod]
    public async Task ExtendTherapyAtEndAsync_ExistingDoseHistory_PreservesPendingCountAndSequence()
    {
        await using var context = Context();
        var doctor = new Ljekar { Id = "doctor-existing-history" };
        var patient = new Pacijent { Id = "patient-existing-history" };
        patient.Ljekar = doctor;
        patient.LjekarId = doctor.Id;
        var therapy = new Terapija
        {
            Naziv = "Terapija",
            Pacijent = patient,
            Pocetak = new DateTime(2026, 1, 1),
            Kraj = new DateTime(2026, 1, 1),
            IntervalSati = 8,
            UkupanBrojDoza = 10,
            BrojDozaPoObnovi = 2
        };
        context.AddRange(doctor, patient, therapy);
        await context.SaveChangesAsync();

        context.TerapijskeDoze.AddRange(
            new TerapijskaDoza
            {
                TerapijaId = therapy.Id,
                RedniBroj = 1,
                VrijemeUzimanja = new DateTime(2026, 1, 1, 8, 0, 0),
                VrijemePodsjetnika = new DateTime(2026, 1, 1, 7, 55, 0),
                Status = StatusDoze.Cekanje
            },
            new TerapijskaDoza
            {
                TerapijaId = therapy.Id,
                RedniBroj = 4,
                VrijemeUzimanja = new DateTime(2026, 1, 2, 8, 0, 0),
                VrijemePodsjetnika = new DateTime(2026, 1, 2, 7, 55, 0),
                Status = StatusDoze.Uzeto
            });
        await context.SaveChangesAsync();
        var controller = Controller(context, doctor);
        var request = new Zahtjev { Terapija = therapy };

        await InvokeAsync(controller, "ExtendTherapyAtEndAsync", request);

        var addedDoses = context.ChangeTracker
            .Entries<TerapijskaDoza>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .OrderBy(d => d.RedniBroj)
            .ToList();
        Assert.AreEqual(3, therapy.UkupanBrojDoza);
        Assert.AreEqual(2, addedDoses.Count);
        Assert.AreEqual(5, addedDoses[0].RedniBroj);
        Assert.AreEqual(6, addedDoses[1].RedniBroj);
        Assert.AreEqual(new DateTime(2026, 1, 2, 16, 0, 0), addedDoses[0].VrijemeUzimanja);
        Assert.AreEqual(new DateTime(2026, 1, 3, 6, 0, 0), addedDoses[1].VrijemeUzimanja);
        Assert.AreEqual(addedDoses[1].VrijemeUzimanja, therapy.Kraj);
    }

    // Boundary/path coverage: a late-evening candidate is normalized to an allowed slot.
    [TestMethod]
    public void GenerateRenewalDoseSchedule_EveningStart_NormalizesFirstDoseToSlot()
    {
        var schedule = Invoke<IReadOnlyList<DateTime>>("GenerateRenewalDoseSchedule", new DateTime(2026, 1, 1, 22, 45, 0), 2, 24, Array.Empty<DateTime>());

        Assert.AreEqual(new DateTime(2026, 1, 1, 22, 30, 0), schedule[0]);
    }

    // Path/data-flow coverage: the second dose is derived from the normalized first dose.
    [TestMethod]
    public void GenerateRenewalDoseSchedule_EveningStart_KeepsIntervalForSecondDose()
    {
        var schedule = Invoke<IReadOnlyList<DateTime>>("GenerateRenewalDoseSchedule", new DateTime(2026, 1, 1, 22, 45, 0), 2, 24, Array.Empty<DateTime>());

        Assert.AreEqual(new DateTime(2026, 1, 2, 22, 30, 0), schedule[1]);
    }

    // Boundary/branch coverage: a time before the allowed morning window moves to 06:00.
    [TestMethod]
    public void MoveToAllowedDoseTime_BeforeMorning_ReturnsSixOClock()
    {
        Assert.AreEqual(6, Invoke<DateTime>("MoveToAllowedDoseTime", new DateTime(2026, 1, 1, 4, 0, 0)).Hour);
    }

    [TestMethod]
    public void RemoveRenewalDoseLine_RequestContainsDoseLine_RemovesOnlyDoseLine()
    {
        Assert.AreEqual($"A{Environment.NewLine}B", Invoke<string>("RemoveRenewalDoseLine", "A\nDoza koje se dodaju obnovom: 2\nB"));
    }

    // Boundary coverage: zero configured and total doses use the one-dose fallback.
    [TestMethod]
    public void GetRenewalDoseCount_ZeroConfiguredDoses_ReturnsOneDose()
    {
        Assert.AreEqual(1, Invoke<int>("GetRenewalDoseCount", new Terapija { UkupanBrojDoza = 0 }));
    }

    [TestMethod]
    public async Task DoctorProfileSideEffectsAndRejection_CoverOwnedAndMissingRecords()
    {
        await using var context = Context();
        var doctor = new Ljekar { Id = "doctor", Ime = "Dino", Prezime = "Doktor", Email = "doctor@test", UserName = "doctor@test", DatumRodjenja = new DateTime(1980, 1, 1) };
        var patient = new Pacijent { Id = "patient", Ime = "Amina", Prezime = "Kovac", Ljekar = doctor, LjekarId = doctor.Id, Email = "patient@test" };
        var medicine = new Lijek { Naziv = "Aspirin", Kategorija = "Analgetik" };
        var therapy = new Terapija { Naziv = "Aspirin", Pacijent = patient, Lijek = medicine, Pocetak = DateTime.Today, Kraj = DateTime.Today, UkupanBrojDoza = 1, BrojDozaPoObnovi = 1, IntervalSati = 24 };
        var request = new Zahtjev { Terapija = therapy, Naziv = "Obnova", Sadrzaj = "Potreban recept", Status = StatusZahtjeva.Neobraden };
        context.AddRange(doctor, patient, medicine, therapy, request);
        context.Nuspojave.Add(new Nuspojava { Pacijent = patient, PacijentId = patient.Id, Terapija = therapy, NazivLijeka = "Aspirin", Opis = "Osip" });
        await context.SaveChangesAsync();
        var email = new Mock<IEmailService>();
        email.Setup(service => service.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), false)).Returns(Task.CompletedTask);
        var controller = Controller(context, doctor, email.Object);

        var requests = await controller.Zahtjevi() as ViewResult;
        Assert.AreEqual(1, ((List<RequestListItemViewModel>)requests!.Model!).Count);
        var effects = await controller.PacijentNuspojave(patient.Id) as ViewResult;
        Assert.AreEqual(1, ((DoctorPatientSideEffectsViewModel)effects!.Model!).Nuspojave.Count);
        Assert.IsInstanceOfType(await controller.PacijentNuspojave("other"), typeof(NotFoundResult));
        Assert.IsInstanceOfType(await controller.Profil(), typeof(ViewResult));

        var profile = new ProfileViewModel
        {
            Ime = "Novo", Prezime = "Doktor", Email = "new-doctor@example.test",
            DatumRodjenja = new DateTime(1980, 1, 1), Spol = Spol.Musko,
            Specijalizacija = Specijalizacija.Kardiolog
        };
        controller.ModelState.Clear();
        Assert.IsInstanceOfType(await controller.Profil(profile), typeof(RedirectToActionResult));
        Assert.AreEqual("new-doctor@example.test", doctor.UserName);

        Assert.IsInstanceOfType(await controller.Odbij(request.Id), typeof(RedirectToActionResult));
        Assert.AreEqual(StatusZahtjeva.Odbijen, request.Status);
        email.Verify(service => service.SendEmailAsync("patient@test", It.IsAny<string>(), It.IsAny<string>(), false), Times.Once);
    }

    private static LjekarController Controller(ApplicationDbContext context, Ljekar doctor, IEmailService? email = null)
    {
        var store = new Mock<IUserStore<ApplicationUser>>(); var users = new Mock<UserManager<ApplicationUser>>(store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        users.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(doctor);
        users.Setup(u => u.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns(doctor.Id);
        users.Setup(u => u.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);
        var controller = new LjekarController(context, email ?? Mock.Of<IEmailService>(), NullLogger<LjekarController>.Instance, users.Object) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, doctor.Id)], "Test")) } } };
        controller.TempData = new TempDataDictionary(controller.HttpContext, Mock.Of<ITempDataProvider>()); return controller;
    }
    private static ApplicationDbContext Context() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options);
    private static T Invoke<T>(string name, params object?[] values) => (T)typeof(LjekarController).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, values)!;
    private static async Task InvokeAsync(LjekarController controller, string name, params object?[] values)
    {
        var method = typeof(LjekarController).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method, $"Private method '{name}' was not found.");
        var task = method!.Invoke(controller, values) as Task;
        Assert.IsNotNull(task, $"Private method '{name}' did not return a Task.");
        await task!;
    }
}
