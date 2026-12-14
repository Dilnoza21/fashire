namespace Fashire.Shared.Results;

public enum ErrorKind { Validation, NotFound, Forbidden, Conflict, PaymentFailed, TooManyRequests }

public sealed record Error(string Code, string Message, ErrorKind Kind = ErrorKind.Validation)
{
    public static Error NotFound(string what) => new("not_found", $"{what} topilmadi", ErrorKind.NotFound);
    public static Error Forbidden(string message = "Bu amal uchun ruxsat yo'q") => new("forbidden", message, ErrorKind.Forbidden);
    public static Error Conflict(string code, string message) => new(code, message, ErrorKind.Conflict);
    public static Error Validation(string code, string message) => new(code, message);
}

public class Result
{
    protected Result(bool ok, Error? error) { IsSuccess = ok; Error = error; }
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }

    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => Result<T>.Ok(value);
    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    private Result(T? value, bool ok, Error? error) : base(ok, error) { Value = value; }
    public T? Value { get; }

    public static Result<T> Ok(T value) => new(value, true, null);
    public static Result<T> Fail(Error error) => new(default, false, error);

    public static implicit operator Result<T>(T value) => Ok(value);
    public static implicit operator Result<T>(Error error) => Fail(error);
}
