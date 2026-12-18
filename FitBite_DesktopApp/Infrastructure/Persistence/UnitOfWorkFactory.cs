using FitBite_DesktopApp.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace FitBite_DesktopApp.Infrastructure.Persistence
{
    // Cada Create() abre un DbContext nuevo con la configuracion de la app.
    public class UnitOfWorkFactory : IUnitOfWorkFactory
    {
        private readonly IDbContextFactory<FitBiteDBContext> _contextFactory;

        public UnitOfWorkFactory(IDbContextFactory<FitBiteDBContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public IUnitOfWork Create() => new UnitOfWork(_contextFactory.CreateDbContext());
    }
}
