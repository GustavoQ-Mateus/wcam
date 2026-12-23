import re
import shlex
from pathlib import Path

from _comum import block, current_branch, find_secret, git, is_sensitive, project_dir, read_event

PROTECTED_BRANCHES = {"main", "master"}
AI_TRAILERS = re.compile(r"co-authored-by|generated with|noreply@anthropic\.com|🤖", re.IGNORECASE)
SEGMENT_SEPARATOR = re.compile(r"&&|\|\||;|\||\r?\n")
ASSIGNMENT = re.compile(r"[A-Za-z_]\w*=")
PUBLISHING_COMMANDS = re.compile(r"\bgit\b.*\bcommit\b|\bgh\s+(?:pr|release)\s+(?:create|edit)\b", re.DOTALL)
HOOKS_OVERRIDE = re.compile(r"core\.hookspath", re.IGNORECASE)
SHORT_NO_VERIFY = re.compile(r"-[aeiqsv]*n[a-z]*")
READ_COMMANDS = {
    "cat", "type", "less", "more", "head", "tail", "bat", "strings", "nl", "od", "xxd", "base64",
    "grep", "egrep", "fgrep", "rg", "sed", "awk", "cut", "sort", "uniq", "diff", "findstr",
    "cp", "copy", "mv", "move", "scp", "rsync", "tar", "zip", "7z", "curl", "wget",
    "get-content", "gc", "select-string", "sls", "copy-item", "cpi", "move-item", "mi", "compress-archive",
    "notepad", "code", "vim", "vi", "nano",
}
SECRET_COMMANDS = re.compile(
    r"(?ix)"
    r"\baws\s+(?:[^|;&]*\s)?configure\s+(?:[^|;&]*\s)?(?:get|export-credentials|set\s+(?:[^|;&]*\s)?aws_(?:access_key_id|secret_access_key|session_token))\b"
    r"|\baws\s+(?:[^|;&]*\s)?iam\s+(?:[^|;&]*\s)?create-access-key\b"
    r"|\baws\s+(?:[^|;&]*\s)?sts\s+(?:[^|;&]*\s)?get-session-token\b"
    r"|\bterraform\s+(?:[^|;&]*\s)?(?:state\s+pull|show\s+(?:[^|;&]*\s)?-json)\b"
    r"|\bterraform\s+(?:[^|;&]*\s)?output\s+(?:[^|;&]*\s)?-json\b"
    r"|(?:^|[\s;|&])(?:printenv|env|set|export\s+-p|declare\s+-x)\s*(?:$|[|;&])"
    r"|\bprintenv\s+\w*(?:SECRET|TOKEN|KEY|PASSWORD)"
    r"|\b(?:get-childitem|gci|dir|ls)\s+env:"
    r"|\$env:(?:AWS_\w*(?:SECRET|TOKEN|KEY)\w*|\w*(?:SECRET|TOKEN|PASSWORD)\w*)"
    r"|\$\{?AWS_(?:SECRET_ACCESS_KEY|SESSION_TOKEN|ACCESS_KEY_ID)\b"
)
LOCATION_COMMANDS = {"cd", "set-location", "sl", "chdir", "pushd"}
FORCE_FLAGS = {"--force", "-f", "--force-with-lease", "--force-if-includes"}
ADD_ALL_ARGS = {".", "-A", "--all", "-u", "--update", ":/"}
CREATE_FLAGS = {"-c", "-C", "--create", "--force-create", "-b", "-B", "--orphan"}
LEAVE_FLAGS = CREATE_FLAGS | {"-", "--detach", "-d", "-t", "--track"}
WORKTREE_DIR = ".worktrees"
WORKTREE_HINT = "git worktree add .worktrees/<nome-curto> -b feature/<nome-curto> origin/main"


def tokenize(segment: str) -> list[str]:
    try:
        return shlex.split(segment, posix="\\" not in segment)
    except ValueError:
        return segment.split()


