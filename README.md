# ValidaCartão

[![CI](https://github.com/vandersant7/valida-cartao-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/vandersant7/valida-cartao-dotnet/actions/workflows/ci.yml)

Validação de **formato** de número de cartão em .NET 10: identifica a
bandeira pelo início do número (BIN/IIN) — incluindo bandeiras brasileiras
como Elo e Hipercard — e confere o dígito verificador pelo algoritmo de
Luhn. Minimal API com documentação Scalar, frontend Razor Pages, suíte de
testes e Docker Compose.

![ValidaCartão no desktop, cartão de teste válido](docs/images/desktop-valido.png)

| Desktop — dígito verificador inválido | Mobile — válido |
| --- | --- |
| ![Desktop, Luhn inválido](docs/images/desktop-invalido.png) | ![Mobile, válido](docs/images/mobile-valido.png) |

## O que ele faz — e o que não faz

Faz:

- Identifica a bandeira a partir das faixas de BIN conhecidas, com
  precedência explícita entre regras que se sobrepõem.
- Confere o dígito verificador (Luhn) e o comprimento por bandeira.
- Devolve um resultado estruturado com código de motivo estável e apenas
  os últimos 4 dígitos do número.

Não faz:

- **Não processa pagamentos** e não se integra a nenhum gateway.
- Não confirma que o cartão existe, está ativo, tem saldo ou pertence a
  alguém — um número pode passar no formato e não ser um cartão real.
- Não valida validade, CVV ou titular.
- Não alega conformidade com PCI DSS; é um projeto de estudo e
  demonstração. **Não digite um cartão real** — use os números públicos de
  teste da interface.

## Como rodar

Pré-requisito: SDK do .NET 10 (ou Docker, abaixo).

```bash
# Terminal 1 — API em http://localhost:5186 (Scalar em /scalar)
dotnet run --project src/ValidadorCartaoCredito.Api --launch-profile http

# Terminal 2 — Frontend em http://localhost:5065
dotnet run --project src/ValidadorCartaoCredito.Frontend --launch-profile http
```

O frontend já vem configurado para falar com a API local
(`ApiSettings:BaseUrl` em `appsettings.json`); em outro ambiente,
sobrescreva com a variável `ApiSettings__BaseUrl`.

### Com Docker

```bash
docker compose up --build
```

Sobe a API em http://localhost:5186 e o frontend em
http://localhost:5065, com healthcheck na API e o frontend chamando a API
pelo nome do serviço (`http://api:8080`). O compose roda em ambiente
Development para demonstração local — é o que habilita o Scalar e dispensa
HTTPS; não é uma configuração de produção.

## API

`POST /api/validar-cartao`

```json
{ "numeroCartao": "4111 1111 1111 1111" }
```

Espaços e hífens são aceitos como separadores; qualquer outro caractere é
rejeitado. Resposta para número bem-formado (`200`, mesmo quando reprovado):

```json
{
  "bandeira": "Visa",
  "valido": true,
  "validoLuhn": true,
  "ultimosDigitos": "1111",
  "mensagem": "Cartão Visa válido.",
  "motivo": "valido"
}
```

| `motivo` | Significado | HTTP |
| --- | --- | --- |
| `valido` | Bandeira identificada e Luhn aprovado | 200 |
| `luhn-invalido` | Bandeira identificada, dígito verificador errado | 200 |
| `bandeira-desconhecida` | Nenhuma regra de BIN reconheceu o número | 200 |
| `formato-invalido` | Vazio, caracteres inválidos ou fora de 13–19 dígitos | 400 ProblemDetails |

`valido` só é `true` com bandeira identificada **e** Luhn aprovado.
Formato inválido, corpo ausente/malformado ou campo ausente respondem
`400` em ProblemDetails, sem ecoar o que foi enviado. Limites: 60
validações por minuto por IP (`429` ao exceder, com `Retry-After`) e corpo
de no máximo 4 KB (`413`). `GET /health` responde se a API está no ar.
Exemplos prontos em
[`src/ValidadorCartaoCredito.Api/ValidadorCartaoCredito.Api.http`](src/ValidadorCartaoCredito.Api/ValidadorCartaoCredito.Api.http).

## Bandeiras e precedência

A primeira regra que casa vence, então regras específicas vêm antes das
genéricas — é isso que impede um Elo começando com `4` de virar "Visa" ou
um UnionPay `62` de virar "Maestro". Cada regra tem teste automatizado que
a exercita.

| Ordem | Bandeira | Início do número (resumo) | Dígitos |
| --- | --- | --- | --- |
| 1 | Elo | 401178/401179, 431274, 438935, 451416, 457393, 457631/457632, 504175, 5067–5069, 509, 627780, 636297, 636368 | 16 |
| 2 | Visa Electron | 4026, 417500, 4508, 4844, 4913, 4917 | 16 |
| 3 | Hipercard | 606282, 384100/384140/384160 | 16 ou 19 (3841: 16) |
| 4 | Hiper | 637095, 637568, 637599, 637609, 637612 | 16 ou 19 |
| 5 | Discover | 6011, 65, 644–649, 622126–622925 | 16 |
| 6 | UnionPay | 62 | 16–19 |
| 7 | American Express | 34, 37 | 15 |
| 8 | Diners Club | 300–305, 36, 38 | 14 |
| 9 | JCB | 3528–3589 | 16 |
| 10 | Mastercard | 51–55, 2221–2720 | 16 |
| 11 | Visa | 4 | 13, 16 ou 19 |
| 12 | Aura | 50 | 16–19 |
| 13 | Maestro | 50, 56–58, 6 (genérica, por último) | 16–19 |

Emissor não é bandeira: um cartão Nubank, por exemplo, é Mastercard e é
classificado como tal.

As faixas de BIN são aproximações a partir de referências públicas e
mudam com o tempo — bandeiras realocam faixas e emissores entram e saem.
Fontes consultadas para as regras:

- [Payment card number — tabela de IIN/BIN por bandeira](https://en.wikipedia.org/wiki/Payment_card_number)
  (Wikipedia, a partir da ISO/IEC 7812)
- [Luhn algorithm](https://en.wikipedia.org/wiki/Luhn_algorithm)
  (Wikipedia)
- Listas públicas de BINs Elo/Hipercard/Hiper divulgadas por adquirentes
  e pela comunidade, conferidas contra os números de teste da suíte.

## Decisões

- **O número não se guarda.** Nada é persistido, registrado em log ou
  devolvido na resposta além dos últimos 4 dígitos. O formulário só envia
  por POST (nunca em query string) e o campo é limpo antes de renderizar.
- **Validação que reprova não é erro HTTP.** Número bem-formado responde
  `200` com o motivo; só formato inválido é `400`.
- **Arquitetura proporcional:** `Core` com a lógica pura (regras + Luhn),
  `Api` Minimal API e `Frontend` Razor Pages chamando a API no servidor,
  sem CORS. Os projetos internos mantêm o nome `ValidadorCartaoCredito`;
  ValidaCartão é o nome do produto.
- **Testes só com números públicos de teste** ou vetores sintéticos de BIN
  público com dígito verificador calculado — nunca número real.

## Testes

```bash
dotnet test ValidadorCartaoCredito.sln
```

67 testes (xUnit v3): cada bandeira, as precedências entre regras, a
regressão do dígito verificador, entradas inválidas e a integração do
endpoint (200/400/413/429, `/health`, OpenAPI e Scalar). O CI roda build
com warnings como erros, a suíte, a checagem de pacotes vulneráveis e um
smoke do Docker Compose.

## Estrutura

```text
src/
  ValidadorCartaoCredito.Core/       regras de bandeira, Luhn, contrato
  ValidadorCartaoCredito.Api/        Minimal API, Scalar, rate limiting
  ValidadorCartaoCredito.Frontend/   Razor Pages
tests/
  ValidadorCartaoCredito.Tests/      unidade + integração
docker-compose.yml                   API + frontend para demonstração
```

## Licença

[MIT](LICENSE)
