using App.Domain.Entities.Models;

namespace App.Application.DTOs
{
    public class UserDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Email { get; set; } = string.Empty;
        public DateTimeOffset CreatedDate { get; set; }

        public static UserDto FromEntity(UserModel user) => new()
        {
            Id = user.Id,
            FullName = user.FullName,
            UserName = user.UserName,
            Age = user.Age,
            Email = user.Email,
            CreatedDate = user.CreatedDate
        };
    }
}
