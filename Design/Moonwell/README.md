# 月泉神殿 · 兵刃大师

用 Unity 6000.7.1f1 打开 Assets/Scenes/Moonwell.unity，按 Play 直接进入第一关。默认均衡加点，装备玄潮大剑、剑气纵横和开刃。第一关首次行动前按 P 或点击「初始加点与配装」可以自由分配点数和选技能。直接移动或攻击会沿用当前方案。战斗中用 Esc → 重新配装 会从第一关重新开始。

从旧的 GASDemo 或 RogueLike25D 场景按 Play，编辑器也会临时进入 Moonwell，停止后保留之前的编辑场景。打包场景顺序为 Moonwell、GASDemo。按 Esc → 返回模式选择 可进入旧版剑士、枪手选择界面。

## 协作开发 · 查配置

纯 C# 目录位于 Assets/Scripts/GAS/Core/Moonwell。查询无需创建战局，示例可直接在引用 RogueLike25D.Moonwell 的代码中使用。

```csharp
var ring = SkillCatalog.Get(Skill.Frost);
var cooldown = ring.Cooldown;
var selectable = SkillCatalog.Starters(SkillKind.Active);
var secondHit = SkillCatalog.Get(Skill.Spear).Strikes[1];
```

- WarriorSkills.cs 配置主被动，WarriorWeapons.cs 配置武器和每一段连招。SkillCatalog.Get 返回只读定义，运行中的等级、冷却和蓄力仍属于各自玩家。开局资格 Starter 和掉落规则 Draft 各自独立，例如追血令可开局选择，第 7 关才进入抽卡池。
- 新增条目时在 BladeTypes.cs 的 Skill 末尾分配未使用的非负编号，不改变旧值。登记定义后，开局校验、配装、说明和抽卡读取相同数据。目录按编号排序，技能注册顺序不影响随机抽取。新武器仍需对应的动画和武器技实现。
- SkillDraft.cs 负责抽卡和近期去重，权重与已有技能协同限制由 DraftRule 声明。只使用战局提供的随机函数。等级上限和商店经济仍由 BladeRewards.cs 控制。
- 定向验证用 `dotnet run --project Design/Moonwell/Trial.csproj -- --catalog`。添加初始选项时同步核对预期顺序，UI 超出单页后自动分页。

## 协作开发 · 新增一个瞬发范围技能

从 [凝霜环](../../Assets/Scripts/GAS/Core/Moonwell/FrostRing.cs) 开始。此模板用于无需预选目标的瞬发技。蓄力、回斩、架刀和被动仍使用原流程。不要在技能里新建战局、读键盘或写冷却。

1. 在 Skill 末尾保留一个新编号，检查同伴使用的编号。复制 FrostRing.cs 并重命名，替换 Definition 和 Cast，避免复用凝霜环的事件来源。新技能默认不进开局菜单，如需开局可选，显式传入 starter: true。
2. 在 WarriorSkills.Register 添加一行 `entries.Add(新类名.Definition);`。基础战斗流程自动结算打断、冷却和战意。用 `cast.Rank` 读取等级，按目标顺序执行命中。控制只需 `actions.Freeze(target, seconds)`，命中、抗性、续期、死亡和破势由战斗适配层处理。
3. 用 [SpellActions.cs](../../Assets/Scripts/GAS/Core/Moonwell/SpellActions.cs) 中的接口传入所需操作。单独验证时可实现 ISpellActions 并记录调用，参考 [Program.cs](Program.cs) 中的 SpellProbe。仅需要施加控制的辅助函数只接收 IControlEffects。正式运行由 SessionSpellActions 对接权威战局。
4. 纯表现开发可直接调用 [FrostPresentation.DrawShell](../../Assets/Scripts/GAS/Unity/Moonwell/FrostPresentation.cs)，传入绘制画布、脚底屏幕位置、身高和剩余秒数，无需创建角色。音效与冰壳颜色也在该文件。新范围特效使用 Cue.Area 和 Source 路由，渲染与声音入口分别在 MoonwellWorld 和 MoonwellAudio。旧的 `"frost"` 事件已迁移到 `cue.Kind == Cue.Area && cue.Source == Skill.Frost`，通过 `cue.AsArea()` 读取中心、来源玩家和半径。
5. 运行 `dotnet run --project Design/Moonwell/Trial.csproj -- --frost` 检查示例。测试覆盖脱离战局的释放顺序、等级缩放、弹心与目标半径边界、遮挡、续冻、首领免控、冷却和碎冰。提交新增 Unity 文件时一并提交 .meta。

