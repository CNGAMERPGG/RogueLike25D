# RogueLike25D 能力系统

当前经验掉落、拾取、升级三选一和镜头说明见 [经验升级版本](../Progression/v1/README.md)。

这是项目内可运行的 GAS 风格单机能力框架。纯 C# 核心负责规则，Unity 组件负责输入、场景目标、投射物、位移和表现。数据通过 ScriptableObject 配置。

## 开始试玩

打开 `Assets/Scenes/GASDemo.unity` 并 Play。原有 RogueLike25D 场景在运行时也会自动安装示例系统。

| 输入 | 行为 |
| --- | --- |
| WASD / 方向键、Shift | 移动、奔跑 |
| 按住鼠标左键 | 朝鼠标方向连续挥剑，等级提高后刀光变长、间隔缩短 |
| Q | 火球，命中后附加可叠层灼烧 |
| 空格 | 朝鼠标方向冲刺，短暂无敌 |
| E | 治疗，有损失生命时可用 |
| R | 5 秒攻击/移速强化，并获得护盾 |
| T | 测试用生命/能量恢复和复活 |
| F1 | 查看属性、标签和生效中的效果 |

木色胶囊是训练目标，红色胶囊会追击。非玩家死亡后 6 秒恢复。敌人和技能表现目前是功能占位素材。

## 模块对应

| GAS 概念 | 本项目实现 | 职责 |
| --- | --- | --- |
| Ability System Component | `AbilitySystemComponent` / `AbilitySystem` | 每个角色的能力容器与独立时钟 |
| Attribute Set | `GameplayAttributeSet` / `AttributeSetAsset` | 基础值、当前值、上下限、变化通知 |
| Gameplay Tag | `GameplayTagContainer` / `GameplayTagCatalog` | 点分层级、引用计数、查询、状态门控 |
| Gameplay Ability | `GameplayAbilityDefinition` / `GameplayAbilityAsset` | 授予、条件、消耗、冷却、施法、取消 |
| Gameplay Effect / Spec | `GameplayEffectDefinition` / `GameplayEffectSpec` / `GameplayEffectAsset` | 即时、持续、无限、周期与叠层效果 |
| Active Gameplay Effect | `ActiveGameplayEffect` / `EffectHandle` | 独立生效实例、移除、剩余时间 |
| Ability Task | `AbilityTask` 及 Wait/Sequence | 等待时间、标签、游戏事件与异步取消 |
| Gameplay Cue / Event | `GameplayCue` / `GameplayEvent` | 表现消息与逻辑事件分别派发 |
| Execution Calculation | `DamageExecution` | 护甲、护盾、生命、免疫、伤害事件 |

