using Microsoft.EntityFrameworkCore;
using PAS.Web.Data;

namespace PAS.Tests.Helpers;

public static class TestDbFactory
{
    public static ApplicationDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