## 协作开发 · 接入伤害和元素反应

写瞬发技能时，只传施法者和目标编号。下面的示例对范围内的目标先破甲，再挂流血并打出雷击。感电、麻痹、跳电、抗性和击杀归属由现有规则处理。示例没有加入抽卡池。

```csharp
public static void Cast(SpellCast cast, ISpellActions actions)
{
    if (!(actions is IElementActions elements))
        throw new System.NotSupportedException("此技能需要 IElementActions");
    foreach (int target in actions.VisibleEnemies(cast.Origin, 135))
    {
        elements.Shred(target, 2f, .25f);
        elements.ApplyBleed(cast.Owner, target, cast.Rank);
        elements.Strike(cast.Owner, target, cast.MagicDamage * .4f);
    }
}
```

`Strike` 已包含一次雷伤。只有需要另加一段可暴击的法术伤害时才调用 `actions.SpellHit`。测试含元素的技能时让替身同时实现 `IElementActions`，原有凝霜环和替身可以照旧使用。

维护底层规则时，每场战斗共用一个 [CombatRules](../../Assets/Scripts/GAS/Core/Moonwell/CombatRules.cs)。参与者列表、随机数、视线判断和事件输出均由调用方提供。不要在表现层再结算命中。

| 要做的事情 | 入口 | 说明 |
| --- | --- | --- |
| 查询攻击或法伤 | `f.StatValue(Stat.Attack)`、`f.MagicDamage()` | 初始加点和祝福属性在 CombatAttributes |
| 预估伤害 | `DamageResolver.Calculate(f, e, amount)` | 只算增伤和易伤，不改血量，不掷暴击 |
| 结算主动命中 | `rules.Hits.Resolve(f, e, amount, HitKind.Blade)` | Blade 普攻、Backstab 强制背击、Wave 剑气、Spell 法术 |
| 结算流血、溅射等追加伤害 | `rules.Damage.Apply(f, e, amount)` | 不重复触发暴击、附魔和吸血，返回实际扣血量 |
| 更新状态 | `FighterBuffs`、`rules.Effects` | 玩家增益与敌人状态各自管理，战局已经每帧推进计时 |
| 玩家受击 | `rules.Vitals.Hurt(f, amount, direction)` | 统一处理格挡、护盾、延迟扣血和受击反馈 |

单独验证用 `dotnet run --project Design/Moonwell/Trial.csproj -- --combat`。参考 [CombatChecks.cs](CombatChecks.cs) 在不启动 Unity 的情况下检查随机数消耗、事件顺序和多人击杀归属。

## 协作开发 · 关卡、怪物与武器

下面的查询不需要启动 Unity 或创建 BladeSession。编号从 1 开始，`CreateEnemy` 的波内位置索引从 0 开始。

```csharp
var room = new RoomPlan(16);
var count = room.WaveSize(3);
var party = new[] { new Fighter { Id = 1, Hp = 5, Pos = Court.Shrine } };
var points = room.PlanSpawns(3, 42, party);
var enemy = room.CreateEnemy(3, 0, 100, points[0], party.Length);
var next = EnemyPatterns.Select(enemy, 90, allyAttacking: false, stillSeconds: 0, rainPending: false);
var tell = new EnemyProfile(enemy.Boss, enemy.Ranged, next).Tell;
var weapon = SkillCatalog.Get(Skill.Spear);
var artSeconds = weapon.Weapon.ArtDuration;
```

