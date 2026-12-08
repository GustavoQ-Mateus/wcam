#!/usr/bin/env bash
set -euo pipefail

REPO="${1:?Uso: scripts/configurar-repo.sh <dono>/<repositorio> [checks obrigatórios separados por vírgula]}"
WORKFLOWS=".github/workflows"

detectar_checks() {
  local checks=()
  [ -f "$WORKFLOWS/ci-dotnet.yml" ] && checks+=("build-test")
  [ -f "$WORKFLOWS/ci-python.yml" ] && checks+=("lint-test")
  [ -f "$WORKFLOWS/ci-typescript.yml" ] && checks+=("lint-test-build")
  [ -f "$WORKFLOWS/ci.yml" ] && checks+=("agent (windows-latest)" "agent (ubuntu-latest)" "web" "e2e" "vcam")
  if [ -f "$WORKFLOWS/seguranca.yml" ]; then
    checks+=("segredos" "vulnerabilidades")
    grep -q "^  semgrep:" "$WORKFLOWS/seguranca.yml" && checks+=("semgrep")
  fi
  local IFS=,
  echo "${checks[*]}"
}

CHECKS="${2:-$(detectar_checks)}"
[ -n "$CHECKS" ] || { echo "Nenhum workflow encontrado em $WORKFLOWS. Rode o script na raiz do repositório."; exit 1; }
echo "Checks obrigatórios: $CHECKS"

echo "Configurando $REPO"

gh api -X PATCH "repos/$REPO" \
  -F delete_branch_on_merge=true \
  -F allow_squash_merge=true \
  -F allow_merge_commit=false \
  -F allow_rebase_merge=false \
  -F squash_merge_commit_title=PR_TITLE \
  -F squash_merge_commit_message=PR_BODY >/dev/null
echo "Merge só por squash e branch apagada depois do merge."

gh api -X PUT "repos/$REPO/vulnerability-alerts" >/dev/null && echo "Alertas do Dependabot ligados."
gh api -X PUT "repos/$REPO/automated-security-fixes" >/dev/null && echo "Correções automáticas de segurança ligadas."

IFS=, read -ra CHECK_LIST <<< "$CHECKS"
CONTEXTS=$(printf '"%s",' "${CHECK_LIST[@]}")
PROTECTION=$(cat <<JSON
{
  "required_status_checks": {"strict": true, "contexts": [${CONTEXTS%,}]},
  "enforce_admins": true,
  "required_pull_request_reviews": {"required_approving_review_count": 0, "dismiss_stale_reviews": true},
  "required_conversation_resolution": true,
  "required_linear_history": true,
  "allow_force_pushes": false,
  "allow_deletions": false,
  "restrictions": null
}
JSON
)

if echo "$PROTECTION" | gh api -X PUT "repos/$REPO/branches/main/protection" --input - >/dev/null 2>&1; then
  echo "main protegida: PR obrigatório, checks obrigatórios, sem force push."
else
  echo "Não deu para proteger a main. Repositório privado em conta ou organização Free não tem proteção de branch."
  echo "Opções: GitHub Pro na conta pessoal, GitHub Team na organização, ou seguir só com os hooks locais e o CI."
fi
