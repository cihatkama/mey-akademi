namespace MeyAkademi.Application.DTOs;

public sealed record CreateContactMessageRequest(string? FullName, string? Email, string? Subject, string? Message);
