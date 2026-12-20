using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TeatroStorchi.Api.Contracts.Theater;
using TeatroStorchi.Api.Data;
using TeatroStorchi.Api.Models;

namespace TeatroStorchi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/theater")]
public sealed class TheaterController(TheaterDbContext dbContext) : ControllerBase
{
    [HttpGet("events")]
    [ProducesResponseType<IReadOnlyList<TheaterEventResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TheaterEventResponse>>> GetEvents(CancellationToken cancellationToken)
    {
        var records = await dbContext.TheaterEvents.AsNoTracking()
            .OrderBy(item => item.Title)
            .Select(item => new TheaterEventResponse(item.Id, item.Title, item.Description, item.Category,
                item.DurationMinutes, item.IsPublished, item.IsDemoData, item.Performances.Count))
            .ToListAsync(cancellationToken);
        return Ok(records);
    }

    [HttpPost("events")]
    [ProducesResponseType<TheaterEventResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TheaterEventResponse>> CreateEvent(
        CreateTheaterEventRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || !Enum.IsDefined(request.Category) || request.DurationMinutes is < 1 or > 600)
            return BadRequest(new { message = "Controlla titolo, categoria e durata dello spettacolo." });

        var theaterEvent = new TheaterEvent
        {
            Title = request.Title.Trim(),
            Description = Clean(request.Description),
            Category = request.Category,
            DurationMinutes = request.DurationMinutes,
            IsPublished = true,
            IsDemoData = false,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.TheaterEvents.Add(theaterEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
        var response = new TheaterEventResponse(theaterEvent.Id, theaterEvent.Title, theaterEvent.Description,
            theaterEvent.Category, theaterEvent.DurationMinutes, theaterEvent.IsPublished, theaterEvent.IsDemoData, 0);
        return CreatedAtAction(nameof(GetEvents), response);
    }

    [HttpGet("performances")]
    [ProducesResponseType<IReadOnlyList<TheaterPerformanceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TheaterPerformanceResponse>>> GetPerformances(CancellationToken cancellationToken)
    {
        var records = await QueryPerformances()
            .OrderBy(item => item.StartsAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(records.Select(ToPerformanceResponse).ToList());
    }

    [HttpPost("performances")]
    [ProducesResponseType<TheaterPerformanceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TheaterPerformanceResponse>> CreatePerformance(
        CreatePerformanceRequest request, CancellationToken cancellationToken)
    {
        if (request.StartsAtUtc == default || string.IsNullOrWhiteSpace(request.VenueName) ||
            request.Capacity is < 1 or > 5000 || request.TicketPrice is < 0 or > 10000)
            return BadRequest(new { message = "Controlla data, sede, capienza e prezzo della replica." });

        var theaterEvent = await dbContext.TheaterEvents
            .SingleOrDefaultAsync(item => item.Id == request.TheaterEventId && item.IsPublished, cancellationToken);
        if (theaterEvent is null) return NotFound(new { message = "Spettacolo non trovato o non pubblicato." });

        var performance = new TheaterPerformance
        {
            TheaterEventId = theaterEvent.Id,
            StartsAtUtc = request.StartsAtUtc.UtcDateTime,
            VenueName = request.VenueName.Trim(),
            Capacity = request.Capacity,
            TicketPrice = request.TicketPrice,
            Status = PerformanceStatus.Scheduled,
            IsDemoData = false
        };
        dbContext.TheaterPerformances.Add(performance);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetPerformances), ToPerformanceResponse(performance, theaterEvent, []));
    }

    [HttpPatch("performances/{id:int}/status")]
    [ProducesResponseType<TheaterPerformanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TheaterPerformanceResponse>> UpdatePerformanceStatus(
        int id, UpdatePerformanceStatusRequest request, CancellationToken cancellationToken)
    {
        var performance = await dbContext.TheaterPerformances
            .Include(item => item.TheaterEvent)
            .Include(item => item.Reservations)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (performance is null) return NotFound(new { message = "Replica non trovata." });
        if (!Enum.IsDefined(request.Status) || request.Status == PerformanceStatus.Scheduled)
            return BadRequest(new { message = "Puoi impostare una replica come svolta o annullata." });
        if (performance.Status == request.Status)
            return Ok(ToPerformanceResponse(performance));
        if (performance.Status != PerformanceStatus.Scheduled)
            return BadRequest(new { message = "Una replica chiusa non puo essere modificata." });
        if (request.Status == PerformanceStatus.Completed && performance.StartsAtUtc > DateTime.UtcNow)
            return BadRequest(new { message = "La replica non puo essere segnata come svolta prima dell'orario previsto." });

        performance.Status = request.Status;
        if (request.Status == PerformanceStatus.Cancelled)
        {
            foreach (var reservation in performance.Reservations.Where(item => item.Status == ReservationStatus.Confirmed))
            {
                reservation.Status = ReservationStatus.Cancelled;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToPerformanceResponse(performance));
    }

    [HttpGet("visitors")]
    [ProducesResponseType<IReadOnlyList<TheaterVisitorResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TheaterVisitorResponse>>> GetVisitors(CancellationToken cancellationToken)
    {
        var records = await dbContext.TheaterVisitors.AsNoTracking()
            .OrderBy(item => item.LastName).ThenBy(item => item.FirstName)
            .Select(item => new TheaterVisitorResponse(item.Id, item.FirstName, item.LastName, item.Email,
                item.Phone, item.IsDemoData, item.CreatedAtUtc, item.Reservations.Count))
            .ToListAsync(cancellationToken);
        return Ok(records);
    }

    [HttpPost("visitors")]
    [ProducesResponseType<TheaterVisitorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TheaterVisitorResponse>> CreateVisitor(
        CreateTheaterVisitorRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Nome, cognome ed email sono obbligatori." });

        var email = request.Email.Trim().ToLowerInvariant();
        if (await dbContext.TheaterVisitors.AnyAsync(item => item.Email == email, cancellationToken))
            return Conflict(new { message = "Esiste gia un visitatore con questa email." });

        var visitor = new TheaterVisitor
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Phone = Clean(request.Phone),
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.TheaterVisitors.Add(visitor);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetVisitors), new TheaterVisitorResponse(visitor.Id, visitor.FirstName,
            visitor.LastName, visitor.Email, visitor.Phone, visitor.IsDemoData, visitor.CreatedAtUtc, 0));
    }

    [HttpGet("reservations")]
    [ProducesResponseType<IReadOnlyList<TheaterReservationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TheaterReservationResponse>>> GetReservations(CancellationToken cancellationToken)
    {
        var records = await QueryReservations()
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(records.Select(ToReservationResponse).ToList());
    }

    [HttpPost("reservations")]
    [ProducesResponseType<TheaterReservationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TheaterReservationResponse>> CreateReservation(
        CreateTheaterReservationRequest request, CancellationToken cancellationToken)
    {
        if (request.Seats is < 1 or > 20)
            return BadRequest(new { message = "Puoi prenotare da 1 a 20 posti per volta." });

        var visitorExists = await dbContext.TheaterVisitors.AnyAsync(item => item.Id == request.TheaterVisitorId, cancellationToken);
        if (!visitorExists) return NotFound(new { message = "Visitatore non trovato." });

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var performance = await dbContext.TheaterPerformances
            .Include(item => item.TheaterEvent)
            .Include(item => item.Reservations)
            .SingleOrDefaultAsync(item => item.Id == request.TheaterPerformanceId, cancellationToken);
        if (performance is null) return NotFound(new { message = "Replica non trovata." });
        if (performance.Status != PerformanceStatus.Scheduled || performance.StartsAtUtc < DateTime.UtcNow)
            return BadRequest(new { message = "La replica non e disponibile per nuove prenotazioni." });

        var reservedSeats = performance.Reservations
            .Where(item => item.Status == ReservationStatus.Confirmed)
            .Sum(item => item.Seats);
        if (reservedSeats + request.Seats > performance.Capacity)
            return Conflict(new { message = $"Posti disponibili: {Math.Max(0, performance.Capacity - reservedSeats)}." });

        var reservation = new TheaterReservation
        {
            ConfirmationCode = $"TS-{DateTime.UtcNow:yyMMdd}-{Guid.NewGuid():N}"[..19].ToUpperInvariant(),
            TheaterPerformanceId = performance.Id,
            TheaterVisitorId = request.TheaterVisitorId,
            Seats = request.Seats,
            Status = ReservationStatus.Confirmed,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.TheaterReservations.Add(reservation);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var created = await QueryReservations().SingleAsync(item => item.Id == reservation.Id, cancellationToken);
        return CreatedAtAction(nameof(GetReservations), ToReservationResponse(created));
    }

    [HttpPatch("reservations/{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelReservation(int id, CancellationToken cancellationToken)
    {
        var reservation = await dbContext.TheaterReservations
            .Include(item => item.TheaterPerformance)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (reservation is null) return NotFound();
        if (reservation.Status == ReservationStatus.Cancelled) return NoContent();
        if (reservation.TheaterPerformance.StartsAtUtc <= DateTime.UtcNow)
            return BadRequest(new { message = "Non puoi annullare una prenotazione dopo l'inizio della replica." });
        reservation.Status = ReservationStatus.Cancelled;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("feedback")]
    [ProducesResponseType<IReadOnlyList<TheaterFeedbackResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TheaterFeedbackResponse>>> GetFeedback(CancellationToken cancellationToken)
    {
        var records = await QueryFeedback().OrderByDescending(item => item.CreatedAtUtc).ToListAsync(cancellationToken);
        return Ok(records.Select(ToFeedbackResponse).ToList());
    }

    [HttpPost("feedback")]
    [ProducesResponseType<TheaterFeedbackResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TheaterFeedbackResponse>> CreateFeedback(
        CreateTheaterFeedbackRequest request, CancellationToken cancellationToken)
    {
        if (request.Rating is < 1 or > 5)
            return BadRequest(new { message = "La valutazione deve essere compresa tra 1 e 5." });

        var performance = await dbContext.TheaterPerformances
            .SingleOrDefaultAsync(item => item.Id == request.TheaterPerformanceId, cancellationToken);
        if (performance is null) return NotFound(new { message = "Replica non trovata." });
        if (performance.Status != PerformanceStatus.Completed || performance.StartsAtUtc > DateTime.UtcNow)
            return BadRequest(new { message = "Il feedback si puo inserire solo dopo una replica svolta." });

        var hasReservation = await dbContext.TheaterReservations.AnyAsync(item =>
            item.TheaterPerformanceId == performance.Id && item.TheaterVisitorId == request.TheaterVisitorId &&
            item.Status == ReservationStatus.Confirmed, cancellationToken);
        if (!hasReservation)
            return BadRequest(new { message = "Il feedback e riservato ai visitatori con una prenotazione confermata." });
        if (await dbContext.TheaterFeedback.AnyAsync(item =>
            item.TheaterPerformanceId == performance.Id && item.TheaterVisitorId == request.TheaterVisitorId,
            cancellationToken))
            return Conflict(new { message = "Questo visitatore ha gia lasciato un feedback per la replica." });

        var feedback = new TheaterFeedback
        {
            TheaterPerformanceId = performance.Id,
            TheaterVisitorId = request.TheaterVisitorId,
            Rating = request.Rating,
            Comment = Clean(request.Comment),
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.TheaterFeedback.Add(feedback);
        await dbContext.SaveChangesAsync(cancellationToken);
        var created = await QueryFeedback().SingleAsync(item => item.Id == feedback.Id, cancellationToken);
        return CreatedAtAction(nameof(GetFeedback), ToFeedbackResponse(created));
    }

    private IQueryable<TheaterPerformance> QueryPerformances() => dbContext.TheaterPerformances.AsNoTracking()
        .Include(item => item.TheaterEvent)
        .Include(item => item.Reservations);

    private IQueryable<TheaterReservation> QueryReservations() => dbContext.TheaterReservations.AsNoTracking()
        .Include(item => item.TheaterPerformance).ThenInclude(item => item.TheaterEvent)
        .Include(item => item.TheaterVisitor);

    private IQueryable<TheaterFeedback> QueryFeedback() => dbContext.TheaterFeedback.AsNoTracking()
        .Include(item => item.TheaterPerformance).ThenInclude(item => item.TheaterEvent)
        .Include(item => item.TheaterVisitor);

    private static TheaterPerformanceResponse ToPerformanceResponse(TheaterPerformance item) =>
        ToPerformanceResponse(item, item.TheaterEvent, item.Reservations);

    private static TheaterPerformanceResponse ToPerformanceResponse(
        TheaterPerformance item, TheaterEvent theaterEvent, IEnumerable<TheaterReservation> reservations)
    {
        var booked = reservations.Where(reservation => reservation.Status == ReservationStatus.Confirmed).Sum(reservation => reservation.Seats);
        return new TheaterPerformanceResponse(item.Id, item.TheaterEventId, theaterEvent.Title, theaterEvent.Category,
            item.StartsAtUtc, item.VenueName, item.Capacity, booked, Math.Max(0, item.Capacity - booked),
            item.TicketPrice, item.Status, item.IsDemoData);
    }

    private static TheaterReservationResponse ToReservationResponse(TheaterReservation item) =>
        new(item.Id, item.ConfirmationCode, item.TheaterPerformanceId, item.TheaterPerformance.TheaterEvent.Title,
            item.TheaterPerformance.StartsAtUtc, item.TheaterVisitorId,
            $"{item.TheaterVisitor.FirstName} {item.TheaterVisitor.LastName}", item.TheaterVisitor.Email,
            item.Seats, item.Seats * item.TheaterPerformance.TicketPrice, item.Status, item.IsDemoData, item.CreatedAtUtc);

    private static TheaterFeedbackResponse ToFeedbackResponse(TheaterFeedback item) =>
        new(item.Id, item.TheaterPerformanceId, item.TheaterPerformance.TheaterEvent.Title,
            item.TheaterPerformance.StartsAtUtc, item.TheaterVisitorId,
            $"{item.TheaterVisitor.FirstName} {item.TheaterVisitor.LastName}", item.Rating, item.Comment, item.IsDemoData, item.CreatedAtUtc);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
