# AeroURL — frontend

Angular 22 (standalone, zoneless, signals), Tailwind 4 + daisyUI 5, ícones Tabler, fonte Inter. Testes com Vitest.

| Comando | Para que serve |
|---|---|
| `npm install` | Instala as dependências |
| `npm start` | Sobe o `ng serve` em `http://localhost:4200`; `/api` e `/signin-*` vão para a API em `https://localhost:7025` (proxy em `proxy.conf.json`, mesma origem) |
| `npm test` | Roda os testes (Vitest) |
| `npm run build` | Gera os arquivos em `dist/aerourl-web/browser` |
| `npm run format` / `npm run format:check` | Formata ou confere a formatação (Prettier) |

Estrutura em `src/app/`: `core/` (api, auth, theme), `layout/`, `shared/` (format, ui) e `features/<feature>/` com `data-access`, `dtos`, `models`, `components`, `pages`. Pastas são criadas quando passam a ter arquivos.