| 工作内容 | 修改位置 | 调用约定 |
| --- | --- | --- |
| 修改关卡和敌人配置 | [RoomPlan.cs](../../Assets/Scripts/GAS/Core/Moonwell/RoomPlan.cs) | 波数、密度、区域锚点、难度、敌人属性、技能奖励关和商店关。预览不消耗战斗随机数 |
| 控制刷怪和转场 | [RoomDirector.cs](../../Assets/Scripts/GAS/Core/Moonwell/RoomDirector.cs) | Start 立即生成首波。清场后 QueueNextWave 固定预警位置，TickArrival 倒计时结束才申请正式编号。敌人和子弹共用战局分配器 |
| 修改走位和决策 | [BladeTactics.cs](../../Assets/Scripts/GAS/Core/Moonwell/BladeTactics.cs) 中的 EnemyTactics | BeginRoom 重置位置记录与攻击名额。Tick 做决策，子弹和接触伤害完成后 Observe 读取当帧事件。保留跨关习惯，不读取玩家输入 |
| 修改怪物招式 | [EnemyPatterns.cs](../../Assets/Scripts/GAS/Core/Moonwell/EnemyPatterns.cs)、[EnemyProfile.cs](../../Assets/Scripts/GAS/Core/Moonwell/EnemyProfile.cs) | Select 只预览招式，执行时才推进连段。范围、蓄力和弹速由 EnemyProfile 提供。预警、躲避空间检查和命中在 EnemyAttacks，寻路在 CourtNavigation |
| 修改武器 | [WarriorWeapons.cs](../../Assets/Scripts/GAS/Core/Moonwell/WarriorWeapons.cs)、[WeaponBehavior.cs](../../Assets/Scripts/GAS/Core/Moonwell/WeaponBehavior.cs) | 每把武器在定义中绑定行为和连招，WeaponCombat 统一处理输入后的连招时序、碰撞和命中结算 |

### 新增武器行为

1. 仅修改普攻倍率、前后摇、距离或动作时，调整 WarriorWeapons 的 WeaponProfile。旋转类可复用 SpinWeapon，分别指定次数、间隔、半径、倍率和重量。
2. 新机制参考 [SpearWeapon.cs](../../Assets/Scripts/GAS/Core/Moonwell/SpearWeapon.cs)。继承 WeaponBehavior，在 Begin 中调用 `actions.ArtStrike`。只在武器技命中时执行的效果放在 OnArtHit。参数 winding 记录目标在命中前是否蓄力，damage 是目标实际损失的血量。战意规则可重写 ConsumeFury。
3. 在 WarriorWeapons 登记带行为的 SkillDefinition。目录中的行为实例由所有玩家共享，运行时计时和连段放在 Fighter。动作、图标和表现资源仍需要在 Unity 层接入。保持已有技能编号不变。
4. 使用 `dotnet run --project Design/Moonwell/Trial.csproj -- --modules`。可直接复制 [ModuleChecks.cs](ModuleChecks.cs) 的 RunWithoutSession，给 AI 和武器传入模拟对象，检查发弹、伤害、击退和冷却。

## 本地游戏

