using System.Diagnostics;
using System.Reflection;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TimeForPill.Data;
using TimeForPill.Models;
using TimeForPill.Services;

namespace TimeForPill.Tests;

[TestClass]
public class IncrementDailyStatisticsPerformanceTests : UnitTestBase
{
    private const int Pacijenata = 20;
    private const int Dana = 10;
    private const int Zagrijavanje = 20;
    private const int BrojPokretanja = 500;

    public TestContext TestContext { get; set; } = null!;

    private static List<TerapijskaDoza> NapraviDoze()
    {
        var pocetak = new DateTime(2026, 12, 1);
        var doze = new List<TerapijskaDoza>();
        for (var p = 0; p < Pacijenata; p++)
        {
            for (var d = 0; d < Dana; d++)
            {
                for (var k = 0; k < 3; k++)
                {
                    doze.Add(new TerapijskaDoza
                    {
                        Terapija = new Terapija { PacijentId = "pacijent" + p },
                        VrijemeUzimanja = pocetak.AddDays(d).AddHours(8 + k * 6)
                    });
                }
            }
        }
        return doze;
    }

    private static async Task<ApplicationDbContext> NapraviKontekst()
    {
        var context = TestInfrastructure.CreateContext();
        var pocetak = new DateTime(2026, 12, 1);
        for (var p = 0; p < Pacijenata; p += 2)
        {
            for (var d = 0; d < Dana; d++)
            {
                context.PacijentDnevneStatistike.Add(new PacijentDnevnaStatistika
                {
                    PacijentId = "pacijent" + p,
                    Datum = pocetak.AddDays(d)
                });
            }
        }
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return context;
    }

    [TestMethod]
    public async Task MjerenjeVremenaIMemorije()
    {
        var doze = NapraviDoze();
        var izvjestaj = new StringBuilder();
        izvjestaj.AppendLine($"Doza: {doze.Count}, grupa: {Pacijenata * Dana}, pokretanja: {BrojPokretanja}");
        izvjestaj.AppendLine("Verzija | Prosjecno vrijeme (ms) | Prosjecna alocirana memorija (KB)");

        foreach (var sufiks in new[] { "", "1", "2", "3", "4" })
        {
            var ime = "IncrementDailyStatisticsAsync" + sufiks;
            var metoda = typeof(DoseWorkflowService).GetMethod(ime, BindingFlags.Instance | BindingFlags.NonPublic);
            if (metoda == null)
            {
                continue;
            }

            await using var context = await NapraviKontekst();
            var service = new DoseWorkflowService(
                context,
                new Mock<IEmailService>().Object,
                Options.Create(new EmailSettings()),
                NullLogger<DoseWorkflowService>.Instance);

            long ukupnoTikova = 0;
            long ukupnoBajtova = 0;

            for (var i = 0; i < Zagrijavanje + BrojPokretanja; i++)
            {
                var bajtoviPrije = GC.GetAllocatedBytesForCurrentThread();
                var start = Stopwatch.GetTimestamp();

                await (Task)metoda.Invoke(service, new object[] { doze, StatusDoze.Uzeto })!;

                var kraj = Stopwatch.GetTimestamp();
                var bajtoviPoslije = GC.GetAllocatedBytesForCurrentThread();

                if (i >= Zagrijavanje)
                {
                    ukupnoTikova += kraj - start;
                    ukupnoBajtova += bajtoviPoslije - bajtoviPrije;
                }

                context.ChangeTracker.Clear();
            }

            var ms = ukupnoTikova * 1000.0 / Stopwatch.Frequency / BrojPokretanja;
            var kb = ukupnoBajtova / 1024.0 / BrojPokretanja;
            izvjestaj.AppendLine($"{ime} | {ms:F3} | {kb:F1}");
        }

        TestContext.WriteLine(izvjestaj.ToString());
        Console.WriteLine(izvjestaj.ToString());
    }
}
