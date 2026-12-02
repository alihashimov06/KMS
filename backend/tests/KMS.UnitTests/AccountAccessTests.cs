using KMS.Application.Identity;
using Xunit;

namespace KMS.UnitTests;

public sealed class AccountAccessTests
{
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void OnlyActiveUnlockedAccountsMaySignIn(bool active, bool locked, bool expected) =>
        Assert.Equal(expected, AccountAccess.CanSignIn(active, locked));
}
