#!/usr/bin/env python3
"""
DeepSeek Worker CLI for Antigravity Orchestrator.

Zero external dependencies (Python standard library only).
Supports single tasks, file context injection, parallel batch execution,
and connectivity health checks against an OpenAI-compatible API endpoint.
"""

from __future__ import annotations

import argparse
import concurrent.futures
import json
import os
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path
from typing import Any

# Ensure clean UTF-8 I/O on Windows terminals
if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
if hasattr(sys.stderr, "reconfigure"):
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

DEFAULT_BASE_URL = "https://evren-llmapi.ssyz.org.tr/v1"
DEFAULT_MODEL = "deepseek-v4.1-flash"
DEFAULT_SYSTEM_PROMPT = (
    "You are a focused specialist coding and analysis worker operating under an "
    "orchestrator agent. Follow the given specification precisely, stay concise, "
    "produce complete and directly usable output without filler, and flag any "
    "ambiguity or missing context explicitly."
)


def find_project_root(start: Path) -> Path:
    cur = start.resolve()
    for candidate in [cur, *cur.parents]:
        if (candidate / ".git").exists() or (candidate / ".env.deepseek").exists():
            return candidate
    return cur


def load_dotenv_file(path: Path) -> dict[str, str]:
    values: dict[str, str] = {}
    if not path.is_file():
        return values
    for raw_line in path.read_text(encoding="utf-8").splitlines():
        line = raw_line.strip()
        if not line or line.startswith("#") or "=" not in line:
            continue
        key, val = line.split("=", 1)
        key = key.strip()
        val = val.strip().strip('"').strip("'")
        if key and val:
            values[key] = val
    return values


def resolve_config(args: argparse.Namespace) -> tuple[str, str, str]:
    root = find_project_root(Path.cwd())
    file_env: dict[str, str] = {}
    for env_name in (".env", ".env.local", ".env.deepseek"):
        file_env.update(load_dotenv_file(root / env_name))

    api_key = (
        os.environ.get("EVREN_LLM_API_KEY")
        or os.environ.get("DEEPSEEK_API_KEY")
        or file_env.get("EVREN_LLM_API_KEY")
        or file_env.get("DEEPSEEK_API_KEY")
        or ""
    ).strip()

    base_url = (
        args.base_url
        or os.environ.get("EVREN_LLM_BASE_URL")
        or file_env.get("EVREN_LLM_BASE_URL")
        or DEFAULT_BASE_URL
    ).strip().rstrip("/")

    model = (
        args.model
        or os.environ.get("EVREN_LLM_MODEL")
        or file_env.get("EVREN_LLM_MODEL")
        or DEFAULT_MODEL
    ).strip()

    if not api_key or "REPLACE_WITH_YOUR_KEY" in api_key:
        raise RuntimeError(
            "EVREN_LLM_API_KEY is not set. Add it to .env.deepseek in the project root "
            "or set the EVREN_LLM_API_KEY environment variable."
        )

    return api_key, base_url, model


def build_file_context(file_paths: list[str], max_chars_per_file: int) -> str:
    if not file_paths:
        return ""
    blocks: list[str] = []
    for raw_path in file_paths:
        p = Path(raw_path)
        if not p.is_file():
            blocks.append(f"### File: {raw_path}\n[ERROR: File not found]")
            continue
        text = p.read_text(encoding="utf-8", errors="replace")
        truncated = ""
        if len(text) > max_chars_per_file:
            text = text[:max_chars_per_file]
            truncated = f"\n... [truncated at {max_chars_per_file} chars]"
        blocks.append(f"### File: {raw_path}\n```\n{text}{truncated}\n```")
    return "\n\n".join(blocks)


