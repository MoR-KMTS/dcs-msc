using Microsoft.Extensions.DependencyInjection;

namespace DCS.Infrastructure.Messaging;

public static class MessagingExtensions
{
    public static IServiceCollection AddMscMessaging(this
IServiceCollection services)
    {
        services.AddScoped<ISender, Sender>();
        return services;
    }
}