# 核心规则与数值测试报告

测试对象为下列源码快照，审查期间核心文件有并行修改，本报告以该快照为准：

- `BattleState.cs` `FAEAF0E0B3D0`
- `RunGenerator.cs` `CEBDF663E7F6`
- `AchievementDatabase.cs` `D0E1C3AF4FB4`
- `ContentDatabase.cs` `B2DE5B7E8395`
- `NarrativeDatabase.cs` `9724207A3E3E`
- `CoreSelfTest.cs` `D3942E39D302`
- `ResonanceGame.cs` `492D0F0CD8EC`

未修改 `Assets`，未操作 Unity Editor，仅生成 `.tools/agent_core_test.exe` 与 `.tools/agent_core_sim.exe`。

## 执行结果

1. 使用指定 Roslyn `csc.exe` 编译 `Assets/Scripts/Core/*.cs` 与 `Tools/CoreTestHarness.cs`、`Tools/SimulationHarness.cs`，两者均编译成功。
2. `agent_core_test.exe`：

   `Core self-test passed: 29 cards, 12 enemies, 8-floor route, all effects/patterns, deterministic combat loop.`

3. `agent_core_sim.exe 1000`：

   `Runs=1000 Victories=70 (7.0%) AvgFloor=6.18 AvgBattles=3.43 AvgTurns=18.5`

4. 使用相同机器人策略扩展跑 2000 局，并记录分层数据：

   - 通关 `135/2000 = 6.75%`，超时战斗 `0`。
   - `Floor 3` 花园守响者阵亡 `732/2000 = 36.6%`。
   - `Floor 5` 熔炉守响者阵亡 `347/1268 = 27.4%`（进入该层的样本）。
   - `Floor 7` 钟楼守响者阵亡 `786/921 = 85.3%`（进入该层的样本）。
   - 所有普通战斗、事件和锚点未出现机器人阵亡，失败全部集中在 Boss 层。

## 发现

### 1. 高：玩家“易伤”在敌人出手前递减，部分敌人的易伤效果完全空转

- 位置：`Assets/Scripts/Core/BattleState.cs:232-239`、`Assets/Scripts/Core/BattleState.cs:357-364`、`Assets/Scripts/Core/BattleState.cs:383-400`、`Assets/Scripts/Core/BattleState.cs:691-743`；敌人模式见 `Assets/Scripts/Core/ContentDatabase.cs:593-598`。
- 原因：`EndPlayerTurn` 在进入敌方阶段前就执行 `PlayerVulnerable--`，而敌方攻击要到随后 `ExecuteEnemyTurn` 才结算。敌方施加给玩家的 2 回合易伤，会在敌方出手前掉到 1；面对非连续攻击敌人时，往往在下一击前已经掉到 0。
- 复现：以 `ember_hound` 的 `PatternIndex=1` 开始，玩家不出牌连续结束回合：
  1. E1 `喷焰` 造成 5 并施加 `Vulnerable=2`。
  2. E2 `磨牙` 只加力量，不出手；玩家回合结束时易伤从 2 降到 1。
  3. E3 `扑咬` 基础 `8 + 力量2 = 10`，玩家回合结束会把易伤从 1 降到 0，实际只造成 `10`，而不是易伤应有的 `15`。
  4. 同一时刻玩家看到的下回合意图按当前易伤计算为 15，结束回合后实际结算却变成 10，显示与结算也不一致。
- 影响：`ember_hound`、`forge_warden`、`garden_warden` 的持续易伤窗口被压缩，Boss 实际压力低于文案；敌方易伤意图也会误导玩家。
- 建议：`PlayerWeak` 仍在玩家回合结束时递减；`PlayerVulnerable` 改为在所有敌人执行完后再递减（增加 `EndEnemyTurn`/`CompleteEnemyTurn`，或由 `ResonanceGame` 与 `SimulationHarness` 在敌方循环结束后调用），保证“易伤 2 回合”覆盖接下来两次敌方行动。同步补一个针对 `ember_hound` 连续三回合的 CoreSelfTest 断言。

### 2. 高：“轻装牌匣”（牌组不超过 7 张获胜）不可达成

