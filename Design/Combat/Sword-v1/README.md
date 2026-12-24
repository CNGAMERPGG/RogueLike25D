# 战士挥剑刀光 v1

在 `Assets/Scenes/GASDemo.unity` 运行。按住鼠标左键，角色按攻击间隔朝鼠标当前位置自动挥剑；松开后停止后续挥剑，已经发出的这一刀会完成。没有新增角色的攻击动作帧，刀光由独立的动态网格表现。

## 当前规则

* 暖白/淡金色的弧形刀光，左右交替横扫，每刀覆盖 110°。
* 每次出刀读取一次最新鼠标方向，挥动过程中保留该方向；连续攻击可以随鼠标转向。
* 无需选中敌人，空挥有效，普通挥剑不消耗能量。
* 伤害沿刀光扫过的扇形逐步检测，一次挥剑对同一敌人只结算一次；背后或范围之外的敌人不受伤。实体墙体会挡住伤害。
* 冷却沿用 GAS 的激活/标签门控。死亡、眩晕和冲刺期间不能开启挥剑，眩晕/死亡/冲刺也会结束正在显示的刀光。
* 松开鼠标、窗口失焦或鼠标位于 HUD 面板上时不自动出刀。恢复条件后，继续按住左键即可恢复攻击。

## 等级成长

| 等级 | 刀光攻击距离 | 攻击间隔 |
| --- | --- | --- |
| 1 | 2.10 米 | 0.55 秒 |
| 10 | 3.54 米 | 约 0.289 秒 |
| 20 | 5.14 米 | 约 0.190 秒 |

默认计算：距离 = `min(8, 2.1 + 0.16 × (Level - 1))`；间隔 = `max(0.12, 0.55 / (1 + 0.1 × (Level - 1)))`。等级范围为 1–100。参数集中在 `SwordCombat`，核心公式在独立 C# 类 `SwordAttackScaling`。

Level 来自 GAS 属性。后续经验升级系统只需修改该属性，不需要改动输入和刀光逻辑：

```csharp
player.GetComponent<RogueLike25D.GAS.SwordCombat>().SetLevel(newLevel);
// 或：player.Model.Attributes.SetBase("Level", newLevel);
```

新的距离与间隔从下一次出刀开始使用，已经提交的当前冷却保持原来的时间。暂未添加经验获取或正式升级流程。

试玩时按 **F1**，在右侧用 **Level - / Level + / Reset Lv.1** 比较不同等级。左上角显示当前等级、攻击距离与间隔。

## 文件

* `Assets/Scripts/GAS/Unity/SwordCombat.cs`：武器配置、等级读取、GAS 冷却参数、出刀事件。
* `SwordSlashEffect.cs`：刀光形状、淡出、逐帧扫掠、去重命中、遮挡及资源清理。
* `GASPlayerInput.cs`：持续按下状态和 HUD/焦点门控。
* `Assets/Shaders/SwordSlash.shader` 与 `Assets/Resources/Gameplay/SwordSlash.mat`：独立透明刀光材质，资源引用确保打包时保留 Shader。
* `Assets/Editor/GAS/SwordAssetUpgrade.cs`：迁移旧示例普攻配置并补充 Level 属性，保留已有资产 GUID。

基本攻击资产仍位于 `Abilities/Claw.asset`、内部 ID 仍是 `Claw`，显示名已改为 Sword Slash，执行类型为 SwordSlash。保留 ID 是为了兼容已有场景和引用；敌人的旧近战执行类型独立保留。

## 验证

核心测试覆盖成长公式、单调变化、数值上下限和升级后的冷却快照。`SwordRuntimeVerification` 用真实场景角色、GAS 冷却、逐帧长按输入入口、物理遮挡和渲染验证命中与表现。

独立试玩程序参数 `-sword-verify <输出目录>` 会运行这套检查，输出 `sword-result.json` 以及 1 级、10 级的实际引擎渲染图；正常试玩不会启动验证逻辑。
