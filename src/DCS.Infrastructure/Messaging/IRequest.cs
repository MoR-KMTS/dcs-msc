namespace DCS.Infrastructure.Messaging;

/// <summary>A request (command or query) that produces a <typeparamref name="TResponse"/>.</summary>
public interface IRequest<TResponse> { }

/// <summary>A request that changes state (write).</summary>
public interface ICommand<TResponse> : IRequest<TResponse> { }

/// <summary>A request that reads state (no change).</summary>
public interface IQuery<TResponse> : IRequest<TResponse> { }