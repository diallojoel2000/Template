using Application.Common.Interfaces;
using Domain.Common;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;


namespace Infrastructure.Interceptors;

public class AuditableEntityInterceptor : SaveChangesInterceptor
{
    // Credentials and token state must never be copied into the change log.
    private static readonly HashSet<string> UnauditedProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "RefreshToken", "RefreshTokenExpiryTime",
        "AccessFailedCount"
    };

    private readonly IUser _user;
    private readonly IDateTime _dateTime;

    public AuditableEntityInterceptor(
        IUser user,
        IDateTime dateTime)
    {
        _user = user;
        _dateTime = dateTime;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public void UpdateEntities(DbContext? context)
    {
        if (context == null) return;

        foreach (var entry in context.ChangeTracker.Entries<BaseAuditableEntity>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified || entry.HasChangedOwnedEntities())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedBy = _user.Id;
                    entry.Entity.Created = _dateTime.Now;
                }
                entry.Entity.LastModifiedBy = _user.Id;
                entry.Entity.LastModified = _dateTime.Now;
            }
        }

        // Snapshot: adding ChangeLog rows below mutates the tracker during enumeration.
        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is ChangeLog)
                continue;

            if (entry.State is EntityState.Modified || entry.HasChangedOwnedEntities())
            {
                var entityName = entry.Entity.GetType().Name;
                var primaryKey = GetPrimaryKeyValue(entry);
                if (primaryKey == null)
                    continue;
                foreach (var prop in entry.OriginalValues.Properties)
                {
                    if (UnauditedProperties.Contains(prop.Name))
                        continue;

                    var currentValue = entry.Property(prop.Name).CurrentValue;
                    var originalValue = entry.Property(prop.Name).OriginalValue;
                    if (entry.Property(prop).IsModified)
                    {
                        var changeLoged = new ChangeLog
                        {
                            PropertyName = prop.Name,
                            EntityName = entityName,
                            PrimaryKeyValue = primaryKey,
                            DateChanged = DateTime.UtcNow,
                            OldValue = originalValue?.ToString(),
                            NewValue = currentValue?.ToString(),
                        };
                        if (changeLoged.OldValue != changeLoged.NewValue)
                        {
                            context.Set<ChangeLog>().Add(changeLoged);
                        }

                    }
                }
            }
        }
    }
    string? GetPrimaryKeyValue(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();

        if (key == null)
            return null;

        // For single-column primary keys
        if (key.Properties.Count == 1)
        {
            return entry.Property(key.Properties[0].Name).CurrentValue?.ToString();
        }

        // For composite primary keys, create a composite string
        var keyValues = key.Properties
            .Select(p => entry.Property(p.Name).CurrentValue?.ToString() ?? "null");

        return string.Join("|", keyValues);
    }
}

public static class Extensions
{
    public static bool HasChangedOwnedEntities(this EntityEntry entry) =>
        entry.References.Any(r =>
            r.TargetEntry != null &&
            r.TargetEntry.Metadata.IsOwned() &&
            (r.TargetEntry.State == EntityState.Added || r.TargetEntry.State == EntityState.Modified));
}
