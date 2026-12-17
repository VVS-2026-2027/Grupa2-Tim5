using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TimeForPill.Models;
using TimeForPill.Services;

namespace TimeForPill.Tests;

[TestClass]
public class DoseWorkflowWhiteBoxTests
{
    private const string ContactEmail = "kontakt@example.test";

    private static List<TerapijskaDoza> CreateDoses(
        int count,
        string? email = ContactEmail,
        string? firstName = "Amina",
        string? lastName = "Kovac")
    {
        var patient = new Pacijent
        {
            Id = "patient-test",
            Ime = firstName!,
            Prezime = lastName!,
            KontaktOsoba = new KontaktOsoba
            {
                Email = email!
            }
        };

        var therapy = new Terapija
        {
            Pacijent = patient,
            PacijentId = patient.Id
        };

        return Enumerable.Range(1, count)
            .Select(i => new TerapijskaDoza
            {
                Id = i,
                RedniBroj = i,
                Terapija = therapy,
                Status = StatusDoze.Propusteno,
                KontaktObavijestPoslana = false
            })
            .ToList();
    }

    private static IList ExecuteMethod(
        IReadOnlyList<TerapijskaDoza> doses)
    {
        using var context = TestInfrastructure.CreateContext();

        var emailService =
            new Mock<IEmailService>(MockBehavior.Strict);

        var service = new DoseWorkflowService(
            context,
            emailService.Object,
            Options.Create(new EmailSettings()),
            NullLogger<DoseWorkflowService>.Instance);

        var serviceType = typeof(DoseWorkflowService);

        var method = serviceType.GetMethod(
            "QueueContactNotificationIfNeeded",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(method);

        var notificationType = serviceType.GetNestedType(
            "ContactEmailNotification",
            BindingFlags.NonPublic);

        Assert.IsNotNull(notificationType);

        var listType = typeof(List<>)
            .MakeGenericType(notificationType!);

        var emailJobs =
            (IList)Activator.CreateInstance(listType)!;

        method!.Invoke(
            service,
            new object[] { doses, emailJobs });

        emailService.VerifyNoOtherCalls();

        return emailJobs;
    }

    private static T ReadProperty<T>(
        object notification,
        string propertyName)
    {
        var property = notification.GetType()
            .GetProperty(propertyName);

        Assert.IsNotNull(property);

        return (T)property!.GetValue(notification)!;
    }

    // Condition coverage, branch coverage, basis path:
    // Prazna kolekcija - prvi uslov OR izraza je tacan.
    [TestMethod]
    public void EmptyStreak_DoesNotQueueNotification()
    {
        var doses = CreateDoses(0);

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);
    }

    // Condition coverage, branch coverage, basis path:
    // Broj doza je pozitivan, ali nije djeljiv sa tri.
    [DataTestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(5)]
    [DataRow(7)]
    public void NonMultipleOfThree_DoesNotQueueNotification(
        int count)
    {
        var doses = CreateDoses(count);

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);

