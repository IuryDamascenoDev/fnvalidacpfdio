using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace fnvalidacpfdio;

public class FnValidaCPF
{
    private readonly ILogger<FnValidaCPF> _logger;

    public FnValidaCPF(ILogger<FnValidaCPF> logger)
    {
        _logger = logger;
    }

    [Function("fnvalidacpf")]
    public async Task<HttpResponseData> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("Iniciando validação de CPF.");

        var body = await new StreamReader(req.Body).ReadToEndAsync();

        if (string.IsNullOrWhiteSpace(body))
        {
            var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badResponse.WriteStringAsync("Necessário informar o CPF");
            return badResponse;
        }

        using var jsonDoc = JsonDocument.Parse(body);
        if (!jsonDoc.RootElement.TryGetProperty("cpf", out var cpfProp))
        {
            var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badResponse.WriteStringAsync("Necessário informar o CPF");
            return badResponse;
        }

        string cpf = cpfProp.GetString() ?? "";

        if (!ValidaCPF(cpf))
        {
            var invalidResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await invalidResponse.WriteStringAsync("CPF inválido ou inexistente");
            return invalidResponse;
        }

        var okResponse = req.CreateResponse(HttpStatusCode.OK);
        await okResponse.WriteStringAsync("CPF verificado e válido");
        return okResponse;
    }

    private static bool ValidaCPF(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            return false;

        var digits = new string(cpf.Where(char.IsDigit).ToArray());
        if (digits.Length != 11)
            return false;

        if (new string(digits[0], 11) == digits)
            return false;

        int[] nums = digits.Select(c => c - '0').ToArray();

        int soma1 = 0;
        for (int i = 0; i < 9; i++)
            soma1 += nums[i] * (10 - i);
        int resto1 = soma1 % 11;
        int dv1 = (resto1 < 2) ? 0 : 11 - resto1;

        if (nums[9] != dv1)
            return false;

        int soma2 = 0;
        for (int i = 0; i < 10; i++)
            soma2 += nums[i] * (11 - i);
        int resto2 = soma2 % 11;
        int dv2 = (resto2 < 2) ? 0 : 11 - resto2;

        return nums[10] == dv2;
    }
}
