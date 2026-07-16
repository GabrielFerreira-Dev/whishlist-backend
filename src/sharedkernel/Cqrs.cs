// Abstrações genéricas de Command/Query. De propósito, sem MediatR: em vez de um pipeline "mágico"
// procurando o handler certo em tempo de execução, cada controller injeta o handler que precisa
// diretamente (via DI comum) — dá pra ver e navegar o fluxo inteiro com Ctrl+Click. Ver docs/architecture/04-tour-pratico.md.
public interface ICommand<TResult>
{
}

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}

public interface IQuery<TResult>
{
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}

// Substituto de "void" para comandos que não retornam dado nenhum (ex.: Logout) — mantém
// o mesmo formato Result<T> para todo mundo, sem caso especial.
public readonly struct Unit
{
    public static readonly Unit Value = default;
}