- 在前七项属性中自由分配 30 点，暴击几率与暴击伤害只能靠稀有祝福提高，单项 0～10，必须用完。左侧可清空或选预设。武器、主动、被动各带一件进入。悬浮看具体效果。
- WASD 或方向键移动，鼠标指向，按住左键普攻，右键武器技，E、R 主动，空格朝移动方向闪避（静止时朝鼠标）。拔刀斩和断潮拔刀均可按住蓄力，回浪势反击、逆鳞、换影斩可二次按键。Esc 暂停查看配装、重开或返回。M 切换全图。
- 满战意强化武器技。推荐玄潮大剑、剑气纵横、开刃，再找追血令和鸣雷附刃。E 和 R 同开后右键旋斩，每圈发射四道剑气，剑气继承流血、暴击和雷。对流血目标触发感电打断及跳电，派生攻击不递归触发剑气。首领免控，累积破势后承伤增加。
- 战场边界不变，莲池单独放大至 1.55 倍，灯柱和莲池阻挡剑气与弹道。第 1～6 关每关 3+3 只，第 7～9 关 3+4 只，第 10～12 关 4+4 只，第 13～15 关 3+3+3 只，第 16～19 关 3+3+4 只。清空当前波次后，地面提示下一波的位置，1.3 秒后进场。第 20 关单挑大型蟹卫首领。
- 均衡配装战斗移速 120，普攻出手期间按 68% 移动。每关开始时有 2 次闪避。每次闪避持续 0.29 秒，结束后可再次使用。每 1.25 秒依次回充一次，踏浪每层缩短 0.1 秒。消耗第二次不会重置正在进行的回充。绿色槽代表可用次数，金色槽显示回充进度。承受未抵消的碰撞伤害僵直 0.12 秒，其他伤害按半心、一心、一心半及以上分别僵直 0.18、0.26、0.32 秒，打断蓄力和旋转。清场后赶路加速。
- 清场后到中央祭坛按 F。每关保底获得 10 金，不自动回血。普通关在恢复两颗心与随机奖励间选一项，满血时治疗改为下关开场获得一颗护盾心，持续 12 秒。奖励有额外金币、技能或武器三选一、普通祝福。前五关三类概率为 40% / 15% / 45%，第六关起为 40% / 38% / 22%。从第六关起连续两关未出现技能选项时，下一关保底提供选牌机会。普通祝福全部达到当前上限时改发金币。
- 第 5、10、15、19 关直接技能或武器三选一。按 1 / 2 / 3 或点击卡片，有可升级的技能时首张保证一项已装备技能 +1。槽位满时可替换同类技能，原等级不保留。第 1、6、11、15 关起技能上限依次为 2、3、4、5 级，新技能最高比当期上限低一级。
- 每 3 关选完后额外进入月泉集市，第 15 关也照常开放。可购买多件祝福，优先避开最近两轮货架，在剩余选项中优先展示一件可升级的祝福。每次集市可花 10 金按 R 刷新一次，也可按当前等级支付 34 / 42 / 50 / 58 金，指定一项已装备技能升一级，每次集市限一次。按 X 跳过当前选择或离开集市，余款带入后续关卡。
- 第 9 关的集市开始有机会刷出稀有祝福。鹰眼每层提高 5 个百分点暴击率，蚀月每层提高 12 个百分点暴击伤害。两项各限 4 层，面板上限分别为 25% 与 198%。过关保留生命、战意、金币、祝福和配装并重置冷却。战败与通关均可重开。
- 剑气纵横发出固定宽度的青色弧刃，射程 256，宽度从 1 级约 64 增至 5 级约 88，沿途不扩张。同一轮旋斩的四道剑气对单个敌人只结算一次。拔刀斩可在开局配装或关后抽取。按住所在的 E 或 R 键，0.84 秒蓄满，松开时朝鼠标释放逐渐扩大的金色斩波，最多按住 1.5 秒。射程从 110 增至 268，满蓄力伤害为未蓄力的 2.45 倍，冷却 5.5 秒。断潮拔刀依旧是穿身位移和回斩。
- 敌人受击闪白，玩家闪红。像素数字合并同一时刻同一位置的连击伤害。暴击放大数字，震屏最短间隔 0.48 秒，单人慢动作最短间隔 1.4 秒。
- 当前仅兵刃大师，武器进阶依靠更换武器。27 个技能与 5 把武器的名称、描述和冷却见 WarriorSkills.cs 和 WarriorWeapons.cs。战斗素材和原声来自已选月泉神殿预览。

