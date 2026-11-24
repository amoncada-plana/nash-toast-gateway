using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Tests.Common;

public sealed class ResultTests
{
    private static readonly Error SampleError = new("player.not_found", "No player matched the search.");

    [Fact]
    public void Success_ExposesValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Failure_ExposesError()
    {
        var result = Result<int>.Failure(SampleError);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(SampleError, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Success_RejectsNull()
    {
        Assert.Throws<ArgumentNullException>(() => Result<string>.Success(null!));
    }

    [Fact]
    public void Failure_RequiresErrorCode()
    {
        Assert.Throws<ArgumentException>(() => Result<int>.Failure(default));
    }
}
