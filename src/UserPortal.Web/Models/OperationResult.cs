namespace UserPortal.Web.Models;

/// <summary>
/// The outcome of an operation, with a user-friendly error when it failed.
/// </summary>
/// <param name="Succeeded">True when the operation completed.</param>
/// <param name="Error">The reason it failed, otherwise null.</param>
public sealed record OperationResult(bool Succeeded, string? Error = null)
{
    public static OperationResult Success() => new(true);

    public static OperationResult Failure(string error) => new(false, error);
}