## v47 · 战斗状态与闪避

- 角色脚下两格对应两次空格闪避。青色为已储存，金色为当前回充进度，右边是向上取整到 0.1 秒的剩余时间。两次顺序恢复，受回充祝福影响。蓄力、连段和受击条独立排在下方。
- 敌人血条上方可并列显示血滴、雪花、金电、破盾、靶心与紫色裂纹。血滴底部短线表示流血层数。紫白落雷是电击，血色电弧是感电跳链，贴身短金弧只在麻痹期间出现。首领免疫控制，以抗性弧和破势刻度代替冰壳或麻痹。护盾、战意、逆鳞、锋回、迟伤等效果跟随持有者。
- 新职业在独立的 `internal sealed partial class MoonwellView` 分部类中实现 ClassMarks、ClassAura 和 ClassReaction。持续状态读取战斗快照，瞬发反应由战斗模拟发出 Cue，按 Tick 计时。当前不生成其余职业的反应，不改变伤害与控制判定。

## 五类武器与基础连招

v46 使用 5 套独立的角色连招，五个方向加水平镜像覆盖八向。动作的重心、步法、双手、武器、尾巴和围巾一起采样。角色每段攻击锁定表现朝向，伤害仍按瞄准向量精确判定。移动、武器技和主动技能保留现有逻辑。

模拟以每秒 60 帧推进。按段锁定起手时的攻速，缩短准备和收招，快速挥击与接触停顿保留固定帧数。大剑两段分别保留 4、5 帧出手与 4、5 帧停顿。战锤两段均保留 5 帧出手，停顿分别为 5、6 帧。极高攻速下会保留最短动作时间。停顿只影响这名角色的普攻姿势，其他角色和场景正常推进。重武器实际命中才有短促的镜头反馈，暴击震动优先。

基础攻速下大剑两段共 83 帧，战锤两段共 90 帧。攻速提高 35% 时分别为 61、67 帧，按连招时间边界取整。

按住左键连续攻击，单点也可以逐段衔接。每段锁定出手方向，前摇完成后判定一次。松键和受伤不会提前结束普攻。受伤仍扣血，保留僵直、轻微击退和闪红。最后 0.12 秒可提前输入下一段普攻。右键武器技、E、R 成功施放或空格闪避会立即打断普攻，清空预输入和连段。技能冷却中、缺少必要目标或处于受击僵直时，按技能键不会取消普攻。前摇取消不产生伤害，后摇取消保留已造成的伤害。结束后 0.42 秒未续接则回到首段。

格挡成功立即刷新触发格挡的技能冷却。回浪势架刀 0.85 秒，成功后 1.45 秒内再按优先穿身反击，反击不重新进入冷却。放弃反击则窗口结束后可直接再次架刀。落空仍触发短斩并保留正常冷却。闪避、护盾吸收和逆鳞减伤不算格挡。成功格挡会在来袭方向迸出金色火花与月弧，伴随金属交击声和“完美格挡”提示。单机顿帧 65 毫秒，期间缓存输入，镜头沿冲击方向轻震 0.16 秒。连续触发时声音、顿帧和震屏共用 0.24 秒保护间隔，HUD 保持稳定。

| 武器 | 连段 | 基础间隔（秒） | 每段攻击力倍率 | 每段范围 |
|---|---|---|---|---|
| 潮月双刃 | 左斩、右斩、快切、十字斩 | 0.23 / 0.21 / 0.19 / 0.32 | 57% / 55% / 51% / 87% | 48 / 49 / 52 / 55 |
| 鸣雷魔剑 | 横斩、反挑、雷刺 | 0.42 / 0.39 / 0.52 | 103% / 97% / 138% | 58 / 60 / 73 |
| 流星长枪 | 直刺、探枪、扫腿 | 0.45 / 0.43 / 0.56 | 116% / 118% / 142% | 84 / 91 / 72 |
| 玄潮大剑 | 斜劈、回旋横斩 | 0.64 / 0.74 | 166% / 202% | 70 / 76 |
| 祈潮战锤 | 横抡、震地 | 0.69 / 0.81 | 188% / 242% | 60 / 64 |