def call_chat_completion(
    *,
    api_key: str,
    base_url: str,
    model: str,
    system_prompt: str,
    user_prompt: str,
    temperature: float,
    max_tokens: int | None,
    timeout: int,
    json_mode: bool = False,
) -> dict[str, Any]:
    url = f"{base_url}/chat/completions"
    payload: dict[str, Any] = {
        "model": model,
        "messages": [
            {"role": "system", "content": system_prompt},
            {"role": "user", "content": user_prompt},
        ],
        "temperature": temperature,
    }
    if max_tokens is not None:
        payload["max_tokens"] = max_tokens
    if json_mode:
        payload["response_format"] = {"type": "json_object"}

    body = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=body,
        headers={
            "Content-Type": "application/json",
            "Authorization": f"Bearer {api_key}",
            "User-Agent": "Antigravity-DeepSeek-Worker/1.0",
        },
        method="POST",
    )

    t0 = time.perf_counter()
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            raw = resp.read().decode("utf-8", errors="replace")
            elapsed = time.perf_counter() - t0
    except urllib.error.HTTPError as e:
        err_body = e.read().decode("utf-8", errors="replace") if e.fp else ""
        raise RuntimeError(f"HTTP {e.code} from {url}: {err_body[:800]}") from e
    except urllib.error.URLError as e:
        raise RuntimeError(f"Network error calling {url}: {e.reason}") from e

    data = json.loads(raw)
    choices = data.get("choices") or []
    if not choices:
        raise RuntimeError(f"No choices returned by API: {raw[:800]}")

    message = choices[0].get("message") or {}
    content = message.get("content") or ""
    reasoning = message.get("reasoning_content")
    usage = data.get("usage") or {}

    return {
        "content": content,
        "reasoning": reasoning,
        "usage": usage,
        "model": data.get("model", model),
        "elapsed_s": round(elapsed, 2),
        "finish_reason": choices[0].get("finish_reason"),
    }


def run_ping(api_key: str, base_url: str, model: str, timeout: int) -> int:
    result = call_chat_completion(
        api_key=api_key,
        base_url=base_url,
        model=model,
        system_prompt="Reply with exactly: OK",
        user_prompt="Ping",
        temperature=0.0,
        max_tokens=16,
        timeout=timeout,
    )
    print(
        f"[OK] model={result['model']} elapsed={result['elapsed_s']}s "
        f"usage={json.dumps(result['usage'])} reply={result['content'].strip()!r}"
    )
    return 0


