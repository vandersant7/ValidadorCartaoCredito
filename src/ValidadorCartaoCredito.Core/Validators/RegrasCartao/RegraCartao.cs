using System.Text.RegularExpressions;

namespace ValidadorCartaoCredito.Core.Validators.RegrasCartao;

/// <summary>Regra de identificação de bandeira por faixa de BIN e comprimento.</summary>
public sealed class RegraCartao
{
    public RegraCartao(string nome, string padraoRegex)
    {
        Nome = nome;
        Padrao = new Regex(padraoRegex, RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));
    }

    public string Nome { get; }

    public Regex Padrao { get; }
}
