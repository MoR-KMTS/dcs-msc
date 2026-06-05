namespace DCS.Infrastructure.Messaging;

/// <summary>Dispatches a request to its registered handler — the single CQRS entry point.</summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request,
CancellationToken cancellationToken = default);
}