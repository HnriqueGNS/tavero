namespace tavero.Domain.Common;
using System.Globalization;

public sealed record Money : IComparable<Money>
{
    public const string MoedaPadrao = "BRL";
    private const int CasasDecimais = 2;
    public decimal Quantidade { get; }
    public string Moeda { get; }

    private Money(decimal quantidade, string moeda)
    {
        if(string.IsNullOrWhiteSpace(moeda) || moeda.Length != 3)
        {
            throw new DomainException("A moeda deve ser um código ISO de 3 letras.");
        }
        
        Quantidade = Math.Round(quantidade, CasasDecimais, MidpointRounding.AwayFromZero);
        Moeda = moeda.ToUpperInvariant();        
    }

     public static Money Of(decimal quantidade, string moeda = MoedaPadrao) => new(quantidade, moeda);

     public static Money Zero(string moeda = MoedaPadrao) => new(0m, moeda);
     public static Money Sum(IEnumerable<Money> values, string moeda = MoedaPadrao) => values.Aggregate(Zero(moeda), (total, value) => total + value);
     public bool eZero => Quantidade == 0m;
     public bool ePositivo => Quantidade > 0m;
     public bool eNegativo => Quantidade < 0m;

     public Money Adicionar(Money outro)
    {
        ExigirMesmaMoeda(outro);
        return new Money(Quantidade + outro.Quantidade, Moeda);
    }
    public Money Subtrair(Money outro)
    {
        ExigirMesmaMoeda(outro);
        return new Money(Quantidade - outro.Quantidade, Moeda);
    }
    public Money Multiplicar(decimal fator)
    {
        return new Money(Quantidade * fator, Moeda);
    }
    public Money Dividir(decimal divisor)
    {
        return new Money(Quantidade / divisor, Moeda);
    }
    public Money porcentagem(decimal porcentagem)
    {
        return new Money(Quantidade * (porcentagem / 100m), Moeda);
    }
    public Money Negativo()
    {
        return new Money(-Quantidade, Moeda);
    }
    public int CompareTo(Money? outro)
    {
       if(outro is null)
        {
            return 1;
        }
        ExigirMesmaMoeda(outro);
        return Quantidade.CompareTo(outro.Quantidade);
    }
    public static Money operator + (Money esquerda, Money direita)
    {
       return esquerda.Adicionar(direita);
    }
    public static Money operator - (Money esquerda, Money direita)
    {
       return esquerda.Subtrair(direita);
    }
    public static Money operator * (Money esquerda, decimal fator)
    {
       return esquerda.Multiplicar(fator);
    }
    public static Money operator / (Money esquerda, decimal divisor)
    {
       return esquerda.Dividir(divisor);
    }
    public static Money operator - (Money esquerda)
    {
        return esquerda.Negativo();
    }
    public static bool operator > (Money esquerda, Money direita)
    {
       return esquerda.CompareTo(direita) > 0;
    }
    public static bool operator < (Money esquerda, Money direita)
    {
        return esquerda.CompareTo(direita) < 0;
    }
    public static bool operator >= (Money esquerda, Money direita)
    {
        return esquerda.CompareTo(direita) >= 0;
    }
    public static bool operator <= (Money esquerda, Money direita)
    {
        return esquerda.CompareTo(direita) <= 0; 
    }
    public override string ToString()
    {
        return $"{Quantidade.ToString($"F2", CultureInfo.InvariantCulture)} {Moeda.ToString("0.00", CultureInfo.InvariantCulture)}";
    }
     
}