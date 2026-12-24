using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TimeForPill.Data;
using TimeForPill.Models;
using TimeForPill.Services;

namespace TimeForPill.ReminderBenchmarks;

[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net80,
    launchCount: 1,
    warmupCount: 5,
    iterationCount: 15)]
public class SendDueReminderEmailsBenchmarks
{
    private const int RunsPerIteration = 400;

    private static readonly InMemoryDatabaseRoot DatabaseRoot = new();

    private readonly List<BenchmarkRun> _runs = new();

    private bool _executed;

    [IterationSetup]
    public void Setup()
    {
        _executed = false;

        for (int i = 0; i < RunsPerIteration; i++)
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(
                        $"ReminderBenchmark-{i}", DatabaseRoot)
                    .Options;

            var context = new ApplicationDbContext(options);

            context.Database.EnsureDeleted();

            SeedDatabase(context);

            var emailService = new FakeEmailService();

            var service = new DoseWorkflowService(
                context,
                emailService,
                Options.Create(new EmailSettings()),
                NullLogger<DoseWorkflowService>.Instance);

            _runs.Add(new BenchmarkRun(
                context,
                service,
                emailService));
        }
    }

    [Benchmark(Baseline = true,
        OperationsPerInvoke = RunsPerIteration)]
    public async Task Baseline()
    {
        foreach (var run in _runs)
        {
            await run.Service.SendDueReminderEmailsAsync();
        }

        _executed = true;
    }

    [Benchmark(OperationsPerInvoke = RunsPerIteration)]
    public async Task Tuning1()
    {
        foreach (var run in _runs)
        {
            await run.Service.SendDueReminderEmailsAsync1();
        }

        _executed = true;
    }

    [Benchmark(OperationsPerInvoke = RunsPerIteration)]
    public async Task Tuning2()
    {
        foreach (var run in _runs)
        {
            await run.Service.SendDueReminderEmailsAsync2();
        }

        _executed = true;
    }

    [Benchmark(OperationsPerInvoke = RunsPerIteration)]
    public async Task Tuning3()
    {
        foreach (var run in _runs)
        {
            await run.Service.SendDueReminderEmailsAsync3();
        }

        _executed = true;
    }

    [Benchmark(OperationsPerInvoke = RunsPerIteration)]
    public async Task Refactored()
    {
        foreach (var run in _runs)
        {
            await run.Service.SendDueReminderEmailsAsync4();
        }

        _executed = true;
    }

    [IterationCleanup]
    public void Cleanup()
    {
        try
        {
            if (_executed)
            {
                foreach (var run in _runs)
                {
                    int marked = run.Context.TerapijskeDoze
                        .Count(d => d.EmailPodsjetnikPoslan);

                    if (run.EmailService.SentCount != 20 ||
                        marked != 30)
                    {
                        throw new InvalidOperationException(
                            "Benchmark scenario produced unexpected results.");
                    }
                }
            }
        }
        finally
        {
            foreach (var run in _runs)
            {
                run.Context.Dispose();
            }

            _runs.Clear();
        }
    }

    private static void SeedDatabase(
        ApplicationDbContext context)
    {
        var now = DateTime.Now;

        var therapies = new List<Terapija>();

        for (int i = 0; i < 5; i++)
        {
            var patient = new Pacijent
            {
                Id = $"patient-{i}",
                UserName = $"patient-{i}",
                Email = i == 4
                    ? null
                    : $"patient-{i}@example.test",

                Ime = "Test",
                Prezime = "Pacijent",
                DatumRodjenja = new DateTime(1990, 1, 1),
                Spol = Spol.Zensko,
                KontaktOsoba = null!
            };

            var medicine = new Lijek
            {
                Naziv = $"Test lijek {i}",
                Kategorija = "Test"
            };

            var therapy = new Terapija
            {
                Naziv = $"Test terapija {i}",
                Pacijent = patient,
                Lijek = medicine,
                Status = StatusTerapije.Cekanje,
                Pocetak = now.Date,
                Kraj = now.Date.AddDays(2),
                DnevnaDoza = 1,
                UkupanBrojDoza = 8,
                BrojDozaPoObnovi = 8,
                IntervalSati = 24
            };

            therapies.Add(therapy);
        }

        for (int i = 0; i < 40; i++)
        {
            var doseTime = i >= 30 && i < 35
                ? now.AddMinutes(30).AddSeconds(i)
                : now.AddMinutes(1).AddSeconds(i);

            var dose = new TerapijskaDoza
            {
                Terapija = therapies[i % 5],
                RedniBroj = i / 5 + 1,
                VrijemeUzimanja = doseTime,
                OriginalnoVrijemeUzimanja = doseTime,
                VrijemePodsjetnika = doseTime.AddMinutes(-5),
                Status = StatusDoze.Cekanje,
                EmailPodsjetnikPoslan = i >= 35
            };

            context.TerapijskeDoze.Add(dose);
        }

        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private sealed record BenchmarkRun(
        ApplicationDbContext Context,
        DoseWorkflowService Service,
        FakeEmailService EmailService);

    private sealed class FakeEmailService : IEmailService
    {
        private int _sentCount;

        public int SentCount => _sentCount;

        public Task SendEmailAsync(
            string to,
            string subject,
            string body,
            bool isBodyHtml = false)
        {
            Interlocked.Increment(ref _sentCount);

            return Task.CompletedTask;
        }
    }
}