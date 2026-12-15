
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Linq.Expressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TimeForPill.Models;
using TimeForPill.Services;

namespace TimeForPill.Tests;

[TestClass]
public class DoseWorkflowPerformanceTests
{
    private const int Iterations = 100000;
    private const int WarmupIterations = 10000;
    private const int Repetitions = 5;

    public TestContext TestContext { get; set; } = null!;

    private static List<TerapijskaDoza> CreateDoses(
        int count, string email)
    {
        var patient = new Pacijent
        {
            Id = "performance-test",
            Ime = "Amina",
            Prezime = "Kovac",
            KontaktOsoba = new KontaktOsoba
            {
                Email = email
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

    [DataTestMethod]
    [TestCategory("Performance")]
    [DataRow(3)]
    [DataRow(30)]
    [DataRow(300)]
    public void MeasureNotificationPerformance(int doseCount)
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

        // Izbor verzije metode za mjerenje performansi.
        string methodName =
            Environment.GetEnvironmentVariable(
                "DOSE_WORKFLOW_VARIANT")
            ?? "QueueContactNotificationIfNeeded";

        string[] allowedMethods =
        {
            "QueueContactNotificationIfNeeded0",
            "QueueContactNotificationIfNeeded1",
            "QueueContactNotificationIfNeeded2",
            "QueueContactNotificationIfNeeded3",
            "QueueContactNotificationIfNeeded"
        };

        Assert.IsTrue(
            allowedMethods.Contains(methodName),
            $"Nepoznata verzija metode: {methodName}");

        var method = serviceType.GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(method);

        var notificationType = serviceType.GetNestedType(
            "ContactEmailNotification",
            BindingFlags.NonPublic);

        Assert.IsNotNull(notificationType);

        var listType = typeof(List<>)
            .MakeGenericType(notificationType!);

        var jobs = (IList)Activator.CreateInstance(listType)!;

        var doses = CreateDoses(
            doseCount, "kontakt@example.test");

        // Priprema delegata izvan mjerenja.
        var dosesParameter = Expression.Parameter(
            typeof(IReadOnlyList<TerapijskaDoza>), "doses");

        var jobsParameter = Expression.Parameter(
            typeof(IList), "jobs");

        var call = Expression.Call(
            Expression.Constant(service),
            method!,
            dosesParameter,
            Expression.Convert(
                jobsParameter,
                method!.GetParameters()[1].ParameterType));

        var execute = Expression.Lambda<
            Action<IReadOnlyList<TerapijskaDoza>, IList>>(
                call,
                dosesParameter,
                jobsParameter).Compile();

        TestContext.WriteLine(
            $"Method: {methodName}");

        // Zagrijavanje prije mjerenja.
        for (int i = 0; i < WarmupIterations; i++)
        {
            execute(doses, jobs);
            jobs.Clear();
        }

        var times = new double[Repetitions];
        var allocations = new long[Repetitions];

        for (int run = 0; run < Repetitions; run++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var stopwatch = new Stopwatch();

            long memoryBefore =
                GC.GetAllocatedBytesForCurrentThread();

            stopwatch.Start();

            for (int i = 0; i < Iterations; i++)
            {
                execute(doses, jobs);
                jobs.Clear();
            }

            stopwatch.Stop();

            long memoryAfter =
                GC.GetAllocatedBytesForCurrentThread();

            times[run] =
                stopwatch.Elapsed.TotalMilliseconds;

            allocations[run] =
                memoryAfter - memoryBefore;

            TestContext.WriteLine(
                $"Run {run + 1}: " +
                $"{times[run]:F3} ms, " +
                $"{allocations[run]} bytes");
        }

        Array.Sort(times);
        Array.Sort(allocations);

        double medianTime = times[Repetitions / 2];
        long medianMemory = allocations[Repetitions / 2];

        TestContext.WriteLine(
            "========================================");

        TestContext.WriteLine(
            $"Method: {methodName}");

        TestContext.WriteLine(
            $"Dose count: {doseCount}");

        TestContext.WriteLine(
            $"Iterations: {Iterations}");

        TestContext.WriteLine(
            $"Warmup iterations: {WarmupIterations}");

        TestContext.WriteLine(
            $"Repetitions: {Repetitions}");

        TestContext.WriteLine(
            $"Median time: {medianTime:F3} ms");

        TestContext.WriteLine(
            $"Time per call: " +
            $"{medianTime * 1000000 / Iterations:F2} ns");

        TestContext.WriteLine(
            $"Allocated memory: {medianMemory} bytes");

        TestContext.WriteLine(
            $"Allocated per call: " +
            $"{(double)medianMemory / Iterations:F2} bytes");

        TestContext.WriteLine(
            "========================================");

        // Provjera rezultata odabrane metode.
        execute(doses, jobs);

        Assert.AreEqual(1, jobs.Count);

        emailService.VerifyNoOtherCalls();
    }
}
