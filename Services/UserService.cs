using Microsoft.EntityFrameworkCore;
using BlazorTest.Data;

namespace BlazorTest.Services;

public class UserService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public UserService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<IQueryable<User>> GetUsersQueryAsync(AppDbContext context)
    {
        // Return IQueryable attached to the provided context for QuickGrid
        return context.Users.Include(u => u.Roles).Include(u => u.Zones).AsNoTracking();
    }

    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Users
            .Include(u => u.Roles)
            .Include(u => u.Zones)
            .FirstOrDefaultAsync(u => u.Username == username);
    }

    public async Task CreateUserAsync(User user)
    {
        using var context = await _contextFactory.CreateDbContextAsync();
        context.Users.Add(user);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("User with this username already exists.");
        }
    }

    public async Task UpdateUserAsync(User user)
    {
        using var context = await _contextFactory.CreateDbContextAsync();
        
        var existingUser = await context.Users
            .Include(u => u.Roles)
            .Include(u => u.Zones)
            .FirstOrDefaultAsync(u => u.Id == user.Id);

        if (existingUser == null)
        {
             throw new InvalidOperationException("User not found.");
        }

        // Check concurrency
        if (existingUser.RowVersion != user.RowVersion)
        {
             throw new InvalidOperationException("The user was modified by another user. Please reload and try again.");
        }

        // Update scalar properties
        existingUser.DisplayName = user.DisplayName;
        // Username is typically not changed or handled separately, but if needed:
        // existingUser.Username = user.Username; 
        
        // Update Roles
        context.UserRoles.RemoveRange(existingUser.Roles);
        foreach (var role in user.Roles)
        {
            // Reset ID to 0 to ensure it's treated as new if it came from the UI with an ID
            role.Id = 0; 
            role.UserId = existingUser.Id; // Ensure FK is set
            existingUser.Roles.Add(role);
        }

        // Update Zones
        context.UserZones.RemoveRange(existingUser.Zones);
        foreach (var zone in user.Zones)
        {
            zone.Id = 0;
            zone.UserId = existingUser.Id;
            existingUser.Zones.Add(zone);
        }
        
        // Update RowVersion to a new value to signal change? 
        // EF Core ConcurrencyCheck on byte[] usually handles this on DB side (SQL Server).
        // For SQLite and Guid, we might need to manually update it if we want to force a version change,
        // but typically the client sends the *original* RowVersion, and we check it against DB.
        // If we save, the DB (or we) should update the RowVersion for the *next* read.
        // Since we defined RowVersion as Guid and initialized it, we should probably rotate it.
        existingUser.RowVersion = Guid.NewGuid();

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("The user was modified by another user. Please reload and try again.");
        }
        catch (DbUpdateException)
        {
             throw new InvalidOperationException("An error occurred while updating.");
        }
    }

    public async Task DeleteUserAsync(string username)
    {
        using var context = await _contextFactory.CreateDbContextAsync();
        var user = await context.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user == null)
        {
             throw new InvalidOperationException("User not found.");
        }

        context.Users.Remove(user);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("The user was modified or deleted by another user.");
        }
    }
}
