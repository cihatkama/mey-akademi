using MeyAkademi.Application.Common.Models;

namespace MeyAkademi.UnitTests.Common;

public class NonGenericResultTests
{
    [Fact]
    public void Success_WithoutMessage_IsSuccessfulWithNoMessageAndNoErrors()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Message);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Success_WithMessage_KeepsMessage()
    {
        var result = Result.Success("Saved");

        Assert.True(result.IsSuccess);
        Assert.Equal("Saved", result.Message);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Failure_WithErrors_IsNotSuccessfulAndKeepsMessageAndErrors()
    {
        var result = Result.Failure("Validation failed", "Name is required", "Email is invalid");

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation failed", result.Message);
        Assert.Equal(new[] { "Name is required", "Email is invalid" }, result.Errors);
    }

    [Fact]
    public void Failure_WithoutErrors_HasEmptyErrorList()
    {
        var result = Result.Failure("Something went wrong");

        Assert.False(result.IsSuccess);
        Assert.Equal("Something went wrong", result.Message);
        Assert.NotNull(result.Errors);
        Assert.Empty(result.Errors);
    }
}

public class GenericResultTests
{
    private sealed record Course(int Id, string Title);

    [Fact]
    public void Success_WithData_ExposesData()
    {
        var course = new Course(1, "C# 101");

        var result = Result<Course>.Success(course);

        Assert.True(result.IsSuccess);
        Assert.Same(course, result.Data);
        Assert.Null(result.Message);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Success_WithDataAndMessage_KeepsBoth()
    {
        var result = Result<int>.Success(42, "Found");

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Data);
        Assert.Equal("Found", result.Message);
    }

    [Fact]
    public void Success_WithNullReferenceData_IsStillSuccessful()
    {
        var result = Result<string?>.Success(null);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Data);
    }

    [Fact]
    public void Failure_ForReferenceType_HasNullDataAndKeepsErrors()
    {
        var result = Result<Course>.Failure("Not found", "Course 7 does not exist");

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Not found", result.Message);
        Assert.Equal(new[] { "Course 7 does not exist" }, result.Errors);
    }

    [Fact]
    public void Failure_ForValueType_HasDefaultData()
    {
        var result = Result<int>.Failure("Not found");

        Assert.False(result.IsSuccess);
        Assert.Equal(default, result.Data);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Failure_ReturnsGenericResult_NotBaseResult()
    {
        Result<Course> result = Result<Course>.Failure("Failed");

        Assert.IsType<Result<Course>>(result);
    }

    [Fact]
    public void GenericResult_CanBeUsedAsBaseResult()
    {
        Result result = Result<int>.Success(5, "ok");

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Message);
    }

    [Theory]
    [InlineData]
    [InlineData("one")]
    [InlineData("one", "two", "three")]
    public void Failure_PreservesErrorCountAndOrder(params string[] errors)
    {
        var result = Result<string>.Failure("Failed", errors);

        Assert.Equal(errors, result.Errors);
    }

    [Fact]
    public void NotFound_HasDefaultDataNoErrorsAndNotFoundType()
    {
        var result = Result<Course>.NotFound("Course not found");

        Assert.IsType<Result<Course>>(result);
        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Course not found", result.Message);
        Assert.Empty(result.Errors);
        Assert.Equal(ResultErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public void Conflict_KeepsErrorsAndHasConflictType()
    {
        var result = Result<Course>.Conflict("Duplicate", "Title already exists");

        Assert.IsType<Result<Course>>(result);
        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal(new[] { "Title already exists" }, result.Errors);
        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public void Success_HasNoneErrorType()
    {
        Assert.Equal(ResultErrorType.None, Result.Success().ErrorType);
        Assert.Equal(ResultErrorType.None, Result<int>.Success(1).ErrorType);
    }
}
