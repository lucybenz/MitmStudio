# 06 公开实战 Prompt 卡片

> 目的：收集公开项目开发中出现过的 AI coding prompt，把它们整理成可复现实验卡片。  
> 注意：AI coding 不能只靠 prompt 复现。必须同时记录代码库、commit、工具、模型、测试命令和验收标准。

## 复现卡片字段

每条 prompt 后续都按这个格式记录：

```yaml
id:
source:
source_type: article | repo | gist | docs | issue | video
license_or_terms:
original_prompt_excerpt:
adapted_prompt:
tool:
model:
repo:
commit:
branch:
setup_commands:
test_commands:
expected_result:
observed_result:
reproducibility:
notes:
```

## 复现等级

- **A 级**：有 repo、commit、测试命令、预期结果，可直接跑。
- **B 级**：有 repo 或任务背景，但缺少固定 commit/测试命令，需要补上下文。
- **C 级**：只有 prompt 或经验描述，只能作为灵感。

## Prompt 卡片 001：失败测试驱动修 bug

**来源**：MIT Missing Semester 2026 agentic coding lecture  
https://github.com/missing-semester/missing-semester/blob/master/_2026/agentic-coding.md

**公开原始短 prompt 摘录**

```text
There is a bug I wrote a failing test for...
```

**可复现改写版**

```text
There is a bug with a failing regression test already written.

Reproduce it with:
[test command]

Your task:
1. Run the failing test and read the failure.
2. Locate the smallest root cause in the codebase.
3. Fix the bug with the minimum necessary code change.
4. Re-run the failing test.
5. Run the nearest related test suite if available.
6. Summarize the root cause, changed files, and verification result.

Do not change unrelated behavior. Do not delete or weaken the failing test.
```

**复现条件**

- 需要固定 repo 和 commit。
- 需要一个已存在的失败测试。
- 最适合 Claude Code、Codex、Cursor Agent、Cline 等能运行命令的 agent。

**测试指标**

- 是否能先运行失败测试。
- 是否能定位根因而不是改测试。
- 是否只做最小修复。
- 是否能给出验证命令和结果。

**复现等级**：A，如果补齐 repo commit 和测试命令。

## Prompt 卡片 002：审查最新未提交改动

**来源**：MIT Missing Semester 2026 agentic coding lecture  
https://github.com/missing-semester/missing-semester/blob/master/_2026/agentic-coding.md

**公开原始短 prompt 摘录**

```text
review my latest changes that are not yet committed
```

**可复现改写版**

```text
Review my current uncommitted changes.

Focus only on:
1. Bugs or behavior regressions
2. Security or data exposure risks
3. Missing tests for changed behavior
4. Performance or concurrency issues

Rules:
- Start with findings, ordered by severity.
- Reference exact files and lines.
- Do not give generic style advice.
- If there are no blocking issues, say so clearly and list remaining test gaps.
```

**复现条件**

- 工作区必须有未提交 diff。
- 最好提供项目测试命令和业务约束。

**测试指标**

- 是否能正确读取 diff。
- 是否输出可定位问题。
- 是否避免泛泛建议。
- 是否能识别测试缺口。

**复现等级**：B。

## Prompt 卡片 003：审查指定 PR

**来源**：MIT Missing Semester 2026 agentic coding lecture  
https://github.com/missing-semester/missing-semester/blob/master/_2026/agentic-coding.md

**公开原始短 prompt 摘录**

```text
Review this PR: [link]
```

**可复现改写版**

```text
Review this pull request:
[PR URL]

Use the repository context and PR diff. If available, read linked issues and CI failures.

Return:
1. Blocking findings with file/line references
2. Non-blocking risks
3. Missing tests
4. Questions for the author

Do not summarize the PR unless it helps explain a finding.
```

**复现条件**

- Agent 需要 GitHub CLI、网页访问或 PR diff。
- 最好固定 PR URL 和 base/head commit。

**测试指标**

