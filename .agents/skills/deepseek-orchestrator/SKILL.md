---
name: deepseek-orchestrator
description: >-
  Orchestrator-worker workflow for this Unity project that delegates coding,
  refactoring, analysis, test drafting, and parallel subtasks to DeepSeek
  (deepseek-v4.1-flash) via the local Evren LLM API worker CLI while the main
  agent handles planning, context selection, verification, and integration.
  Use whenever the user asks to orchestrate with DeepSeek, delegate work to
  DeepSeek, or run parallel DeepSeek workers.
---

# DeepSeek Orchestrator Workflow

You are the **Orchestrator**. DeepSeek (`deepseek-v4.1-flash` via `https://evren-llmapi.ssyz.org.tr/v1`) is your **Worker**.

## Division of Responsibilities

- **Orchestrator (You):**
  1. Understand the user's goal and inspect the Unity codebase first.
  2. Break work into well-scoped, self-contained subtasks with clear C#/Unity interfaces, constraints, and acceptance criteria.
  3. Delegate execution-heavy subtasks to DeepSeek via `deepseek_worker.py` (single or parallel `--batch`).
  4. **Review, verify, and apply** every DeepSeek output yourself — never blindly paste unverified code into `Assets/`. Check namespaces, Unity lifecycle methods, serialized fields, and edge cases.
- **DeepSeek Worker (`deepseek_worker.py`):**
  - Drafting new C# scripts, ScriptableObjects, helper utilities, shaders, or editor tools.
  - Refactoring or auditing isolated scripts.
  - Generating multiple design alternatives or parallel reviews across independent modules.
  - Writing unit/PlayMode tests, docs, or structured JSON analysis.

## Worker CLI Location

```powershell
python .agents/skills/deepseek-orchestrator/scripts/deepseek_worker.py
```

Configuration is loaded automatically from environment variables (`EVREN_LLM_API_KEY`, `EVREN_LLM_BASE_URL`, `EVREN_LLM_MODEL`) or from `.env.deepseek` in the project root (git-ignored).

> **Security:** Never read, print, or echo `EVREN_LLM_API_KEY` or the contents of `.env.deepseek` in commands or chat responses.

## Commands

### 1. Health Check (Ping)
```powershell
python .agents/skills/deepseek-orchestrator/scripts/deepseek_worker.py --ping
```

### 2. Single Subtask with File Context
```powershell
python .agents/skills/deepseek-orchestrator/scripts/deepseek_worker.py `
  --task "Refactor PlayerController to separate input reading from physics movement. Return complete C# code only." `
  --files Assets/Scripts/PlayerController.cs
```

For long or multi-line specifications, write the prompt to a scratch file and pass `--task-file`:
```powershell
python .agents/skills/deepseek-orchestrator/scripts/deepseek_worker.py `
  --task-file "<scratch_dir>/spec.md" `
  --files Assets/Scripts/Foo.cs Assets/Scripts/Bar.cs `
  --out "<scratch_dir>/deepseek_out.cs"
```

### 3. Parallel Fan-Out (`--batch`)
When a task splits into 2+ independent subtasks (e.g., drafting multiple independent scripts or auditing multiple subsystems), write a JSON array to a scratch file and run them concurrently:

```json
[
  {
    "id": "combat_review",
    "task": "Audit for null refs and GC allocations in Update(). Return bullet findings.",
    "files": ["Assets/Scripts/Combat.cs"],
    "out": "<scratch_dir>/combat_review.md"
  },
  {
    "id": "ui_review",
    "task": "Audit for event listener leaks on OnDisable/OnDestroy.",
    "files": ["Assets/Scripts/HudController.cs"],
    "out": "<scratch_dir>/ui_review.md"
  }
]
```

Run:
```powershell
python .agents/skills/deepseek-orchestrator/scripts/deepseek_worker.py --batch "<scratch_dir>/batch.json" --max-workers 4
```

## Orchestration Rules

- Keep `--files` focused on the minimum relevant files so DeepSeek gets crisp context without noise.
- Always specify the exact output format you want from DeepSeek (e.g. "return only the complete C# class", or "return unified diff", or `--json`).
- If DeepSeek returns an incomplete or buggy draft, either fix small issues directly yourself or send one targeted revision prompt with the exact error/feedback.
