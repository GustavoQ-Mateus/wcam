#!/usr/bin/env bash
set -euo pipefail

REPO="${1:?Uso: scripts/configurar-repo.sh <dono>/<repositorio> [checks obrigatórios separados por vírgula]}"
WORKFLOWS=".github/workflows"
PYTHON=$(command -v python || command -v python3) || { echo "Python não encontrado no PATH."; exit 1; }
export PYTHONUTF8=1

detectar_checks() {
  "$PYTHON" - "$WORKFLOWS" <<'PY'
import re
import sys
from pathlib import Path

checks = []
for workflow in sorted(Path(sys.argv[1]).glob("*.y*ml")):
    text = workflow.read_text(encoding="utf-8")
    if not re.search(r"^  pull_request:", text, re.MULTILINE):
        continue
    jobs = re.split(r"^jobs:\s*$", text, maxsplit=1, flags=re.MULTILINE)[-1]
    parts = re.split(r"^  ([\w-]+):\s*$", jobs, flags=re.MULTILINE)[1:]
    for job, body in zip(parts[::2], parts[1::2]):
        found = re.search(r"^    name:\s*(.+?)\s*$", body, re.MULTILINE)
        name = found.group(1).strip("\"'") if found else job
        if "matrix." not in name:
            checks.append(name)
            continue
        key = re.search(r"matrix\.([\w-]+)", name).group(1)
        values = re.findall(rf"^\s+- (?:\{{\s*)?{key}:\s*([\w-]+)", body, re.MULTILINE)
        inline = re.search(rf"^\s+{key}:\s*\[(.+?)\]", body, re.MULTILINE)
        values += [item.strip() for item in inline.group(1).split(",")] if inline else []
        checks += [re.sub(r"\$\{\{\s*matrix\.[\w-]+\s*\}\}", value, name) for value in values]
print(",".join(dict.fromkeys(checks)))
PY
}

CHECKS="${2:-$(detectar_checks | tr -d '\r')}"
[ -n "$CHECKS" ] || { echo "Nenhum workflow de PR encontrado em $WORKFLOWS. Rode o script na raiz do repositório."; exit 1; }
if EXISTENTES=$(gh api "repos/$REPO/branches/main/protection/required_status_checks" -q '.contexts | join(",")' 2>/dev/null) && [ -n "$EXISTENTES" ]; then
  CHECKS=$(printf '%s,%s' "$EXISTENTES" "$CHECKS" | tr ',' '\n' | awk 'NF && !visto[$0]++' | paste -sd, -)
  echo "A main já tinha checks obrigatórios. Eles foram mantidos e somados aos detectados."
fi
echo "Checks obrigatórios: $CHECKS"
if [ "${SO_MOSTRAR:-0}" = "1" ]; then
  exit 0
fi

echo "Configurando $REPO"

gh api -X PATCH "repos/$REPO" \
  -F delete_branch_on_merge=true \
  -F allow_squash_merge=true \
  -F allow_merge_commit=false \
  -F allow_rebase_merge=false \
  -F squash_merge_commit_title=PR_TITLE \
  -F squash_merge_commit_message=PR_BODY >/dev/null
echo "Merge só por squash e branch apagada depois do merge."

if [ -d .githooks ]; then
  git config core.hooksPath .githooks
  echo "Hooks de git do repositório ligados: pre-commit, commit-msg e pre-push."
fi
if ! command -v gitleaks >/dev/null 2>&1; then
  echo "Atenção: gitleaks não está instalado, e os hooks vão recusar commit e push até instalar."
  echo "Windows: winget install Gitleaks.Gitleaks. Depois reabra o terminal."
fi

SECURITY='{"security_and_analysis":{"secret_scanning":{"status":"enabled"},"secret_scanning_push_protection":{"status":"enabled"}}}'
if echo "$SECURITY" | gh api -X PATCH "repos/$REPO" --input - >/dev/null 2>&1; then
  echo "Varredura de segredos e push protection do GitHub ligadas."
else
  echo "Varredura de segredos do GitHub não disponível neste repositório. Em privado no plano gratuito ela é paga, e valem os hooks e o gitleaks do CI."
fi

gh api -X PUT "repos/$REPO/vulnerability-alerts" >/dev/null && echo "Alertas do Dependabot ligados. O Renovate usa esses alertas para abrir o PR."
if gh api -X DELETE "repos/$REPO/automated-security-fixes" >/dev/null 2>&1; then
  echo "PR automático do Dependabot desligado, para não duplicar o do Renovate."
fi

PROTECTION=$("$PYTHON" - "$CHECKS" <<'PY'
import json
import sys

print(json.dumps({
    "required_status_checks": {"strict": True, "contexts": [name for name in sys.argv[1].split(",") if name]},
    "enforce_admins": True,
    "required_pull_request_reviews": {"required_approving_review_count": 0, "dismiss_stale_reviews": True},
    "required_conversation_resolution": True,
    "required_linear_history": True,
    "allow_force_pushes": False,
    "allow_deletions": False,
    "restrictions": None,
}))
PY
)

if ERRO=$(echo "$PROTECTION" | gh api -X PUT "repos/$REPO/branches/main/protection" --input - 2>&1 >/dev/null); then
  echo "main protegida: PR obrigatório, checks obrigatórios, sem force push."
else
  echo "Não deu para proteger a main. Resposta do GitHub: $ERRO"
  echo "Se o motivo for o plano, repositório privado em conta ou organização Free não tem proteção de branch."
  echo "Opções: GitHub Pro na conta pessoal, GitHub Team na organização, ou seguir só com os hooks locais e o CI."
  exit 1
fi
