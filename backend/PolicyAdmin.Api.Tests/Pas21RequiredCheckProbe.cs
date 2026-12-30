using Xunit;

namespace PolicyAdmin.Api.Tests;

public sealed class Pas21RequiredCheckProbe
{
    [Fact]
    public void DeliberateFailureBlocksMerge()
    {
        Assert.Fail("PAS-21 intentional failure on disposable branch only");
    }
}
