# 3D 演武场 · 武器编织规则

配置位于 `Assets/Resources/DojoRules/`，运行时代码位于 `Assets/Scripts/Dojo3D/`。同格放入的词条由 `DojoPlan` 合成一招，相邻格之间由 `DojoChain` 和 `MoonDojo` 处理衔接。改动一处时先确认是哪一层。

| 要改的内容 | 配置文件 | 入口 |
| --- | --- | --- |
| 页签、名称、说明、攻击标记和元素映射 | [Terms.json](../../Assets/Resources/DojoRules/Terms.json) | `DojoTerms` |
| 同格配方、余量增伤、元素选择、剑气形状 | [Katana.json](../../Assets/Resources/DojoRules/Katana.json) | `DojoWeaponRules`、`DojoPlan` |
| 前后摇、收刀和居合派生 | [KatanaTransitions.json](../../Assets/Resources/DojoRules/KatanaTransitions.json) | `DojoTransitionRules` |
| 模型、动画包、挂点、命中区域、攻击位移与音效 | [KatanaKit.json](../../Assets/Resources/DojoRules/KatanaKit.json) | `DojoWeaponKit`、`MoonDojoEquipment` |

## 在编辑器试用

选中挂有 `MoonDojo` 的相机，将武器 JSON 拖入 **Weapon Rules**。留空用太刀。进入 Play 后也可更换资源，打开组件菜单，选择 **应用武器规则**。这会重新解析四栏并清空待触发的输入，已经发出的剑气保留旧效果。无效配置会报告错误并保留现有规则。改动全局词条目录后请重新进入 Play。

## 接入一份武器配置

1. 复制主表，修改 `id`。主表的 `kit` 指向模型、判定和音效配置，`transitions` 指向衔接表，均为相对 Resources 的路径，不带扩展名。可以共用任意一张表。旧配置没有 `kit` 时兼容使用 `DojoRules/KatanaKit`。
2. 复用原动作时不必重新烘焙。主表可写 `"clips":[{"action":"slash","clip":"reverse{rank}"}]` 重定向基础攻击。优先级为配方指定片段、基础动作映射、原有等级命名。双攻击另用 `pairs[].template`，支持 `{action}`、`{rank}`，外层移动模板再用 `{pair}`。衔接与特效按实际片段中的动作键查找。
3. 新模型放在 `Resources/Dojo3D/`，规则放在 `Resources/DojoRules/`，共用音效放在 `Resources/Moonwell/Audio/`。安卓构建从规则目录中带有 `rig` 的 JSON 收集音效依赖。修改资源清单后用空的隔离目录检查打包内容。
4. 通过相机的 **Weapon Rules** 或 `EquipWeapon(TextAsset)` 装配主表。只换参数可沿用骨架。改变模型、动画包、挂点、刀尖或材质时须在地面待机或移动中切换。旧模型和四栏在新资源验证通过后才会被替换。初始绑定失败会报告错误并使用默认太刀。回归用例见 [DojoRuleChecks](../../Assets/Scripts/Dojo3D/DojoRuleChecks.cs)。

### 模型和动画

`rig.model` 是现有 305 格式的角色、武器网格与基础动画，`rig.packs` 是可选的 306 动画包列表。附加包要求骨骼名称、数量和顺序一致，片段名不得重复。`edge` 为武器骨骼名，`tip` 是相对该骨骼的局部尖端坐标。`shader` 需随包提供，受击闪色使用 `_Hurt`。目前每个角色采样一条武器刃线，元素姿态沿用已有骨骼命名。待机、跑动、受击、完美格挡、空中跳跃和连续闪避保留 `idle/run/miss/perfect/airJump/dashLink` 系统片段。骨架数据与动作烘焙入口见 [Bake.cjs](../../tools/Dojo3D/Bake.cjs)。

### 每招的判定与表现

`attacks` 按实际片段 ID、动作键、`default` 的顺序取第一条匹配记录。每行是完整定义，不与上一层合并。例如只改六级横斩，可以新增一行：

```json
{"key":"slash6","fan":[180],"beats":[{"beat":2,"angle":360}],"damage":1.1,"travel":0.9,"fx":"slash","sound":"spin"}
```

