using Domain.Entities;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Application.Common.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<AppRole> AppRoles { get; }
        DbSet<AppRolePermission> AppRolePermissions { get; }
        DbSet<LoginLog> LoginLogs { get; }
        DbSet<SampleEntity> SampleEntities { get; }
        DbSet<Customer> Customers { get; }
        
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
        public DatabaseFacade Database { get; }
    }
}
