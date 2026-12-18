# 集成 QA 报告

- 检查快照：2026-12-16 18:41:47（Asia/Shanghai）
- 检查范围：核心规则、叙事/成就/内容数据库、游戏状态机、HUD、像素资源导入、校验脚本、README、Unity 日志
- 操作约束：只读检查；未修改 `Assets`；未操作正在运行的 Unity Editor；本报告是本次唯一写入的工程文件

## 结论摘要

当前源码的结构、资源引用和编译状态整体健康。工程校验、tree-sitter、Unity Roslyn 语义编译、CoreSelfTest 与 1000 轮模拟均通过；Unity 日志中没有当前版本的 `error CS`、未处理 `Exception` 或 `NullReferenceException`。

仍有 1 个功能性高优先级问题：成就 `thin_box`（轻装牌匣）在正常流程中不可达。另有 1 处事件选项文案与结算结果不一致，以及 README 数值和终局重开行为的低优先级问题。

## 验证结果

| 项目 | 结果 | 说明 |
|---|---|---|
| `python Tools/verify_project.py` | 通过 | 18 个 C# 文件、29 张卡牌、12 种敌人、8 页剧情、8 位 NPC、12 个成就 |
| tree-sitter C# | 通过 | `verify_project.py` 已实际执行；全部 18 个文件无语法错误 |
| Unity Roslyn 完整运行时源码编译 | 通过 | 使用 Unity 2022.3.62f3 的 `csc.dll` 与现有 `.rsp` 编译当前 17 个运行时脚本，退出码 0 |
| `CoreSelfTest` | 通过 | `29 cards, 12 enemies, 8-floor route, all effects/patterns, deterministic combat loop` |
| `SimulationHarness 1000` | 通过 | `Runs=1000 Victories=70 (7.0%) AvgFloor=6.18 AvgBattles=3.43 AvgTurns=18.5` |
| Unity 资源引用 | 通过 | 20 个 PNG 全部存在且为 RGBA；卡牌图标、敌人贴图、路线节点图标均无缺失 |
| 图片导入设置 | 通过 | 20 个 `.png.meta` 均为 Point 过滤、关闭 Mipmap、默认平台未压缩、无平台覆盖 |
| 事件/成就 ID 覆盖 | 通过 | 16 个 NPC 选项 ID 均有 `switch` 分支；12 个成就 ID 均有解锁调用，无未定义 ID |
| PlayerPrefs 键 | 通过 | 5 个进度键和 3 个设置键均在加载与保存路径成对出现 |

### 数量与 README 核对

| 内容 | 代码/资源 | README | 结果 |
|---|---:|---:|---|
| C# 文件 | 18 | 18 | 一致 |
| 卡牌 | 29 | 29 | 一致 |
| 敌人 | 12（8 普通 + 4 Boss） | 12 | 一致 |
| 像素贴图 | 20 | 20 | 一致 |
| 剧情页 | 8 | 8 | 一致 |
| NPC | 8 | 8 | 一致 |
| 成就 | 12 | 12 | 一致 |
| 模拟统计 | 70 胜 / 6.18 页 | 72 胜 / 6.19 页 | 不一致，见低优先级问题 |

## 问题清单

### 高：`thin_box` 成就无法在正常流程中达成

- 成就定义：`Assets/Scripts/Core/AchievementDatabase.cs:37`
  - “在牌组不超过 7 张时赢得战斗。”
- 解锁条件：`Assets/Scripts/Game/ResonanceGame.cs:842-845`
  - `Run.Deck.Count <= 7` 时解锁。
- 起始牌组固定为 10 张：`Assets/Scripts/Core/ContentDatabase.cs:116-130`；3 个以上钟楼印记时还会额外加 1 张。
- 唯一删牌路径是熔炉区 `copper_tongue` 的 `forge_remove`：
  - `Assets/Scripts/Core/RunGenerator.cs:297-308`
  - `Assets/Scripts/Core/RunGenerator.cs:449-469`
- 每次远征只会经过熔炉区一次，事件节点只能结算一次，因此单局最多删掉 1 张牌。无印记时最低可达牌组为 9 张，有印记时最低为 10 张；其余奖励和事件只会增加、升级或保持不变，不会继续删牌。
- 牌组不会跨局保留，`CreateNewRun` 每次都会重新生成起始牌组，所以该条件实际不可达。

建议修复方案：

1. 将成就条件改为“牌组不超过 9 张时赢得战斗”，并同步文案；或
2. 增加至少 2 次稳定可达的删牌机会，例如共鸣锚点增加删牌选项、铁匠事件允许多次删牌；或
3. 降低起始牌组到 7 张。

同时建议在 `CoreSelfTest` 中增加“正常流程最低可达牌组数 <= 成就阈值”的可达性断言。

### 中：`belfry_touch` 选项文案与实际结算不一致

- 选项文案：`Assets/Scripts/Core/NarrativeDatabase.cs:149`
  - “失去 6 点生命，生命上限 +20，并随机升级一张牌。”
- 实际结算：`Assets/Scripts/Core/RunGenerator.cs:310-318`
  - 先失去最多 6 点生命，再执行 `MaxHp += 20` 和 `Hp += 20`。
- 结果文本：`Assets/Scripts/Core/RunGenerator.cs:317`
  - 只写了“失去 X 点生命，生命上限 +20”，同样没有说明当前生命额外 +20。
- 例如满血 72/72 选择后变为 86/92，净回复 14 点生命；玩家仅看提示会以为当前生命变为 66/92。