        Assert.IsTrue(doses.All(
            d => !d.KontaktObavijestPoslana));
    }

    // Branch coverage, condition coverage, basis path:
    // Posljednja doza vec je oznacena kao obavijestena.
    [TestMethod]
    public void AlreadyNotified_DoesNotQueueDuplicate()
    {
        var doses = CreateDoses(3);
        doses[^1].KontaktObavijestPoslana = true;

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);
        Assert.IsTrue(doses[^1].KontaktObavijestPoslana);
        Assert.IsFalse(doses[0].KontaktObavijestPoslana);
        Assert.IsFalse(doses[1].KontaktObavijestPoslana);
    }

    // Statement coverage, branch coverage, basis path:
    // Ispravni podaci i broj doza djeljiv sa tri.
    [DataTestMethod]
    [DataRow(3)]
    [DataRow(6)]
    [DataRow(9)]
    public void ValidStreak_QueuesCorrectNotification(
        int count)
    {
        var doses = CreateDoses(count);

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(1, jobs.Count);

        var job = jobs[0]!;

        Assert.AreEqual(
            ContactEmail,
            ReadProperty<string>(job, "To"));

        Assert.AreEqual(
            "Upozorenje o terapiji",
            ReadProperty<string>(job, "Subject"));

        Assert.AreEqual(
            $"Pacijent Amina Kovac je propustio {count} uzastopnih doza terapije. Molimo provjerite njegovo stanje.",
            ReadProperty<string>(job, "Body"));

        Assert.AreEqual(
            "patient-test",
            ReadProperty<string>(job, "PacijentId"));

        var queuedDoses =
            ReadProperty<IReadOnlyList<TerapijskaDoza>>(
                job, "Doze");

        CollectionAssert.AreEqual(
            doses.ToArray(),
            queuedDoses.ToArray());

        Assert.AreNotSame(doses, queuedDoses);

        Assert.IsTrue(doses.All(
            d => !d.KontaktObavijestPoslana));
    }

    // Statement coverage, branch coverage, loop testing:
    // Email adresa je null, prazna ili sadrzi razmake.
    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void MissingEmail_MarksAllDoses(
        string? email)
    {
        var doses = CreateDoses(3, email);

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);

        Assert.IsTrue(doses.All(
            d => d.KontaktObavijestPoslana));
    }

    // Loop testing:
    // Najmanji dostupan broj iteracija i veci broj iteracija.
    [DataTestMethod]
    [DataRow(3)]
    [DataRow(6)]
    [DataRow(9)]
    [DataRow(30)]
    public void MissingEmail_LoopMarksEveryDose(
        int count)
    {
        var doses = CreateDoses(count, "");

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);

        Assert.AreEqual(
            count,
            doses.Count(d => d.KontaktObavijestPoslana));
    }

    // Branch coverage, null-conditional operator:
    // Posljednja doza nema pridruzenu terapiju.
    [TestMethod]
    public void MissingTherapy_MarksAllDoses()
    {
        var doses = CreateDoses(3);
        doses[^1].Terapija = null;

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);

        Assert.IsTrue(doses.All(
            d => d.KontaktObavijestPoslana));
    }

    // Branch coverage, null-conditional operator:
    // Terapija nema pridruzenog pacijenta.
    [TestMethod]
    public void MissingPatient_MarksAllDoses()
    {
        var doses = CreateDoses(3);
        doses[^1].Terapija!.Pacijent = null;

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);

        Assert.IsTrue(doses.All(
            d => d.KontaktObavijestPoslana));
    }

    // Branch coverage, null-conditional operator:
    // Pacijent nema kontakt osobu.
    [TestMethod]
    public void MissingContact_MarksAllDoses()
    {
        var doses = CreateDoses(3);

        doses[^1].Terapija!.Pacijent!
            .KontaktOsoba = null!;

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(0, jobs.Count);

        Assert.IsTrue(doses.All(
            d => d.KontaktObavijestPoslana));
    }

    // Statement coverage, branch coverage, basis path:
    // Prazno ime i prezime aktiviraju zamjenski naziv.
    [DataTestMethod]
    [DataRow("", "")]
    [DataRow("   ", "   ")]
    [DataRow(null, null)]
    public void MissingPatientName_UsesFallbackName(
        string? firstName,
        string? lastName)
    {
        var doses = CreateDoses(
            3, ContactEmail, firstName, lastName);

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(1, jobs.Count);

        Assert.AreEqual(
            "Pacijent Pacijent je propustio 3 uzastopnih doza terapije. Molimo provjerite njegovo stanje.",
            ReadProperty<string>(jobs[0]!, "Body"));
    }

    // Condition and branch coverage:
    // Samo ime ili samo prezime je dostupno.
    [DataTestMethod]
    [DataRow("Amina", "", "Amina")]
    [DataRow("", "Kovac", "Kovac")]
    public void PartialPatientName_UsesAvailableName(
        string firstName,
        string lastName,
        string expectedName)
    {
        var doses = CreateDoses(
            3, ContactEmail, firstName, lastName);

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(1, jobs.Count);

        Assert.AreEqual(
            $"Pacijent {expectedName} je propustio 3 uzastopnih doza terapije. Molimo provjerite njegovo stanje.",
            ReadProperty<string>(jobs[0]!, "Body"));
    }

    // Path testing:
    // Ranija doza je oznacena, ali posljednja nije.
    [TestMethod]
    public void EarlierDoseNotified_StillQueuesNotification()
    {
        var doses = CreateDoses(6);
        doses[0].KontaktObavijestPoslana = true;

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(1, jobs.Count);
        Assert.IsTrue(doses[0].KontaktObavijestPoslana);
        Assert.IsFalse(doses[^1].KontaktObavijestPoslana);
    }

    // Path testing:
    // Nedostaje identifikator pacijenta, ali email postoji.
    [TestMethod]
    public void MissingPatientId_QueuesNotification()
    {
        var doses = CreateDoses(3);
        doses[^1].Terapija!.PacijentId = null;

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(1, jobs.Count);

        Assert.IsNull(
            ReadProperty<string?>(jobs[0]!, "PacijentId"));
    }

    // Path testing:
    // Kolekcija doza u obavijesti predstavlja kopiju liste.
    [TestMethod]
    public void QueuedNotification_PreservesDoseList()
    {
        var doses = CreateDoses(3);

        var jobs = ExecuteMethod(doses);

        Assert.AreEqual(1, jobs.Count);

        var queuedDoses =
            ReadProperty<IReadOnlyList<TerapijskaDoza>>(
                jobs[0]!, "Doze");

        doses.Clear();

        Assert.AreEqual(3, queuedDoses.Count);
    }
}
