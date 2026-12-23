using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TimeForPill.Data;
using TimeForPill.Models;
using TimeForPill.Services;

namespace TimeForPill.Tests;

[TestClass]
public class IncrementDailyStatisticsWhiteBoxTests : UnitTestBase
{
    private static readonly DateTime Dan = new(2026, 12, 10);

    private static TerapijskaDoza Doza(string? pacijentId, DateTime vrijeme) => new()
    {
        Terapija = pacijentId == null ? null : new Terapija { PacijentId = pacijentId },
        VrijemeUzimanja = vrijeme
    };

    private static Task Pozovi(string metoda, ApplicationDbContext context, StatusDoze status, params TerapijskaDoza[] doze)
    {
        var service = new DoseWorkflowService(
            context,
            new Mock<IEmailService>().Object,
            Options.Create(new EmailSettings()),
            NullLogger<DoseWorkflowService>.Instance);

        var info = typeof(DoseWorkflowService).GetMethod(
            metoda,
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        return (Task)info.Invoke(service, new object[] { doze, status })!;
    }

    // Loop coverage: 0 iteracija petlje.
    // Path coverage: put 1 (ulaz - nema grupa - izlaz).
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task PraznaLista_NeKreiraStatistiku(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();

        await Pozovi(metoda, context, StatusDoze.Uzeto);

        Assert.AreEqual(0, context.PacijentDnevneStatistike.Local.Count);
    }

    // Branch coverage: operator ?. kada je Terapija null.
    // Path coverage: put 2 (doza se odbacuje, petlja se ne izvrsava).
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task DozaBezTerapije_SePreskace(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();

        await Pozovi(metoda, context, StatusDoze.Uzeto, Doza(null, Dan));

        Assert.AreEqual(0, context.PacijentDnevneStatistike.Local.Count);
    }

    // Condition coverage: Terapija postoji, ali je PacijentId prazan (uslov filtera je netacan).
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task PrazanPacijentId_SePreskace(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();

        await Pozovi(metoda, context, StatusDoze.Uzeto, Doza("   ", Dan));

        Assert.AreEqual(0, context.PacijentDnevneStatistike.Local.Count);
    }

    // Statement i branch coverage: statistic == null (true), status == Uzeto (true).
    // Loop coverage: tacno 1 iteracija.
    // Data flow: statistic definisana sa new, koristena u grani Uzeto.
    // Path coverage: put 3.
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task NovaStatistika_Uzeto_PovecavaBrojUzetih(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();

        await Pozovi(metoda, context, StatusDoze.Uzeto, Doza("p1", Dan.AddHours(8)), Doza("p1", Dan.AddHours(20)));

        var statistika = context.PacijentDnevneStatistike.Local.Single();
        Assert.AreEqual(2, statistika.BrojUzetih);
        Assert.AreEqual(0, statistika.BrojPropustenih);
        Assert.AreEqual(Dan, statistika.Datum);
    }

    // Branch coverage: status == Uzeto (false), status == Propusteno (true).
    // Data flow: statistic definisana sa new, koristena u grani Propusteno.
    // Path coverage: put 4.
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task NovaStatistika_Propusteno_PovecavaBrojPropustenih(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();

        await Pozovi(metoda, context, StatusDoze.Propusteno, Doza("p1", Dan));

        var statistika = context.PacijentDnevneStatistike.Local.Single();
        Assert.AreEqual(0, statistika.BrojUzetih);
        Assert.AreEqual(1, statistika.BrojPropustenih);
    }

    // Branch coverage: status == Uzeto (false), status == Propusteno (false).
    // Path coverage: put 5.
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task DrugiStatus_NeMijenjaBrojace(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();

        await Pozovi(metoda, context, StatusDoze.Cekanje, Doza("p1", Dan));

        var statistika = context.PacijentDnevneStatistike.Local.Single();
        Assert.AreEqual(0, statistika.BrojUzetih);
        Assert.AreEqual(0, statistika.BrojPropustenih);
    }

    // Branch coverage: statistic == null (false).
    // Condition i MC/DC coverage za &&: oba uslova tacna.
    // Data flow: statistic definisana upitom iz baze, koristena u grani Uzeto.
    // Path coverage: put 6.
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task PostojecaStatistika_SeAzurira(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();
        context.PacijentDnevneStatistike.Add(new PacijentDnevnaStatistika { PacijentId = "p1", Datum = Dan, BrojUzetih = 3 });
        await context.SaveChangesAsync();

        await Pozovi(metoda, context, StatusDoze.Uzeto, Doza("p1", Dan));

        Assert.AreEqual(4, context.PacijentDnevneStatistike.Local.Single().BrojUzetih);
    }

    // Condition i MC/DC coverage za &&: prvi uslov netacan (drugi pacijent, isti datum).
    // Path coverage: put 7.
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task DrugiPacijent_IstiDatum_KreiraNovuStatistiku(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();
        context.PacijentDnevneStatistike.Add(new PacijentDnevnaStatistika { PacijentId = "p2", Datum = Dan });
        await context.SaveChangesAsync();

        await Pozovi(metoda, context, StatusDoze.Uzeto, Doza("p1", Dan));

        Assert.AreEqual(2, context.PacijentDnevneStatistike.Local.Count);
    }

    // Condition i MC/DC coverage za &&: prvi uslov tacan, drugi netacan (isti pacijent, drugi datum).
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task IstiPacijent_DrugiDatum_KreiraNovuStatistiku(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();
        context.PacijentDnevneStatistike.Add(new PacijentDnevnaStatistika { PacijentId = "p1", Datum = Dan.AddDays(-1) });
        await context.SaveChangesAsync();

        await Pozovi(metoda, context, StatusDoze.Uzeto, Doza("p1", Dan));

        Assert.AreEqual(2, context.PacijentDnevneStatistike.Local.Count);
    }

    // Loop coverage: 2 iteracije (dvije grupe).
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task DvijeGrupe_KreiraDvijeStatistike(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();

        await Pozovi(metoda, context, StatusDoze.Uzeto, Doza("p1", Dan), Doza("p2", Dan));

        Assert.AreEqual(2, context.PacijentDnevneStatistike.Local.Count);
    }

    // Loop coverage: vise iteracija (pet grupa).
    [TestMethod]
    [DataRow("IncrementDailyStatisticsAsync")]
    [DataRow("IncrementDailyStatisticsAsync1")]
    [DataRow("IncrementDailyStatisticsAsync2")]
    [DataRow("IncrementDailyStatisticsAsync3")]
    [DataRow("IncrementDailyStatisticsAsync4")]
    public async Task PetGrupa_KreiraPetStatistika(string metoda)
    {
        await using var context = TestInfrastructure.CreateContext();
        var doze = Enumerable.Range(0, 5).Select(i => Doza("p1", Dan.AddDays(i))).ToArray();

        await Pozovi(metoda, context, StatusDoze.Propusteno, doze);

        Assert.AreEqual(5, context.PacijentDnevneStatistike.Local.Count);
    }
}
