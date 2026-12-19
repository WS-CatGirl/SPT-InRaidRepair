# 贡献与参考指南 / Contribution and Reference Guide

[中文](#中文) · [English](#english) · [项目主页](README.md) · [English README](README.en.md) · [MIT License](LICENSE)

---

## 中文

感谢你愿意了解、参考或改进 SPT-InRaidRepair。这个项目本身也参考了旧版 In-Raid Repair，因此我们理解后续开发者会有类似的需要。下面把我们自己的引用方式、致谢原则和贡献流程写清楚，供你直接参考。

### 我想引用或参考这个项目

1. **只借鉴思路、行为设计或 API 切入点，且未复制受版权保护的代码表达**：这不需要取得额外许可。我们希望你仍能在 README、致谢或提交信息里注明来源，例如：

   ```text
   Reference: logic inspired by WS-CatGirl / SPT-InRaidRepair (https://github.com/WS-CatGirl/SPT-InRaidRepair)
   ```

   同时简单说明借鉴了哪一点（例如“参考了原生 Repair 菜单的启用方式”或“参考了整组修复的覆盖范围”），并清楚说明其余部分是你自己的实现。仅参考思路不代表你是本项目的共同作者，无需写 `Co-authored-by`。

2. **复制源代码或实质复用代码**：本项目采用 [MIT License](LICENSE)，在保留版权和许可声明的前提下允许修改、分发与再发布。请：
   - 在你的项目或发行物中保留本项目的 MIT 许可文本与版权声明；
   - 在 README、`THIRD_PARTY_NOTICES` 或类似文件里写明来源仓库、使用的版本或提交，以及做了哪些修改；
   - 不要暗示原作者为你的项目背书。

3. **同时参考旧版 In-Raid Repair**：我们参考的上游项目是 [WYYQWQ-1 / InRaidRepair](https://github.com/WYYQWQ-1/InRaidRepair)（In-Raid Repair v1.1.1，作者 Kirisame dish，MIT License，Copyright © 2026 Kirisame dish）。如果你也参考或使用它，请按它的 MIT 许可与致谢方式单独注明。涉及上游的内容由你自行核对，不要误把它当作本项目的版权或授权来源。

### 本项目如何标注参考来源

完整的参考来源、借鉴范围、自行实现部分与特别感谢写在 [README.md 的「许可、参考来源与特别感谢」](README.md#许可参考来源与特别感谢)。每次相关提交在提交信息或致谢中保留：

```text
Reference: logic inspired by WYYQWQ-1 / InRaidRepair (In-Raid Repair by Kirisame dish)
```

我们希望这条规则成为惯例：**借鉴思路要大方致谢，真正复制代码则同时履行对应的 MIT 许可义务。**

### 参与贡献

- 从最新 `main` 创建功能分支（例如 `feat/...`、`fix/...`、`docs/...`），不要直接提交到 `main`，也不要强推或改写已推送的历史；改动通过 Pull Request 合入，由维护者审阅。
- 提交信息使用 [Conventional Commits](https://www.conventionalcommits.org/)：首行英文祈使句，例如 `fix: restore weapon repair entry in raids`。仓库根目录的 `COMMIT_MSG.txt` 仅用于本地 `git commit -F`，已被 `.gitignore` 忽略，不要提交它。
- 在 PR 中说明改了什么、为什么、如何验证，以及仍未验证或已知的限制。涉及战局内交互的改动请写明实际测过的场景；无法实测时请明确标注，不要写成已验证。
- 如果改动参考了其他开源项目，请在 PR 说明里写清项目名、链接、许可和借鉴点；纳入代码时同时更新 `README.md`、`README.en.md` 的相关致谢。
- 用户可见行为、配置项、公式或限制发生变化时，同步更新 [README.md](README.md) 与 [README.en.md](README.en.md)。
- 不提交 `.env`、API Token、私钥、`bin/`、`obj/`、DLL/PDB、日志或玩家存档；也不要修改 `items.json`、玩家 profile 或安全/签名校验。运行状态尽量保持内存态，需要新增持久化时请先讨论方案和回滚办法。
- 报告问题时请附上复现步骤、改过的配置项、是否使用其他模组，以及 `BepInEx\LogOutput.log` 中与 `InRaidRepair` 相关的片段。提交日志前请先删掉 Token、路径中的敏感信息和账号标识。

---

## English

Thank you for referencing or improving SPT-InRaidRepair. This project itself builds on the earlier In-Raid Repair, so we understand that later developers may have similar needs. Here is how we handle citations, acknowledgements and contributions.

### Referencing this project

1. **Borrowing ideas, behavior designs or API hook points without copying protected code expression:** no extra permission is needed. We still hope you credit the source in your README, acknowledgements or commit message, for example:

   ```text
   Reference: logic inspired by WS-CatGirl / SPT-InRaidRepair (https://github.com/WS-CatGirl/SPT-InRaidRepair)
   ```

   Briefly state what you referenced (for example "native Repair menu gating" or "the scope of group repair") and make clear that the rest is your own implementation. Referencing ideas does not make you a co-author, so `Co-authored-by` is not required.

2. **Copying or substantively reusing source code:** this project is under the [MIT License](LICENSE), which allows modification, distribution and redistribution provided copyright and permission notices are retained. Please:
   - keep the MIT license text and copyright notice in your project or distribution;
   - state the source repository, version or commit used, and what you changed, in your README, `THIRD_PARTY_NOTICES` or similar;
   - do not imply that the original author endorses your project.

3. **Also referencing the old In-Raid Repair:** the upstream project we referenced is [WYYQWQ-1 / InRaidRepair](https://github.com/WYYQWQ-1/InRaidRepair) (In-Raid Repair v1.1.1 by Kirisame dish, MIT License, Copyright © 2026 Kirisame dish). If you reference or use it as well, credit it separately under its own MIT license. Verify upstream material yourself; it is not the license or copyright source of this project.

### How this project credits its references

The full reference, what was borrowed, what was implemented here and our special thanks are in [the "License, references and special thanks" section of README.en.md](README.en.md#license-references-and-special-thanks). Related commits keep this line in the commit message or acknowledgements:

```text
Reference: logic inspired by WYYQWQ-1 / InRaidRepair (In-Raid Repair by Kirisame dish)
```

Our rule of thumb: **credit ideas generously; when code is actually copied, also meet the applicable MIT notice requirements.**

### Contributing

- Branch from the latest `main` using a name such as `feat/...`, `fix/...` or `docs/...`. Do not commit directly to `main`, force-push or rewrite pushed history; changes go through a Pull Request reviewed by the maintainer.
- Use [Conventional Commits](https://www.conventionalcommits.org/), with an English imperative subject such as `fix: restore weapon repair entry in raids`. `COMMIT_MSG.txt` at the repository root is only for local `git commit -F`; it is ignored by `.gitignore` and must not be committed.
- In the PR, explain what changed, why, how it was verified and what remains untested or limited. For in-raid interactions, list the scenarios actually tested; if you could not test something, say so instead of marking it verified.
- If your change references another open-source project, name it with a link, its license and what you borrowed; when incorporating code, update the acknowledgements in `README.md` and `README.en.md` as well.
- When user-visible behavior, config options, formulas or limitations change, update [README.md](README.md) and [README.en.md](README.en.md) together.
- Do not commit `.env`, API tokens, private keys, `bin/`, `obj/`, DLL/PDB files, logs or player saves. Do not modify `items.json`, player profiles or security/signature checks. Prefer memory-only runtime state; discuss any new persistence and its rollback plan first.
- For bug reports, include reproduction steps, changed config values, other installed mods and the `InRaidRepair` lines from `BepInEx\LogOutput.log`. Remove tokens, sensitive path details and account identifiers before posting logs.
