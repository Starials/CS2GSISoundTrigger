# CS2 GSI Sound Trigger — 游戏事件说明

## 回合事件

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `RoundStarted` | 回合开始 | 新一回合正式开始，冻结时间结束后触发 |
| `RoundConcluded` | 回合结束 | 回合分出胜负时触发（CT/T 胜利、炸弹爆炸/拆除等） |
| `FreezetimeStarted` | 冻结时间开始 | 回合开始前的装备购买阶段开始（无法移动） |
| `FreezetimeOver` | 冻结时间结束 | 装备购买阶段结束，开始可以移动战斗 |

## 地图/阶段事件

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `WarmupStarted` | 热身开始 | 进入服务器后的热身阶段开始 |
| `WarmupOver` | 热身结束 | 热身阶段结束，准备进入正式比赛 |
| `MatchStarted` | 比赛开始 | 正式比赛开始（热身结束后） |
| `Gameover` | 游戏结束 | 整场比赛结束，进入结算画面 |
| `IntermissionStarted` | 中场休息开始 | 竞技模式半场换边时触发 |
| `IntermissionOver` | 中场休息结束 | 半场休息结束，下半场开始 |

## 暂停/暂停时间

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `PauseStarted` | 暂停开始 | 队伍叫出战术暂停 |
| `PauseOver` | 暂停结束 | 战术暂停结束，比赛继续 |
| `TimeoutStarted` | 技术暂停开始 | 技术暂停（教练暂停）开始 |
| `TimeoutOver` | 技术暂停结束 | 技术暂停结束，比赛继续 |

## 炸弹事件

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `BombPlanted` | 炸弹已安放 | T 方成功安放 C4 炸弹 |
| `BombPlanting` | 正在安放炸弹 | T 方开始安放 C4（按住 E 键过程中） |
| `BombDefused` | 炸弹已拆除 | CT 方成功拆除 C4 |
| `BombDefusing` | 正在拆除炸弹 | CT 方开始拆除 C4（按住 E 键过程中） |
| `BombExploded` | 炸弹已爆炸 | C4 倒计时归零爆炸，T 方获胜 |
| `BombDropped` | 炸弹掉落 | 携带 C4 的玩家死亡或主动丢弃炸弹 |
| `BombPickedup` | 炸弹被拾起 | 玩家捡起掉落的 C4 |

## 击杀事件 — 通用

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `PlayerGotKill_Kill` | 任意击杀（通用） | 本局你击杀任意敌人（无论击杀数、是否爆头），始终触发 |
| `PlayerGotKill_Headshot` | 任意爆头击杀（通用） | 本局你爆头击杀任意敌人（无论击杀数），始终触发 |

> 💡 通用事件与连杀事件同时触发。例如本局第三杀时，会同时触发 `PlayerGotKill_Kill` + `PlayerGotKill_Kill_3`。

## 击杀事件 — 连杀分级

### 普通击杀（Kill）

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `PlayerGotKill_Kill_1` | 第一杀 | 本回合第 1 次击杀（任意敌人） |
| `PlayerGotKill_Kill_2` | 第二杀 | 本回合第 2 次击杀 |
| `PlayerGotKill_Kill_3` | 第三杀 | 本回合第 3 次击杀 |
| `PlayerGotKill_Kill_4` | 第四杀 | 本回合第 4 次击杀 |
| `PlayerGotKill_Kill_5` | 第五杀 | 本回合第 5 次击杀（ACE） |
| `PlayerGotKill_Kill_6` | 第六杀+ | 本回合第 6 次及以上击杀（极其罕见） |

### 爆头击杀（Headshot）

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `PlayerGotKill_Headshot_1` | 爆头第一杀 | 本回合第 1 次爆头击杀 |
| `PlayerGotKill_Headshot_2` | 爆头第二杀 | 本回合第 2 次爆头击杀 |
| `PlayerGotKill_Headshot_3` | 爆头第三杀 | 本回合第 3 次爆头击杀 |
| `PlayerGotKill_Headshot_4` | 爆头第四杀 | 本回合第 4 次爆头击杀 |
| `PlayerGotKill_Headshot_5` | 爆头第五杀 | 本回合第 5 次爆头击杀 |
| `PlayerGotKill_Headshot_6` | 爆头第六杀+ | 本回合第 6 次及以上爆头击杀 |

> 📌 连杀计数在以下情况重置为 0：回合开始、冻结时间开始、热身结束、玩家死亡。

## 其他玩家事件

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `PlayerDied` | 玩家死亡 | 你被击杀，进入死亡视角 |
| `PlayerTookDamage` | 受到伤害 | 你受到任何来源的伤害（含伤害量） |
| `PlayerHealthChanged` | 生命值变化 | 你的血量发生变化（受伤/治疗） |
| `PlayerActiveWeaponChanged` | 切换武器 | 你切换到不同武器（含切刀、切雷） |
| `PlayerWeaponsPickedUp` | 拾取武器 | 你从地上拾取了武器 |
| `PlayerMVPsChanged` | MVP 变化 | 你的 MVP 次数增加 |
| `PlayerMoneyAmountChanged` | 金钱变化 | 你的金钱数额变化（购买/奖励/失败补偿等） |
| `PlayerFlashAmountChanged` | 闪光弹致盲 | 被闪光弹闪到，致盲程度变化（0~255） |
| `PlayerBurningAmountChanged` | 火焰烧伤 | 被燃烧弹/火焰烧伤（0~255） |

## 队伍事件

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `TeamRoundVictory_2` | T 方胜利 | 恐怖分子（T）方赢得本回合 |
| `TeamRoundVictory_3` | CT 方胜利 | 反恐精英（CT）方赢得本回合 |
| `TeamRoundLoss_2` | T 方失败 | 恐怖分子（T）方输掉本回合 |
| `TeamRoundLoss_3` | CT 方失败 | 反恐精英（CT）方输掉本回合 |
| `TeamScoreChanged` | 队伍分数变化 | 任意队伍的比分发生变化 |

## 击杀信息（观战模式）

| 事件名 | 中文 | 触发时机 |
|--------|------|----------|
| `KillFeed_Headshot` | 爆头击杀提示 | 在观战/HLTV 模式下，任意玩家发生爆头击杀 |
| `KillFeed_Normal` | 普通击杀提示 | 在观战/HLTV 模式下，任意玩家发生普通击杀 |

> 📌 KillFeed 事件仅在观战模式或 HLTV 回放中可用，正常游戏时不触发。
