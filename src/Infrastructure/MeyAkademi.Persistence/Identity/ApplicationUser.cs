using Microsoft.AspNetCore.Identity;

namespace MeyAkademi.Persistence.Identity;

/// <summary>Yönetim paneline giriş yapan personel (yönetici ya da öğretmen).</summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
}

public static class Roles
{
    /// <summary>Tüm yönetim işlemleri ve kullanıcı yönetimi.</summary>
    public const string Admin = "Admin";

    /// <summary>Öğrenci bilgileri, deneme sonucu girişi ve analizler.</summary>
    public const string Teacher = "Ogretmen";

    public const string Staff = Admin + "," + Teacher;

    public static readonly string[] All = [Admin, Teacher];

    public static string DisplayName(string role) => role switch
    {
        Admin => "Yönetici",
        Teacher => "Öğretmen",
        _ => role
    };
}
