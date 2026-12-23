# Handoff vX.Y.Z, <escopo>

Spec: `docs/specs/spec-vX.Y.Z.md`, aprovada e já na `main`
Branch: `feature/<nome-curto>`
Worktree: `.worktrees/<nome-curto>`
Relatório de fechamento: `docs/relatorio-vX.Y.Z-<escopo>.md`

## Antes de começar
Leia, nesta ordem: `AGENTS.md`, a spec, `docs/contrato.md`, <ADRs deste escopo>.

Este handoff completa a spec e não a substitui. Se os dois divergirem, ou se algo estiver ambíguo, pare e pergunte ao autor.

## Onde trabalhar
- Só dentro da worktree acima. Confira com `git rev-parse --show-toplevel` e `git branch --show-current` antes de editar.
- Pastas deste escopo: <pastas>. Não altere <pastas de outras sessões>, specs, ADRs nem `.claude/`. Achou algo errado neles, escreva no relatório.
- Portas desta worktree, em `WCAM_CONSOLE_PORT` e `WCAM_PHONE_PORT`: <valores>. O Docker Compose usa portas fixas e sobe numa worktree por vez.
- Commits locais pequenos. Sem push, PR, merge ou tag até a orquestradora revisar.

## Ordem sugerida
1. <passo>

## Detalhes que a spec deixa em aberto
- <detalhe de implementação já decidido>

## Verificação
- <comandos e critérios de aceite deste escopo>
