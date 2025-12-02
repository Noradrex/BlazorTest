using System.ComponentModel.DataAnnotations;

using Microsoft.EntityFrameworkCore;

namespace BlazorTest.Data;

[Index(nameof(Username), IsUnique = true)]
public class User
{
    public int Id { get; set; }

    [Required]
    [EmailAddress]
    public string Username { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();

    public ICollection<UserZone> Zones { get; set; } = new List<UserZone>();

    [ConcurrencyCheck]
    public Guid RowVersion { get; set; } = Guid.NewGuid();
}