- 位置：`Assets/Scripts/Core/AchievementDatabase.cs:37`、`Assets/Scripts/Core/RunGenerator.cs:14-29`、`Assets/Scripts/Core/RunGenerator.cs:306-308`、`Assets/Scripts/Core/RunGenerator.cs:449-470`、`Assets/Scripts/Game/ResonanceGame.cs:842-845`。
- 原因：新局固定以 10 张基础牌开始（钟楼印记达到 3 时还会变为 11 张）。整条流程中只有一处删牌：`forge_remove`；该事件只会在 `Floor 4` 的锻造区事件节点出现，且若抽到 `ash_bell` 连删牌机会都没有。一次远征最多删 1 张，胜利时牌组最小为 9 张，永远不可能满足 `<= 7`。
- 建议：把条件改为 `<= 9`（与当前单次删牌能力匹配），或增加至少 3 次可获得删牌的节点/NPC 分支，或允许初始牌组随进度缩减。修改后在 CoreSelfTest 中校验该阈值与全流程最小可达牌组数。

### 3. 中：数值曲线在 Boss 层断层，机器人测试显示花园守响者与终局 Boss 明显偏硬

- 位置：`Assets/Scripts/Core/ContentDatabase.cs:606-610`（花园守响者）、`Assets/Scripts/Core/ContentDatabase.cs:620-625`（钟楼守响者）、`Assets/Scripts/Core/BattleState.cs:368-378`（Boss 狂响）。
- 数据：1000 局官方 harness 胜率 `7.0%`；2000 局分层样本中，前两层普通/Boss 战均无阵亡，`Floor 3` 一次淘汰 36.6%，最终层淘汰 85.3% 的到达者。
- 解读：机器人是贪心策略（条件增伤牌也按满额计分），不代表高手胜率，但“无失败直到 Boss，随后在花园守响者与终局 Boss 集中死亡”强烈说明难度断点来自 Boss 数值/狂响与玩家在 3 战前可获得的构筑资源不匹配，而不是普通战斗。
- 建议：优先下调花园守响者 `盛放 6×3` 或狂响后的多段增幅，并复核终局 Boss 的 104 生命、三连击与狂响叠加；或提高前两场战斗的构筑成长。调整后重跑 2000 局并观察分层阵亡率，而不是只看总胜率。

### 4. 中：当前流程始终只有 1 个敌人，导致 `弧刃` 严格弱于初始 `墨刃`

- 位置：运行期只构造单个敌人：`Assets/Scripts/Game/ResonanceGame.cs:686-692`；卡牌定义：`Assets/Scripts/Core/ContentDatabase.cs:276-282`、`Assets/Scripts/Core/ContentDatabase.cs:116-130`。
- 问题：`弧刃` 是 1 费普通牌，单选目标实际伤害为 4（升级 6）；初始牌 `墨刃` 同样 1 费却造成 6（升级 9），且 `墨刃` 全程在牌组中。只要没有多敌人战斗，`弧刃` 在奖励池里是严格劣解，还会被按普通牌权重 6.5 稀释奖励。
- 相关支配：同为普通、0 费、消耗的 `铜芯蓄能`（获得 1 共鸣并抽 1）也严格优于基础版 `余响共振`（只获得 1 共鸣），见 `ContentDatabase.cs:303-310` 与 `431-438`。
- 建议：要么加入至少一场 2 敌人遭遇来让 AoE 与“所有敌人”文案成立，要么把 `弧刃` 改为单体/提高伤害；同时给 `余响共振` 与 `铜芯蓄能` 做费用、抽牌或稀有度区分。

### 5. 中：能力牌没有离场或独立能力区，可反复洗回牌库叠加力量

- 位置：`Assets/Scripts/Core/BattleState.cs:199-208`、`Assets/Scripts/Core/ContentDatabase.cs:313-319`、`368-374`、`460-466`。
- 原因：`CardType.Power` 在战斗逻辑中没有任何特殊处理，只有显式 `Exhaust` 才进入消耗堆。`旧日刻痕`、`钟芯律动`、`炉心过载` 的 `Exhaust` 均为 `false`，打出后进入弃牌堆，下次洗牌可再次打出。
- 复现：单场中把 `旧日刻痕` 打出两次，力量从 0 变为 4，弃牌堆 1 张、消耗堆 0 张。长线 Boss 战中三张能力牌都能每次循环重复叠加，`炉心过载` 每次仅以 4 生命换 3/4 力量。
- 影响：短线影响小，但牌组越精简、战斗越长，力量成长越接近无上限，容易压过其他流派；同时又与“能力”牌的常规预期不一致。
- 建议：给所有 `CardType.Power` 增加统一规则（打出后消耗或进入能力区不再洗回），或明确将其改名为可重复技能并相应降低数值。若加入统一能力离场规则，补一个“第二次洗牌不会再次抽到该能力牌”的自测。

