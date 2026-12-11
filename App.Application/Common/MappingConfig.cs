using App.Application.DTOs;
using App.Domain.Entities.Models;
using Mapster;

namespace App.Application.Common
{
    public static class MappingConfig
    {
        private static readonly object Gate = new();
        private static bool _ready;

        public static void Register()
        {
            if (_ready)
                return;

            lock (Gate)
            {
                if (_ready)
                    return;

                TypeAdapterConfig<UserModel, UserDto>.NewConfig();
                _ready = true;
            }
        }
    }
}
