namespace TeatroStorchi.Api.Contracts.Theater;

public sealed record LoginRequest(string Email, string Password);

public sealed record CurrentUserResponse(int Id, string Email, string DisplayName, string Role);
