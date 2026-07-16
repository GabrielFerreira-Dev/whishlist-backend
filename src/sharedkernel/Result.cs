// O que status HTTP o erro deveria virar na borda (Api layer). Ver docs/architecture/02-solid.md
// (exemplo de OCP: adicionar um ResultError novo não exige tocar em nenhum controller existente).
public enum ResultErrorType
{
    None,
    Validation,   // 400
    Unauthorized, // 401
    Forbidden,    // 403
    NotFound,     // 404
    Conflict      // 409
}

// Resultado de uma operação de Application que pode falhar de forma "esperada" (regra de negócio),
// em vez de usar exceptions para controle de fluxo. Ver docs/architecture/02-solid.md e 01-clean-architecture.md.
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; }
    public ResultErrorType ErrorType { get; }

    protected Result(bool isSuccess, string error, ResultErrorType errorType)
    {
        IsSuccess = isSuccess;
        Error = error;
        ErrorType = errorType;
    }

    public static Result Success() => new(true, string.Empty, ResultErrorType.None);

    public static Result Failure(string error, ResultErrorType errorType = ResultErrorType.Validation) =>
        new(false, error, errorType);

    public static Result<T> Success<T>(T value) => new(value, true, string.Empty, ResultErrorType.None);

    public static Result<T> Failure<T>(string error, ResultErrorType errorType = ResultErrorType.Validation) =>
        new(default!, false, error, errorType);
}

public class Result<T> : Result
{
    public T Value { get; }

    protected internal Result(T value, bool isSuccess, string error, ResultErrorType errorType)
        : base(isSuccess, error, errorType)
    {
        Value = value;
    }
}
