using MeyAkademi.Domain.Common;

namespace MeyAkademi.Domain.Entities;

/// <summary>
/// Web sitesindeki "Bilgi & Ön Kayıt" formundan gelen mesaj.
/// </summary>
public class ContactMessage : BaseEntity
{
    public const int FullNameMaxLength = 100;
    public const int EmailMaxLength = 256;
    public const int SubjectMaxLength = 150;
    public const int MessageMaxLength = 4000;

    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
}
