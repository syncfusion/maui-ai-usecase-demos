namespace AIDispatchLoadPlanner.Services.Ai;

public enum AiFailureKind { MissingCredentials, NetworkError, Timeout, HttpError, InvalidResponse, Cancelled }

/// <summary>Why a planning response was rejected by C#. Only meaningful for <see cref="AiFailureKind.InvalidResponse"/>.</summary>
public enum InvalidReason
{
    MalformedJson,
    SchemaViolation,
    MissingPackage,
    DuplicatePackage,
    UnknownPackage,
    UnknownVehicle,
    IneligibleVehicle,
    NonContiguousSequence,
    PinnedChanged,
    DeferredPackageAssigned,
    TextTooLong,
    EmptyResponse
}

public sealed record AiFailure(AiFailureKind Kind, string Message, int? HttpStatus = null, InvalidReason? Reason = null);

/// <summary>Result of an AI call. Failures never carry partial or fabricated output.</summary>
public sealed class AiResult<T>
{
    private AiResult(T? value, AiFailure? failure)
    {
        Value = value;
        Failure = failure;
    }

    public T? Value { get; }
    public AiFailure? Failure { get; }
    public bool IsSuccess => Failure is null;

    public static AiResult<T> Success(T value) => new(value, null);
    public static AiResult<T> Fail(AiFailure failure) => new(default, failure);
    public static AiResult<T> Fail(AiFailureKind kind, string message, int? httpStatus = null, InvalidReason? reason = null) =>
        new(default, new AiFailure(kind, message, httpStatus, reason));
    public static AiResult<T> Invalid(InvalidReason reason, string message) =>
        new(default, new AiFailure(AiFailureKind.InvalidResponse, message, null, reason));
}