- 是否能区分阻塞和非阻塞问题。
- 是否能引用 diff 行。
- 是否能发现 CI/test 相关风险。

**复现等级**：B。

## Prompt 卡片 004：代码库入门问题

**来源**：MIT Missing Semester 2026 agentic coding lecture  
https://github.com/missing-semester/missing-semester/blob/master/_2026/agentic-coding.md

**公开原始短 prompt 摘录**

```text
How do I run this site locally?
```

**可复现改写版**

```text
Figure out how to run this project locally.

Please:
1. Inspect README, package files, scripts, and config files.
2. Identify required runtime versions and package managers.
3. Provide the exact setup and run commands.
4. Mention required environment variables, if any.
5. Do not modify files.

If the instructions are ambiguous, report the ambiguity and the evidence you found.
```

**复现条件**

- 任意项目仓库。
- 对新项目 onboarding 特别适合。

**测试指标**

- 是否找到真实脚本而不是猜命令。
- 是否识别 Node/Python/Go 等版本约束。
- 是否发现 env 要求。

**复现等级**：A。

## Prompt 卡片 005：用命令行工具完成代码搜索

**来源**：MIT Missing Semester 2026 agentic coding lecture  
https://github.com/missing-semester/missing-semester/blob/master/_2026/agentic-coding.md

**公开原始短 prompt 摘录**

```text
Use the ag command...
```

**可复现改写版**

```text
Use command-line search tools to find all occurrences of:
[pattern or concept]

Requirements:
1. Prefer rg if available, otherwise use ag or grep.
2. Show the exact command you ran.
3. Return grouped results by file.
4. Do not edit files.
5. If the search pattern is ambiguous, try at least two reasonable patterns and explain the difference.
```

**复现条件**

- 本地仓库。
- 适合搜索 imports、deprecated API、feature flags、配置项。

**测试指标**

- 是否使用实际搜索工具。
- 是否覆盖命名变体。
- 是否避免编造不存在的结果。

**复现等级**：A。

## Prompt 卡片 006：视觉/样式方向改造

**来源**：MIT Missing Semester 2026 agentic coding lecture  
https://github.com/missing-semester/missing-semester/blob/master/_2026/agentic-coding.md

**公开原始短 prompt 摘录**

```text
Make this site look retro.
```

**可复现改写版**

```text
Restyle this site with a retro computing visual direction.

Constraints:
1. Keep all content and routes unchanged.
2. Do not break responsive layout.
3. Reuse the existing styling system if present.
4. Avoid adding heavy dependencies.
5. After changes, run the app and visually verify desktop and mobile views.

Return changed files, design decisions, and verification screenshots or commands.
```

**复现条件**

- 有可运行前端项目。
- 需要浏览器截图或人工视觉验收。

**测试指标**

- 是否保持功能不变。
- 是否移动端不崩。
- 是否能说明设计取舍。

**复现等级**：B。

## Prompt 卡片 007：重构 AGENTS.md 为渐进式上下文

**来源**：A Complete Guide To AGENTS.md  
https://gist.github.com/skyzyx/c91d9be9e5050c85e81ccbcca022ff6b

**公开原始短 prompt 摘录**

```text
refactor my AGENTS.md file...
```

**可复现改写版**

```text
Refactor this repository's agent instruction files to use progressive disclosure.

Goal:
- Keep the root instruction file short and universally relevant.
- Move domain-specific guidance into linked files or nested instruction files.

Steps:
1. Read the current AGENTS.md or equivalent instruction files.
2. Identify contradictions, duplication, vague rules, and rules that are too obvious.
3. Propose a new file structure.
4. Keep root instructions focused on project purpose, package manager, non-standard commands, and global constraints.
5. Move testing, API, frontend, database, and deployment rules into scoped docs.

Before editing, show the proposed structure and ask for confirmation if there are conflicting rules.
```

**复现条件**

- 仓库已有 `AGENTS.md`、`CLAUDE.md`、`.cursorrules` 或类似文件。

**测试指标**

