using App.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Security
{
    public class BcryptPasswordHasher : IPasswordHasher
    {
        private readonly int _workFactor;

        public BcryptPasswordHasher(IOptions<PasswordHashingOptions> options)
        {
            var workFactor = options.Value.WorkFactor;
            _workFactor = workFactor is >= 4 and <= 16 ? workFactor : 12;
        }

        public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, _workFactor);

        public bool Verify(string password, string hash)
        {
            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hash);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                return false;
            }
        }
    }
}
