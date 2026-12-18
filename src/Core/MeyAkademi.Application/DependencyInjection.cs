using MeyAkademi.Application.Features.ContactMessages;
using MeyAkademi.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MeyAkademi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Use Cases, MediatR, FluentValidation, AutoMapper vb. servis kayıtları buraya eklenecek.
        services.AddScoped<IContactMessageService, ContactMessageService>();
        return services;
    }
}
