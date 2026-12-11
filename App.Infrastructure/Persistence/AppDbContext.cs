using App.Application.Abstractions;
using App.Domain.Entities.Models;
#if (rabbitmq)
using MassTransit;
#endif
using Microsoft.EntityFrameworkCore;

namespace App.Infrastructure.Persistence
{
    public class AppDbContext : DbContext, IAppDbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<UserModel> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserModel>(entity =>
            {
                entity.HasIndex(user => user.UserName).IsUnique();
                entity.HasIndex(user => user.Email).IsUnique();
                entity.Property(user => user.FullName).HasMaxLength(200);
                entity.Property(user => user.UserName).HasMaxLength(64);
                entity.Property(user => user.Email).HasMaxLength(256);
                entity.Property(user => user.Password).HasMaxLength(200);
            });

#if (rabbitmq)
            modelBuilder.AddInboxStateEntity();
            modelBuilder.AddOutboxMessageEntity();
            modelBuilder.AddOutboxStateEntity();
#endif
        }
    }
}
