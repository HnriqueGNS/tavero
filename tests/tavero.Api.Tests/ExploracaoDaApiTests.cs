using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace tavero.Api.Tests;

/// <summary>
/// Sobe a API em memória, descobre todas as rotas pelo OpenAPI e envia dados
/// inesperados para cada uma. Entrada ruim pode ser recusada (4xx), mas nunca
/// pode derrubar a API (5xx). Rotas novas entram sozinhas no teste.
/// </summary>
[Trait("Categoria", "Exploratorio")]
public class ExploracaoDaApiTests(WebApplicationFactory<Program> fabrica)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] Verbos = ["get", "post", "put", "patch", "delete"];

    private static readonly string[] Ids =
        [Guid.Empty.ToString(), "11111111-1111-1111-1111-111111111111", "abc", "-1"];

    private static readonly string?[] Corpos =
    [
        null,
        "",
        "null",
        "{}",
        "[]",
        "{ isto não é json",
        """{"nome":null}""",
        """{"nome":""}""",
        """{"nome":123}""",
        """{"id":"abc","nome":"Teste"}""",
        """{"nome":"<script>alert(1)</script>'; DROP TABLE x; --"}""",
        $$"""{"nome":"{{new string('a', 100_000)}}"}""",
    ];

    [Fact]
    public async Task Nenhuma_rota_quebra_com_dados_inesperados()
    {
        using var cliente = fabrica.CreateClient();
        var falhas = new List<string>();
        var chamadas = 0;

        foreach (var (verbo, rota) in await ListarRotas(cliente))
        {
            string?[] corpos = verbo is "get" or "delete" ? [null] : Corpos;

            foreach (var url in MontarUrls(rota))
            foreach (var corpo in corpos)
            {
                using var requisicao = new HttpRequestMessage(new HttpMethod(verbo.ToUpperInvariant()), url);
                if (corpo is not null)
                    requisicao.Content = new StringContent(corpo, Encoding.UTF8, "application/json");

                using var resposta = await cliente.SendAsync(requisicao);
                chamadas++;

                if ((int)resposta.StatusCode >= 500)
                    falhas.Add($"{verbo.ToUpperInvariant()} {url} corpo={Resumir(corpo)} => {(int)resposta.StatusCode}");
            }
        }

        Assert.True(chamadas > 0, "Nenhuma rota foi encontrada no OpenAPI.");
        Assert.True(falhas.Count == 0, string.Join(Environment.NewLine, falhas));
    }

    [Fact]
    public async Task Rota_que_nao_existe_responde_404()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/rota-que-nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    private static async Task<List<(string Verbo, string Rota)>> ListarRotas(HttpClient cliente)
    {
        using var documento = JsonDocument.Parse(await cliente.GetStringAsync("/openapi/v1.json"));

        return documento.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(rota => rota.Value.EnumerateObject()
                .Where(operacao => Verbos.Contains(operacao.Name))
                .Select(operacao => (operacao.Name, rota.Name)))
            .ToList();
    }

    private static IEnumerable<string> MontarUrls(string rota) =>
        rota.Contains('{')
            ? Ids.Select(id => System.Text.RegularExpressions.Regex.Replace(rota, @"\{[^}]+\}", id))
            : [rota];

    private static string Resumir(string? corpo) =>
        corpo is null ? "(sem corpo)" : corpo.Length > 60 ? corpo[..60] + "…" : corpo;
}
