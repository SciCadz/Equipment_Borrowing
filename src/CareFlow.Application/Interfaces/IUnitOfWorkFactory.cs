namespace CareFlow.Application.Interfaces;

/// <summary>
/// Creates a fresh <see cref="IUnitOfWork"/> per operation. A desktop app is long-lived, so a
/// single shared database session would accumulate stale state; short-lived sessions avoid that.
/// </summary>
public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();
}
