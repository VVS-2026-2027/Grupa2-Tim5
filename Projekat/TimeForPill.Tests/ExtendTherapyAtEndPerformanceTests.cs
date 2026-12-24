using System.Diagnostics;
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

namespace TimeForPill.Tests;

[TestClass]
[DoNotParallelize]
public class ExtendTherapyAtEndPerformanceTests : UnitTestBase
{
    private const int Iterations = 10_000;
    private const int WarmupIterations = 1_000;
    private const int Repetitions = 5;

    // Performance test: compares a selected implementation against fixed histories.
    [DataTestMethod]
    [TestCategory("Performance")]
    [DataRow(3)]
    [DataRow(300)]
    public async Task MeasureExtendTherapyAtEnd(int existingDoseCount)
    {
        await using var context = CreateContext();
        var doctor = new Ljekar { Id = "performance-doctor" };
        var patient = new Pacijent
        {
            Id = "performance-patient",
            Ljekar = doctor,
            LjekarId = doctor.Id
        };
        var therapy = new Terapija
        {
            Naziv = "Performance therapy",
            Pacijent = patient,
            PacijentId = patient.Id,
            Pocetak = new DateTime(2026, 1, 1),
            Kraj = new DateTime(2026, 1, 1, 8, 0, 0),
            IntervalSati = 24,
            UkupanBrojDoza = existingDoseCount,
            BrojDozaPoObnovi = 3,
            Status = StatusTerapije.Cekanje
        };
        context.AddRange(doctor, patient, therapy);
        await context.SaveChangesAsync();

        var firstDoseTime = new DateTime(2026, 1, 1, 8, 0, 0);
        for (var index = 0; index < existingDoseCount; index++)
        {
            context.TerapijskeDoze.Add(new TerapijskaDoza
            {
                TerapijaId = therapy.Id,
                RedniBroj = index + 1,
                VrijemeUzimanja = firstDoseTime.AddHours(index),
                OriginalnoVrijemeUzimanja = firstDoseTime.AddHours(index),
                VrijemePodsjetnika = firstDoseTime.AddHours(index).AddMinutes(-5),
                Status = index % 4 == 0
                    ? StatusDoze.Uzeto
                    : StatusDoze.Cekanje
            });
        }
        await context.SaveChangesAsync();

        var controller = CreateController(context, doctor);
        var request = new Zahtjev { Terapija = therapy };
        var methodName =
            Environment.GetEnvironmentVariable("EXTEND_THERAPY_VARIANT")
            ?? "ExtendTherapyAtEndAsync3";
        var allowedMethods = new[]
        {
            "ExtendTherapyAtEndAsync0",
            "ExtendTherapyAtEndAsync1",
            "ExtendTherapyAtEndAsync2",
            "ExtendTherapyAtEndAsync3"
        };
        Assert.IsTrue(
            allowedMethods.Contains(methodName),
            $"Nepoznata verzija metode: {methodName}");

        var method = typeof(LjekarController).GetMethod(
            methodName,
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(method);
        var execute = (Func<Zahtjev, Task>)method!.CreateDelegate(
            typeof(Func<Zahtjev, Task>),
            controller);

        TestContext.WriteLine($"Method: {methodName}");
        TestContext.WriteLine($"Existing dose count: {existingDoseCount}");

        for (var index = 0; index < WarmupIterations; index++)
        {
            await execute(request);
            context.ChangeTracker.Clear();
        }

        var times = new double[Repetitions];
        var allocations = new long[Repetitions];
        for (var repetition = 0; repetition < Repetitions; repetition++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var stopwatch = Stopwatch.StartNew();
            var memoryBefore = GC.GetTotalAllocatedBytes();
            for (var index = 0; index < Iterations; index++)
            {
                await execute(request);
                context.ChangeTracker.Clear();
            }
            stopwatch.Stop();

            times[repetition] = stopwatch.Elapsed.TotalMilliseconds;
            allocations[repetition] =
                GC.GetTotalAllocatedBytes() - memoryBefore;
            TestContext.WriteLine(
                $"Run {repetition + 1}: " +
                $"{times[repetition]:F3} ms, " +
                $"{allocations[repetition]} bytes");
        }

        Array.Sort(times);
        Array.Sort(allocations);
        var medianTime = times[Repetitions / 2];
        var medianAllocation = allocations[Repetitions / 2];

        TestContext.WriteLine($"Iterations: {Iterations}");
        TestContext.WriteLine($"Warmup iterations: {WarmupIterations}");
        TestContext.WriteLine($"Repetitions: {Repetitions}");
        TestContext.WriteLine($"Median time: {medianTime:F3} ms");
        TestContext.WriteLine(
            $"Time per call: " +
            $"{medianTime * 1_000_000 / Iterations:F2} ns");
        TestContext.WriteLine($"Allocated memory: {medianAllocation} bytes");
        TestContext.WriteLine(
            $"Allocated per call: " +
            $"{(double)medianAllocation / Iterations:F2} bytes");

        await execute(request);
        var addedDoses = context.ChangeTracker
            .Entries<TerapijskaDoza>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .OrderBy(dose => dose.RedniBroj)
            .ToArray();
        Assert.AreEqual(3, addedDoses.Length);
        Assert.AreEqual(existingDoseCount + 1, addedDoses[0].RedniBroj);
        Assert.AreEqual(existingDoseCount + 2, addedDoses[1].RedniBroj);
        Assert.AreEqual(existingDoseCount + 3, addedDoses[2].RedniBroj);
        var expectedPendingDoseCount = Enumerable
            .Range(0, existingDoseCount)
            .Count(index => index % 4 != 0);
        Assert.AreEqual(
            expectedPendingDoseCount + 3,
            therapy.UkupanBrojDoza);
        Assert.AreEqual(
            addedDoses[2].VrijemeUzimanja,
            therapy.Kraj);
        context.ChangeTracker.Clear();
        Assert.AreEqual(existingDoseCount, await context.TerapijskeDoze.CountAsync());
    }

    private static ApplicationDbContext CreateContext()
    {
        return new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options);
    }

    private static LjekarController CreateController(
        ApplicationDbContext context,
        Ljekar doctor)
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var users = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        users.Setup(user => user.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(doctor);
        users.Setup(user => user.GetUserId(It.IsAny<ClaimsPrincipal>()))
            .Returns(doctor.Id);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, doctor.Id)],
                "PerformanceTest"))
        };
        var controller = new LjekarController(
            context,
            Mock.Of<IEmailService>(),
            NullLogger<LjekarController>.Instance,
            users.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };
        controller.TempData = new TempDataDictionary(
            httpContext,
            Mock.Of<ITempDataProvider>());
        return controller;
    }
}
