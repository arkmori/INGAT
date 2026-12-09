using Ingat.Application.Services;
using Xunit;

namespace Ingat.Application.Tests.Services;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new(1000);

    [Fact]
    public void Hash_UsesTheVersionedFormat_AndNeverContainsThePassword()
    {
        var hash = _hasher.Hash("Secret123");

        Assert.StartsWith("v1.1000.", hash);
        Assert.DoesNotContain("Secret123", hash);
    }

    [Fact]
    public void Hash_IsDifferentEachTime_BecauseOfTheSalt()
    {
        Assert.NotEqual(_hasher.Hash("Secret123"), _hasher.Hash("Secret123"));
    }

    [Fact]
    public void Verify_AcceptsTheRightPassword_AndRejectsAWrongOne()
    {
        var hash = _hasher.Hash("Secret123");

        Assert.True(_hasher.Verify("Secret123", hash));
        Assert.False(_hasher.Verify("secret123", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("v1.abc.def.ghi")]
    [InlineData("v2.1000.AAAA.BBBB")]
    [InlineData("v1.1000.!!!.???")]
    public void Verify_RejectsDamagedHashes(string storedHash)
    {
        Assert.False(_hasher.Verify("Secret123", storedHash));
    }
}