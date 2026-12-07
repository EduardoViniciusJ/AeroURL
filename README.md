<p align="center">
  <img src="frontend/public/favicon.svg" alt="AeroURL icon" width="96">
</p>

<h1 align="center">AeroURL</h1>

<p align="center">
  <strong>Short links that redirect fast and count every click.</strong><br>
  A URL shortener built to stay quick under load: Redis in front of PostgreSQL, clicks counted in the background, and several API instances behind a load balancer.
</p>

<p align="center">
  <a href="#features">Features</a> · <a href="#how-it-works">How it works</a> · <a href="#tech-stack">Tech stack</a> · <a href="#getting-started">Getting started</a> · <a href="#your-data">Your data</a>
</p>

> [!NOTE]
> Paste a long URL and get a short one, no account needed. Sign in with Google or GitHub to keep your links, see how many people clicked and delete the ones you no longer want.

## Features

- **Shorten without an account:** paste a URL and copy the short link. Limited to 10 links per minute per visitor.
- **Fast redirects:** the short link answers from the Redis cache; PostgreSQL is only asked on a cache miss.
- **Click counting that never slows the redirect:** each click becomes an event on RabbitMQ and a separate worker counts it.
- **Your links, in one place:** sign in with Google or GitHub to list your links (newest first), see clicks and the last click, copy and delete.
- **Deleting is immediate:** a deleted link leaves the cache at the same moment, so it stops redirecting right away.
- **Built to run on more than one server:** two API instances behind Traefik, with health checks that take a stuck instance out of rotation in about 3 seconds.

## How it works

```
                         ┌──────────────► Angular (nginx)      screens: /, /app/*
Browser ──HTTPS──► Traefik
                         └──round robin─► API #1 ┐             everything else: /{code}, /api/*
                                          API #2 ┴─► Redis ──► PostgreSQL
                                                       │
                                                       └─► RabbitMQ ──► Worker ──► PostgreSQL
```

