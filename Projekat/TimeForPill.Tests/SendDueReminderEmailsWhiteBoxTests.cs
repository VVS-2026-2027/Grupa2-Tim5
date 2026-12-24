using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TimeForPill.Data;
using TimeForPill.Models;
using TimeForPill.Services;

namespace TimeForPill.Tests;

[TestClass]
public class SendDueReminderEmailsWhiteBoxTests : UnitTestBase
{
    protected virtual Task ExecuteReminderAsync(
        DoseWorkflowService service)
    {
        return service.SendDueReminderEmailsAsync();
    }

    private static DoseWorkflowService CreateService(
        ApplicationDbContext context,
        Mock<IEmailService> email)
    {
        return new DoseWorkflowService(
            context,
            email.Object,
            Options.Create(new EmailSettings
            {
                AppUrl = "https://example.test"
            }),
            NullLogger<DoseWorkflowService>.Instance);
    }

    private static Mock<IEmailService> CreateEmailMock(
        bool fails = false)
    {
        var email = new Mock<IEmailService>(
            MockBehavior.Strict);

        var setup = email.Setup(x => x.SendEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<bool>()));

        if (fails)
        {
            setup.ThrowsAsync(
                new InvalidOperationException("SMTP error"));
        }
        else
        {
            setup.Returns(Task.CompletedTask);
        }

