using Application.Common.Models;

namespace Application.Common.Interfaces;
public interface IIdentityRoleServices
{
    Task<Permission> GetRole(string id, CancellationToken cancellation);
    Task<List<Permission>> GetRoles(CancellationToken cancellation);
}
