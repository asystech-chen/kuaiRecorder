# AGENTS.md - 本项目规则

- net48 + WinForms 项目：任务完成且构建验证通过后**自动 commit**（只提交本任务相关改动，先 `git status` + `git diff --stat` 自查）。
- 🔴 **绝不自己 `git push`**；推送必须等桶哥明确指令。
- commit 消息用中文，带 `fix:/feat:/docs:/chore:` 前缀。