架构参考：[Epic 的 GAS 概览](https://dev.epicgames.com/documentation/en-us/unreal-engine/understanding-the-unreal-engine-gameplay-ability-system)。本实现拥有独立 API 与规则，不是 UE 插件的逐项移植。

## 文件与依赖

* `Assets/Scripts/GAS/Core`：独立程序集 `RogueLike25D.GAS.Core`，不引用 Unity。
* `Assets/Scripts/GAS/Unity`：MonoBehaviour、数据资产类型、输入、HUD、战斗示例。
* `Assets/Editor/GAS`：示例数据和场景生成器、编译/打包验证入口。
* `Assets/Resources/Gameplay`：2 套属性、7 个能力（含敌人攻击和被动）、5 个效果、标签表与示例目录。
* `Assets/Scenes/GASDemo.unity`：独立战斗沙盒。原场景与四个人设均保留。
* `Design/GAS/Tests`：无网络、无 NuGet 依赖的核心测试，可使用本机 .NET 10 SDK 执行。

Unity 适配层使用现有 Input System、CharacterController 和 URP。运行时规则不依赖编辑器接口。

## 添加技能与效果

在 Project 中使用 Create → RogueLike25D → GAS 创建属性、能力或效果资产。将能力加入角色的 `AbilitySystemComponent.abilities`；示例玩家的配置来自 `DemoCatalog.playerAbilities`。运行前修改资产后重新 Play，核心定义会在 Initialize 时构建。

现成的 Unity 技能执行类型有挥剑刀光、近战、投射物、冲刺、治疗和自身效果。新逻辑可以通过 `GameplayAbilityDefinition.Execute` / `TaskFactory` 接入；Unity 示例的世界交互集中在 `AbilitySystemComponent.Execute`。数据资产不是保存运行时冷却或叠层的容器；两个角色使用同一个资产仍有独立状态。

```csharp
using RogueLike25D.GAS.Core;

var actor = new AbilitySystem("Soot");
actor.Attributes.Define("MaxHealth", 120);
actor.Attributes.Define("Health", 120, maximumAttribute: "MaxHealth");
actor.Attributes.Define("Energy", 100);

actor.Grant(new GameplayAbilityDefinition {
    Id = "Roar",
    Costs = new System.Collections.Generic.Dictionary<string, float> {{"Energy", 10}},
    CooldownSeconds = 3,
    CastSeconds = 0.2f,
    ActivationTags = new[] {"State.Casting"},
    Execute = context => context.Owner.RaiseCue("Cue.Roar", context.Owner, 1)
});

var result = actor.TryActivate("Roar"); // 统一返回失败原因，成功后一次性提交消耗/冷却
actor.Tick(0.2f);                       // 驱动等待任务、周期效果、到期移除
actor.Dispose();                       // 取消任务并移除效果与订阅
```

```csharp
var slow = new GameplayEffectDefinition {
    Id = "Effect.Slow",
    Duration = EffectDuration.Timed,
    DurationSeconds = 2,
    GrantedTags = new[] {"Debuff.Slow"},
    Modifiers = new[] {new GameplayModifier("MoveSpeed", ModifierOperation.Multiply, 0.7f)}
};
EffectHandle handle = target.ApplyEffect(slow, source);
target.RemoveEffect(handle); // 主动解除，否则到期自动还原
```

## 明确的运行规则

* 核心采用调用者提供的单线程时钟。Unity 每帧调用 Tick；关闭组件 autoTick 后可由服务器模拟或测试驱动。当前没有网络同步、客户端预测、回滚或存档实现。
* 标签按完整段匹配：`State.Stunned` 满足 `State`，不会满足 `State.Stun`。效果标签引用计数归各实例所有；松散标签通过 AddLooseTag / RemoveLooseTag 管理。TagCatalog 是编辑用清单，不强制拒绝自定义合法标签。
* 当前值为 `(Base + Add 总和) × Multiply 乘积`，再取最高优先级 Override；相同优先级取最近应用者。最后执行上下限。乘法规则是普通连乘，与 UE 的所有聚合细节并不相同。
* Health / Energy 等消耗资源使用 Base 表示剩余量；持续增益修改 MaxHealth / MaxEnergy 等容量，不要用持续 Add/Multiply 修改正在扣除的资源本身。临时容量过期会裁掉多余资源，避免藏血。
* 源属性、等级和 SetByCaller 在效果应用时捕获。叠层合并保留第一份数值快照；每层使用该数值。BySource 按来源区分，ByTarget 在目标上合并，Independent 各自独立。达到上限仍可按配置刷新时长。
* 周期效果会补齐粗帧间隔内的到点 tick，包含恰好在到期时刻的一次 tick。period 最小为 0.01 秒。非周期持续修正到期后会完整移除。
* 激活先校验标签、目标、全部资源，再提交费用和冷却。任务期间获得 Dead / Stunned 会取消。默认取消不退费，可在核心定义启用 RefundCostsOnCancel；冷却始终保留。执行委托抛错会释放任务/标签，但不能回滚已经发生的世界交互。
* 示例冲刺通过 CharacterController 与协程执行；冲刺标签/无敌随效果到期清理，死亡和眩晕中断位移。它不提供 UE 网络 Root Motion Task 的预测语义。
* 伤害计算护甲减伤 `100/(100+Armor)`，先扣 Shield 再扣 Health。周期灼烧是直接 Health modifier，因此不走护甲/护盾执行器。需要其他规则时显式换用执行计算。
* Health 为 0 自动添加 State.Dead 并取消能力；恢复生命后清理系统拥有的死亡标签。表现与规则通过 Cue / Event 解耦。
* WaitGameplayEventTask 在结束/取消时解除订阅；移除角色时 Dispose，避免跨场景残留。

## 验证与维护

核心测试在 `Design/GAS/Tests`：

```powershell
& 'E:\Unity\Editor\Data\DotNetSdk\dotnet.exe' run --project '.\Design\GAS\Tests\AbilitySystem.Tests.csproj' --configuration Release
```

测试项目直接编译 `Assets/Scripts/GAS/Core` 的真实源文件；离线 NuGet.Config 清空所有包源。覆盖标签边界、数值聚合、资源上限、叠层/刷新、周期补齐、快照、原子消耗、冷却、施法/取消、事件任务、被动触发、护盾、死亡恢复与重入。

`GASRuntimeVerification` 仅在独立程序参数含 `-gas-verify <输出目录>` 时运行，正常游戏不执行检查。它会真实激活技能、等待碰撞与时间经过，并导出 JSON 和截图。编辑器打包入口为 `RogueLike25D.Editor.ProjectVerification.Run`，建议在隔离的项目副本执行，避免影响正在编辑的场景。

编辑器菜单 Tools → RogueLike25D 可重建缺失的示例数据与创建示例场景；现有资产会保留，避免覆盖手工调参。运行时注册表在 SubsystemRegistration 清空，兼容关闭 Domain Reload 后再次 Play。

## 美术修正

`SourceSheetsClean` 与 `Resources/Characters/Soot/Clean` 为新的游戏用五视图切纸素材。保留角色造型和八方向动画，减少原画上的密集排线；PaperCutout 材质对轮廓裁切、内部实色绘制，关闭 AlphaToMask。旧版概念与动画素材继续保留。Game 视图应使用 1× 比例查看。

这版重点是可继续开发的单机战斗基础。背包、装备、技能树、联机预测、保存加载和最终战斗特效尚未包含。


## 战士普攻更新

左键已改为持续按下自动挥剑。按 F1 后使用右侧 XP +20 / XP +100 按钮测试经验升级，左上角显示当前等级、距离和攻击间隔。详细规则与参数见 [刀光说明](../Combat/Iaido-v1/README.md)，验证记录见该目录 Verification。普通挥剑不消耗能量。


当前普攻表现已更新为太刀拔刀式的直线闪光，整段同时结算，残光淡出不再次命中。按住左键持续攻击，Level 属性控制长度与间隔。详细说明见 [直线拔刀](../Combat/Iaido-v1/README.md)。


## 自动刷怪与主动斩击

当前正常流程由屏幕外补怪驱动，怪物随生存时间增强。新增 F 弧光斩并共享伤害、范围和频率强化；频率强化缩短主动冷却。见 [生存与弧光斩](../Survival/v1/README.md)。