表中为攻击速度 100% 时的标称参数，实际间隔以动作帧数为准，未计附魔和被动。长枪直刺判定为窄直线，末段横扫打断敌人，右键贯穿推退并破甲。大锤末段在身前落点造成圆形冲击。首领免疫控制。按 P 可预览每种武器的首击参数和连段。

第 6 关起加入凝霜环、落星印、振军三项主动，饮露、先手、震荡三项被动，以及轻羽、引星、甲胄、滋养四种祝福。第 6～14 关抽到技能时优先提供一项中期新技能。新技能和武器连续两轮避重，已装备技能的 +1 保底单独轮换。

### 动作资源与回归检查

- 用已安装 Pillow 的 Python 运行 `python Design/Moonwell/GenerateCombos.py` 重新生成透明图集和裁切坐标。游戏直接加载已生成的文件。每套武器的关键帧参数须与 `WeaponProfile` 一致，启动时会核对。图集导入保留原始像素尺寸。
- 使用 `SootGAS.exe -moonwell-combo-check` 在 Windows 版自动演示五套连招后退出。日志中的 `MOON captures` 指出系统临时目录内 14 张命中截图的位置，成功标志为 `MOON PLAYER PASS`。完整关卡机器人仍仅在隔离工程运行。

## 心形生命与防御

- 默认 5 颗心，生命上限每点增加半颗，最多 10 颗。红心为生命，蓝心为临时护盾。战意在金条上显示。
- 碰撞、普通横扫、普通弹和扇射各扣半心。突刺、重扫和落弹各扣一心。首领普通攻击扣一心，突刺和落弹扣一颗半，环形震击扣两颗。
- 命中保护持续 0.8 秒，闪避和位移途中不会受到接触伤害。眩晕、被击飞或击退中的敌人不造成接触伤害，突刺期间独立判定。
- 防御按命中积累，满 100% 抵消下次半心。恢复按战斗时间积累，鸣雷魔剑重击按造成的伤害积累吸血，两者各自满 100% 恢复半心。逆鳞、迟伤诀和叩关的护盾同样以半心结算。

## 敌人决策

每波进场即开始索敌。进入战斗后，主机按目标距离、视线、队友、地形、近期战斗记录等条件为行动评分。每次选择后保持短暂行动间隔，预警出现后锁定方向或落点。突刺蓄力 0.55 秒，横扫 0.45 秒，重扫 0.85 秒。普通射击不画预警。多点落弹锁定地面，地形过窄时减少落点。多名敌人的预警重叠时会采样检查躲避路线。

| 关卡 | 近战 / 远程同时攻击上限 | 新增行为 |
|---|---|---|
| 1～3 | 1 / 1 | 追击、突刺、横扫、单发 |
| 4～6 | 2 / 1 | 侧移、侧翼绕行、后撤和多点落弹 |
| 7～9 | 2 / 1 | 预判、绕后、重扫、扇射和紧急后跳 |
| 10～12 | 2 / 2 | 保护远程、交叉射击、封锁退路 |
| 13～15 | 2 / 2 | 正面格挡反击、二段攻击、寻找掩体 |
| 16～19 | 3 / 2 | 佯攻、诱敌，根据惯用闪避方向、追击对象、普攻、剑气与旋转攻击调整决策 |

普通敌人生命从首关的 100% 逐步提高至 160%，移动速度从 100% 提高至 115%，伤害不随关数增长。决策间隔从 0.5 秒缩短到 0.18 秒。进攻名额按整队计算，三人波为两近战一远程，四人波为三近战一远程或两近战两远程。近期行为记录在模拟帧结束后更新，保留跨关习惯，清空房间内位移历史。

