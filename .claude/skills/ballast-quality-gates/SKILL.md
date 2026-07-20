---
name: ballast-quality-gates
description: Regras permanentes de qualidade do repo Ballast — os comandos de verificação que precisam estar verdes, restrições absolutas anti-gaming, disciplina de rollback e a definição de "done". Use SEMPRE que for escrever/alterar código, testes, migrations ou docs; ao rodar o pipeline de verificação; revisar uma mudança; corrigir bug; ou quando o usuário mencionar "quality", "gate", "coverage", "done" ou "pronto pra merge". Esta skill define o que "done" significa no Ballast.
---

# ballast-quality-gates

Regras permanentes de qualidade do Ballast. Prompts de tarefa definem *o que fazer nesta execução*; esta skill define *as regras que valem sempre*. Em conflito, a regra mais restritiva vence.

## Comandos de verificação (precisam estar verdes antes de "done")

| Área | Comando(s) |
|---|---|
| Backend format | `cd backend && dotnet format backend.slnx --verify-no-changes` |
| Backend build | `dotnet build backend.slnx` |
| Backend unit | `dotnet test src/Ballast.Tests/` |
| Backend E2E | `dotnet test src/Ballast.Tests.E2E/` (EF InMemory — sem Postgres/LLM) |
| Frontend tudo-em-um | `cd frontend && npm run check` (= lint + typecheck + format:check + test:run) |

Baseline verde hoje: **161 unit backend + 27 E2E backend + 115 frontend**. Uma mudança não está done enquanto as suítes que ela toca não estiverem verdes — e todo comportamento novo tem teste.

## Disciplina de coverage e testes

O Ballast **não** força um gate numérico de coverage nem CI hoje (sem `.github/workflows`, sem threshold de coverlet, sem threshold de Vitest). Isso **não** é licença para pular teste — significa que a barra é comportamental, garantida por revisão:

- Novo use case / endpoint / método de store → um **teste unit** (mocke a porta) e, para rota nova, um **teste E2E** cobrindo o caminho feliz **e pelo menos um caso de falha de auth/validação** (401 sem token, 400 cursor inválido, 422 body inválido).
- Correção de bug → escreva também o **teste de regressão** que teria pego o bug.
- Frontend: relatório de coverage via `npm run test:coverage`; adicione teste Vitest/component p/ qualquer componente ou hook não-trivial.
- Nome do teste descreve o cenário (`ReturnsValidationError_WhenDueDateInPast`), não o método. 1 cenário por teste (Arrange-Act-Assert). Unit: sem timer real, sem rede, sem DB (integração é papel do E2E).

> Se quiser um gate forçado, configure `coverage.thresholds` do Vitest (`frontend/vitest.config.ts`) e/ou `Threshold`/`ThresholdType` do coverlet nos projetos de teste do backend, e adicione um workflow de CI — mas decida os números deliberadamente, não os back-fille pra passar.

## Restrições absolutas (anti-gaming)

- **NUNCA** `--no-verify` no commit ou `--force` no push.
- **NUNCA** `eslint-disable`, `// @ts-ignore`, `#pragma warning disable` ou `[ExcludeFromCodeCoverage]` para silenciar warning legítimo ou atingir gate. Exceção só com comentário explicando por quê + link para issue.
- Warning legítimo apontando código morto → **remova o código, não o warning**.
- **NUNCA** commitar segredos — `.env`, `appsettings.{Production,Local}.json`, API keys reais ou connection strings. Credencial "de teste" versionada num doc também é violação. Chaves de LLM e a connection string do DB ficam em **User Secrets** (ver `README.md`).
- **Migration destrutiva** (`DropColumn`/`DropTable`, `AlterColumn` reduzindo nullability/tamanho, FK `ReferentialAction.Cascade`) sem rollback plan documentado → **pare e reporte** antes de aplicar. Migrations rodam automaticamente no startup (`BallastProgramSetup`), então uma ruim atinge todo ambiente.
- **Só LINQ provider-agnóstico** nos EF stores — sem `ExecuteDelete`/`ExecuteUpdate`/SQL bruto, ou o EF InMemory dos E2E quebra.

## Disciplina de rollback

Se uma etapa quebrar um verde anterior (testes falhando, flakiness nova, build vermelho) e a correção não for óbvia em ~15 min: **reverta o commit da etapa**, registre no backlog e siga. Nunca avance com o verde quebrado.

## Convenção de commits

Conventional Commits com tipo adequado ao conteúdo: `feat`, `fix`, `test`, `refactor`, `chore`, `ci`, `docs`. Mantenha histórico granular (rollback é o motivo dele existir); prefira merge commit a squash de histórico com significado. Encerre commits co-autorados conforme a convenção do CLAUDE.md do repo.

## Definição de "done"

- Resultado reportado é **específico** ("verifiquei X, Y, Z com `<comando>` → verde"), nunca um "done" vago.
- Correção em path A sem checar um path B paralelo **não** está done.
- Todos os comandos de verificação da(s) área(s) tocada(s) verdes (tabela acima).
- Comportamento novo tem teste; bug corrigido tem teste de regressão.
- Sem warnings novos; sem warnings silenciados; sem segredos commitados.

## Template de relatório (para tarefas que reportam)

```markdown
# <Tarefa/Fase> — <nome>

## Critérios de done
- [✅/❌] <critério> — <evidência: número, comando, path>

## Mudanças
| Arquivo | Tipo | Justificativa |

## Backlog gerado
- <item>

## Trade-offs assumidos
- <decisão> — <razão>
```

Budget: ≤ 1500 palavras; detalhes longos em anexos separados.
