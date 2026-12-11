using App.Application.DTOs;
using MediatR;

namespace App.Application.UseCases.Users.Queries
{
    public class GetAllUsersQuery : IRequest<List<UserDto>>
    {
    }
}
