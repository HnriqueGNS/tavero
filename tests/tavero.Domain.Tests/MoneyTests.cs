using tavero.Domain.Common;

namespace tavero.Domain.Tests;

public class MoneyTests
{
    [Fact]
    public void Soma_subtrai_e_multiplica()
    {
        var dez = Money.Of(10m);
        var cinco = Money.Of(5m);

        Assert.Equal(Money.Of(15m), dez + cinco);
        Assert.Equal(Money.Of(5m), dez - cinco);
        Assert.Equal(Money.Of(30m), dez * 3);
    }

    // decimal não é aceito em [InlineData]; por isso os valores vêm como texto.
    [Theory]
    [InlineData("10.004", "10.00")]
    [InlineData("10.005", "10.01")]
    [InlineData("-10.005", "-10.01")]
    public void Arredonda_para_duas_casas(string valor, string esperado)
    {
        var cultura = System.Globalization.CultureInfo.InvariantCulture;

        Assert.Equal(decimal.Parse(esperado, cultura), Money.Of(decimal.Parse(valor, cultura)).Quantidade);
    }

    [Fact]
    public void Soma_uma_lista_de_valores()
    {
        Assert.Equal(Money.Of(6m), Money.Sum([Money.Of(1m), Money.Of(2m), Money.Of(3m)]));
        Assert.True(Money.Sum([]).eZero);
    }

    [Fact]
    public void Compara_valores()
    {
        Assert.True(Money.Of(10m) > Money.Of(5m));
        Assert.True(Money.Of(5m) <= Money.Of(5m));
    }

    [Fact]
    public void Mostra_valor_e_moeda()
    {
        Assert.Equal("10.50 BRL", Money.Of(10.5m).ToString());
    }
}
