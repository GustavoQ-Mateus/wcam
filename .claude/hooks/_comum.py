import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

SENSITIVE_ALLOWED_NAMES = {".env.example", ".env.sample", ".env.template", "example.env", "sample.env"}
SENSITIVE_ALLOWED_SUFFIXES = (".example", ".sample", ".template")
SENSITIVE_EXTENSIONS = {".pem", ".key", ".pfx", ".p12", ".jks", ".keystore", ".tfstate", ".tfvars", ".tfplan", ".env"}
SENSITIVE_NAMES = {"credentials", "credentials.json", "terraform.tfstate.backup", "secrets.json", ".netrc", "_netrc", ".pypirc", "kubeconfig"}
SENSITIVE_PREFIXES = ("id_rsa", "id_ed25519", "id_ecdsa", "service-account", "service_account")
SENSITIVE_DIRECTORIES = {".aws", ".ssh", ".kube"}
SECRET_PATTERNS = (
    re.compile(r"\b(AKIA|ASIA|ABIA|ACCA)[0-9A-Z]{16}\b"),
    re.compile(r"(?i)aws_?secret_?access_?key\s*[\"']?\s*[=:]\s*[\"']?[A-Za-z0-9/+]{40}\b"),
    re.compile(r"(?i)aws_?session_?token\s*[\"']?\s*[=:]\s*[\"']?[A-Za-z0-9/+=]{100,}"),
    re.compile(r"-----BEGIN (RSA |EC |OPENSSH |DSA |ENCRYPTED )?PRIVATE KEY-----"),
    re.compile(r"\b(ghp|gho|ghu|ghs|ghr)_[A-Za-z0-9]{36}\b|\bgithub_pat_[A-Za-z0-9_]{60,}\b"),
    re.compile(r"\bsk-ant-[A-Za-z0-9_-]{20,}"),
    re.compile(r"\bsk-or-v1-[a-f0-9]{64}\b"),
    re.compile(r"\bsk-(?:proj|svcacct|admin)-[A-Za-z0-9_-]{40,}"),
    re.compile(r"\bsk-[A-Za-z0-9]{48}\b"),
    re.compile(r"\bAIza[A-Za-z0-9_-]{35}"),
    re.compile(r"\bgsk_[A-Za-z0-9]{50,}\b"),
    re.compile(r"\bhf_[A-Za-z]{34}\b"),
    re.compile(r"\bnpm_[A-Za-z0-9]{36}\b"),
    re.compile(r"\bxox[abprs]-[A-Za-z0-9-]{20,}"),
)
SECRET_EXAMPLES = ("AKIAIOSFODNN7EXAMPLE", "wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY")


sys.stdout.reconfigure(encoding="utf-8")
sys.stderr.reconfigure(encoding="utf-8")


def read_event() -> dict:
    try:
        return json.loads(sys.stdin.buffer.read().decode("utf-8"))
    except (json.JSONDecodeError, UnicodeDecodeError, ValueError):
        return {}


def block(message: str) -> None:
    print(message, file=sys.stderr)
    sys.exit(2)


def project_dir() -> Path:
    path = str(os.environ.get("CLAUDE_PROJECT_DIR") or os.getcwd())
    # O vitest quebra todas as suítes quando a letra da unidade do Windows vem minúscula.
    if Path(path).drive.endswith(":"):
        path = path[0].upper() + path[1:]
    return Path(path)


def is_sensitive(path: str) -> bool:
    candidate = Path(path.strip("\"'").replace("\\", "/"))
    name = candidate.name.lower()
    if not name or name in SENSITIVE_ALLOWED_NAMES or name.endswith(SENSITIVE_ALLOWED_SUFFIXES):
        return False
    if any(part.lower() in SENSITIVE_DIRECTORIES for part in candidate.parts[:-1]):
        return True
    if name == ".env" or name.startswith(".env."):
        return True
    if name in SENSITIVE_NAMES or name.endswith(".tfstate.backup") or name.endswith(".tfvars.json"):
        return True
    if name.startswith(SENSITIVE_PREFIXES) and not name.endswith(".pub"):
        return True
    return Path(name).suffix in SENSITIVE_EXTENSIONS


def find_secret(text: str) -> str:
    for pattern in SECRET_PATTERNS:
        for match in pattern.finditer(text):
            if not any(example in match.group(0) for example in SECRET_EXAMPLES):
                return pattern.pattern
    return ""


def execute(command: list[str], cwd: Path, timeout: int) -> tuple[int, str, str]:
    if not cwd.is_dir():
        cwd = project_dir()
    executable = shutil.which(command[0])
    if executable is None:
        return 127, "", f"{command[0]} não encontrado no PATH"
    try:
        result = subprocess.run(
            [executable, *command[1:]],
            cwd=cwd,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=timeout,
        )
    except subprocess.TimeoutExpired:
        return 124, "", f"tempo esgotado depois de {timeout}s: {' '.join(command)}"
    return result.returncode, result.stdout, result.stderr


def run(command: list[str], cwd: Path, timeout: int = 300) -> tuple[int, str]:
    code, output, errors = execute(command, cwd, timeout)
    return code, (output + errors).strip()


def git(args: list[str], cwd: Path | None = None) -> str:
    code, output, _ = execute(["git", *args], cwd or project_dir(), timeout=30)
    return output if code == 0 else ""


def current_branch(cwd: Path | None = None) -> str:
    return git(["branch", "--show-current"], cwd).strip()
