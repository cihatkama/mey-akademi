using MeyAkademi.Application.Common.Models;

namespace MeyAkademi.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Success_HasNoErrorType()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Data);
        Assert.Equal(ResultErrorType.None, result.ErrorType);
    }

    [Fact]
    public void Failure_IsValidationError()
    {
        var result = Result.Failure("hata", "e1", "e2");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.Validation, result.ErrorType);
        Assert.Equal(["e1", "e2"], result.Errors);
    }

    [Fact]
    public void NotFoundAndConflict_CarryTheirErrorTypes()
    {
        Assert.Equal(ResultErrorType.NotFound, Result<string>.NotFound("yok").ErrorType);
        Assert.Equal(ResultErrorType.Conflict, Result<string>.Conflict("çakışma").ErrorType);
    }
}
