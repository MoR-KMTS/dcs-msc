using Microsoft.Extensions.DependencyInjection;

namespace DCS.Infrastructure.Messaging;

/// <summary>
/// Resolves the matching IRequestHandler&lt;TRequest, TResponse&gt; from the DI container and invokes it.
/// Hand-rolled to avoid MediatR (banned by the platform). Handlers keep their normal injected
/// dependencies (e.g. IMscDbContext) because they're created by the container, not by reflection.
/// </summary>
internal sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    public async Task<TResponse> Send<TResponse>(
        IRequest<TResponse> request,
        CancellationToken cancellationToken = default)
    {
        // Build the closed handler type for THIS request's concrete type, e.g.
        // IRequestHandler<CreateWorkflowDefinitionCommand, Result<Ulid>>.
        var handlerType = typeof(IRequestHandler<,>)
            .MakeGenericType(request.GetType(), typeof(TResponse));

        var handler = serviceProvider.GetRequiredService(handlerType);

        var handleMethod =
handlerType.GetMethod(nameof(IRequestHandler<IRequest<TResponse>,
TResponse>.Handle))!;

        var task = (Task<TResponse>)handleMethod.Invoke(handler,
[request, cancellationToken])!;
        return await task;
    }
}