### 6. 低：“触碰残影”实际额外回复 20 生命，但选项与结果文案都未说明

- 位置：`Assets/Scripts/Core/NarrativeDatabase.cs:149`、`Assets/Scripts/Core/RunGenerator.cs:310-319`。
- 问题：选项提示只写“失去 6 点生命，生命上限 +20，并随机升级一张牌”；实际执行还包含 `run.Hp += 20`，结果文案也没有写回复 20。
- 复现：在 `Hp=1/80` 时选择该选项，最终变为 `20/100` 且 `Success=true`；在 `80/80` 时则变为 `94/100`，与提示的直觉结果明显不同。
- 建议：按设计意图把提示和结果补成“失去 6 点生命，生命上限 +20 并回复 20 点生命”；若不希望回复，则删除 `run.Hp += 20` 并重新定义低血量死亡处理。

### 7. 低：自测与模拟器会掩盖部分规则问题

- `CoreSelfTest.cs:148-178` 只检查每张牌“能被 PlayCard 调用”，不校验伤害、状态持续时间、格挡是否保留、消耗统计或成就可达性；且卡牌隔离测试在 `CoreSelfTest.cs:162` 人为构造了两个敌人，正好掩盖了运行期单敌人导致 `弧刃` 过弱的问题。
- `Tools/SimulationHarness.cs:100-153` 使用 100 回合上限，但循环结束后只判断 `Defeat`，其余状态都按胜利计数。本次 2000 局没有触发超时（stalls=0），因此现有统计不受影响；但未来若出现死循环会被错误算作胜利。
- 建议：对两个新增效果、易伤/虚弱时序、能力牌离场、成就最小牌组、NPC 边界血量增加精确断言；模拟器在 `Phase != Victory && Phase != Defeat` 时单独计为 `stalled` 并失败退出。

## 已确认正常的部分

- 29 张牌、12 个敌人、8 层路线数据完整；每张牌基础/升级形态都能成功打出。
- 已修复项复核：`LoseHp` 现在绕过格挡（`80` 生命、`5` 格挡打 `炉心过载` 后为 `76` 生命且格挡仍为 `5`）；`MapNodeOption.EventKey` 已固定 NPC，修改 `RunState.Seed` 后再准备节点仍进入同一 NPC。
- 条件伤害与格挡反击：`钟摆反击` 在 10 格挡时造成 12 伤害且保留 10 格挡；`裂响` 对易伤目标按 `(5+6)*1.5` 结算 16；`压制回声` 对虚弱目标结算 11；`DamageEqualToBlock` 不消耗格挡。
- 抽牌与消耗：`记忆结` 抽 2 并累计 1 张消耗牌；`铜芯蓄能` 正确回能、抽牌并消耗；`DrawCards` 洗回弃牌堆时不会抽回正在结算中的牌，手牌上限 10 生效。所有 0 费抽牌/回能牌均带消耗，2000 局未发现死循环。
- 虚弱时序：敌方虚弱在其行动后递减、玩家虚弱在玩家回合结束后递减，与“持续对应阵营 N 个回合”的当前定义一致；玩家施加给敌人的易伤也覆盖当前与下一玩家回合。
- 自动结束判定核心：`HasPlayableCard` 在能量不足时返回 false、能量足够时返回 true，回合开始会把能量补满；`ResonanceGame` 在出牌协程后据此调用 `BeginEnemyTurn`。本次未在 Unity 内交互验证协程表现。
- 8 位 NPC：每区 2 位，`GetEventNpc` 确定性哈希不消费 `RunState.Rng()`；20,000 个种子下四区两位 NPC 分布均约 50/50；16 个选项全部可解析且重复调用被 `SafeResolved` 阻止；`garden_gamble` 10,000 次成功率为 50.01%。
- 成就基础机制：12 个 ID 唯一，全解锁掩码 `4095`，8 位 NPC 掩码 `255`，`TryUnlock` / `MarkNpcSeen` 幂等；`PlayerPrefs` 的加载与保存键一一对应；成就 Toast 已改为队列，不再互相覆盖。除 `thin_box` 外其余成就在代码路径上均可达。
- 剧情映射：`Floor 0..7` 与八页标题、旁白、`BossPage` 一一对应；奇数 Boss 层都有 `BossLine`，偶数普通层都有 `BattleLine`，`SyncStory` 与战斗开场读取同一 `Floor`。
