namespace Modules.Common.Domain.Handlers;

/// <summary>
/// Marker interface identifying a use-case handler.
/// </summary>
/// <remarks>
/// Found by <c>RegisterHandlersFromAssemblyContaining</c>. Each slice derives a narrow
/// interface from it (e.g. <c>IRegisterUserHandler</c>). See
/// <c>docs/adr/0003-cqrs-hand-written-handlers.md</c>.
/// </remarks>
public interface IHandler;
