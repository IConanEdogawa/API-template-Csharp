using App.Application.UseCases.Users.Commands;
using App.Application.UseCases.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace App.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public UsersController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>Registers a new user. The password is stored as a BCrypt hash.</summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterUserCommand command, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(command, cancellationToken);
            return result.StatusCode switch
            {
                201 => StatusCode(StatusCodes.Status201Created, result),
                409 => Conflict(result),
                _ => BadRequest(result)
            };
        }

        /// <summary>Checks username and password.</summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginUserCommand command, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(command, cancellationToken);
            return result.IsSuccess ? Ok(result) : Unauthorized(result);
        }

        /// <summary>Returns all users without passwords (cached for 5 minutes).</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var users = await _mediator.Send(new GetAllUsersQuery(), cancellationToken);
            return Ok(users);
        }
    }
}
