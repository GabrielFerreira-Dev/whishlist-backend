namespace Knowletter.Application.Common;

public enum ErrorType { None, Validation, Unauthorized, NotFound, Conflict }

public record Result(ErrorType ErrorType, string Error)
{
    public bool IsSuccess => ErrorType == ErrorType.None;

    public static Result Ok() => new(ErrorType.None, string.Empty);
    public static Result<T> Ok<T>(T value) => new(value, ErrorType.None, string.Empty);
    public static Result Fail(string error, ErrorType type = ErrorType.Validation) => new(type, error);
    public static Result<T> Fail<T>(string error, ErrorType type = ErrorType.Validation) => new(default, type, error);
}

public sealed record Result<T>(T? Value, ErrorType ErrorType, string Error) : Result(ErrorType, Error);

// Lançada pela persistência quando outra requisição gravou o mesmo registro primeiro.
public sealed class ConcurrencyException() : Exception("Os dados mudaram enquanto você salvava. Tente novamente.");

public sealed class DuplicateEmailException() : Exception("Já existe uma conta com este e-mail.");
