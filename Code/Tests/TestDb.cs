using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Tests;

// Окрема in-memory база для кожного тесту, щоб тести не залежали від Postgres і один від одного
public static class TestDb
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated(); // застосовує HasData (3 тестових юзери)
        return db;
    }
}
