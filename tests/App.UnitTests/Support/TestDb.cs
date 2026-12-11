using App.Application.Abstractions;
using App.Domain.Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace App.UnitTests.Support
{
    internal sealed class TestDb : IDisposable
    {
        public TestDb()
        {
            var options = new DbContextOptionsBuilder<TestDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            Context = new TestDbContext(options);
            Context.Database.EnsureCreated();
        }

        public TestDbContext Context { get; }

        public void Dispose() => Context.Dispose();
    }

    internal sealed class TestDbContext : DbContext, IAppDbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        public DbSet<UserModel> Users { get; set; } = null!;
    }
}