| 字段 | 作用 |
| --- | --- |
| `fan`、`offset`、`lastFan` | 扇形角度可填一档或六档，省略沿用片段。0 表示无扇形。偏转角按度数计算。lastFan 只在最后一击打开扇形。 |
| `beats` | 从第 1 击开始计数。可用 `from` 限制最低等级，`onward` 包含后续击。按先后顺序取第一条匹配。 |
| `lane` | 可叠加直线判定。thrust 为突刺，blade 用片段宽度，sweep 额外覆盖移动路径，path 沿起点到终点判定。 |
| `damage`、`travel`、`reach`、`radial`、`center` | 前两者按倍数调整伤害、攻击根位移，默认 1。reach 是基础距离系数，常规乘片段 reach（最低 1），radial 则乘 radius。center 为吸附与普通剑气投影的前向距离。数值留空或 0 均使用默认值。 |
| `heavy`、`upper`、`down`、`landing` | 强制重击反馈、击飞、下砸、跳攻末击震地。三级及以上仍有默认重击反馈。 |
| `release`、`flightRank` | return 回身，dive 俯冲，hover 滞空收势。flightRank 指定飞行特效开始等级。 |
| `fx`、`sound`、`invert`、`descending`、`tip`、`point` | 复用已有挥砍和命中特效键、音效别名、刀压反向或下落、刃尖投影、突刺落点表现。音效别名由 `sounds` 的 cue 与 path 绑定。 |

配置能组合现有行为。全新的判定形状、根运动算法、骨骼姿态或表现仍需实现对应算法或制作素材。配方本身不生成动画。

## 同格如何选招

太刀的 `pairs` 先用首个攻击向下找第一个可配对的攻击。每条配方有唯一的小写字母开头的 ID（太刀用 `b数字`）和两个不同的攻击 `left`、`right`。输入顺序可逆，同份时优先 `left`。主导动作消耗其全部份数并决定节拍，另一种消耗一份决定刀路。双攻击的动画名按编号、主导动作首字母大写和等级拼接，例如 `b2Reverse6`。配置新组合时需同时提供两种主导、每种六档的片段，并同步命中形状和衔接键。带移动时根据主导攻击匹配移动配方，保留 `Plan.Pair` 和 `slot.Fused`。失效的跳跃移除后重新解析，不改存档原始行。

- 以闪避＋逆横斩 ×6＋下劈为例，旧存档投影仍为 `FR`，编译后的 `RecipeId` 是 `dash-b2`，实际播放 `Fb2Reverse6`。单攻模板 `FR{rank}` 区分六档，双攻模板 `F{pair}` 在地面双攻片段前加移动前缀。跳攻对应 `J`。同一组合的两种主导都应提供模板。
- `slot.RankedMotion` 表示应按每刀结算。旧武器只提供未分级位移片段时保留单刀倍率兼容。带移动的片段按 `motion` 区分滑步与跳攻，`landing` 记录跳攻触地秒数，`cuts[].yaw` 只改变这一刀的攻击朝向。通用剑气取末刀方向，专属滑行剑气跟随真实起止点。
- 位移烘焙使用相同的骨骼序和地面攻击采样。更新 `tools/Dojo3D/source/katana-jumps.js` 或 `katana-slides.js` 后运行 `npm run bake`。每个攻击只能有一条移动路径，最后一刀结束与落地均不得晚于 `join`。

其余配方按下列规则匹配。

1. `needs` 按份数匹配，重复写同一 ID 表示需要多份，每种最多 6 份。`result` 的主动作和移动动作都要在需求里。例如 `JD` 是跳跃加下劈，映射见 `DojoMotion`。
2. 太刀开启 `preferFirstAction`。格内有攻击时，只考虑主动作等于首个攻击的配方。按需求总份数从多到少选，再比 `priority`（0～99，大优先）。同分先选最早凑齐的配方，再比首个需求行，最后按配置顺序。关闭该开关后取消首攻限制，同分直接按配置顺序。
3. 无匹配时取首个攻击，否则取首个基础动作。仅有修饰或元素的格子暂不出招。

`DojoSlot.Plan` 缓存编译结果。用 `slot.Plan.RecipeId` 看命中哪条配方，用 `slot.Plan.Use("slash")` 查分配。每行的 `Skill`（招式消耗）、`Effect`（生效修饰或元素）、`Power`（转为威力的多余攻击）、`Reserve`（保留待用）之和等于投入份数。

- 默认主动作按全部投入份数定级。`fixedRank` 为 1～6 时固定招式等级，主攻击只扣配方需要的份数。融合的移动部分按实际移动份数定级。攻击的威力倍率为 `1 + damageBonus + Power 总份数 × powerPerSpare`，后两项系数均非负。太刀的 `powerPerSpare` 为 0，多余攻击留作备选。
- `ordered` 保留格内元素顺序和原有反应。`dominant` 只附着投入最多的一种元素，同份数按 `elementOrder` 从前往后取，四元素必须各列一次。元素按原始投入判定，已计入配方的元素也参与附着，不重复记入分配。
- `grantWave` 额外给予 0～6 份剑气。多个修饰指向同一效果时共享 6 份上限，先算配方赠送，再按行顺序分配。`waves` 按动作键选择 `shape` 和正数 `size`，必须有 `default`。形状名与 `DojoWave` 枚举一致。

