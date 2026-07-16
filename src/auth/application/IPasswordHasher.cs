// Porta (definida por quem consome, a Application): a Application sabe que precisa "hashear e
// verificar senha", mas não sabe (nem quer saber) que isso é feito com BCrypt — isso é decisão da
// Infrastructure. Ver docs/architecture/02-solid.md (DIP).
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
