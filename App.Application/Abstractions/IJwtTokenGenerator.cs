using App.Application.DTOs;

namespace App.Application.Abstractions
{
    public interface IJwtTokenGenerator
    {
        string Create(UserDto user);
    }
}
