namespace Cozinema.Domain.Tests;

internal static class ResultAssertions
{
    public static T ShouldSucceed<T>(this Result<T> result)
        where T : notnull
    {
        Assert.True(result.IsSuccess, result.Error?.ToString());
        return result.Value;
    }

    public static void ShouldFail<T>(this Result<T> result, string code)
        where T : notnull
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(code, result.Error.Code);
    }
}
