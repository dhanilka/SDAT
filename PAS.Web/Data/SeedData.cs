using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PAS.Web.Models;

namespace PAS.Web.Data;

public static class SeedData
{
    private static readonly string[] Roles = ["Student", "Supervisor", "Admin", "WebMaster"];

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var scopedServices = scope.ServiceProvider;

        var dbContext = scopedServices.GetRequiredService<ApplicationDbContext>();
        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }

        var roleManager = scopedServices.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scopedServices.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await SeedUserAsync(userManager, "admin@pas.local", "Admin User", "Admin");
        await SeedUserAsync(userManager, "student1@pas.local", "Student One", "Student");
        await SeedUserAsync(userManager, "supervisor1@pas.local", "Supervisor One", "Supervisor");

        if (!await dbContext.ResearchAreas.AnyAsync())
        {
            dbContext.ResearchAreas.AddRange(
                new ResearchArea { Name = "Artificial Intelligence" },
                new ResearchArea { Name = "Web Development" },
                new ResearchArea { Name = "Cybersecurity" },
                new ResearchArea { Name = "Cloud Computing" },
                new ResearchArea { Name = "Data Engineering" });

            await dbContext.SaveChangesAsync();
        }

        var supervisor = await userManager.FindByEmailAsync("supervisor1@pas.local");
        if (supervisor is null)
        {
            return;
        }

        var anyExpertise = await dbContext.SupervisorExpertises.AnyAsync(x => x.SupervisorId == supervisor.Id);
        if (!anyExpertise)
        {
            var areaIds = await dbContext.ResearchAreas
                .Where(x => x.Name == "Artificial Intelligence" || x.Name == "Cloud Computing")
                .Select(x => x.Id)
                .ToListAsync();

            foreach (var areaId in areaIds)
            {
                dbContext.SupervisorExpertises.Add(new SupervisorExpertise
                {
                    SupervisorId = supervisor.Id,
                    ResearchAreaId = areaId
                });
            }

            await dbContext.SaveChangesAsync();
        }
    }

    private static async Task SeedUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };

            var createResult = await userManager.CreateAsync(user, "Pass@1234");
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed user {email}: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }
}
