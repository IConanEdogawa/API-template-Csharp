using App.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Shouldly;

namespace App.UnitTests.Security
{
    public class BcryptPasswordHasherTests
    {
        [Fact]
        public void Hashes_and_verifies_without_accepting_a_bad_hash()
        {
            var hasher = new BcryptPasswordHasher(Options.Create(new PasswordHashingOptions { WorkFactor = 4 }));

            var hash = hasher.Hash("secret1");

            hash.ShouldNotBe("secret1");
            hasher.Verify("secret1", hash).ShouldBeTrue();
            hasher.Verify("other", hash).ShouldBeFalse();
            hasher.Verify("secret1", "not-a-bcrypt-hash").ShouldBeFalse();
        }
    }
}
