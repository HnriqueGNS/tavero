using tavero.Domain.Common;

namespace tavero.Domain.Tests;

public class UserTests
{
    private static User CriarAna() => new("1", "Ana", "ana@empresa.com", "hash");

    [Fact]
    public void Cria_usuario_com_dados_validos()
    {
        var ana = CriarAna();

        Assert.Equal("Ana", ana.Nome);
        Assert.Equal("ana@empresa.com", ana.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("@a.com")]
    [InlineData("ana@")]
    [InlineData("a@b@c.com")]
    public void Nao_cria_usuario_com_email_invalido(string email)
    {
        Assert.Throws<DomainException>(() => new User("1", "Ana", email, "hash"));
    }

    [Theory]
    [InlineData("", "Ana", "hash")]
    [InlineData("1", " ", "hash")]
    [InlineData("1", "Ana", "")]
    public void Nao_cria_usuario_sem_dado_obrigatorio(string id, string nome, string senhaHash)
    {
        Assert.Throws<DomainException>(() => new User(id, nome, "ana@empresa.com", senhaHash));
    }

    [Fact]
    public void Atualiza_nome_e_email()
    {
        var ana = CriarAna();

        ana.AtualizarUsuario("Ana Silva", "ana.silva@empresa.com");

        Assert.Equal("Ana Silva", ana.Nome);
        Assert.Equal("ana.silva@empresa.com", ana.Email);
    }

    [Theory]
    [InlineData("Bia", "abc")]
    [InlineData("", "bia@empresa.com")]
    public void Atualizacao_invalida_mantem_os_dados_anteriores(string nome, string email)
    {
        var ana = CriarAna();

        Assert.Throws<DomainException>(() => ana.AtualizarUsuario(nome, email));

        Assert.Equal("Ana", ana.Nome);
        Assert.Equal("ana@empresa.com", ana.Email);
    }
}
