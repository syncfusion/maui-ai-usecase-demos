namespace AIDispatchLoadPlanner.Models;

/// <summary>Outcome of an operation whose expected failures are values, not exceptions.</summary>
public class Result
{
    protected Result(bool isSuccess, IReadOnlyList<string> errors)
    {
        IsSuccess = isSuccess;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public IReadOnlyList<string> Errors { get; }
    public string? FirstError => Errors.Count > 0 ? Errors[0] : null;

    public static Result Success() => new(true, Array.Empty<string>());
    public static Result Failure(params string[] errors) => new(false, errors);
    public static Result Failure(IEnumerable<string> errors) => new(false, errors.ToList());
}

public sealed class Result<T> : Result
{
    private Result(bool isSuccess, T? value, IReadOnlyList<string> errors) : base(isSuccess, errors) => Value = value;

    public T? Value { get; }

    public static Result<T> Success(T value) => new(true, value, Array.Empty<string>());
    public static new Result<T> Failure(params string[] errors) => new(false, default, errors);
    public static new Result<T> Failure(IEnumerable<string> errors) => new(false, default, errors.ToList());
}
