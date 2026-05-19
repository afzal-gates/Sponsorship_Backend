using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task InitialiseAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();

        try
        {
            await db.Database.MigrateAsync();
            await SeedAsync(db, hasher);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database migration/seed failed");
            throw;
        }
    }

    private static async Task SeedAsync(ApplicationDbContext db, IPasswordHasher hasher)
    {
        // 1. Sponsorship types
        if (!await db.SponsorshipTypes.AnyAsync())
        {
            db.SponsorshipTypes.AddRange(
                new SponsorshipType { Name = "Community Event", Description = "Local community events and outreach" },
                new SponsorshipType { Name = "Industry Conference", Description = "Trade shows and industry conferences" },
                new SponsorshipType { Name = "Education / Training", Description = "Educational programs, workshops, scholarships" },
                new SponsorshipType { Name = "Charity / NGO", Description = "Charitable donations or NGO partnerships" },
                new SponsorshipType { Name = "Sports Event", Description = "Sports teams, tournaments, sponsorship" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Built-in roles + their permission sets
        var roleDefs = BuiltInRoles();
        var existingRoleNames = await db.Roles.Select(r => r.Name).ToListAsync();
        var rolesByName = await db.Roles.Include(r => r.Permissions).ToDictionaryAsync(r => r.Name);

        foreach (var (name, description, permissions) in roleDefs)
        {
            if (!existingRoleNames.Contains(name))
            {
                var role = new Role
                {
                    Name = name,
                    Description = description,
                    IsSystemRole = true,
                    Permissions = permissions
                        .Select(p => new RolePermission { Permission = p })
                        .ToList()
                };
                db.Roles.Add(role);
                rolesByName[name] = role;
            }
        }
        await db.SaveChangesAsync();

        // Reload after save so Ids are populated
        rolesByName = await db.Roles.Include(r => r.Permissions).ToDictionaryAsync(r => r.Name);

        // 3. Users + their role assignments
        if (!await db.Users.AnyAsync())
        {
            var requestor = NewUser("requestor@sponsorship.local", "Requestor@123", "Riley Requestor", "Marketing", hasher);
            var manager = NewUser("manager@sponsorship.local", "Manager@123", "Mark Manager", "Operations", hasher);
            var finance = NewUser("finance@sponsorship.local", "Finance@123", "Fiona Finance", "Finance", hasher);
            var admin = NewUser("admin@sponsorship.local", "Admin@123", "System Admin", "IT", hasher);
            db.Users.AddRange(requestor, manager, finance, admin);
            await db.SaveChangesAsync();

            db.UserRoles.AddRange(
                new UserRoleAssignment { UserId = requestor.Id, RoleId = rolesByName[Roles.Requestor].Id },
                new UserRoleAssignment { UserId = manager.Id,   RoleId = rolesByName[Roles.Manager].Id },
                new UserRoleAssignment { UserId = finance.Id,   RoleId = rolesByName[Roles.FinanceAdmin].Id },
                new UserRoleAssignment { UserId = admin.Id,     RoleId = rolesByName[Roles.SystemAdmin].Id }
            );
            await db.SaveChangesAsync();
        }
    }

    private static List<(string Name, string Description, string[] Permissions)> BuiltInRoles() => new()
    {
        (Roles.Requestor, "Submits sponsorship requests", new[]
        {
            Permissions.Request.Read,
            Permissions.Request.Create,
            Permissions.Request.Update,
            Permissions.Request.Submit,
            Permissions.Request.Cancel
        }),
        (Roles.Manager, "Reviews and approves/rejects requests at the first step", new[]
        {
            Permissions.Request.Read,
            Permissions.Request.ManagerApprove,
            Permissions.Request.ManagerReject
        }),
        (Roles.FinanceAdmin, "Final review and approval", new[]
        {
            Permissions.Request.Read,
            Permissions.Request.FinanceApprove,
            Permissions.Request.FinanceReject
        }),
        (Roles.SystemAdmin, "Full access to the system, including RBAC management",
            Permissions.AllKeys.ToArray())
    };

    private static User NewUser(string email, string password, string name, string dept, IPasswordHasher hasher) =>
        new()
        {
            Email = email.ToLower(),
            FullName = name,
            Department = dept,
            PasswordHash = hasher.Hash(password),
            IsActive = true
        };
}