def run_batch(
    batch_path: Path,
    api_key: str,
    base_url: str,
    default_model: str,
    default_system: str,
    default_temperature: float,
    default_max_tokens: int | None,
    timeout: int,
    max_workers: int,
    max_chars_per_file: int,
) -> int:
    tasks = json.loads(batch_path.read_text(encoding="utf-8"))
    if not isinstance(tasks, list) or not tasks:
        raise RuntimeError("Batch file must contain a non-empty JSON list of task objects.")

    def execute_one(idx: int, item: dict[str, Any]) -> dict[str, Any]:
        task_id = str(item.get("id") or f"task_{idx + 1}")
        task_text = item.get("task") or ""
        if not task_text and item.get("task_file"):
            task_text = Path(item["task_file"]).read_text(encoding="utf-8")
        if not task_text:
            return {"id": task_id, "ok": False, "error": "Missing 'task' or 'task_file'"}

        files = item.get("files") or []
        context = build_file_context(files, max_chars_per_file)
        user_prompt = f"{task_text}\n\n{context}" if context else task_text

        try:
            res = call_chat_completion(
                api_key=api_key,
                base_url=base_url,
                model=item.get("model") or default_model,
                system_prompt=item.get("system") or default_system,
                user_prompt=user_prompt,
                temperature=float(item.get("temperature", default_temperature)),
                max_tokens=item.get("max_tokens", default_max_tokens),
                timeout=int(item.get("timeout", timeout)),
                json_mode=bool(item.get("json", False)),
            )
            out_path = item.get("out")
            if out_path:
                out_file = Path(out_path)
                out_file.parent.mkdir(parents=True, exist_ok=True)
                out_file.write_text(res["content"], encoding="utf-8")
            return {
                "id": task_id,
                "ok": True,
                "out": out_path,
                "elapsed_s": res["elapsed_s"],
                "usage": res["usage"],
                "finish_reason": res["finish_reason"],
                "content": None if out_path else res["content"],
            }
        except Exception as exc:  # noqa: BLE001
            return {"id": task_id, "ok": False, "error": str(exc)}

    results: list[dict[str, Any]] = [None] * len(tasks)  # type: ignore[list-item]
    with concurrent.futures.ThreadPoolExecutor(max_workers=max_workers) as pool:
        futures = {
            pool.submit(execute_one, idx, item): idx for idx, item in enumerate(tasks)
        }
        for future in concurrent.futures.as_completed(futures):
            idx = futures[future]
            results[idx] = future.result()

    print(json.dumps(results, ensure_ascii=False, indent=2))
    return 0 if all(r.get("ok") for r in results) else 1


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="DeepSeek worker CLI for Antigravity.")
    parser.add_argument("--ping", action="store_true", help="Verify API connectivity.")
    parser.add_argument("--task", type=str, help="Task prompt string.")
    parser.add_argument("--task-file", type=Path, help="Read task prompt from a file.")
    parser.add_argument(
        "--files",
        nargs="*",
        default=[],
        help="Workspace file paths to attach as context.",
    )
    parser.add_argument("--batch", type=Path, help="JSON file of parallel tasks.")
    parser.add_argument("--out", type=Path, help="Write response text to this file.")
    parser.add_argument("--system", type=str, default=DEFAULT_SYSTEM_PROMPT)
    parser.add_argument("--model", type=str, default=None)
    parser.add_argument("--base-url", type=str, default=None)
    parser.add_argument("--temperature", type=float, default=0.2)
    parser.add_argument("--max-tokens", type=int, default=12000)
    parser.add_argument("--timeout", type=int, default=300)
    parser.add_argument("--max-workers", type=int, default=2)
    parser.add_argument("--max-chars-per-file", type=int, default=60000)
    parser.add_argument("--json", action="store_true", help="Request JSON object output.")
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    try:
        api_key, base_url, model = resolve_config(args)
    except RuntimeError as exc:
        print(f"[CONFIG ERROR] {exc}", file=sys.stderr)
        return 2

    if args.ping:
        try:
            return run_ping(api_key, base_url, model, args.timeout)
        except Exception as exc:  # noqa: BLE001
            print(f"[PING FAILED] {exc}", file=sys.stderr)
            return 1

    if args.batch:
        try:
            return run_batch(
                batch_path=args.batch,
                api_key=api_key,
                base_url=base_url,
                default_model=model,
                default_system=args.system,
                default_temperature=args.temperature,
                default_max_tokens=args.max_tokens,
                timeout=args.timeout,
                max_workers=args.max_workers,
                max_chars_per_file=args.max_chars_per_file,
            )
        except Exception as exc:  # noqa: BLE001
            print(f"[BATCH FAILED] {exc}", file=sys.stderr)
            return 1

    task_text = args.task or ""
    if args.task_file:
        task_text = args.task_file.read_text(encoding="utf-8")
    elif not task_text and not sys.stdin.isatty():
        task_text = sys.stdin.read().strip()

    if not task_text:
        print("[ERROR] Provide --task, --task-file, --batch, --ping, or stdin.", file=sys.stderr)
        return 2

    context = build_file_context(args.files, args.max_chars_per_file)
    user_prompt = f"{task_text}\n\n{context}" if context else task_text

    try:
        res = call_chat_completion(
            api_key=api_key,
            base_url=base_url,
            model=model,
            system_prompt=args.system,
            user_prompt=user_prompt,
            temperature=args.temperature,
            max_tokens=args.max_tokens,
            timeout=args.timeout,
            json_mode=args.json,
        )
    except Exception as exc:  # noqa: BLE001
        print(f"[API ERROR] {exc}", file=sys.stderr)
        return 1

    print(
        f"[deepseek-worker] model={res['model']} elapsed={res['elapsed_s']}s "
        f"finish={res['finish_reason']} usage={json.dumps(res['usage'])}",
        file=sys.stderr,
    )

    if args.out:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        args.out.write_text(res["content"], encoding="utf-8")
        print(f"[deepseek-worker] wrote output to {args.out}", file=sys.stderr)
    else:
        print(res["content"])

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
