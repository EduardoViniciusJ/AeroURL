# AeroURL

API de encurtamento de URLs em .NET 10, construída do zero como estudo de system design, performance, arquitetura e mensageria.

## Status
**Planejamento concluído; implementação não iniciada.** O andamento está em [TASKS.md](TASKS.md). Os comandos abaixo passam a funcionar conforme as tarefas T01 e T02 forem concluídas.

## Funcionalidades
- Login com Google ou GitHub (OAuth).
- Encurtar uma URL: ID atômico (Redis `INCR`), embaralhado e codificado em Base62.
- Redirecionar (HTTP 307) com cache-aside no Redis e fallback no PostgreSQL.
- Contar cliques de forma assíncrona com RabbitMQ e um Worker.
- Consultar o total de cliques de um link próprio.

## Stack
| Camada | Tecnologia |
|---|---|
| API | .NET 10, ASP.NET Core Minimal APIs |
| Banco | PostgreSQL com EF Core |
| Cache e IDs | Redis |
| Mensageria | RabbitMQ |
| Load balancer | NGINX |
| Testes | xUnit, Testcontainers, BenchmarkDotNet |
| CI | GitHub Actions |

## Pré-requisitos
- .NET SDK 10
- Docker com Docker Compose
- Credenciais OAuth de um app no Google e de um no GitHub (para o login)

## Configuração
Copie `.env.example` para `.env` e preencha. Nunca commite o `.env`. Os nomes finais das variáveis são definidos nas tarefas T02 e T16; a lista esperada é:

| Variável | Para quê |
|---|---|
| Usuário, senha e nome do banco PostgreSQL | Persistência |
| Endereço do Redis | Cache e geração de ID |
| Endereço, usuário e senha do RabbitMQ | Eventos de clique |
| Client ID e client secret do Google | Login |
| Client ID e client secret do GitHub | Login |

Segredos da Api ficam no user-secrets (nunca no repositório):

```bash
cd backend/src/AeroUrl.Api
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=127.0.0.1;Port=5435;Database=...;Username=...;Password=..."
dotnet user-secrets set "ShortCode:Alphabet" "<alfabeto próprio, embaralhado, sem repetir caracteres>"
dotnet user-secrets set "RateLimit:KeySecret" "<texto aleatório com 32 caracteres ou mais>"
dotnet user-secrets set "ConnectionStrings:RabbitMq" "amqp://<usuário>:<senha>@127.0.0.1:5672/"
dotnet user-secrets set "Authentication:Google:ClientId" "<client id do Google>"
dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret do Google>"
dotnet user-secrets set "Authentication:GitHub:ClientId" "<client id do GitHub>"
dotnet user-secrets set "Authentication:GitHub:ClientSecret" "<client secret do GitHub>"
dotnet user-secrets set "DataProtection:Certificate" "<PFX em base64 que criptografa as chaves do cookie>"
dotnet user-secrets set "DataProtection:CertificatePassword" "<senha do PFX>"
```

O login usa o perfil `https` (`https://localhost:7025`); as URLs de retorno cadastradas nos provedores são `https://localhost:7025/signin-google` e `https://localhost:7025/signin-github`.

O Worker (`backend/src/AeroUrl.Worker`) tem os próprios user-secrets, só com o que ele usa:

```powershell
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=127.0.0.1;Port=5435;Database=...;Username=...;Password=..."
dotnet user-secrets set "ConnectionStrings:RabbitMq" "amqp://<usuário>:<senha>@127.0.0.1:5672/"
```

| Chave | Para quê |
|---|---|
| `ConnectionStrings:Postgres` | Conexão com o PostgreSQL |
| `ShortCode:Alphabet` | Alfabeto do Sqids; nunca pode mudar depois de criar links |
| `RateLimit:KeySecret` | Chave do HMAC que embaralha o IP no rate limit; o IP nunca é gravado |

Sem qualquer uma delas, a Api não sobe e diz qual falta.

## Como executar
```bash
docker compose up -d                          # PostgreSQL, Redis e RabbitMQ
dotnet run --project backend/src/AeroUrl.Api
dotnet run --project backend/src/AeroUrl.Worker
```

## Como testar
```bash
dotnet test backend
```
Os testes de integração sobem PostgreSQL, Redis e RabbitMQ reais com Testcontainers, então o Docker precisa estar rodando.

## Estrutura de pastas
```
AeroURL/
├── docker-compose.yml
├── backend/
│   ├── src/
│   │   ├── AeroUrl.Domain/          entidades e regras
│   │   ├── AeroUrl.Application/     use cases e interfaces
│   │   ├── AeroUrl.Infrastructure/  PostgreSQL, Redis, RabbitMQ
│   │   ├── AeroUrl.Api/             endpoints por feature
│   │   └── AeroUrl.Worker/          consumidor de eventos de clique
│   └── tests/
│       ├── AeroUrl.UnitTests/
│       └── AeroUrl.IntegrationTests/
└── frontend/                        fora do escopo atual
```

## Documentação
| Documento | Conteúdo |
|---|---|
| [BRIEF.md](BRIEF.md) | Resumo de 1 página |
| [PRD.md](PRD.md) | Requisitos, arquitetura e modelo de dados |
| [SCOPE.md](SCOPE.md) | Escopo, decisões e hipóteses |
| [TASKS.md](TASKS.md) | Plano de execução e registro de validações |
| [AGENTS.md](AGENTS.md) | Regras para agentes de IA |

## Licença
Não definida.