首领生命高于 70% 时以突刺、横扫、震击为主。降至 70% 后依次双突刺、弹幕、落弹。降至 35% 后佯攻接突刺、转身横扫、震击和预判落弹，完成后有 1.65 秒虚弱，额外承受 35% 伤害。

## 协作开发 · 表现层

战斗规则在 Assets/Scripts/GAS/Core/Moonwell，Unity 代码在 Assets/Scripts/GAS/Unity/Moonwell。场景仍挂 MoonwellGame。它负责绑定玩家、收发指令和调用各表现模块。绘制时使用脱离战局的快照，按钮通过 IMoonwellMenu 提交意图。

| 修改目标 | 从这里开始 |
| --- | --- |
| 键鼠映射、短按缓冲、格挡后再按 | [MoonwellInput.cs](../../Assets/Scripts/GAS/Unity/Moonwell/MoonwellInput.cs) |
| 界面布局、选择菜单、等待队友 | [MoonwellUi.cs](../../Assets/Scripts/GAS/Unity/Moonwell/MoonwellUi.cs) 和 MoonwellView。HUD、镜头和脚下闪避条均跟随本机编号 |
| 连招图集、动作帧和握点 | [MoonwellPoses.cs](../../Assets/Scripts/GAS/Unity/Moonwell/MoonwellPoses.cs)。MoonwellArsenal 负责武器绘制 |
| 伤害数字合并、特效寿命及去重 | [CueTimeline.cs](../../Assets/Scripts/GAS/Core/Moonwell/CueTimeline.cs)。同一 tick 的多个命中按攻击者与落点合并，不修改原始事件 |
| 场景、攻击和状态绘制 | MoonwellWorld、MoonwellEffects、MoonwellStatus。用 Cue.Owner 查施放者，不要假设画面中的动作属于本机 |
| 音效映射与同类声音限频 | [MoonwellAudio.cs](../../Assets/Scripts/GAS/Unity/Moonwell/MoonwellAudio.cs) |
| 镜头震动、格挡顿帧和暴击慢放 | [MoonwellImpact.cs](../../Assets/Scripts/GAS/Unity/Moonwell/MoonwellImpact.cs)。仅单机使用变速时钟 |

## 协作开发 · 联机接口

[MatchHost](../../Assets/Scripts/GAS/Core/Moonwell/MatchHost.cs) 提供进程内主机。[IMatchClient](../../Assets/Scripts/GAS/Core/Moonwell/MatchClient.cs) 是单个玩家的收发接口，只能提交输入、提交结算操作和取更新。示例可在 .NET 中直接运行。

```csharp
var host = new MatchHost(213);
host.Join(9, Blades.Balanced, Skill.Twins, Skill.Waves, Skill.Bleed);
host.Join(2, Blades.Balanced, Skill.Hammer, Skill.Parry, Skill.Bleed);
host.Begin();
var seat = host.Connect(9);
var feed = new MatchFeed(seat);
feed.Poll();
feed.Send(new Command { Player = feed.Owner, Tick = feed.State.Tick + 1, Buttons = Press.Attack });
host.Step();
feed.Poll();
var player = feed.Self;
```

