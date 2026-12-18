using System.Text.Json.Serialization;

namespace MeyAkademi.Application.Common.Models;

public enum ResultErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3
}

public class Result
{
    public bool IsSuccess { get; }
    public string? Message { get; }
    public IReadOnlyList<string> Errors { get; }

    /// <summary>Hatanın türü; sunum katmanı bunu HTTP durum koduna çevirir.</summary>
    [JsonIgnore]
    public ResultErrorType ErrorType { get; }

    protected Result(bool isSuccess, string? message, IReadOnlyList<string>? errors = null, ResultErrorType errorType = ResultErrorType.None)
    {
        IsSuccess = isSuccess;
        Message = message;
        Errors = errors ?? Array.Empty<string>();
        ErrorType = isSuccess ? ResultErrorType.None : errorType;
    }

    public static Result Success(string? message = null) => new(true, message);
    public static Result Failure(string message, params string[] errors) => new(false, message, errors, ResultErrorType.Validation);
    public static Result NotFound(string message) => new(false, message, null, ResultErrorType.NotFound);
    public static Result Conflict(string message, params string[] errors) => new(false, message, errors, ResultErrorType.Conflict);
}

public class Result<T> : Result
{
    public T? Data { get; }

    private Result(bool isSuccess, T? data, string? message, IReadOnlyList<string>? errors = null, ResultErrorType errorType = ResultErrorType.None)
        : base(isSuccess, message, errors, errorType)
    {
        Data = data;
    }

    public static Result<T> Success(T data, string? message = null) => new(true, data, message);
    public new static Result<T> Failure(string message, params string[] errors) => new(false, default, message, errors, ResultErrorType.Validation);
    public new static Result<T> NotFound(string message) => new(false, default, message, null, ResultErrorType.NotFound);
    public new static Result<T> Conflict(string message, params string[] errors) => new(false, default, message, errors, ResultErrorType.Conflict);
}
