using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Identity;
public class ApplicationUser : IdentityUser
{
    [MaxLength(150)]
    public required string FullName { get; set; }
    [MaxLength(150)]
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }
    public DateTime? LastLogin { get; set; }
    [MaxLength(150)]
    public string? RefreshTokenFamily { get; set; }
    public long AppRoleId { get; set; }
}
