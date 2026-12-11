using App.Application.Abstractions;
using App.Application.Common;
using App.Application.DTOs;
using App.Application.UseCases.Users.Queries;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Application.UseCases.Users.Handlers
{
    public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, List<UserDto>>
    {
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

        private readonly IAppDbContext _db;
        private readonly IMemoryCache _cache;

        public GetAllUsersQueryHandler(IAppDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task<List<UserDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
        {
            if (_cache.TryGetValue(CacheKeys.AllUsers, out List<UserDto>? cached) && cached is not null)
                return cached;

            var users = await _db.Users
                .Where(u => !u.IsDeleted)
                .OrderBy(u => u.CreatedDate)
                .ToListAsync(cancellationToken);

            var result = users.Select(UserDto.FromEntity).ToList();
            _cache.Set(CacheKeys.AllUsers, result, CacheDuration);
            return result;
        }
    }
}
