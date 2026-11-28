namespace MeyAkademi.Application.Common.Models;

public class Result
{
    public bool IsSuccess { get; }
    public string? Message { get; }
    public IReadOnlyList<string> Errors { get; }

    protected Result(bool isSuccess, string? message, IReadOnlyList<string>? errors = null)
    {
        IsSuccess = isSuccess;
        Message = message;
        Errors = errors ?? Array.Empty<string>();
    }

    public static Result Success(string? message = null) => new(true, message);
    public static Result Failure(string message, params string[] errors) => new(false, message, errors);
}

public class Result<T> : Result
{
    public T? Data { get; }

    private Result(bool isSuccess, T? data, string? message, IReadOnlyList<string>? errors = null)
        : base(isSuccess, message, errors)
    {
        Data = data;
    }

    public static Result<T> Success(T data, string? message = null) => new(true, data, message);
    public new static Result<T> Failure(string message, params string[] errors) => new(false, default, message, errors);
}