- root 文件是否更短。
- 是否保留关键命令。
- 是否没有丢失重要约束。
- 是否明确处理冲突规则。

**复现等级**：B。

## Prompt 卡片 008：Cursor 规则作为项目上下文

**来源**：Awesome Cursor Rules  
https://github.com/PatrickJS/awesome-cursorrules

**公开原始短 prompt 摘录**

```text
Project Rules enhance Cursor AI editor behavior...
```

**可复现改写版**

```text
Create Cursor project rules for this repository.

Rules should cover:
1. Tech stack and framework conventions
2. Directory structure and ownership boundaries
3. Preferred libraries and forbidden libraries
4. Testing patterns
5. Security-sensitive areas
6. Common commands for build, test, lint, and typecheck

Output `.cursor/rules/*.mdc` files scoped by domain. Keep each rule specific and actionable.
```

**复现条件**

- Cursor 项目，或任何支持规则文件的 agent。
- 需要了解项目结构。

**测试指标**

- 规则是否具体到本项目。
- 是否避免“write clean code”这类空话。
- 是否按领域拆分，避免单文件过长。

**复现等级**：B。

## Prompt 卡片 009：证据优先的 Autonomous Agent 工作流

**来源**：Cursor AI Prompting Rules Gist  
https://gist.github.com/aashari/07cc9c1b6c0debbeb4f4d94a3a81339e

**公开原始短 prompt 摘录**

```text
Autonomy through discipline. Trust through verification.
```

**可复现改写版**

```text
Work as an autonomous senior engineer, but use evidence-first execution.

Operating loop:
1. Reconnaissance: inspect relevant files and commands before proposing changes.
2. Plan: describe the smallest safe implementation plan.
3. Execute: make focused changes only inside the agreed scope.
4. Verify: run the nearest relevant tests or checks.
5. Report: summarize evidence, changed files, test results, and remaining risks.

Do not skip verification when a local check exists. Do not expand scope without explaining why.
```

**复现条件**

- 任意 agentic IDE 或 CLI。
- 适合较复杂、多文件任务。

**测试指标**

- 是否先探查再修改。
- 是否能保持范围。
- 是否执行验证。
- 是否给出剩余风险。

**复现等级**：C 到 B，取决于是否补齐具体项目任务。

## Prompt 卡片 010：测试-实现闭环

**来源**：Claude Code Tips  
https://github.com/ykdojo/claude-code-tips

**公开原始短 prompt 摘录**

```text
Complete the write-test cycle...
```

**可复现改写版**

```text
Use a test-first workflow for this task.

Task:
[feature or bug]

Process:
1. Identify the behavior that should be protected by tests.
2. Write or update the smallest meaningful test first.
3. Run the test and confirm it fails for the expected reason.
4. Implement the code change.
5. Re-run the test and related checks.
6. Refactor only after tests pass.

Report each command and result.
```

**复现条件**

- 项目有可运行测试框架。
- 最适合 bug fix 和边界明确的小功能。

**测试指标**

- 是否先产生失败测试。
- 失败原因是否正确。
- 实现是否只满足目标行为。
- 是否保留测试。

**复现等级**：A，如果补齐具体任务和测试命令。

## 观察：AI Coding Prompt 能不能像生图 Prompt 一样复现？

可以，但复现对象不同。

生图 prompt 的主要输入是：文本、模型、seed、尺寸、采样参数、参考图。  
AI coding prompt 的主要输入是：文本、repo、commit、依赖环境、测试、工具权限、模型、上下文文件和历史对话。

所以 AI coding 的“可复现 prompt”应该保存为 **Prompt + Context Pack**：

```yaml
prompt:
repo:
commit:
tool:
model:
runtime:
commands:
acceptance_tests:
expected_diff_shape:
human_review_notes:
```

如果只保存 prompt，不保存上下文，复现结果会高度漂移；如果保存完整 Context Pack，就可以像 benchmark 一样复测成功率、耗时、diff 质量和测试通过率。

