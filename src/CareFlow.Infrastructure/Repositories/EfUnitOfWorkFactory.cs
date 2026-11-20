using CareFlow.Application.Interfaces;
using CareFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CareFlow.Infrastructure.Repositories;

/// <summary>Creates a new DbContext-backed unit of work for every application operation.</summary>
public sealed class EfUnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly IDbContextFactory<CareFlowDbContext> _contextFactory;

    public EfUnitOfWorkFactory(IDbContextFactory<CareFlowDbContext> contextFactory) =>
        _contextFactory = contextFactory;

    public IUnitOfWork Create() => new EfUnitOfWork(_contextFactory.CreateDbContext());
}
