using App.Domain.Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace App.Application.Abstractions
{
    public interface IAppDbContext
    {
        DbSet<UserModel> Users { get; set; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