def git_subcommand(tokens: list[str]) -> tuple[str, list[str], Path | None]:
    index = 1
    directory = None
    while index < len(tokens) and tokens[index].startswith("-"):
        if tokens[index] == "-C" and index + 1 < len(tokens):
            directory = Path(tokens[index + 1])
            index += 2
            continue
        index += 2 if tokens[index] == "-c" else 1
    if index >= len(tokens):
        return "", [], directory
    return tokens[index], tokens[index + 1 :], directory


def resolve(base: Path, directory: Path | None) -> Path:
    if directory is None:
        return base
    return directory if directory.is_absolute() else base / directory


def has_no_commits(cwd: Path) -> bool:
    return git(["rev-list", "--all", "--count"], cwd).strip() == "0"


def check_commit(arguments: list[str], cwd: Path) -> None:
    if any(argument == "--no-verify" or SHORT_NO_VERIFY.fullmatch(argument) for argument in arguments):
        block("Commit com --no-verify está bloqueado. Corrija o que o hook de pre-commit apontou.")
    branch = current_branch(cwd)
    if branch in PROTECTED_BRANCHES and not has_no_commits(cwd):
        block(f"Commit direto na {branch} está bloqueado. Crie a worktree da spec na raiz do repositório com: {WORKTREE_HINT}")


def git_dir(cwd: Path, kind: str) -> Path | None:
    output = git(["rev-parse", "--path-format=absolute", kind], cwd).strip()
    return Path(output).resolve() if output else None


def is_main_checkout(cwd: Path) -> bool:
    own, common = git_dir(cwd, "--git-dir"), git_dir(cwd, "--git-common-dir")
    return own is not None and own == common


def positionals(arguments: list[str]) -> list[str]:
    return [argument for argument in arguments if not argument.startswith("-")]


def is_revision(name: str, cwd: Path) -> bool:
    references = [f"refs/heads/{name}", f"refs/remotes/*/{name}"]
    if git(["for-each-ref", "--format=%(refname)", *references], cwd).strip():
        return True
    return bool(git(["rev-parse", "--verify", "--quiet", f"{name}^{{commit}}"], cwd).strip())


def leaves_main(subcommand: str, arguments: list[str], cwd: Path) -> bool:
    if LEAVE_FLAGS & set(arguments):
        return True
    targets = positionals(arguments)
    if subcommand == "switch":
        return any(name not in PROTECTED_BRANCHES for name in targets)
    return len(targets) == 1 and targets[0] not in PROTECTED_BRANCHES and is_revision(targets[0], cwd)


def check_switch(subcommand: str, arguments: list[str], cwd: Path) -> None:
    if "--" in arguments or not is_main_checkout(cwd) or has_no_commits(cwd):
        return
    if leaves_main(subcommand, arguments, cwd):
        block(f"O checkout principal fica na main e não troca de branch, porque outras sessões trabalham neste repositório. Crie uma worktree com: {WORKTREE_HINT}")


def check_worktree(arguments: list[str], cwd: Path) -> None:
    if not arguments or arguments[0] != "add":
        return
    if FORCE_FLAGS & set(arguments):
        block("git worktree add com --force está bloqueado. Uma branch fica numa worktree só.")
    values = {index + 1 for index, argument in enumerate(arguments) if argument in {"-b", "-B", "--reason"}}
    paths = [argument for index, argument in enumerate(arguments[1:], 1) if index not in values and not argument.startswith("-")]
    common = git_dir(cwd, "--git-common-dir")
    if not paths or common is None:
        return
    expected = common.parent / WORKTREE_DIR
    if resolve(cwd, Path(paths[0])).resolve().parent != expected:
        block(f"Worktree só dentro de {expected}, nunca em pasta irmã ou temporária. Use, na raiz do repositório: {WORKTREE_HINT}")


