// Lançada por guard clauses de Domain quando uma invariante é violada (ex.: preço negativo).
// A Application layer captura DomainException e converte em Result.Failure — o Domain nunca
// "sabe" que existe HTTP, Result, ou qualquer coisa fora dele mesmo.
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