建议修复：

- 若保留当前实现，提示与结果文案都改为“失去 6 点生命，回复 20 点生命，生命上限 +20，并随机升级一张牌”；或
- 若设计意图只是提高上限，则删除 `run.Hp += 20`，保持提示与结算一致。

### 低：README 中的模拟统计已过期

- `README.md:79` 写的是“72 轮通关，平均抵达第 6.19 页”。
- 对当前源码实际运行 `SimulationHarness 1000` 得到：
  - `Runs=1000 Victories=70 (7.0%) AvgFloor=6.18 AvgBattles=3.43 AvgTurns=18.5`
- 当前 `LoseHp` 已改为直接扣血、不被格挡抵消，模拟结果随之发生变化，README 未同步更新。

建议将 README 更新为当前结果，或在文档中只保留“可重复运行命令”而不写易漂移的固定数值。

### 低：README 对钟楼印记生命上限的描述与代码不一致

- `README.md:39`：“每个印记提高新远征生命上限”。
- `Assets/Scripts/Core/RunGenerator.cs:21`：
  - `MaxHp = 72 + Math.Min(12, Math.Max(0, echoMarks) * 4)`。
- 生命上限加成最多 12 点，即前 3 枚印记各 +4；第 4 枚及之后的印记不再提高生命上限，只保留进度计数。

建议文案改为“前 3 枚印记每枚使新远征生命上限 +4；拥有 3 枚印记起额外获得一张铭刻牌”。

### 低：终局界面的“再次拾响”按钮未直接开始新远征

- 终局界面按钮：`Assets/Scripts/UI/ResonanceHud.cs:786-788`
  - 文案为“再次拾响 [Enter]”，调用 `RestartFromEnd()`。
- `Assets/Scripts/Game/ResonanceGame.cs:463-473`
  - `RestartFromEnd()` 实际调用 `EnterTitle()`，只返回标题页。
- 失败界面的同名按钮 `Assets/Scripts/UI/ResonanceHud.cs:814-816` 则直接调用 `StartNewRun()`。
- `README.md:26` 将“开始 / 再战”都描述为 `Enter/Space`，终局处实际需要额外再按一次 `Enter`。

建议让 `RestartFromEnd()` 直接调用 `StartNewRun()`；若希望先回标题，则将按钮文案改为“返回标题”。

## Unity 日志与程序集同步状态

### 日志结论

- 日志文件：`C:\Users\ThinkPad\AppData\Local\Unity\Editor\Editor.log`
- 日志最后写入时间：2026-12-16 18:38:07
- 最近一次实际脚本编译成功：18:34:54，`Tundra build success`
- 日志中最近一次历史编译错误是 `Editor.log:2599-2606` 的 `CS1061`（`GameScreen` 上调用 `SetResolution`），该问题已由 `UnityEngine.Screen.SetResolution` 修复，后续编译成功。
- 在最近一次编译之后，日志中未发现 `error CS`、未处理 `Exception` 或 `NullReferenceException`。
- 最近一次日志中的规则层自检为 29 张牌、12 种敌人（`Editor.log:3511`）。

### 当前不同步风险

`Library/ScriptAssemblies/Assembly-CSharp.dll` 的时间为 **18:34:54**，但以下源码在之后继续修改：

- `Assets/Scripts/Core/BattleState.cs`：18:36:16
- `Assets/Scripts/Game/ResonanceGame.cs`：18:38:00
- `Assets/Scripts/Core/NarrativeDatabase.cs`：18:39:47
- `Assets/Scripts/Core/AchievementDatabase.cs`：18:39:47
- `Assets/Scripts/UI/ResonanceHud.cs`：18:39:58

因此当前正在运行的 Unity Editor 程序集并不包含最新源码。虽然独立 Roslyn 编译已确认当前源码无编译错误，但在进行 Play Mode 回归前，仍需要让 Unity 重新编译并完成域重载。

## 建议的实机回归项

1. 等待 Unity 完成最新源码重编译，确认 Console 无错误后进入 Play Mode。
2. 打开成就页，核对 12 个成就的排版；修复 `thin_box` 后验证其真实可达性。
3. 打开牌匣并检查长名称/长描述卡牌：`守响者之钉`、`原初·回声`、`朱墨裁页`、`花园盛放`。
4. 强制进入 `clock_shadow` 事件，选择“触碰残影”，核对提示、结算结果和生命数值三者一致。
5. 击败最终 Boss 并选择结局，核对“再次拾响”按钮是否能直接进入新远征。
6. 触发多个成就同时解锁，确认成就提示队列依次显示且不被菜单暂停打断。

## 已核对通过的重点项

- `LoseHp` 已在 `BattleState.cs:555-572` 中改为直接扣除生命，不会被格挡抵消。
- 成就提示已改为队列机制，连续解锁时不再互相覆盖。
- HUD 已为长卡名增加降号样式，并扩大手牌与牌匣卡牌高度；`朱墨裁页` 等长描述已有更大的文本区域。
- `EventKey` 会保留路线图选中的 NPC，进入事件时不会因重新计算而切换成另一名 NPC。
- 20 张贴图与代码中的 20 个 `PixelArtLibrary` 键一一对应；12 个敌人贴图和所有卡牌/节点图标引用完整。
- `PlayerPrefs` 进度键与设置键读写一致，成就位掩码 12 位、NPC 位掩码 8 位均未越界。
- 16 个 NPC 选项 ID 与 `ApplySafeChoice` 分支完全覆盖，另有 2 个锚点选项分支。
