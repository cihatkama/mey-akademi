namespace MeyAkademi.Application.Common;

internal static class Normalize
{
    public static string Code(string value) => value.Trim().ToUpperInvariant();
    public static string Email(string value) => value.Trim().ToLowerInvariant();
    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

internal static class Messages
{
    public static string NotFound(string entityName, Guid id) => $"{entityName} bulunamadı (Id: {id}).";
}
