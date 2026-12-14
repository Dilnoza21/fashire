using Fashire.Modules.Chat.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Fashire.Modules.Chat;

public static class ChatModule
{
    public static IServiceCollection AddChatModule(this IServiceCollection services)
    {
        services.AddScoped<ChatService>();
        return services;
    }
}
