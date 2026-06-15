# 05 来源索引

> 本页记录本次知识库整理使用的公开来源。检索日期：2026-06-16。优先采用官方文档、一手工程博客和产品文档。

## 官方和一手来源

### OpenAI Codex

- OpenAI Codex use cases  
  https://developers.openai.com/codex/use-cases  
  用途：云端 coding agent 的任务类型、代码审查、自动化开发流程参考。

- OpenAI Prompt engineering / prompt guidance  
  https://developers.openai.com/api/docs/guides/prompt-guidance  
  用途：结构化指令、上下文、明确输出和约束的 prompt 方法。

### Anthropic Claude Code

- Claude Code best practices  
  https://www.anthropic.com/engineering/claude-code-best-practices  
  用途：终端 coding agent 的工作流、上下文管理、探索代码库、迭代验证。

- Claude Code overview/docs  
  https://docs.anthropic.com/en/docs/claude-code/overview  
  用途：Claude Code 能力边界、安装和典型使用场景。

### GitHub Copilot

- GitHub Copilot documentation  
  https://docs.github.com/en/copilot  
  用途：IDE 辅助、代码解释、测试生成、PR 辅助和团队使用方式。

- GitHub Copilot code review  
  https://docs.github.com/en/copilot/using-github-copilot/code-review  
  用途：AI 辅助代码审查场景。

### Cursor

- Cursor documentation  
  https://docs.cursor.com/  
  用途：IDE agent、代码库上下文、跨文件编辑和 editor 内工作流。

### Sourcegraph Cody

- Sourcegraph Cody docs  
  https://sourcegraph.com/docs/cody  
  用途：代码搜索、代码库上下文和企业代码理解场景。

## 辅助来源

### MIT Missing Semester

- Agentic coding lecture notes  
  https://github.com/missing-semester/missing-semester/blob/master/_2026/agentic-coding.md  
  用途：公开课堂材料里的 AI coding 实战 prompt 片段，包括 bug 修复、PR review、本地运行探索、命令行搜索和视觉改造。

### AGENTS.md / Agent Rules

- A Complete Guide To AGENTS.md  
  https://gist.github.com/skyzyx/c91d9be9e5050c85e81ccbcca022ff6b  
  用途：coding agent 项目上下文文件、渐进式披露和规则组织方式。

- Awesome Cursor Rules  
  https://github.com/PatrickJS/awesome-cursorrules  
  用途：Cursor 项目规则、不同技术栈的 agent context 样例。

- Cursor AI Prompting Rules  
  https://gist.github.com/aashari/07cc9c1b6c0debbeb4f4d94a3a81339e  
  用途：自主 agent 工作循环、验证优先和工程执行规范。

- Claude Code Tips  
  https://github.com/ykdojo/claude-code-tips  
  用途：Claude Code 使用技巧、测试-实现循环等实践 prompt。

### Stack Overflow Developer Survey / AI 工具趋势

- Stack Overflow Developer Survey  
  https://survey.stackoverflow.co/  
  用途：开发者采用 AI 工具的趋势背景。

### SWE-bench

- SWE-bench benchmark  
  https://www.swebench.com/  
  用途：评估 coding agent 在真实 GitHub issue 上修复问题的能力。

## 来源使用原则

- 工具能力、API、产品行为：优先官方文档。
- 效果指标：优先 benchmark、论文、厂商透明报告，避免只引用营销表述。
- Prompt 实践：优先官方 guide 和经过项目验证的团队经验。
- 案例复盘：优先写“模式”和“约束”，不要只摘录成功故事。