def check_push(arguments: list[str], cwd: Path) -> None:
    if FORCE_FLAGS & set(arguments) or any(argument.startswith("+") for argument in arguments):
        block("Force push está bloqueado.")
    if "--no-verify" in arguments:
        block("Push com --no-verify está bloqueado. Ele pula o gitleaks do pre-push. Corrija o que o hook apontou.")
    refspecs = [argument for argument in arguments if not argument.startswith("-")][1:]
    for refspec in refspecs:
        target = refspec.split(":")[-1].removeprefix("refs/heads/")
        if target in PROTECTED_BRANCHES:
            block(f"Push direto na {target} está bloqueado. Abra um PR a partir da branch da spec.")
    if not refspecs and current_branch(cwd) in PROTECTED_BRANCHES:
        block("Push direto na main está bloqueado. Abra um PR a partir da branch da spec.")


def check_add(arguments: list[str], cwd: Path) -> None:
    explicit = [argument for argument in arguments if not argument.startswith("-") or argument in ADD_ALL_ARGS]
    sensitive = [argument for argument in explicit if is_sensitive(argument)]
    if ADD_ALL_ARGS & set(arguments):
        pending = git(["ls-files", "--others", "--modified", "--exclude-standard"], cwd).splitlines()
        sensitive += [path for path in pending if is_sensitive(path)]
    if sensitive:
        block(f"git add de arquivo sensível está bloqueado: {', '.join(sorted(set(sensitive)))}. Coloque no .gitignore.")


def without_assignments(tokens: list[str]) -> list[str]:
    index = 0
    while index < len(tokens) and ASSIGNMENT.match(tokens[index]):
        index += 1
    return tokens[index:]


def check_segment(tokens: list[str], cwd: Path) -> None:
    command = tokens[0].lower()
    if any(is_sensitive(argument) for argument in tokens[1:]) and (command in READ_COMMANDS or "<" in tokens):
        block("Leitura ou cópia de segredo pelo terminal está bloqueada. Use o .env.example como referência.")
    if command != "git":
        return
    if any(HOOKS_OVERRIDE.search(token) for token in tokens) and not {".githooks", "--get"} & set(tokens):
        block("Trocar o core.hooksPath no comando está bloqueado, porque desliga os hooks de git.")
    subcommand, arguments, directory = git_subcommand(tokens)
    target = resolve(cwd, directory)
    if subcommand == "commit":
        check_commit(arguments, target)
    elif subcommand == "push":
        check_push(arguments, target)
    elif subcommand == "add":
        check_add(arguments, target)
    elif subcommand in {"switch", "checkout"}:
        check_switch(subcommand, arguments, target)
    elif subcommand == "worktree":
        check_worktree(arguments, target)


def main() -> None:
    event = read_event()
    command = (event.get("tool_input") or {}).get("command", "")
    if not command:
        return
    if PUBLISHING_COMMANDS.search(command) and AI_TRAILERS.search(command):
        block("Commit, PR ou release com Co-Authored-By, Generated with ou referência à IA está bloqueado. Tire a linha do texto.")
    if SECRET_COMMANDS.search(command):
        block("Comando que mostra, cria ou grava credencial está bloqueado, como aws configure get, export-credentials, create-access-key, terraform state pull, terraform output -json, env ou $env com segredo. Peça ao autor para rodar ele mesmo, se precisar.")
    if find_secret(command):
        block("O comando tem o que parece ser uma credencial escrita nele. Credencial nunca vai em comando, arquivo ou log.")
    cwd = Path(event.get("cwd") or project_dir())
    for segment in SEGMENT_SEPARATOR.split(command):
        tokens = without_assignments(tokenize(segment.strip()))
        if not tokens:
            continue
        if tokens[0].lower() in LOCATION_COMMANDS and len(tokens) > 1:
            cwd = resolve(cwd, Path(tokens[1]))
            continue
        check_segment(tokens, cwd)


if __name__ == "__main__":
    main()