1. 主机将已认证的连接映射到玩家编号 1～99，最多四人。由主机调用 Connect，绝不能用客户端包里的编号替换连接身份。Begin 后锁队。所有主机 API 在同一模拟线程调用，网络回调先入队。
2. 单机由 MoonwellGame 自己创建并驱动主机。外部接入时，在 Awake 后、首个完整快照可用时调用 `game.BindClient(seat)`。如果返回 false，原战局保留。绑定成功后由外部主机按每秒 60 步推进，Unity 只收发数据，暂停菜单和镜头不暂停主机。每次新对局新建连接与 MatchFeed。
3. 每位玩家每步可提交一条下一 tick 的 Command。缺失视为中立输入。Move 和 Aim 使用世界方向，Buttons 传按住的位掩码。只有主机计算按键边沿、伤害、随机掉落和胜负。
4. MatchFrame.Revision 从 1 开始，战斗推进或任一玩家成功结算时增加。MatchFeed.Poll 拒绝旧版本和倒退的帧，按 Owner 查找 Self。快照隐藏主机种子和队友候选。外部适配器须提供独立完整的快照，不要反复覆盖已交给显示端的数组。
5. 活跃玩家在祭坛交互后，全队进入 Reward。调用 `feed.Reward(RewardAction.Choose, index, slot)` 等提交操作。槽 0 是武器，1、2 是主动，3、4 是被动。每位玩家有独立的 RewardVersion，结算期间 Tick 保持不变。只有本人的操作成功后才更新其令牌。重发原请求应保留原房间和令牌，不能用新令牌重新提交旧选择。
6. 当前步的事件在 State.Events。进程内主机另保留最近 60 步的事件，漏读时通过 MissedEvents 按顺序补回同一房间的事件。超过 5 步的旧事件只补仍有效的画面，避免补播一串音效和震动。客户端首次接入没有历史回放。
7. 目前没有跨设备网络传输、账号认证、匹配、断线重连、延迟补偿和选卡超时。真正联网时需要实现 IMatchClient 的传输适配、服务端身份映射和输入缓冲。显示快照不能用于恢复主机内部状态。

定向检查用 `dotnet run --project Design/Moonwell/Trial.csproj -- --client`。见 [ClientChecks.cs](ClientChecks.cs) 中的双人操作与事件回放示例。隔离工程中的 Smoke.cs.txt 还会绑定第二个席位核对 HUD 归属和队友旋转特效。

## 验证

本版见[五把武器的逐段动作](Verification/weapon-chains.png)和[开局配装](Verification/weapon-setup.png)。下列历史截图的关卡编号沿用旧版。技能对比见[剑气纵横](Verification/tide-fixed.png)与[拔刀斩](Verification/tide-draw.png)，另有[第三波](Verification/tide-wave.png)。场景和结算截图见[莲池](Verification/market-court.png)、[普通关二选一](Verification/market-fork.png)和[月泉集市](Verification/market-shop.png)。旧版心形血条可查看[初始五心](Verification/hearts-start.png)、[半心受伤](Verification/hearts-hit.png)以及[护盾与半心上限显示测试](Verification/hearts-shield.png)。

- .NET 10 执行 `dotnet run --project Design/Moonwell/Trial.csproj`。覆盖心形生命、接触分离、格挡反击、延迟伤害、六阶段攻击名额、预判射击、首领连段、4 人指令与选卡、非法输入、快照隔离、碰撞、五类武器的伤害、距离、连段、两种闪避取消、主动技能与武器技、组合触发、敌人攻击模式、固定剑气宽度、拔刀斩蓄力和侧翼命中、分段位移、祭坛距离、波次、僵直、金币交易与定向修炼校验、100 个种子的发牌约束，以及只发送正常输入的 20 关实战。测试产物不提交。
- 仅在隔离验证项目把 Smoke.cs.txt 复制为 Assets/MoonwellSmoke.cs，构建首场景为 Moonwell、第二场景为 GASDemo 的 Windows 开发版，运行 `SootGAS.exe -force-d3d11 -moonwell-verify "D:\Temp\Moonwell"`。验证脚本通过 Unity Input System 注入虚拟按键实际驱动 Update，覆盖四向、松键、无鼠标移动。其后用固定输入测试 20 关、祭坛、技能选择与商店、重开、死亡与返回。正常工程不编入验证脚本。
- 编辑器 Play 使用同一参数。隔离批处理从旧场景启动测试时，在进入 Play 前手动调用 MoonwellPlay.Configure() 以模拟正常编辑器入口。
- Unity 批处理执行 RogueLike25D.Editor.HudEditorVerification.Run，验证旧版入口和 HUD。