        return email;
    }

    private static async Task<TerapijskaDoza> SeedDoseAsync(
        ApplicationDbContext context,
        DateTime scheduledAt,
        Action<TerapijskaDoza>? configure = null)
    {
        var patient = TestInfrastructure.CreatePatient(
            Guid.NewGuid().ToString("N"));

        patient.Email = "pacijent@example.test";

        var medicine = new Lijek
        {
            Naziv = "Test lijek",
            Kategorija = "Test"
        };

        var therapy = TestInfrastructure.CreateTherapy(
            patient, medicine);

        therapy.Naziv = "Test terapija";

        var dose = TestInfrastructure.CreateDose(
            therapy, scheduledAt);

        configure?.Invoke(dose);

        context.TerapijskeDoze.Add(dose);

        await context.SaveChangesAsync();

        return dose;
    }

    private static async Task<TerapijskaDoza> ReloadDoseAsync(
        ApplicationDbContext context,
        int doseId)
    {
        context.ChangeTracker.Clear();

        return await context.TerapijskeDoze.SingleAsync(
            d => d.Id == doseId);
    }

    private static void VerifyEmailCount(
        Mock<IEmailService> email,
        int expectedCount)
    {
        email.Verify(x => x.SendEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<bool>()),
            Times.Exactly(expectedCount));
    }

    // TC-01: Loop Coverage (0 iteracija), Branch Coverage - prazna baza.
    /*Start → LINQ → OrderBy/Take → D6(F)
    → Slanje emailova / SaveChanges → Kraj*/
    [TestMethod]
    public async Task SendDue_remindersEmpty_DoesNotSendEmail()
    {
        //Arrange
        await using var context =
                TestInfrastructure.CreateContext();

        var email = CreateEmailMock();
        var service = CreateService(context, email);

        //Act
        await ExecuteReminderAsync(service);

        //Assert
        VerifyEmailCount(email, 0);
    }

    // TC-02: Statement Coverage, Branch Coverage,
    // Basis Path Testing - regularna putanja slanja.
    [TestMethod]
    public async Task SendDue_ValidDose_SendsAndMarksReminder()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3));

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 1);

        email.Verify(x => x.SendEmailAsync(
            "pacijent@example.test",
            "Vrijeme je za terapiju",
            It.Is<string>(body => body.Contains("Test lijek")),
            true),
            Times.Once);
    }

    // TC-03: Branch, Condition, MC/DC i Data Flow Coverage.
    // D3(False), D4(True), D7(True).
    [TestMethod]
    public async Task SendDue_IncorrectReminderTime_CorrectsAndSends()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var now = DateTime.Now;

        var dose = await SeedDoseAsync(
            context,
            now.AddMinutes(3),
            d => d.VrijemePodsjetnika = now.AddMinutes(15));

        var expectedTime =
            dose.VrijemeUzimanja.AddMinutes(-5);

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.AreEqual(
            expectedTime,
            savedDose.VrijemePodsjetnika);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 1);
    }

    // TC-04: Statement i Branch Coverage.
    // D10(True) za null, prazan string i razmake.
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public async Task SendDue_MissingEmail_MarksWithoutSending(
        string? address)
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3),
            d => d.Terapija!.Pacijent!.Email = address);

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 0);
    }

    // TC-05: Branch, Condition i MC/DC Coverage.
    // D1(False) za uzetu i propustenu dozu.
    [TestMethod]
    [DataRow(StatusDoze.Uzeto)]
    [DataRow(StatusDoze.Propusteno)]
    public async Task SendDue_NonWaitingDose_IsExcluded(
        StatusDoze status)
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3),
            d => d.Status = status);

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsFalse(savedDose.EmailPodsjetnikPoslan);

        Assert.AreEqual(status, savedDose.Status);

        VerifyEmailCount(email, 0);
    }

    // TC-06: Branch, Condition i MC/DC Coverage.
    // D2(False) - sprecavanje ponovnog slanja.
    [TestMethod]
    public async Task SendDue_AlreadySent_DoesNotSendAgain()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3),
            d => d.EmailPodsjetnikPoslan = true);

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 0);
    }

    // TC-07: Condition, Branch, Multiple Condition i MC/DC.
    // D3(False), D4(False) - prerano za slanje.
    [TestMethod]
    public async Task SendDue_FutureDose_IsExcluded()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(20));

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsFalse(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 0);
    }

    // TC-08: Condition, MC/DC i Data Flow Coverage.
    // Originalno vrijeme doze je starije od jednog sata.
    [TestMethod]
    public async Task SendDue_ExpiredOriginalTime_IsExcluded()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var now = DateTime.Now;

        var dose = await SeedDoseAsync(
            context,
            now.AddMinutes(3),
            d => d.OriginalnoVrijemeUzimanja =
                now.AddMinutes(-90));

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsFalse(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 0);
    }

    // TC-09: Branch, Condition i Data Flow Coverage.
    // Null-coalescing operator koristi vrijeme uzimanja.
    [TestMethod]
    public async Task SendDue_NullOriginalTime_UsesScheduledTime()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3),
            d => d.OriginalnoVrijemeUzimanja = null);

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsNull(savedDose.OriginalnoVrijemeUzimanja);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 1);
    }

    // TC-10: Branch, Statement i Basis Path Testing.
    // D9(False) - terapija nema povezanog pacijenta.
    [TestMethod]
    public async Task SendDue_NoPatient_MarksWithoutSending()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3),
            d =>
            {
                d.Terapija!.Pacijent = null;
                d.Terapija.PacijentId = null;
            });

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 0);
    }

    // TC-11: Branch, Data Flow i Basis Path Testing.
    // D12(False) - koristi naziv terapije umjesto naziva lijeka.
    [TestMethod]
    public async Task SendDue_NoMedicine_UsesTherapyName()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3),
            d =>
            {
                d.Terapija!.Lijek = null;
                d.Terapija.LijekId = null;
                d.Terapija.Naziv = "Test terapija";
            });

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 1);

        email.Verify(x => x.SendEmailAsync(
            "pacijent@example.test",
            "Vrijeme je za terapiju",
            It.Is<string>(body =>
                body.Contains("Test terapija")),
            true),
            Times.Once);
    }

    // TC-12: Error Handling i Data Flow Testing.
    // Simulacija greske pri slanju email podsjetnika.
    [TestMethod]
    public async Task SendDue_EmailFailure_LeavesReminderUnsent()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(3));

        var email = CreateEmailMock(fails: true);

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsFalse(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 1);
    }

    // TC-13: Loop, Branch i Statement Coverage.
    // Dvije iteracije - continue ne prekida cijelu petlju.
    [TestMethod]
    public async Task SendDue_TwoDoses_ContinuesAfterMissingEmail()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var now = DateTime.Now;

        var firstDose = await SeedDoseAsync(
            context,
            now.AddMinutes(1),
            d => d.Terapija!.Pacijent!.Email = null);

        var secondDose = await SeedDoseAsync(
            context,
            now.AddMinutes(3),
            d => d.Terapija!.Lijek!.Naziv = "Drugi lijek");

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedFirst = await ReloadDoseAsync(
            context, firstDose.Id);

        var savedSecond = await ReloadDoseAsync(
            context, secondDose.Id);

        Assert.IsTrue(savedFirst.EmailPodsjetnikPoslan);
        Assert.IsTrue(savedSecond.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 1);

        email.Verify(x => x.SendEmailAsync(
            "pacijent@example.test",
            "Vrijeme je za terapiju",
            It.Is<string>(body => body.Contains("Drugi lijek")),
            true),
            Times.Once);
    }

    // TC-14: Loop Coverage i Boundary Value Testing.
    // Provjera granica 24, 25 i 26 doza i ispravnog sortiranja.
    [TestMethod]
    [DataRow(24)]
    [DataRow(25)]
    [DataRow(26)]
    public async Task SendDue_BatchLimit_ProcessesEarliest25(
        int doseCount)
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var now = DateTime.Now;

        for (int i = doseCount - 1; i >= 0; i--)
        {
            await SeedDoseAsync(
                context,
                now.AddMinutes(-10).AddSeconds(i));
        }

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        context.ChangeTracker.Clear();

        var savedDoses = await context.TerapijskeDoze
            .OrderBy(d => d.VrijemeUzimanja)
            .ToListAsync();

        var expectedCount = Math.Min(doseCount, 25);

        Assert.AreEqual(doseCount, savedDoses.Count);

        Assert.AreEqual(
            expectedCount,
            savedDoses.Count(d => d.EmailPodsjetnikPoslan));

        for (int i = 0; i < savedDoses.Count; i++)
        {
            Assert.AreEqual(
                i < expectedCount,
                savedDoses[i].EmailPodsjetnikPoslan);
        }

        VerifyEmailCount(email, expectedCount);
    }

    // TC-15: Condition, Multiple Condition i MC/DC Coverage.
    // Prvi OR uslov je True, drugi logicki False.
    [TestMethod]
    public async Task SendDue_EarlyReminderWithFutureDose_IsProcessed()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var now = DateTime.Now;

        var dose = await SeedDoseAsync(
            context,
            now.AddMinutes(20),
            d => d.VrijemePodsjetnika = now.AddMinutes(-2));

        var expectedTime =
            dose.VrijemeUzimanja.AddMinutes(-5);

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.AreEqual(
            expectedTime,
            savedDose.VrijemePodsjetnika);

        Assert.IsTrue(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 1);
    }

    // TC-16: Condition, Data Flow i Branch Coverage.
    // Null originalno vrijeme i prestaro vrijeme uzimanja.
    [TestMethod]
    public async Task SendDue_NullOriginalAndExpiredDose_IsExcluded()
    {
        // Arrange
        await using var context =
            TestInfrastructure.CreateContext();

        var dose = await SeedDoseAsync(
            context,
            DateTime.Now.AddMinutes(-90),
            d => d.OriginalnoVrijemeUzimanja = null);

        var email = CreateEmailMock();

        context.ChangeTracker.Clear();

        // Act
        await ExecuteReminderAsync(CreateService(context, email));

        // Assert
        var savedDose = await ReloadDoseAsync(
            context, dose.Id);

        Assert.IsNull(savedDose.OriginalnoVrijemeUzimanja);

        Assert.IsFalse(savedDose.EmailPodsjetnikPoslan);

        VerifyEmailCount(email, 0);
    }
}



[TestClass]
public sealed class SendDueReminderEmailsWhiteBoxV1Tests
    : SendDueReminderEmailsWhiteBoxTests
{
    protected override Task ExecuteReminderAsync(
        DoseWorkflowService service)
    {
        return service.SendDueReminderEmailsAsync1();
    }
}

[TestClass]
public sealed class SendDueReminderEmailsWhiteBoxV2Tests
    : SendDueReminderEmailsWhiteBoxTests
{
    protected override Task ExecuteReminderAsync(
        DoseWorkflowService service)
    {
        return service.SendDueReminderEmailsAsync2();
    }
}

[TestClass]
public sealed class SendDueReminderEmailsWhiteBoxV3Tests
    : SendDueReminderEmailsWhiteBoxTests
{
    protected override Task ExecuteReminderAsync(
        DoseWorkflowService service)
    {
        return service.SendDueReminderEmailsAsync3();
    }
}

[TestClass]
public sealed class SendDueReminderEmailsWhiteBoxV4Tests
    : SendDueReminderEmailsWhiteBoxTests
{
    protected override Task ExecuteReminderAsync(
        DoseWorkflowService service)
    {
        return service.SendDueReminderEmailsAsync4();
    }
}