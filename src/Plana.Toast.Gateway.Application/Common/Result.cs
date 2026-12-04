namespace Plana.Toast.Gateway.Application.Common;

/// <summary>
/// Outcome of an operation whose failure is expected (CLAUDE.md: <c>Result&lt;T&gt;</c> for declines,
/// insufficient balance, over limit; exceptions only for unexpected failures).
/// </summary>
/// <typeparam name="T">Type of the success value.</typeparam>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error _error;

    private Result(T value)
    {
        _value = value;
        IsSuccess = true;
    }

    private Result(Error error)
    {
        _error = error;
    }

    /// <summary>True when the operation succeeded and <see cref="Value"/> is available.</summary>
    public bool IsSuccess { get; }

    /// <summary>True when the operation failed and <see cref="Error"/> is available.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>The success value. Throws when the result is a failure.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Result is a failure ({_error.Code}) and has no value.");

    /// <summary>The failure. Throws when the result is a success.</summary>
    public Error Error => IsFailure
        ? _error
        : throw new InvalidOperationException("Result is a success and has no error.");

    /// <summary>Creates a successful result.</summary>
    public static Result<T> Success(T value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        return new Result<T>(value);
    }

    /// <summary>Creates a failed result.</summary>
    public static Result<T> Failure(Error error)
    {
        if (string.IsNullOrWhiteSpace(error.Code))
        {
            throw new ArgumentException("Error code is required.", nameof(error));
        }

        return new Result<T>(error);
    }
}
