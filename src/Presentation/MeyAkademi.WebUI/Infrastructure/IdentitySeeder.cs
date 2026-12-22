using MeyAkademi.Persistence.Identity;
using Microsoft.AspNetCore.Identity;

namespace MeyAkademi.WebUI.Infrastructure;

/// <summary>
/// Rolleri oluşturur ve hiç yönetici yoksa "AdminSeed" ayarlarındaki hesabı yönetici olarak ekler.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        try
        {
            await SeedCoreAsync(services, configuration);
        }
        catch (Exception ex)
        {
            // Veritabanına ulaşılamasa bile genel site açılmaya devam etsin.
            services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder))
                .LogError(ex, "Kimlik verileri oluşturulamadı. Veritabanı bağlantısını ve migration'ları kontrol edin.");
        }
    }

    private static async Task SeedCoreAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder));

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }

        if ((await userManager.GetUsersInRoleAsync(Roles.Admin)).Count > 0)
            return;

        var email = configuration["AdminSeed:Email"];
        var password = configuration["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Hiç yönetici hesabı yok. İlk hesabı oluşturmak için AdminSeed:Email ve AdminSeed:Password ayarlarını girin.");
            return;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = configuration["AdminSeed:FullName"] ?? "Sistem Yöneticisi"
            };

            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                logger.LogError("İlk yönetici oluşturulamadı: {Errors}", string.Join(" ", created.Errors.Select(e => e.Description)));
                return;
            }
        }

        await userManager.AddToRoleAsync(user, Roles.Admin);
        logger.LogInformation("İlk yönetici hesabı oluşturuldu: {Email}", email);
    }
}
