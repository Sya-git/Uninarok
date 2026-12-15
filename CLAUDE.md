# CLAUDE.md: Uninarok

Unity (C#) custom client for Ragnarok Online, built to talk to **Hercules** servers (login → char → map). Target `PACKETVER` is **20220406**. This repo uses **Spec-Driven Development (SDD)**: every non-trivial change starts as a spec, becomes a plan, and is executed from a task list.

---

## 1. SDD workflow

Specs live in `docs/specs/NNNN-slug/` as `spec.md` (what and why) → `plan.md` (how) → `tasks.md` (ordered, tagged tasks). Status: `Draft → Approved → Implementing → Implemented`. **Only a human sets `Approved`.**

- **Create:** `/sdd-spec [NNNN] <description>` runs the agents `sdd-spec-writer`, `sdd-plan-writer` and `sdd-task-writer`, with a human gate between stages.
- **Execute:** `/sdd-exec [NNNN] [P0X | Tn.m]` runs tasks, one commit each, with the model the task tag asks for.
- **Gate:** no production code without an approved spec, plan and task. If asked for something that has none, propose the spec first.
- Templates, rules, numbering and commit format live in `.claude/skills/sdd-spec`, `.claude/skills/sdd-exec` and `.claude/agents/`, not here.

---

## 2. Project conventions

Subsystem rules (threading, allocation, packet formats and so on) live in that subsystem's `plan.md` and reference docs, not here. Read the plan of the spec you are working on.

- **Idioma:** os arquivos `.md` do projeto e os comentários em C# são escritos em português (pt-BR). Nomes de classes, funções e variáveis continuam em inglês.
- **Specs com nome:** ao falar com o usuário, todo número de spec vem acompanhado do título dela, por exemplo "SPEC-0024 (Menu do jogo e opções)". Número solto não é aceito; vale também para a lista de várias specs.
- **Unity API:** only on the main thread unless a plan says otherwise.
- **Logging levels:** `LogError` only for real errors. State changes and info use `Log`/`LogWarning`.
- **Generated code:** never hand-edit generated files; change the generator or its inputs.
- **Reference docs:** a doc that is normative for a topic (for example the packet reference of SPEC-0001) is updated in the same commit as the code it describes.
- **Dependencies:** no new third-party libraries without a plan entry.
- **UI Toolkit em UXML:** telas e janelas de UI Toolkit são feitas em UXML + USS (`Assets/UI/`), com o `VisualTreeAsset` e a `StyleSheet` referenciados na cena, para poderem ser vistos e ajustados no editor (UI Builder). O código C# só liga eventos, dados e estado (`Q<>` por nome), não monta a hierarquia da tela. Construir a hierarquia em código só é aceito quando o `plan.md` registra o motivo (por exemplo, itens dinâmicos como grades e listas), e mesmo assim a moldura da tela fica em UXML.
- **Ecossistema Unity primeiro:** o que o Unity (engine e pacotes oficiais) já oferece é feito com ele (por exemplo, câmera e tremor com Cinemachine). Código próprio só quando o ecossistema não atende ao requisito, e o `plan.md` registra o que foi avaliado e por que não serve.
- **Diagrams:** architecture and flow diagrams in specs, plans and reference docs are written in Mermaid (a `mermaid` code block), not ASCII art.
- **Dev-only code:** every dev command, dev hotkey, debug HUD, viewer and test hook exists only in the editor or development builds, behind `#if UNITY_EDITOR || DEVELOPMENT_BUILD` (the project's one dev guard), and is absent from release builds. Specs state this for each such FR. Every dev command (`/`, `@`, `#`), debug key and dev entry point is listed, with its syntax, in the shared `docs/devtools-commands.md`, updated in the same commit as its code. Unity Editor menus are listed in `docs/editor-tools.md`, under the same rule.
- **Secrets:** never commit credentials. Dev-only credential fields must be stripped from release builds.

### Commands
Use Unity-MCP to refresh unity solutions and run commands
