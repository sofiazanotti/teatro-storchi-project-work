using System.ComponentModel.DataAnnotations;
using TeatroStorchi.Api.Models;

namespace TeatroStorchi.Api.Contracts.Theater;

public sealed record TheaterEventResponse(
    int Id, string Title, string? Description, CulturalEventCategory Category,
    int DurationMinutes, bool IsPublished, bool IsDemoData, int PerformanceCount);

public sealed record TheaterPerformanceResponse(
    int Id, int TheaterEventId, string EventTitle, CulturalEventCategory Category,
    DateTime StartsAtUtc, string VenueName, int Capacity, int ReservedSeats,
    int AvailableSeats, decimal TicketPrice, PerformanceStatus Status, bool IsDemoData);

public sealed record TheaterVisitorResponse(
    int Id, string FirstName, string LastName, string Email, string? Phone, bool IsDemoData,
    DateTime CreatedAtUtc, int ReservationCount);

public sealed record TheaterReservationResponse(
    int Id, string ConfirmationCode, int TheaterPerformanceId, string EventTitle,
    DateTime StartsAtUtc, int TheaterVisitorId, string VisitorName, string VisitorEmail,
    int Seats, decimal TotalPrice, ReservationStatus Status, bool IsDemoData, DateTime CreatedAtUtc);

public sealed record TheaterFeedbackResponse(
    int Id, int TheaterPerformanceId, string EventTitle, DateTime StartsAtUtc,
    int TheaterVisitorId, string VisitorName, int Rating, string? Comment, bool IsDemoData, DateTime CreatedAtUtc);

public sealed class CreateTheaterEventRequest
{
    [Required, MaxLength(160)]
    public required string Title { get; set; }
    [MaxLength(2000)]
    public string? Description { get; set; }
    [EnumDataType(typeof(CulturalEventCategory))]
    public CulturalEventCategory Category { get; set; }
    [Range(1, 600)]
    public int DurationMinutes { get; set; }
}

public sealed record CreatePerformanceRequest(
    int TheaterEventId, DateTimeOffset StartsAtUtc, string VenueName, int Capacity, decimal TicketPrice);

public sealed class CreateTheaterVisitorRequest
{
    [Required, MaxLength(80)]
    public required string FirstName { get; set; }
    [Required, MaxLength(80)]
    public required string LastName { get; set; }
    [Required, EmailAddress, MaxLength(160)]
    public required string Email { get; set; }
    [MaxLength(30)]
    public string? Phone { get; set; }
}

public sealed record CreateTheaterReservationRequest(int TheaterPerformanceId, int TheaterVisitorId, int Seats);
public sealed record UpdatePerformanceStatusRequest(PerformanceStatus Status);

public sealed class CreateTheaterFeedbackRequest
{
    [Range(1, int.MaxValue)]
    public int TheaterPerformanceId { get; set; }
    [Range(1, int.MaxValue)]
    public int TheaterVisitorId { get; set; }
    [Range(1, 5)]
    public int Rating { get; set; }
    [MaxLength(1000)]
    public string? Comment { get; set; }
}
