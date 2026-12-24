using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net;
using TimeForPill.Data;
using TimeForPill.Models;

namespace TimeForPill.Services
{
    public class DoseWorkflowService : IDoseWorkflowService
    {
        private const int MaxConcurrentEmailSends = 5;

        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<DoseWorkflowService> _logger;
        private const int ReminderMinutesBeforeDose = 5;//koliko minuta prije dose je potrebno slati mail
        private const int MaxHoursSinceOriginalDoseTime = 1;//iskljucivanje doza sa prestarim vremenskim pragom
        private const int MaxDosesPerReminderBatch = 25;//najveci broj doza koje obradjujemo je 25

        //kompajlirani upit kod kojeg se samo mijenjaju parametri
        private static readonly Func<
            ApplicationDbContext,
            DateTime,
            DateTime,
            DateTime,
            IAsyncEnumerable<TerapijskaDoza>> DueReminderQuery =

        EF.CompileAsyncQuery(
        (ApplicationDbContext context,
         DateTime now,
         DateTime scheduledLimit,
         DateTime earliestAllowedTime) =>

            context.TerapijskeDoze
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Pacijent)
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Lijek)
                .Where(d =>
                    d.Status == StatusDoze.Cekanje &&
                    !d.EmailPodsjetnikPoslan &&
                    (d.VrijemePodsjetnika <= now ||
                        d.VrijemeUzimanja <= scheduledLimit) &&
                    (d.OriginalnoVrijemeUzimanja ??
                        d.VrijemeUzimanja) > earliestAllowedTime)
                .OrderBy(d => d.VrijemeUzimanja)
                .Take(MaxDosesPerReminderBatch));

        private static readonly string ReminderLoginLinkHtml =
        "<p><a href=\"" + WebUtility.HtmlEncode(EmailSettings.PublicAppUrl + "/Account/Login") +
        "\" target=\"_blank\" rel=\"noopener\">" + "Kliknite ovdje za prijavu u TimeForPill</a></p>";
        public DoseWorkflowService(
            ApplicationDbContext context,
            IEmailService emailService,
            IOptions<EmailSettings> emailSettings,
            ILogger<DoseWorkflowService> logger)
        {
            _context = context;
            _emailService = emailService;
            _emailSettings = emailSettings.Value;
            _logger = logger;
        }

        public async Task RefreshMissedDosesAsync()
        {
            var now = DateTime.Now;
            var missedLimit = now.AddHours(-1);

            var newlyMissed = await _context.TerapijskeDoze
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Pacijent)
                        .ThenInclude(p => p!.KontaktOsoba)
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Lijek)
                .Where(d =>
                    d.Status == StatusDoze.Cekanje &&
                    (d.OriginalnoVrijemeUzimanja ?? d.VrijemeUzimanja) <= missedLimit)
                .ToListAsync();

            foreach (var doza in newlyMissed)
            {
                doza.Status = StatusDoze.Propusteno;
                doza.VrijemeEvidentiranja ??= now;
            }

            await IncrementDailyStatisticsAsync(
                newlyMissed,
                status: StatusDoze.Propusteno);

            var affectedTherapyIds = newlyMissed
                .Select(d => d.TerapijaId)
                .Distinct()
                .ToList();

            if (newlyMissed.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            foreach (var terapijaId in affectedTherapyIds)
            {
                await UpdateTherapyStatusAsync(terapijaId);
            }

            if (affectedTherapyIds.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            await NotifyContactsForMissedDosesAsync();
        }

        //BASELINE METODA SendDueReminderemailsAsync()
        public async Task SendDueReminderEmailsAsync()
        {
            var now = DateTime.Now;
            var reminders = await _context.TerapijskeDoze
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Pacijent)
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Lijek)
                .Where(d =>
                    d.Status == StatusDoze.Cekanje &&   
                    !d.EmailPodsjetnikPoslan &&        
                    (d.VrijemePodsjetnika <= now ||    
                        d.VrijemeUzimanja <= now.AddMinutes(5)) && 
                    (d.OriginalnoVrijemeUzimanja ?? d.VrijemeUzimanja) > now.AddHours(-1))
                .OrderBy(d => d.VrijemeUzimanja)
                .Take(25)
                .ToListAsync();

            var emailJobs = new List<DoseReminderEmail>();
            foreach (var doza in reminders)
            {
                var expectedReminderTime = doza.VrijemeUzimanja.AddMinutes(-5);
                if (doza.VrijemePodsjetnika != expectedReminderTime)
                {
                    doza.VrijemePodsjetnika = expectedReminderTime;
                }

                var pacijent = doza.Terapija?.Pacijent;
                var email = pacijent?.Email;
                if (string.IsNullOrWhiteSpace(email))
                {
                    doza.EmailPodsjetnikPoslan = true;
                    continue;
                }

                var naziv = doza.Terapija?.Lijek?.Naziv ??
                    doza.Terapija?.Naziv ??
                    "lijek";

                emailJobs.Add(new DoseReminderEmail(
                    doza,
                    email,
                    "Vrijeme je za terapiju",
                    BuildDoseReminderBody(naziv, doza.VrijemeUzimanja),
                    IsBodyHtml: true));
            }

            await SendDoseReminderEmailsAsync(emailJobs);
            await _context.SaveChangesAsync();
        }

        //Code Tuning - 1 Predalokacija kapaciteta liste
        public async Task SendDueReminderEmailsAsync1()
        {
            var now = DateTime.Now;
            var reminders = await _context.TerapijskeDoze
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Pacijent)
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Lijek)
                .Where(d =>
                    d.Status == StatusDoze.Cekanje &&
                    !d.EmailPodsjetnikPoslan &&
                    (d.VrijemePodsjetnika <= now ||
                        d.VrijemeUzimanja <= now.AddMinutes(5)) &&
                    (d.OriginalnoVrijemeUzimanja ?? d.VrijemeUzimanja) > now.AddHours(-1))
                .OrderBy(d => d.VrijemeUzimanja)
                .Take(25)
                .ToListAsync();

            var emailJobs = 
                new List<DoseReminderEmail>(reminders.Count);
            foreach (var doza in reminders)
            {
                var expectedReminderTime = doza.VrijemeUzimanja.AddMinutes(-5);
                if (doza.VrijemePodsjetnika != expectedReminderTime)
                {
                    doza.VrijemePodsjetnika = expectedReminderTime;
                }

                var pacijent = doza.Terapija?.Pacijent;
                var email = pacijent?.Email;
                if (string.IsNullOrWhiteSpace(email))
                {
                    doza.EmailPodsjetnikPoslan = true;
                    continue;
                }

                var naziv = doza.Terapija?.Lijek?.Naziv ??
                    doza.Terapija?.Naziv ??
                    "lijek";

                emailJobs.Add(new DoseReminderEmail(
                    doza,
                    email,
                    "Vrijeme je za terapiju",
                    BuildDoseReminderBody(naziv, doza.VrijemeUzimanja),
                    IsBodyHtml: true));
            }

            await SendDoseReminderEmailsAsync(emailJobs);
            await _context.SaveChangesAsync();
        }

        //Code Tuning 2 - Compiled Query optimization
        //kesiramo nacin izvrsavanja upita
        //dodane tri vremenske vrijednosti bitne za nas upit
        public async Task SendDueReminderEmailsAsync2()
        {
            var now = DateTime.Now;
           
            var scheduledLimit = now.AddMinutes(5);
            var earliestAllowedTime = now.AddHours(-1);

            var reminders = new List<TerapijskaDoza>();

            await foreach (var doza in DueReminderQuery(
                _context,
                now,
                scheduledLimit,
                earliestAllowedTime))
            {
                reminders.Add(doza);
            }

            var emailJobs = new List<DoseReminderEmail>(reminders.Count);

            foreach (var doza in reminders)
            {
                var expectedReminderTime =
                    doza.VrijemeUzimanja.AddMinutes(-5);

                if (doza.VrijemePodsjetnika != expectedReminderTime)
                {
                    doza.VrijemePodsjetnika = expectedReminderTime;
                }

                var pacijent = doza.Terapija?.Pacijent;
                var email = pacijent?.Email;

                if (string.IsNullOrWhiteSpace(email))
                {
                    doza.EmailPodsjetnikPoslan = true;
                    continue;
                }

                var naziv = doza.Terapija?.Lijek?.Naziv ??
                    doza.Terapija?.Naziv ??
                    "lijek";

                emailJobs.Add(new DoseReminderEmail(
                    doza,
                    email,
                    "Vrijeme je za terapiju",
                    BuildDoseReminderBody(
                        naziv, doza.VrijemeUzimanja),
                    IsBodyHtml: true));
            }

            await SendDoseReminderEmailsAsync(emailJobs);

            await _context.SaveChangesAsync();
        }

        //CODE TUNING 3 - Precomputation - prethodno
        //izracunavanje nepromjenljivih vrijednosti
        //adresa za prijavu "http://timeforpill.runasp.net";
        public async Task SendDueReminderEmailsAsync3()
        {
            var now = DateTime.Now;

            var scheduledLimit = now.AddMinutes(5);
            var earliestAllowedTime = now.AddHours(-1);

            var reminders = new List<TerapijskaDoza>();

            await foreach (var doza in DueReminderQuery(
                _context,
                now,
                scheduledLimit,
                earliestAllowedTime))
            {
                reminders.Add(doza);
            }

            var emailJobs = new List<DoseReminderEmail>(reminders.Count);

            foreach (var doza in reminders)
            {
                var expectedReminderTime =
                    doza.VrijemeUzimanja.AddMinutes(-5);

                if (doza.VrijemePodsjetnika != expectedReminderTime)
                {
                    doza.VrijemePodsjetnika = expectedReminderTime;
                }

                var pacijent = doza.Terapija?.Pacijent;
                var email = pacijent?.Email;

                if (string.IsNullOrWhiteSpace(email))
                {
                    doza.EmailPodsjetnikPoslan = true;
                    continue;
                }

                var naziv = doza.Terapija?.Lijek?.Naziv ??
                    doza.Terapija?.Naziv ??
                    "lijek";

                emailJobs.Add(new DoseReminderEmail(
                    doza,
                    email,
                    "Vrijeme je za terapiju",
                    BuildDoseReminderBody3(
                        naziv, doza.VrijemeUzimanja),
                    IsBodyHtml: true));
            }

            await SendDoseReminderEmailsAsync(emailJobs);

            await _context.SaveChangesAsync();
        }

        //REFACTORING

        //metoda dohvaca doze tako sto salje podate DueReminderQuery
        //koji smo vec koristili za optimizaciju LINQ
        //ciklomatsak kompleksnost 2
        private async Task<List<TerapijskaDoza>>
        GetDosesDueForReminderAsync(DateTime currentTime)
        {
            var latestDoseTimeForReminder =
                currentTime.AddMinutes(ReminderMinutesBeforeDose);

            var originalDoseTimeCutoff =
                currentTime.AddHours(-MaxHoursSinceOriginalDoseTime);

            var reminders = new List<TerapijskaDoza>();

            await foreach (var doza in DueReminderQuery(
                _context,
                currentTime,
                latestDoseTimeForReminder,
                originalDoseTimeCutoff))
            {
                reminders.Add(doza);
            }

            return reminders;
        }

        //provjera da li se vrijeme podjsetnika slaze sa
        //vremenom kada je stavljeno u dozi da je vrijeme podjsetnika
        //ciklomatska kompleksnot 2
        private static void CorrectReminderTimeIfNeeded(
        TerapijskaDoza doza)
        {
            var correctReminderTime =
                doza.VrijemeUzimanja.AddMinutes(
                    -ReminderMinutesBeforeDose);

            if (doza.VrijemePodsjetnika != correctReminderTime)
            {
                doza.VrijemePodsjetnika = correctReminderTime;
            }
        }

        //odredjivanje naziva lijeka i sta radimo ako ne postoji
        //ciklomatska kompleksnost 6
        private static string GetMedicineNameForReminder(
        Terapija? terapija)
        {
            return terapija?.Lijek?.Naziv ??
                terapija?.Naziv ??
                "lijek";
        }

        //kreira email za slanje 
        //ciklomatska kompleksnost 4
        private static DoseReminderEmail?
        CreateReminderEmailJobOrMarkProcessed(
        TerapijskaDoza doza)
        {
            var terapija = doza.Terapija;
            var email = terapija?.Pacijent?.Email;

            if (string.IsNullOrWhiteSpace(email))
            {
                doza.EmailPodsjetnikPoslan = true;
                return null;
            }

            var naziv = GetMedicineNameForReminder(terapija);

            return new DoseReminderEmail(
                doza,
                email,
                "Vrijeme je za terapiju",
                BuildDoseReminderBody3(
                    naziv, doza.VrijemeUzimanja),
                IsBodyHtml: true);
        }

        //priprema emailove za slanje
        //ciklomatsak kompleksnost je 3
        private static List<DoseReminderEmail>
        PrepareReminderEmailJobs(
        IReadOnlyList<TerapijskaDoza> reminders)
        {
            var emailJobs =
                new List<DoseReminderEmail>(reminders.Count);

            foreach (var doza in reminders)
            {
                CorrectReminderTimeIfNeeded(doza);

                var emailJob =
                    CreateReminderEmailJobOrMarkProcessed(doza);

                if (emailJob != null)
                {
                    emailJobs.Add(emailJob);
                }
            }

            return emailJobs;
        }
        //FINALNA METODA NAKON REFACTORINGA
        public async Task SendDueReminderEmailsAsync4()
        {
            var reminders =
                await GetDosesDueForReminderAsync(DateTime.Now);

            var emailJobs =
                PrepareReminderEmailJobs(reminders);

            await SendDoseReminderEmailsAsync(emailJobs);

            await _context.SaveChangesAsync();
        }

        private async Task NotifyContactsForMissedDosesAsync()
        {
            var completedDoses = await _context.TerapijskeDoze
                .Include(d => d.Terapija)
                    .ThenInclude(t => t!.Pacijent)
                        .ThenInclude(p => p!.KontaktOsoba)
                .Where(d =>
                    (d.Status != StatusDoze.Cekanje ||
                        d.BrojOdgoda >= 2) &&
                    d.Terapija != null &&
                    d.Terapija.PacijentId != null)
                .ToListAsync();

            var contactEmailJobs = new List<ContactEmailNotification>();
            foreach (var patientDoses in completedDoses
                .GroupBy(d => d.Terapija!.PacijentId!))
            {
                var orderedDoses = patientDoses
                    .OrderBy(GetOriginalDoseTime)
                    .ThenBy(d => d.Id)
                    .ToList();
                var missedStreak = new List<TerapijskaDoza>();

                foreach (var doza in orderedDoses)
                {
                    if (IsMissedForContactNotification(doza))
                    {
                        missedStreak.Add(doza);
                        QueueContactNotificationIfNeeded(
                            missedStreak,
                            contactEmailJobs);
                        continue;
                    }

                    missedStreak.Clear();
                }
            }

            await SendContactNotificationEmailsAsync(contactEmailJobs);
            await _context.SaveChangesAsync();
        }

        private void QueueContactNotificationIfNeeded(
            IReadOnlyList<TerapijskaDoza> missedStreak,
            ICollection<ContactEmailNotification> emailJobs)
        {
            var missedCount = missedStreak.Count;
            if (missedCount <= 0 ||
                missedCount % 3 != 0)
            {
                return;
            }

            var markerDose = missedStreak[^1];
            if (markerDose.KontaktObavijestPoslana)
            {
                return;
            }

            var sample = markerDose;
            var pacijent = sample.Terapija?.Pacijent;
            var kontaktEmail = pacijent?.KontaktOsoba?.Email;
            if (string.IsNullOrWhiteSpace(kontaktEmail))
            {
                foreach (var doza in missedStreak)
                {
                    doza.KontaktObavijestPoslana = true;
                }

                return;
            }

            var imePrezime = $"{pacijent?.Ime} {pacijent?.Prezime}".Trim();
            if (string.IsNullOrWhiteSpace(imePrezime))
            {
                imePrezime = "Pacijent";
            }

            emailJobs.Add(new ContactEmailNotification(
                missedStreak.ToList(),
                kontaktEmail,
                "Upozorenje o terapiji",
                $"Pacijent {imePrezime} je propustio {missedCount} uzastopnih doza terapije. Molimo provjerite njegovo stanje.",
                sample.Terapija?.PacijentId));
        }

        private async Task SendDoseReminderEmailsAsync(
            IReadOnlyList<DoseReminderEmail> emailJobs)
        {
            if (emailJobs.Count == 0)
            {
                return;
            }

            using var throttler = new SemaphoreSlim(MaxConcurrentEmailSends);
            var tasks = emailJobs.Select(async job =>
            {
                await throttler.WaitAsync();
                try
                {
                    await _emailService.SendEmailAsync(
                        job.To,
                        job.Subject,
                        job.Body,
                        job.IsBodyHtml);

                    return job;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Email podsjetnik nije poslan za dozu {DozaId}.",
                        job.Doza.Id);

                    return null;
                }
                finally
                {
                    throttler.Release();
                }
            });

            var sentJobs = await Task.WhenAll(tasks);
            foreach (var sentJob in sentJobs.Where(job => job != null))
            {
                sentJob!.Doza.EmailPodsjetnikPoslan = true;
            }
        }

        private async Task SendContactNotificationEmailsAsync(
            IReadOnlyList<ContactEmailNotification> emailJobs)
        {
            if (emailJobs.Count == 0)
            {
                return;
            }

            using var throttler = new SemaphoreSlim(MaxConcurrentEmailSends);
            var tasks = emailJobs.Select(async job =>
            {
                await throttler.WaitAsync();
                try
                {
                    await _emailService.SendEmailAsync(
                        job.To,
                        job.Subject,
                        job.Body);

                    return job;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Kontakt osoba nije obavijestena za pacijenta {PacijentId} nakon tri uzastopne propustene doze.",
                        job.PacijentId);

                    return null;
                }
                finally
                {
                    throttler.Release();
                }
            });

            var sentJobs = await Task.WhenAll(tasks);
            foreach (var sentJob in sentJobs.Where(job => job != null))
            {
                foreach (var doza in sentJob!.Doze)
                {
                    doza.KontaktObavijestPoslana = true;
                }
            }
        }

        private async Task UpdateTherapyStatusAsync(int terapijaId)
        {
            var terapija = await _context.Terapije
                .FirstOrDefaultAsync(t => t.Id == terapijaId);

            if (terapija == null)
            {
                return;
            }

            var statuses = await _context.TerapijskeDoze
                .Where(d => d.TerapijaId == terapijaId)
                .Select(d => d.Status)
                .ToListAsync();

            if (statuses.Count == 0)
            {
                terapija.Status = StatusTerapije.Cekanje;
            }
            else if (statuses.All(s => s == StatusDoze.Uzeto))
            {
                terapija.Status = StatusTerapije.Uzeto;
            }
            else if (!statuses.Any(s => s == StatusDoze.Cekanje) &&
                statuses.Any(s => s == StatusDoze.Propusteno))
            {
                terapija.Status = StatusTerapije.Propusteno;
            }
            else
            {
                terapija.Status = StatusTerapije.Cekanje;
            }
        }

        private async Task IncrementDailyStatisticsAsync(
            IReadOnlyList<TerapijskaDoza> doze,
            StatusDoze status)
        {
            foreach (var group in doze
                .Where(d => !string.IsNullOrWhiteSpace(d.Terapija?.PacijentId))
                .GroupBy(d => new
                {
                    PacijentId = d.Terapija!.PacijentId!,
                    Datum = GetOriginalDoseTime(d).Date
                }))
            {
                var statistic = await _context.PacijentDnevneStatistike
                    .FirstOrDefaultAsync(s =>
                        s.PacijentId == group.Key.PacijentId &&
                        s.Datum == group.Key.Datum);

                if (statistic == null)
                {
                    statistic = new PacijentDnevnaStatistika
                    {
                        PacijentId = group.Key.PacijentId,
                        Datum = group.Key.Datum
                    };

                    _context.PacijentDnevneStatistike.Add(statistic);
                }

                if (status == StatusDoze.Uzeto)
                {
                    statistic.BrojUzetih += group.Count();
                }
                else if (status == StatusDoze.Propusteno)
                {
                    statistic.BrojPropustenih += group.Count();
                }
            }
        }

        private static DateTime GetOriginalDoseTime(TerapijskaDoza doza)
        {
            return doza.OriginalnoVrijemeUzimanja ?? doza.VrijemeUzimanja;
        }

        private static bool IsMissedForContactNotification(TerapijskaDoza doza)
        {
            return doza.Status == StatusDoze.Propusteno ||
                doza.BrojOdgoda >= 2;
        }

        private string GetLoginUrl()
        {
            return $"{EmailSettings.PublicAppUrl}/Account/Login";
        }

        private string BuildDoseReminderBody(string naziv, DateTime vrijemeUzimanja)
        {
            var encodedNaziv = WebUtility.HtmlEncode(naziv);
            var loginUrl = WebUtility.HtmlEncode(GetLoginUrl());

            return
                "<p>Za 5 minuta trebate uzeti lijek " +
                $"<strong>{encodedNaziv}</strong>.</p>" +
                "<p>Planirano vrijeme uzimanja: " +
                $"<strong>{vrijemeUzimanja:dd.MM.yyyy HH:mm}</strong>.</p>" +
                $"<p><a href=\"{loginUrl}\" target=\"_blank\" rel=\"noopener\">Kliknite ovdje za prijavu u TimeForPill</a></p>";
        }

        private static string BuildDoseReminderBody3(
                string naziv,
                DateTime vrijemeUzimanja)
        {
            var encodedNaziv = WebUtility.HtmlEncode(naziv);

            return
                "<p>Za 5 minuta trebate uzeti lijek " +
                $"<strong>{encodedNaziv}</strong>.</p>" +
                "<p>Planirano vrijeme uzimanja: " +
                $"<strong>{vrijemeUzimanja:dd.MM.yyyy HH:mm}</strong>.</p>" +
                ReminderLoginLinkHtml;
        }

        private sealed record DoseReminderEmail(
            TerapijskaDoza Doza,
            string To,
            string Subject,
            string Body,
            bool IsBodyHtml);

        private sealed record ContactEmailNotification(
            IReadOnlyList<TerapijskaDoza> Doze,
            string To,
            string Subject,
            string Body,
            string? PacijentId);
    }
}