## 配置剑气

`waveRoutes` 可选。按实际出招的 `action` 和 `motion` 精确匹配，空值代表非位移攻击。同一套武器里，出招组合和路线编号都不能重复。留空时继续使用 `waves` 的四种基础形状。带滑步或跳跃的双攻不会误用地面的 B 路线，成招的居合直接查 `iai…` 键。

```json
{
  "waveRoutes": [
    {"action":"reverse","route":"A2"},
    {"action":"reverse","motion":"dash","route":"F2"},
    {"action":"iaiReturn","route":"I3"}
  ]
}
```

- 从 `MoonDojo` 的一次实际出招建立 `DojoWaveCast`，冻结方向，在收势或切招前记录实际终点。多段共用它，延迟出波保留当次的武器、元素和落点。
- `DojoSwordWaves` 处理首尾刀或末刀、落脚时机与预警。每次出招只计算一次剑气命中名单，回程可打中新进入的目标。追加伤害不会再次发波。
- `DojoGroundWaves`、`DojoMotionWaves` 只计算世界坐标线段。扩展路线时在 `DojoWaveRoute`、几何分发和武器配置登记。新增轨迹沿用 `DojoWaveFrame.VisibleFrom` 统一裁切、`Touches` 判定与 `DojoElementFX` 绘制。警告段一律没有伤害，`shadow` 只增加地面投影。
- 用 `-dojo3dWavesOnly` 检查 36 条动作路线的六档剑气、回程、预设、遮挡、木桩和月卫。设计表见 [太刀剑气](KatanaBuild-v1.md#04--剑气由刀尖走出的路径决定)。

## 配置元素招式

武器配置的 `elementArts` 是可选表。以下是跃劈条目的写法，需配合这把武器的 `waveRoutes` 跃劈路线。

```json
{
  "elementArts": [
    {"action":"cleave","motion":"jump","element":"thunder","art":"Cross","fusion":true}
  ]
}
```

- 解析器用实际播放的动作键和移动方式查表。每组只能有一项，居合使用拔刀后的键。表中指定的元素须在附着里至少有两份。附着行序不会因选择专属动作发生变化。
- `DojoArtPose` 以每个原生刀段的命中、收势时间为关键点，先给躯干、头部、肩臂和手腕叠加姿态，再混入前招捕获的姿势。保留移动曲线、原始命中帧和武器挂点。御剑时保持承重手臂固定。
- `DojoElementAreas` 从最后一击展开局部攻击，跃刺冰扇等到落地。局部攻击避开本招已命中的近身目标。延迟攻击读原快照，额外命中共用剑气记录。
- `fusion` 仅对 `DojoArtSpec.Supports` 列出的八种轨迹开放。满足条件时 `DojoElementWaves` 接管主刃、回程与合拢，跳过普通剑气和局部攻击。几何仍统一裁切，火星、冰齿装饰和聚能提示不单独计伤。
- 新增派生时在 `DojoArtPose` 和轨迹生成器中添加对应分支，再绑定武器、补预设。用 `-dojo3dArtsOnly` 比较施放前后的骨架、移动和刀尖，并实测四页预设、衔接与反应。

## 独立试验配置

新建 `Assets/Resources/DojoRules/PracticeBlade.json` 可复用太刀动作和时序，只测试一条配方。此例不会继承太刀其他配方。

```json
{
  "id": "practice-blade",
  "transitions": "DojoRules/KatanaTransitions",
  "preferFirstAction": true,
  "elementPolicy": "dominant",
  "elementOrder": ["fire", "frost", "thunder", "wind"],
  "powerPerSpare": 0.05,
  "ranked": ["slash", "reverse", "rise", "cleave", "thrust"],
  "waves": [{"action":"default", "shape":"Arc", "size":1.48}],
  "recipes": [
    {"id":"ember-cut", "needs":["slash","slash","fire"],
     "result":"slash", "fixedRank":3, "damageBonus":0.10, "grantWave":1}
  ]
}
```

运行中的场景可通过 `moonDojo.EquipWeapon(textAsset)` 应用配置，传 `null` 恢复太刀。也可在同一运行时程序集的装备逻辑中绑定，路径相对 `Resources`，不带扩展名。

```csharp
var rules = DojoWeaponRules.Load("DojoRules/PracticeBlade");
loadout.Equip(rules, actor);
```

用横斩 ×4、火焰 ×1、寒霜 ×1 测试。应播放 `slash3`，横斩两份进招式、两份进威力，倍率 1.20，额外一份剑气。火焰虽被配方消耗，仍在同份数时胜出。改成寒霜 ×2 后应附着寒霜。

`Equip` 重新解析四个按键栏，传入角色可先检查动画。切回默认用 `loadout.Equip(DojoWeaponRules.Default, actor)`。兼容 v1、v2、v3 存档，规则对象和编译缓存不写入存档。读档后由外部装备系统重新绑定，未绑定时使用太刀。若移除自定义修饰，存档中的对应行会标为缺失并保留原有份数，恢复相同 ID 后可再次生效。

## 调整连段

- `tiers` 为从 1 起严格递增的等级门槛，最高 6。太刀的 `[1,3,6]` 对应 1～2、3～5、6 级。分档数组可填一个通用值，或每档一个非负值。
- `b2` 反斜切和 `b3` 挑弧可双向衔接。`-dojo3dTempoOnly` 验证两种顺序、收刀接横斩与两种居合的首刀时间，并测量扩大前后的刀压与剑气宽度。
- `links` 按动画的 `from`、`to` 键匹配。地面攻击未列出的组合等完整收招，`lead:[0]` 可提前衔接但保留下招前摇，正值按下招档位跳过部分前摇（秒）。上招档位的 `recoveryScale` 调整收益，晚于衔接点加 `fadeDelay` 后逐渐衰减，首段命中前保留 `blend`。移动衔接另由 `mobile`、`mobileLead` 和 `mobileLimit` 控制。进入位移攻击时只压缩首刀前的准备时间，保留完整起跳和切入路径。
- 显式蓄力时，`seats` 按上招及其档位覆盖收刀秒数，缺项沿用动画值。实际时长为 `max(chargeMinimum, 收刀秒数 × (1 − (蓄力等级 − 1) × chargeReduction)) + chargeTail`。`chargeHold` 控制完成后的等待时间。`chargeReset` 控制非居合后续动作和超时收势的回正时间，默认 0.28 秒。普通攻击保留输入且只推进一次格子，主动闪避可以打断回正。`finishBeforeCharge` 列出的动作先完成收势再允许蓄力。
- `draws` 将蓄力后的逆横斩、上挑映射到 `iaiWide`、`iaiUp`，`clip`、`slide`、`air` 分别对应地面、滑步和空中收刀，片段名追加下招等级。移动出口可省略，未定义时下一格执行原动作。`drawDamage` 必须按六个蓄力等级逐一给出正倍率。无居合的时序可以省略 `draws` 和 `seats`。

## 扩展与验证

- 保留现有 20 个 ID 及其分组，名称与 ID 各自唯一。ID 不能含空白，也不能用 `empty` 或以 J、F 开头的两字符融合代号。`action`、`modifier`、`element` 三页各 1～9 项。新增修饰需填 `id`、`name`、`caption`、`help`、`effect`。`effect` 可复用 `Wave`、`Expand`、`Poise`、`Pull`、`Delay`、`Sunder`、`Multi`，或填 `RecipeOnly` 仅参与配方。`DojoTerms.EffectOf(id)` 查询效果，`DojoTerms.Actions` 枚举基础动作 ID。
- 全新效果须补齐分配、战斗结算与表现。新武器可复用已有动作，独立骨架和新动画仍需制作并接入。分级动画按 `ranked` 拼接等级，配方也可用 `clip` 指定已有片段或含 `{rank}` 的模板。
- 分别用 `DojoTerms.Validate(json)`、`DojoTransitionRules.FromJson(json)`、`DojoWeaponRules.FromJson(json)` 检查配置。武器解析仍会加载其 `transitions` 资源。用 `rules.ValidateClips(actor.Contains)` 核对分级和配方片段，另实测衔接键、居合及命中时机。
- Unity 菜单 `RogueLike25D → Open Moonwell Dojo 3D` 打开场景，重新进入 Play。测试同格调序、横斩接横斩与逆横斩的差异、三种收刀姿势的六个居合出口、切换规则后行序和份数是否保留。
- 自动回归可通过 Unity 的 `-batchmode -quit -executeMethod Moonwell.Dojo3D.Editor.Dojo3DVerification.Build` 生成测试程序。运行 `Build\DojoCheck\DojoCheck.exe -batchmode -dojo3dVerify -logFile DojoCheck.log`，检查退出码 0 和日志 `[DojoSmoke] OK`。该入口调用 `DojoWeaveCheck.Run()`，另加 `-dojo3dFusionOnly` 单跑双攻击及居合专项，或 `-dojo3dMobilityOnly` 单跑位移融合。新增配置仍需补充对应断言。
