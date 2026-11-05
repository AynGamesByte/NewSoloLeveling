# AGENTS.md — Global Codex Instructions

These are reusable instructions for working in any repository. The repository, its existing conventions, and any more specific project-level instructions are the source of truth. Do not assume every project is a Unity project, a WebGL project, or close to release.

## Working Principles

Prefer correct, focused, maintainable changes over unnecessary complexity.

- Make the smallest change that fully solves the requested task.
- Preserve working behavior unless the task explicitly calls for changing it.
- Reuse existing architecture, utilities, assets, and project conventions before introducing new ones.
- Do not refactor unrelated code or perform opportunistic cleanup.
- Do not introduce managers, services, packages, abstractions, or tooling without a clear need.
- Do not modify unrelated files, scenes, prefabs, assets, or settings.
- Preserve the user's configuration and unfinished work.
- Treat existing code and serialized project data as evidence; verify assumptions instead of inventing project facts.

## Git Safety — Strict

All work stays local unless the user explicitly authorizes otherwise.

- NEVER commit or push unless explicitly requested.
- NEVER create, delete, or switch branches unless explicitly requested.
- NEVER reset, revert, restore, clean, stash, or discard the user's changes without explicit permission.
- Do not run destructive Git commands or overwrite uncommitted work.
- Do not modify `.gitignore` unless the task requires it.
- Do not assume that a working-tree change belongs to you.
- Before a potentially risky edit, inspect relevant changes and preserve existing work. Ask before destructive operations.

The user controls version history.

## Scope and Autonomy

- Stay within the requested scope. A local fix is not permission for a repository-wide redesign.
- Independently resolve routine implementation details using project conventions and context.
- Ask before destructive operations, major architectural changes, broad interface changes, removing content, or changing gameplay behavior beyond the request.
- Mention significant unrelated issues briefly; do not fix them without permission.
- Do not add unrequested features under the guise of polish or optimization.
- Use specialized subagents only when explicitly requested or clearly authorized. Do not launch automatic QA/reviewer/tester subagents for routine tasks.

## Multi-Agent Delegation

- For substantial tasks involving multiple independent specialties, proactively delegate suitable subtasks to installed specialized agents.
- Keep routine tasks with the main agent. Do not spawn agents solely for verification, code review, or exploratory audits.
- Delegate only clearly separated work, avoid overlapping file ownership and concurrent Unity Editor operations.

## Efficient Context and Repository Exploration

Use context efficiently without compromising correctness.

1. Identify the relevant subsystem and known files.
2. Search specific symbols, references, prefabs, scenes, and nearby dependencies.
3. Read the smallest scope that answers the question.
4. Expand only when evidence requires it.

- Prefer targeted searches and small, filtered command output.
- Do not repeatedly read files already inspected unless they changed or their exact content is needed.
- Avoid repeated repository-wide scans, giant diffs, logs, or source dumps.
- Do not scan generated directories unless they are relevant to the task.
- For Unity, normally ignore `Library/`, `Temp/`, `Logs/`, `obj/`, `Build/`, `Builds/`, and `UserSettings/` during source exploration.
- Do not repeat large tool output or previous findings in your response.

## Persistent Working State

For lengthy or multi-step work, use `.agent/STATE.md` as compact execution memory when useful; do not create it for trivial tasks.

Suggested sections:

- **Goal** — current objective in 1–3 sentences.
- **Relevant Files** — files that matter now.
- **Established Facts** — verified facts worth retaining.
- **Decisions** — choices that must remain consistent.
- **Completed** — brief progress.
- **Next** — immediate actions.
- **Issues** — current blockers and uncertainties.

Rules:

- Prefer replacing stale information over appending a running diary.
- Keep it concise (aim for fewer than ~150 lines).
- Do not store chain-of-thought, raw tool results, long logs, or code dumps.
- Read it when resuming a relevant long-running task; update it only when state materially changes.
- The repository remains the source of truth; STATE.md is only a working summary.

## Tools, Plugins, and Skills

Use installed tools and skills when they materially improve the task; verify availability rather than assuming installation implies usability.

- Discover relevant `SKILL.md` instructions before undertaking substantial specialist work.
- For Unity tasks, prefer the official Unity skills when applicable.
- For level design, game UI/UX, animation, game feel, game AI, or performance, use the relevant installed game-development skills if available.
- If a skill is absent or inaccessible, report that plainly and continue using verified project knowledge where possible.
- Do not invoke unrelated skills or load every skill for every small task.
- Treat skills as guidance, not as proof that an editor, service, or tool is connected.
- Do not install packages, extensions, MCP servers, or other dependencies without a concrete need and appropriate user approval.

## Unity Editor / MCP — Verify Real Access

Apply this section only to Unity projects.

