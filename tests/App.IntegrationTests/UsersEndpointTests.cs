using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Shouldly;

namespace App.IntegrationTests
{
    [Collection(ApiCollection.Name)]
    public class UsersEndpointTests
    {
        private readonly ApiFactory _factory;

        public UsersEndpointTests(ApiFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Health_reports_healthy()
        {
            var client = _factory.CreateClient();
            var response = await client.GetAsync("/health");
            var body = await response.Content.ReadAsStringAsync();
            response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
            body.ShouldContain("\"status\":\"Healthy\"");
        }

        [Fact]
        public async Task Register_login_and_authorized_get_users()
        {
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var userName = "user" + suffix;
            var email = suffix + "@example.com";
            var password = "secret1";

            var created = await client.PostAsJsonAsync("/api/users/register", new
            {
                fullName = "Test User",
                userName,
                age = 30,
                email,
                password
            });
            created.StatusCode.ShouldBe(HttpStatusCode.Created);

            var invalid = await client.PostAsJsonAsync("/api/users/register", new
            {
                fullName = "",
                userName = "x",
                age = 0,
                email = "bad",
                password = "no"
            });
            invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            var duplicate = await client.PostAsJsonAsync("/api/users/register", new
            {
                fullName = "Test User",
                userName,
                age = 30,
                email,
                password
            });
            duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);

            var anonymous = await client.GetAsync("/api/users");
            anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            var login = await client.PostAsJsonAsync("/api/users/login", new { userName, password });
            login.StatusCode.ShouldBe(HttpStatusCode.OK);
            var session = await login.Content.ReadFromJsonAsync<LoginBody>();
            session.ShouldNotBeNull();
            session!.IsSuccess.ShouldBeTrue();
            session.AccessToken.ShouldNotBeNullOrWhiteSpace();
            session.AccessToken!.Split('.').Length.ShouldBe(3);

            var badLogin = await client.PostAsJsonAsync("/api/users/login", new { userName, password = "wrong-password" });
            badLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            var users = await client.GetAsync("/api/users");
            var raw = await users.Content.ReadAsStringAsync();
            users.StatusCode.ShouldBe(HttpStatusCode.OK);
            raw.ShouldContain(userName);
            raw.ShouldContain(email);
            raw.ShouldNotContain(password);
            raw.ShouldNotContain("\"password\"");

#if (rabbitmq)
            var deadline = DateTime.UtcNow.AddSeconds(30);
            var seen = false;
            while (DateTime.UtcNow < deadline)
            {
                if (_factory.Events.Snapshot().Any(evt => evt.UserName == userName))
                {
                    seen = true;
                    break;
                }
                await Task.Delay(200);
            }
            seen.ShouldBeTrue();
#endif
        }

        private sealed class LoginBody
        {
            public bool IsSuccess { get; set; }
            public string? AccessToken { get; set; }
        }
    }
}
