using ContosoDashboard.Data;
using Microsoft.EntityFrameworkCore;

namespace ContosoDashboard.IntegrationTests;

public static class TestDbFactory
{
    public static ApplicationDbContext Create(string name)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite($"Data Source={name}.db").Options;
        var db = new ApplicationDbContext(options); db.Database.EnsureDeleted(); db.Database.EnsureCreated(); return db;
    }
}
