using BenchmarkDotNet.Running;
using TimeForPill.ReminderBenchmarks;

BenchmarkRunner.Run<SendDueReminderEmailsBenchmarks>();