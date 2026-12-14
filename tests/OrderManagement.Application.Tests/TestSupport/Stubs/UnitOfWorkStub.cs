using OrderManagement.Application.Persistence;

namespace OrderManagement.Application.Tests.TestSupport.Stubs;

internal sealed class UnitOfWorkStub(Exception? exceptionToThrow = null) : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;

        cancellationToken.ThrowIfCancellationRequested();

        if (exceptionToThrow is not null)
        {
            return Task.FromException<int>(exceptionToThrow);
        }

        return Task.FromResult(1);
    }
}