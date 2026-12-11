using System.Text.Json;
using App.Application.Abstractions;
using App.Application.Common;
using App.Application.DTOs;
using App.Application.UseCases.Users.Queries;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace App.Application.UseCases.Users.Handlers
{
    public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, List<UserDto>>
    {
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
        private static readonly JsonSerializerOptions CacheJson = new(JsonSerializerDefaults.Web);

        private readonly IAppDbContext _db;
        private readonly IDistributedCache _cache;

        public GetAllUsersQueryHandler(IAppDbContext db, IDistributedCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task<List<UserDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
        {
            var cached = await _cache.GetAsync(CacheKeys.AllUsers, cancellationToken);
            if (cached is { Length: > 0 })
            {
                var fromCache = JsonSerializer.Deserialize<List<UserDto>>(cached, CacheJson);
                if (fromCache is not null)
                    return fromCache;
            }

            var users = await _db.Users
                .Where(user => !user.IsDeleted)
                .OrderBy(user => user.CreatedDate)
                .ToListAsync(cancellationToken);

            var result = users.Adapt<List<UserDto>>();
            await _cache.SetAsync(
                CacheKeys.AllUsers,
                JsonSerializer.SerializeToUtf8Bytes(result, CacheJson),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheDuration },
                cancellationToken);
            return result;
        }
    }
}