### Creating a short link
1. Redis `INCR` hands out the next id. It is atomic, so two API instances never get the same number.
2. [Sqids](https://sqids.org) turns the id into a code like `k3G7Qa` with a private alphabet: codes are short and do not reveal how many links exist.
3. The link is saved in PostgreSQL. A unique index on the code is the last guard against duplicates.

### Redirecting (cache-aside)
1. Look up the code in Redis.
   - **Found:** redirect (HTTP 307) and renew the 24-hour time to live.
   - **Known as missing:** answer 404 without touching the database. Unknown codes are remembered for 1 minute, so random guesses cannot flood PostgreSQL.
   - **Not in the cache:** read PostgreSQL, store the answer in Redis, then redirect.
2. If Redis is slow or down (more than 500 ms), the API skips it and reads PostgreSQL directly: redirects keep working without the cache.

### Counting clicks
The redirect only drops a click event in an in-memory queue and answers at once. A background service publishes it to RabbitMQ, and the **Worker** adds it to the link's total. Each event has an id, so a message delivered twice is counted once.

### Deleting a link
Remove from Redis, delete in PostgreSQL, then remove from Redis again (in case a redirect cached the link in between). If Redis cannot confirm the removal, nothing is deleted and the API asks to try again: a link deleted in the database but still in the cache would keep working for up to 24 hours.

### Security
- Sessions live in an `HttpOnly`, `Secure`, `SameSite=Lax` cookie; JavaScript never sees them.
- Every write made with a session needs the `X-Requested-With` header. Together with no CORS, another site cannot make your browser create or delete links.
- Rate limit per IP, kept in Redis so it holds across instances. The IP is hashed with a secret key and never stored.
- A strict Content Security Policy on the frontend: no inline scripts.
- Errors follow [Problem Details](https://www.rfc-editor.org/rfc/rfc9457) with fixed texts: no stack traces, no echo of the input, never the internal id.
- Only `http` and `https` destinations; private network addresses and links to the shortener itself are refused.

## Tech stack

| Layer | Technologies |
|---|---|
| API | .NET 10 · ASP.NET Core Minimal APIs · Clean Architecture |
| Worker | .NET 10 Worker Service |
| Database | PostgreSQL 17 · EF Core |
| Cache, ids and rate limit | Redis (StackExchange.Redis) |
| Messaging | RabbitMQ |
| Frontend | Angular 22 · Tailwind CSS 4 · daisyUI 5 |
| Reverse proxy and load balancer | Traefik 3 |
| Containers | Docker Compose · chiseled .NET images · unprivileged nginx |
| Tests | xUnit · Testcontainers (real PostgreSQL, Redis and RabbitMQ) · Vitest |
| CI | GitHub Actions |

## Getting started

You need Docker with Docker Compose, plus an OAuth app on Google and one on GitHub for the login.

```bash
git clone https://github.com/EduardoViniciusJ/AeroURL.git
cd AeroURL
cp .env.example .env    # fill in the values
docker compose up -d --build
```

Open `https://localhost:7025`. The local certificate is self-signed, so the browser warns the first time.

Compose starts Traefik, runs the database migrations once, then two API instances, the Worker, the frontend, PostgreSQL, Redis and RabbitMQ. Only Traefik is exposed.

In the Google and GitHub OAuth apps, register these callback URLs:

```
https://localhost:7025/signin-google
https://localhost:7025/signin-github
```

### Configuration

All secrets come from `.env` (see [.env.example](.env.example)); nothing secret is in the repository.

| Variable | Purpose |
|---|---|
| `POSTGRES_*`, `RABBITMQ_DEFAULT_*` | Database and broker credentials (no `:` `@` `/` `?` `#` in passwords) |
| `SHORTCODE_ALPHABET` | Private Sqids alphabet. **Never change it after links exist**, or old codes stop working |
| `RATE_LIMIT_KEY_SECRET` | Key that hashes visitor IPs for the rate limit (32+ characters) |
| `GOOGLE_*`, `GITHUB_*` | OAuth client id and secret |
| `DATA_PROTECTION_CERTIFICATE*` | Base64 PFX and its password: every API instance must read the same session cookie |

### Development commands

| Command | What it does |
|---|---|
| `docker compose up -d postgres redis rabbitmq` | Starts only the dependencies |
| `dotnet run --project backend/src/AeroUrl.Api --launch-profile https` | Runs the API on `https://localhost:7025` (stop Traefik first, same port) |
| `dotnet run --project backend/src/AeroUrl.Worker` | Runs the click counter |
| `dotnet test backend` | Unit and integration tests (Docker must be running) |
| `npm --prefix frontend start` | Frontend on `http://localhost:4200`, proxying `/api` to the API |
| `npm --prefix frontend test` | Frontend tests |

For `dotnet run`, the API and the Worker read the same settings from user-secrets (`ConnectionStrings:Postgres`, `ShortCode:Alphabet`, and so on).

### Health checks

| Endpoint | Checks | Used by |
|---|---|---|
| `/health/live` | Only that the process answers | Traefik, every 2 seconds |
| `/health/ready` | PostgreSQL, Redis and RabbitMQ (result cached for 10 seconds) | Monitoring |

Traefik uses only `/health/live` on purpose: a database outage hits every instance at once, and taking them all out would bring the whole site down.

## Production

The frontend runs on **Vercel**; the API, the Worker, PostgreSQL, Redis and RabbitMQ run on a VPS with **Dokploy** ([docker-compose.prod.yml](docker-compose.prod.yml)).

```
Browser ──► aerourl.vercel.app ── /, /app/*, built files ──► Vercel CDN
                    └── /api/*, /signin-*, /{code} + X-Origin-Secret ──► Traefik (Dokploy) ──► API ×2
```

- The browser sees a single domain, so the session cookie, OAuth and the CSRF header work without CORS.
- Vercel adds a secret header to every forwarded request; the API answers 404 to anything without it, so nobody skips Vercel by calling the server directly.
- Scheme and host come from `PUBLIC_BASE_URL`: the OAuth return goes to the Vercel domain, not to the server's.
- Every API answer is `Cache-Control: no-store`, so the CDN never keeps one user's data or a deleted link.

## Project layout

```
backend/src/
  AeroUrl.Domain/          entities and rules
  AeroUrl.Application/     use cases and the interfaces they need
  AeroUrl.Infrastructure/  PostgreSQL, Redis, RabbitMQ, Sqids
  AeroUrl.Api/             HTTP endpoints, grouped by feature
  AeroUrl.Worker/          click counter
backend/tests/             unit and integration tests
frontend/                  Angular app (core, layout, shared, features)
docker-compose.yml         the whole stack behind Traefik
```

## Your data

- **Anonymous links** have no owner and cannot be listed or deleted by anyone.
- **Signed-in users:** only the display name and the account id from Google or GitHub are kept; no email, no password.
- **Clicks:** only a total and the time of the last click per link. No IP, browser, country or referrer is stored.
- **Rate limit:** the visitor IP is hashed with a secret key and kept in Redis for one minute, never in the database.
- **Logs** never contain full URLs or personal data.
