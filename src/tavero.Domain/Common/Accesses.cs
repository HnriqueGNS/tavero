namespace tavero.Domain.Common;
using System.Globalization;

public class Accesses
{
    public string Id { get; private set; }
    public string Proprietario { get; private set; }
    public string Administrador { get; private set; }
    public string Gerente {get; private set; }
    public string Caixa { get; private set; }
    public string Atendente { get; private set; }
    public string Financeiro { get; private set; }
    public string Role { get; private set; }

    public Accesses(string id, string proprietario, string administrador, string gerente, string caixa, string atendente, string financeiro)
    {
        Id = id;
        Proprietario = proprietario;
        Administrador = administrador;
        Gerente = gerente;
        Caixa = caixa;
        Atendente = atendente;
        Financeiro = financeiro;
        Role = role.ObterRole(role);
    }
    public void Atualizar(string proprietario, string administrador, string gerente, string caixa, string atendente, string financeiro)
    {
        Proprietario = proprietario;
        Administrador = administrador;
        Gerente = gerente;
        Caixa = caixa;
        Atendente = atendente;
        Financeiro = financeiro;
    }
    public string ObterRole(string role)
    {
        if (string.IsNullOrEmpty(role))
        {
            throw new DomainException($"Permissão inválida para o usuário {Id}.");
        }
        if(role != "Proprietario" && role != "Administrador" && role != "Gerente")
        {
            throw new DomainException($"Permissão não autorizada para o usuário {Id}.");
        }
        return role switch
        {
            "Proprietario" => Proprietario,
            "Administrador" => Administrador,
            "Gerente" => Gerente,
            "Caixa" => Caixa,
            "Atendente" => Atendente,
            "Financeiro" => Financeiro,
            _ => throw new DomainException("Permissão inválida.")
        };
    }
}