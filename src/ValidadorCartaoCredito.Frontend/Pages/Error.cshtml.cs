using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ValidadorCartaoCredito.Frontend.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string Titulo { get; private set; } = "Algo deu errado";
    public string Mensagem { get; private set; } =
        "Ocorreu um erro inesperado. Tente novamente em instantes.";

    public void OnGet(int? statusCode)
    {
        if (statusCode == StatusCodes.Status404NotFound)
        {
            Titulo = "Página não encontrada";
            Mensagem = "O endereço acessado não existe neste projeto.";
        }
    }
}
