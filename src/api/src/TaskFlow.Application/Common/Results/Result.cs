namespace TaskFlow.Application.Common.Results;

/// <summary>Lets ValidationBehavior build a failure for any Result type without reflection.</summary>
public interface IResultFailure<TSelf> where TSelf : IResultFailure<TSelf>
{
    static abstract TSelf Failure(Error error);
}

/// <summary>Result with no value (commands like Archive).</summary>
public sealed class Result : IResultFailure<Result>
{
    private Result(Error? error) => Error = error;

    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);
    public static Result Failure(Error error) => new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : IResultFailure<Result<T>>
{
    private readonly T? _value;

    private Result(T value) => _value = value;
    private Result(Error error) => Error = error;

    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot read Value of a failed result.");

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}
