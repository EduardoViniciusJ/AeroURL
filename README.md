# AeroURL

API de encurtamento de URLs em .NET 10, construída do zero como estudo de system design, performance, arquitetura e mensageria.

## Status
**Em desenvolvimento.** Encurtar, redirecionar, contar cliques, login com Google/GitHub, estatísticas e gestão dos próprios links funcionam; tudo roda no Docker Compose atrás do Traefik com 2 instâncias da API.

## Funcionalidades
- Login com Google ou GitHub (OAuth).
- Encurtar uma URL: ID atômico (Redis `INCR`), embaralhado e codificado em Base62.
- Redirecionar (HTTP 307) com cache-aside no Redis e fallback no PostgreSQL.
- Contar cliques de forma assíncrona com RabbitMQ e um Worker.
- Consultar o total de cliques de um link próprio.
- Listar os próprios links (`GET /api/urls`, paginado por cursor) e excluir um deles (`DELETE /api/urls/{code}`), o que também o tira do cache.

## Stack
| Camada | Tecnologia |
|---|---|
| API | .NET 10, ASP.NET Core Minimal APIs |
| Banco | PostgreSQL com EF Core |
| Cache e IDs | Redis |
| Mensageria | RabbitMQ |
| Proxy reverso e load balancer | Traefik (o mesmo que o Dokploy usa) |
| Testes | xUnit, Testcontainers, BenchmarkDotNet |
| CI | GitHub Actions |

## Pré-requisitos
- .NET SDK 10
- Docker com Docker Compose
- Credenciais OAuth de um app no Google e de um no GitHub (para o login)

## Configuração
Há dois jeitos de rodar, e cada um lê os segredos de um lugar. **Nenhum segredo vai para o repositório.**

| Jeito | Segredos em |
|---|---|
| Tudo no Docker (`docker compose up`) | `.env`, copiado de `.env.example` (os nomes estão lá, os valores não) |
| Api e Worker com `dotnet run` | user-secrets, abaixo |

As senhas do PostgreSQL e do RabbitMQ não podem ter `:` `@` `/` `?` `#`, porque entram dentro de endereços de conexão.

Segredos da Api no user-secrets:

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

### Tudo no Docker (como em produção)
```bash
docker compose up -d --build
```
Sobe o Traefik, aplica as migrations (serviço `migrate`, que roda uma vez e termina), 2 instâncias da API, o Worker, o PostgreSQL, o Redis e o RabbitMQ. Acesse `https://localhost:7025`: o certificado local é autoassinado, então o navegador avisa na primeira vez. A API não tem porta própria; só o Traefik recebe tráfego.

```
Navegador ─HTTPS─► Traefik (:7025) ─► API #1 ┐
                   round robin     └► API #2 ┴─► PostgreSQL, Redis, RabbitMQ ─► Worker
```

A API só confia no IP e no protocolo encaminhados (`X-Forwarded-For`, `X-Forwarded-Proto`) quando a conexão vem da rede listada em `ForwardedHeaders:KnownNetworks`. No Compose é o endereço fixo do Traefik; sem essa configuração, ninguém é confiável.

Saúde da API:

| Endereço | Responde | Quem usa |
|---|---|---|
| `/health/live` | `Healthy` se o processo responde; não olha os bancos | O Traefik, a cada 2 s (limite de 1 s): instância que não responde sai do balanceamento em cerca de 3 s e volta sozinha |
| `/health/ready` | `Healthy` (200) ou `Unhealthy` (503) para PostgreSQL, Redis e RabbitMQ; resultado guardado por 10 s | Pessoas e monitoramento |

Os dois respondem só a palavra, sem detalhes internos.

Proteção contra CSRF: com sessão, todo `POST`, `PUT`, `PATCH` e `DELETE` precisa do cabeçalho `X-Requested-With: XMLHttpRequest` (sem ele, 403). Pedidos anônimos não precisam. O `/health/live` não olha os bancos de propósito: um banco fora afeta todas as instâncias, e tirá-las do balanceamento só derrubaria o site inteiro.

O aviso `libgssapi_krb5.so.2` no log vem do driver do PostgreSQL procurando Kerberos, que a imagem mínima não tem e o projeto não usa.

### Desenvolvimento (Api e Worker fora do Docker)
```bash
docker compose up -d postgres redis rabbitmq
dotnet run --project backend/src/AeroUrl.Api --launch-profile https
dotnet run --project backend/src/AeroUrl.Worker
```
O Traefik e o `dotnet run` com o perfil `https` usam a mesma porta (7025): rode um de cada vez.

## Frontend

Angular 22 + Tailwind 4 + daisyUI 5 em `frontend/` (detalhes em [frontend/README.md](frontend/README.md)). Com a API no Docker:

```powershell
cd frontend
npm install
npm start
```

Abre em `http://localhost:4200`; as chamadas a `/api` vão para `https://localhost:7025` pelo proxy do `ng serve`.

No Docker Compose o front já vem junto (serviço `web`, nginx sem root): `https://localhost:7025/` abre o site, e o Traefik manda as telas para o front e o resto (`/api`, `/signin-*`, `/health`, códigos curtos) para a API. O login com Google/GitHub funciona por esse endereço, que é o cadastrado nos provedores.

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
│   │   ├── AeroUrl.Api/             endpoints por feature (Dockerfile da API e das migrations)
│   │   └── AeroUrl.Worker/          consumidor de eventos de clique (Dockerfile)
│   └── tests/
│       ├── AeroUrl.UnitTests/
│       └── AeroUrl.IntegrationTests/
└── frontend/                        interface web (planejada, T34)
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
