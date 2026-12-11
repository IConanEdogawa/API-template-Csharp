using App.Application.Common;
using App.Application.DTOs;
using App.Domain.Entities.Models;
using Mapster;
using Shouldly;

namespace App.UnitTests.Mapping
{
    public class UserMappingTests
    {
        public UserMappingTests()
        {
            MappingConfig.Register();
        }

        [Fact]
        public void Maps_user_fields_and_leaves_the_password_behind()
        {
            var user = new UserModel
            {
                Id = Guid.NewGuid(),
                FullName = "Ada Lovelace",
                UserName = "ada",
                Age = 30,
                Email = "ada@example.com",
                Password = "hashed-secret",
                CreatedDate = DateTimeOffset.Parse("2024-01-02T03:04:05Z")
            };

            var dto = user.Adapt<UserDto>();

            dto.Id.ShouldBe(user.Id);
            dto.FullName.ShouldBe(user.FullName);
            dto.UserName.ShouldBe(user.UserName);
            dto.Age.ShouldBe(user.Age);
            dto.Email.ShouldBe(user.Email);
            dto.CreatedDate.ShouldBe(user.CreatedDate);
            typeof(UserDto).GetProperty("Password").ShouldBeNull();
        }
    }
}
