import re
from pathlib import Path

from _comum import current_branch, project_dir, run

GITHUB_ACCOUNT = re.compile(r"Conta do GitHub: `([A-Za-z0-9-]+)`")
PROTECTED_BRANCHES = {"main", "master"}
WORKTREE_HINT = "git worktree add .worktrees/<nome-curto> -b feature/<nome-curto> origin/main"
SPEC_NAME = re.compile(r"spec-v(\d+)\.(\d+)\.(\d+)\.md$")
STATUS_LINE = re.compile(r"status\s*[:|]\s*\**\s*([\w ]+)", re.IGNORECASE)


def spec_version(path: Path) -> tuple[int, int, int]:
    match = SPEC_NAME.search(path.name)
    return tuple(int(part) for part in match.groups()) if match else (0, 0, 0)


def spec_status(path: Path) -> str:
    for line in path.read_text(encoding="utf-8", errors="replace").splitlines()[:30]:
        match = STATUS_LINE.search(line)
        if match:
            return match.group(1).strip()
    return "sem status"


def worktrees(repository: Path) -> list[tuple[Path, str]]:
    code, output = run(["git", "worktree", "list", "--porcelain"], repository, timeout=8)
    if code != 0:
        return []
    found: list[tuple[Path, str]] = []
    for line in output.splitlines():
        if line.startswith("worktree "):
            found.append((Path(line.removeprefix("worktree ")).resolve(), "sem branch"))
        elif line.startswith("branch ") and found:
            found[-1] = (found[-1][0], line.removeprefix("branch refs/heads/"))
    return found


def describe_worktrees(repository: Path, branch: str) -> list[str]:
    found = worktrees(repository)
    if not found:
        return []
    principal = found[0][0]
    here = repository.resolve()
    lines = []
    if here == principal:
        if branch not in PROTECTED_BRANCHES:
            lines.append(f"  Atenção, o checkout principal está em {branch}. Ele fica na main, e o trabalho vai para uma worktree.")
        lines.append(f"  Checkout principal. Para editar, crie a worktree: {WORKTREE_HINT}")
    else:
        lines.append(f"  Worktree {here.name}.")
    for path, name in found[1:]:
        if path.parent != principal / ".worktrees":
            lines.append(f"  Worktree fora do lugar, em {path}. Mova com: git worktree move {path} .worktrees/{path.name}")
    others = [f"{path.name} ({name})" for path, name in found[1:] if path != here]
    if others:
        lines.append("  Outras sessões podem estar em: " + ", ".join(others))
    return lines


def describe(repository: Path) -> list[str]:
    branch = current_branch(repository) or "sem branch"
    lines = [f"{repository.name}: branch {branch}"]
    lines.extend(describe_worktrees(repository, branch))
    specs = sorted((repository / "docs" / "specs").glob("spec-v*.md"), key=spec_version)
    if not specs:
        lines.append("  Nenhuma spec em docs/specs.")
        return lines
    latest = specs[-1]
    lines.append(f"  Última spec: {latest.name}, status {spec_status(latest)}")
    approved = [spec.name for spec in specs if spec_status(spec).lower().startswith("aprovada")]
    if approved and approved[-1] != latest.name:
        lines.append(f"  Spec aprovada em andamento: {approved[-1]}")
    return lines


def expected_github_account(repositories: list[Path]) -> str:
    for repository in repositories:
        rules = repository / "AGENTS.md"
        match = GITHUB_ACCOUNT.search(rules.read_text(encoding="utf-8", errors="replace")) if rules.exists() else None
        if match:
            return match.group(1)
    return ""


def github_account_warning(root: Path, expected: str) -> str:
    if not expected:
        return ""
    code, login = run(["gh", "api", "user", "--jq", ".login"], root, timeout=8)
    if code != 0 or login.strip() == expected:
        return ""
    return f"Conta ativa do gh é {login.strip()}. Troque com: gh auth switch --hostname github.com --user {expected}"


def main() -> None:
    root = project_dir()
    repositories = [root] if (root / ".git").exists() else sorted(c for c in root.iterdir() if (c / ".git").exists())
    output = []
    for repository in repositories:
        output.extend(describe(repository))
    warning = github_account_warning(root, expected_github_account(repositories))
    if warning:
        output.append(warning)
    if output:
        print("Estado do projeto no início da sessão:\n" + "\n".join(output))


if __name__ == "__main__":
    main()
