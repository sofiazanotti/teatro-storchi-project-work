using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TeatroStorchi.Api.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CulturalEventCategory
{
    Prose = 1,
    Comedy = 2,
    Music = 3,
    Dance = 4,
    Workshop = 5,
    Other = 6
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PerformanceStatus
{
    Scheduled = 1,
    Completed = 2,
    Cancelled = 3
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReservationStatus
{
    Confirmed = 1,
    Cancelled = 2
}

public sealed class TheaterEvent
{
    public int Id { get; set; }

    [MaxLength(160)]
    public required string Title { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    public CulturalEventCategory Category { get; set; }

    [Range(1, 600)]
    public int DurationMinutes { get; set; }

    public bool IsPublished { get; set; } = true;

    public bool IsDemoData { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<TheaterPerformance> Performances { get; set; } = new List<TheaterPerformance>();
}

public sealed class TheaterPerformance
{
    public int Id { get; set; }

    public int TheaterEventId { get; set; }

    public DateTime StartsAtUtc { get; set; }

    [MaxLength(100)]
    public required string VenueName { get; set; }

    [Range(1, 5000)]
    public int Capacity { get; set; }

    [Range(typeof(decimal), "0", "10000")]
    public decimal TicketPrice { get; set; }

    public PerformanceStatus Status { get; set; } = PerformanceStatus.Scheduled;

    public bool IsDemoData { get; set; }

    public TheaterEvent TheaterEvent { get; set; } = null!;

    public ICollection<TheaterReservation> Reservations { get; set; } = new List<TheaterReservation>();

    public ICollection<TheaterFeedback> Feedback { get; set; } = new List<TheaterFeedback>();
}

public sealed class TheaterVisitor
{
    public int Id { get; set; }

    [MaxLength(80)]
    public required string FirstName { get; set; }

    [MaxLength(80)]
    public required string LastName { get; set; }

    [MaxLength(160), EmailAddress]
    public required string Email { get; set; }

    [MaxLength(30)]
    public string? Phone { get; set; }

    public bool IsDemoData { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<TheaterReservation> Reservations { get; set; } = new List<TheaterReservation>();

    public ICollection<TheaterFeedback> Feedback { get; set; } = new List<TheaterFeedback>();
}

public sealed class TheaterReservation
{
    public int Id { get; set; }

    [MaxLength(30)]
    public required string ConfirmationCode { get; set; }

    public int TheaterPerformanceId { get; set; }

    public int TheaterVisitorId { get; set; }

    [Range(1, 20)]
    public int Seats { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Confirmed;

    public bool IsDemoData { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public TheaterPerformance TheaterPerformance { get; set; } = null!;

    public TheaterVisitor TheaterVisitor { get; set; } = null!;
}

public sealed class TheaterFeedback
{
    public int Id { get; set; }

    public int TheaterPerformanceId { get; set; }

    public int TheaterVisitorId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }

    public bool IsDemoData { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public TheaterPerformance TheaterPerformance { get; set; } = null!;

    public TheaterVisitor TheaterVisitor { get; set; } = null!;
}

public sealed class TheaterUser
{
    public int Id { get; set; }

    [MaxLength(160), EmailAddress]
    public required string Email { get; set; }

    [MaxLength(100)]
    public required string DisplayName { get; set; }

    [MaxLength(500)]
    public required string PasswordHash { get; set; }

    [MaxLength(40)]
    public string Role { get; set; } = "Administrator";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