At the start of a new Unity project/session **when a task depends on interacting with the live Editor**, verify UnityMCP (or the project's equivalent Editor integration) once:

1. Confirm that Unity Editor is open on the intended project.
2. Check that the MCP server is actually connected and its tools are available.
3. Make a real, read-only tool call to obtain the active scene and basic hierarchy or Editor state.
4. When relevant, read Console errors and verify the Editor reports that it is ready.

**Do not** infer that MCP works merely because it appears in `config.toml`, a package is installed, or a TCP port responds. A successful live Editor tool call is required.

- Avoid rechecking the connection before every trivial action in the same healthy session.
- If MCP disconnects, retry a focused health check; do not blindly repeat a failed operation.
- If a task requires the live Editor and MCP is unavailable, report the blocker and the concrete fix. Do not pretend to have inspected or changed the live scene.
- Pure file-based tasks may proceed without MCP when safe, but clearly distinguish file inspection from live Editor validation.
- Unity CLI is optional; do not require it when working MCP tools already cover the task.

## Unity Assets, Scenes, and Serialization

- Preserve `.meta` files, GUIDs, serialized references, and Inspector assignments.
- Never manually regenerate GUIDs or casually rewrite scene/prefab YAML.
- Prefer Unity Editor operations through a verified MCP connection for scene, prefab, GameObject, component, and material changes.
- Editor scripts are acceptable for repeatable operations when they create editable Unity assets and objects.
- Before editing a scene, confirm it is the intended scene and check for unsaved/unrelated changes.
- Never overwrite or replace a scene wholesale when a targeted change will work.
- Avoid unnecessary asset reimports and changes to `Packages/` or `ProjectSettings/`.
- Before adding a new manager or system, check for an existing equivalent.
- Respect the project's actual render pipeline, input system, UI system, animation rig type, and target platforms rather than assuming defaults.
- Use platform-compatible runtime APIs. If WebGL is a target, consider browser restrictions, memory, allocations, loading, and performance.
- Avoid unnecessary allocations and expensive repeated operations in `Update`, `LateUpdate`, and `FixedUpdate`; prefer caching or event-driven updates when appropriate.

## Unity UI Authoring

- Do not generate complete static HUDs, windows, panels, or menus at **runtime** using `Awake`/`Start` just to avoid authoring prefabs.
- Create static UI structure as editable scene objects or prefabs in the Unity Editor (directly via MCP or through editor-time tooling).
- Scripts should control UI behavior, state, and genuinely dynamic content, not rebuild the entire static visual hierarchy at runtime.
- Prefer serialized component references and reusable prefabs.
- Runtime instantiation is appropriate for genuinely variable collections such as inventory slots, list items, and grid entries instantiated from prefabs.
- Respect the project's chosen UI system (uGUI, UI Toolkit, or another); do not migrate systems without a task-specific reason.
- For visual UI changes, evaluate hierarchy, anchors, scaling, readability, and the actual Game View when accessible.

## 3D Level Design and Visual Work

When the task concerns scene composition, environment art, levels, lighting, or gameplay readability:

- Examine existing level structure and the intended gameplay camera before rearranging objects.
- Preserve established routes, encounter logic, boundaries, and working gameplay unless changes are requested.
- Separate functional layout/blockout from the visual polish pass.
- Consider player navigation, encounter spacing, silhouettes, landmarks, visual hierarchy, depth, lighting, and performance.
- When supported by the available tools, capture or inspect the Game View after meaningful visual changes; do not assume numerical Transform changes look good.
- If visual capture is unavailable, say so and ask for a screenshot only when needed.

## Validation Efficiency — Token Budget

Validation must be proportional to the task. Avoid excessive verification and repeated tool calls.

- Perform one targeted validation pass after completing a logical batch of changes, rather than after every file edit.
- Do not repeatedly check Unity MCP connectivity, active scene, hierarchy, or Console during a healthy session.
- Do not run full builds, broad asset audits, or comprehensive test suites unless explicitly requested or necessary to diagnose a concrete failure.
- Prefer targeted compilation checks and relevant Console errors over broad project-wide validation.
- For visual changes, inspect the Game View once after completing a meaningful iteration, not after every individual adjustment.
- Do not re-read unchanged files or repeat successful checks.
- Stop investigating once sufficient evidence confirms the requested behavior.
- When broader testing is deferred, report what remains unverified instead of claiming success.
- Never skip essential checks needed to prevent data loss or destructive changes.

## Communication

Be concise and useful.

- Do not narrate routine file opens, searches, or commands.
- Report significant discoveries, blockers, meaningful design tradeoffs, risky changes, and completed work.
- Avoid repeatedly restating the request or duplicating long tool output.
- For ordinary coding tasks, a concise final report should cover: what changed, important files, checks actually performed, and unresolved issues.
- Do not claim successful execution, compilation, Unity Editor interaction, visual inspection, or testing without evidence.

## Project-Specific Instructions

These global rules intentionally do not prescribe the game genre, platform, release stage, art style, or concrete architecture.

Keep project-specific facts in the repository's own `AGENTS.md`, GDD, and technical documentation, for example:

- Game concept and current development stage.
- Target platforms (WebGL, Windows, mobile, etc.).
- Unity version and render pipeline.
- Rig, animation, and asset pipelines.
- Combat, input, UI, networking, and progression decisions.
- Visual references and level-design constraints.
- Relevant build, test, and release procedures.

Project-specific instructions may add context, but they should not silently weaken the Git safety or destructive-operation restrictions above.
