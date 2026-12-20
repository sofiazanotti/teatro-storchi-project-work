using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using TeatroStorchi.Api.Models;

namespace TeatroStorchi.Api.Data;

public static class TheaterDatabaseSeeder
{
    public static async Task SeedAsync(TheaterDbContext db, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var demoEmail = (configuration["DemoUser:Email"] ?? "admin@teatrostorchi.demo").Trim().ToLowerInvariant();
        var demoPassword = configuration["DemoUser:Password"] ?? "StorchiDemo2026!";
        if (!await db.TheaterUsers.AnyAsync(item => item.Email == demoEmail, cancellationToken))
        {
            var demoUser = new TheaterUser
            {
                Email = demoEmail,
                DisplayName = "Amministratore Teatro",
                PasswordHash = string.Empty,
                Role = "Administrator",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            demoUser.PasswordHash = new PasswordHasher<TheaterUser>()
                .HashPassword(demoUser, demoPassword);
            db.TheaterUsers.Add(demoUser);
            await db.SaveChangesAsync(cancellationToken);
        }

        var eventPlans = new[]
        {
            ("La citta in controluce", CulturalEventCategory.Prose, 105, "Spettacolo dimostrativo: una storia corale ambientata in una citta in trasformazione."),
            ("Il club delle occasioni perdute", CulturalEventCategory.Comedy, 95, "Commedia dimostrativa in due atti."),
            ("Atlante delle voci", CulturalEventCategory.Music, 80, "Progetto musicale dimostrativo tra narrazione e musica dal vivo."),
            ("Piccole scene, grandi storie", CulturalEventCategory.Workshop, 120, "Laboratorio dimostrativo di teatro per ragazze e ragazzi.")
        };

        var events = await db.TheaterEvents.Include(item => item.Performances).ToListAsync(cancellationToken);
        foreach (var plan in eventPlans)
        {
            if (events.Any(item => item.Title == plan.Item1)) continue;
            var theaterEvent = new TheaterEvent
            {
                Title = plan.Item1,
                Category = plan.Item2,
                DurationMinutes = plan.Item3,
                Description = plan.Item4,
                IsPublished = true,
                IsDemoData = true
            };
            db.TheaterEvents.Add(theaterEvent);
            events.Add(theaterEvent);
        }
        await db.SaveChangesAsync(cancellationToken);

        var today = DateTime.UtcNow.Date;
        var performancePlans = new[]
        {
            ("La citta in controluce", 3, 20, PerformanceStatus.Scheduled, 110, 22m),
            ("La citta in controluce", 4, 16, PerformanceStatus.Scheduled, 110, 22m),
            ("Il club delle occasioni perdute", 8, 20, PerformanceStatus.Scheduled, 110, 18m),
            ("Atlante delle voci", -6, 20, PerformanceStatus.Completed, 110, 16m),
            ("Piccole scene, grandi storie", 12, 10, PerformanceStatus.Scheduled, 32, 8m)
        };
        var performances = await db.TheaterPerformances.Include(item => item.TheaterEvent)
            .Include(item => item.Reservations).ToListAsync(cancellationToken);
        foreach (var plan in performancePlans)
        {
            var theaterEvent = events.Single(item => item.Title == plan.Item1);
            var plannedCountForEvent = performancePlans.Count(item => item.Item1 == plan.Item1);
            if (performances.Count(item => item.TheaterEventId == theaterEvent.Id && item.IsDemoData) >= plannedCountForEvent)
                continue;
            var start = today.AddDays(plan.Item2).AddHours(plan.Item3);
            if (performances.Any(item => item.TheaterEventId == theaterEvent.Id && item.StartsAtUtc == start)) continue;
            var performance = new TheaterPerformance
            {
                TheaterEventId = theaterEvent.Id,
                StartsAtUtc = start,
                VenueName = "Teatro Storchi, Modena",
                Capacity = plan.Item5,
                TicketPrice = plan.Item6,
                Status = plan.Item4,
                IsDemoData = true
            };
            db.TheaterPerformances.Add(performance);
            performances.Add(performance);
        }
        await db.SaveChangesAsync(cancellationToken);

        var visitorPlans = new[]
        {
            ("Giulia", "Neri", "giulia.neri@example.test", "+39 059 555 0101"),
            ("Lorenzo", "Riva", "lorenzo.riva@example.test", "+39 059 555 0102"),
            ("Elena", "Serra", "elena.serra@example.test", "+39 059 555 0103"),
            ("Paolo", "Conti", "paolo.conti@example.test", "+39 059 555 0104")
        };
        var visitors = await db.TheaterVisitors.ToListAsync(cancellationToken);
        foreach (var plan in visitorPlans)
        {
            var email = plan.Item3.ToLowerInvariant();
            if (visitors.Any(item => item.Email == email)) continue;
            var visitor = new TheaterVisitor
            {
                FirstName = plan.Item1,
                LastName = plan.Item2,
                Email = email,
                Phone = plan.Item4,
                IsDemoData = true
            };
            db.TheaterVisitors.Add(visitor);
            visitors.Add(visitor);
        }
        await db.SaveChangesAsync(cancellationToken);

        performances = await db.TheaterPerformances.Include(item => item.TheaterEvent)
            .Include(item => item.Reservations).ToListAsync(cancellationToken);
        var currentEvents = events.ToDictionary(item => item.Title);
        var currentVisitors = visitors.ToDictionary(item => item.Email);
        var cityPerformances = performances
            .Where(item => item.TheaterEventId == currentEvents["La citta in controluce"].Id && item.IsDemoData)
            .OrderBy(item => item.StartsAtUtc)
            .ToList();
        var musicPerformance = performances.Single(item =>
            item.TheaterEventId == currentEvents["Atlante delle voci"].Id &&
            item.IsDemoData && item.Status == PerformanceStatus.Completed);

        var reservations = new[]
        {
            ("TS-DEMO-0001", cityPerformances[0], "giulia.neri@example.test", 2),
            ("TS-DEMO-0002", cityPerformances[1], "lorenzo.riva@example.test", 1),
            ("TS-DEMO-0003", cityPerformances[0], "elena.serra@example.test", 3),
            ("TS-DEMO-0004", musicPerformance, "paolo.conti@example.test", 2),
            ("TS-DEMO-0005", musicPerformance, "lorenzo.riva@example.test", 1)
        };
        var knownCodes = await db.TheaterReservations.Select(item => item.ConfirmationCode).ToHashSetAsync(cancellationToken);
        foreach (var plan in reservations)
        {
            if (knownCodes.Contains(plan.Item1)) continue;
            var performance = plan.Item2;
            db.TheaterReservations.Add(new TheaterReservation
            {
                ConfirmationCode = plan.Item1,
                TheaterPerformanceId = performance.Id,
                TheaterVisitorId = currentVisitors[plan.Item3].Id,
                Seats = plan.Item4,
                Status = ReservationStatus.Confirmed,
                IsDemoData = true,
                CreatedAtUtc = performance.StartsAtUtc.AddDays(-10)
            });
            knownCodes.Add(plan.Item1);
        }
        await db.SaveChangesAsync(cancellationToken);

        var pastPerformance = musicPerformance;
        var pastFeedback = new[]
        {
            ("paolo.conti@example.test", 5, "Un'esperienza coinvolgente e ben organizzata."),
            ("lorenzo.riva@example.test", 4, "Bella proposta musicale, con un ritmo equilibrato.")
        };
        var existingFeedback = await db.TheaterFeedback
            .Where(item => item.TheaterPerformanceId == pastPerformance.Id)
            .Select(item => item.TheaterVisitorId)
            .ToHashSetAsync(cancellationToken);
        foreach (var plan in pastFeedback)
        {
            var visitor = currentVisitors[plan.Item1];
            if (existingFeedback.Contains(visitor.Id)) continue;
            db.TheaterFeedback.Add(new TheaterFeedback
            {
                TheaterPerformanceId = pastPerformance.Id,
                TheaterVisitorId = visitor.Id,
                Rating = plan.Item2,
                Comment = plan.Item3,
                IsDemoData = true,
                CreatedAtUtc = pastPerformance.StartsAtUtc.AddHours(3)
            });
            existingFeedback.Add(visitor.Id);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
