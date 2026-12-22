namespace tavero.Domain.Common;

public class User
{
    public string Id { get; private set; }
    public string Nome { get; private set; }
    public string Email { get; private set; }
    public string SenhaHash { get; private set; }

    public User(string id, string nome, string email, string senha)
    {
        try
        {
            ValidarEmail(email);
            Nome = nome;
            Email = email;
            SenhaHash = senha;

            if(string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nome) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            {
                throw new DomainException($"Usuário inválido.");
            }
            
            Id = id;
            Nome = nome;
            Email = email;
            SenhaHash = senha;
        }
        catch (DomainException)
        {
            throw;
        }
    }
    public void AtualizarUsuario(string nome, string email)
    {
        try
        {
            ValidarEmail(email);
            if(string.IsNullOrWhiteSpace(nome) || string.IsNullOrWhiteSpace(email))
            {
                throw new DomainException($"Usuário inválido.");
            }
            Nome = nome;
            Email = email;


            if(string.IsNullOrWhiteSpace(nome) || string.IsNullOrWhiteSpace(email))
            {
                throw new DomainException($"Usuário inválido.");
            }
        }
        catch (DomainException)
        {
            throw;
        }
    }
    public static void ValidarEmail(string email)
    {
        try
        {
            if(string.IsNullOrWhiteSpace(email))
            {
                throw new DomainException($"Email inválido.");
            }
            if(!email.Contains("@") || !email.Contains("."))
            {
                throw new DomainException($"Email inválido.");
            }
            var partes = email.Split('@');
            if(partes.Length != 2 || string.IsNullOrWhiteSpace(partes[0]) || string.IsNullOrWhiteSpace(partes[1]))
            {
                throw new DomainException($"Email inválido.");
            }
        }
        catch (DomainException)
        {
            throw;
        }
    }
}