using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MeyAkademi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // E-posta, SMS, Dosya Depolama, Caching, Kimlik Doğrulama (JWT/Identity) vb. dış servis kayıtları buraya eklenecek.
        return services;
    }
}
