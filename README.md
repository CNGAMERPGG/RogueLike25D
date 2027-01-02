# RogueLike25D

在月泉演武场里选择太刀剑士或星轨术士，自由编排动作，在木桩或会反击的月卫身上试招。项目使用 Unity 6000.7.1f1 和 URP。

## 已发布 · 月泉演武场 3D v5

[发布说明与 SHA-256 校验文件](https://github.com/CNGAMERPGG/RogueLike25D/releases/tag/dojo3d-v5) · [本版源码](https://github.com/CNGAMERPGG/RogueLike25D/tree/dojo3d-v5)

| 平台 | 下载与启动 | 换人 |
| --- | --- | --- |
| Windows x64 | [下载 ZIP](https://github.com/CNGAMERPGG/RogueLike25D/releases/download/dojo3d-v5/Moonwell-Dojo3D-v5-Windows-x64.zip)，完整解压后运行 `Moonwell-Dojo3D.exe` | 按 Esc → 换人 |
| Android ARM64 | [下载 APK](https://github.com/CNGAMERPGG/RogueLike25D/releases/download/dojo3d-v5/Moonwell-Dojo3D-Android-v3.apk)，Android 8.0 及以上，测试签名，应用版本 1.2.0 | 点顶部「演武设置」→ 换人 |

Windows 可按 **M** 在枯骨断崖和月泉台之间切换，按 **G** 切换木桩和月卫。安卓包只包含月泉台。两位角色分别保存配招，换人会重置当前对练。

### v5 · 刀劲与星灵

在编织里选同一格，把动作从 ×1 依次调到 ×3、×6，比较三个阶段。

- **太刀剑士**　试「横斩＋火焰＋剑气」。火沿刀锋向外甩出，中阶多一道内侧压痕，高阶刀压分层，剑气边缘迸出火星。换成下劈看落地碎石和地裂。战士不会召出元素之灵。
- **星轨术士**　试「下压＋火焰」。低阶以火舌和落点为主，中阶展开太阳仪。下压叠到 ×6，再把握爆拖入同一格，火凤会俯冲向落点。也可以直接试「星核坍缩」预设。
- **更换元素**　火焰、寒霜、雷电、飓风对应火凤、冰鹿、雷龙、风狼。高阶单系法术保留星盘，达成融合或触发元素反应才会显灵。详见[触发条件与对照配方](tools/Dojo3D/README.md#元素特效分阶)。

本次调整保留原有攻击判定、伤害、元素反应顺序与配招存档。

### 试试星轨术士

1. 选择星轨术士。用 WASD 或左摇杆移动，松开后保留朝向。右键开护盾，空格起飞，左 Shift 跃迁。触屏默认依次对应技能 2、3、4。
2. 长按左键或技能 1，依次打出推射、横挥、上托、下压、握爆。连续顺接三次，会额外降下星雨。
3. 按 Tab 或点右上角编织，选左键或技能 1，载入「星核坍缩」预设。聚能后，握爆与下压会先聚拢敌人，再落下流星并引发回响。

**同格融合，分格连招。** 五个攻击动作两两组合成十种法术。同名攻击叠到 ×3、×6 时，地面和空中的动作都会升阶。追踪能修正弹道和落点，回响会延迟重放法术。

[全部配方与键位](tools/Dojo3D/README.md) · [安卓触屏与构建说明](tools/Dojo3D/Android.md)

## 主线开发进度

- **月铸编辑器**　从 Unity 的 **MoonForge → 地图编辑器** 进入。房间编辑直接在画布放门、灯柱与出生点，选中对象再调参数。地图生成可改种子、分支和房间数。美术由程序自动拼接。旧文档中的「房间工作区」和「路线工坊」现为同一窗口的两个页面。

- **月铸地图工具 · P09-N（开发主线）**　打开 [EclipseRoom](Assets/Scenes/EclipseRoom.unity) 按 Play，WASD 沿酒红地毯走近拱门，铁闸升起后自动穿行。自动路线按房间用途、出口和相邻房型选择八类布局。沿后墙查看彩窗与投光，沿前景矮墙查看远处断桥、钟楼。出生厅和首领厅使用不同的地面纹章。高墙转入矮墙时分三级降低。沿侧墙查看转角石、台阶与墙脚阴影，墙面、压顶和墙脚沿门肩转入门柱，穿过四向门楼可查看砖纹衔接与角色遮挡。沿前景矮墙查看蓝晶灯柱和下层拱廊，每条通道共用一座门楼。沿前墙查看红晶台下方的承重墩，再从两侧穿过同一扇铁闸，观察角色经过门洞时的遮挡。已修复地板发黑，出生点两侧可查看石板纹理和局部水光。踩月钥解锁封闭通道。可在 **MoonForge → 地图编辑器 → 地图生成** 换种子和路线。见[试玩及验证说明](Design/MapEditor/PLAN.md)。未发布新安装包。

- **月铸地图工具 · P08**　在房间工作区加载 [07-MoonCourt](Design/MapEditor/Rooms/07-MoonCourt.json)，打开「墙线」查看四向门洞和墙角。点「区域」画雕花、碎叶或锁定局部，再点「Play 临时试玩」检查自动拼接。仅在 Unity 工程内提供。

- **3D 演武场**　打开 [MoonwellDojo3D.unity](Assets/Scenes/MoonwellDojo3D.unity) 后按 Play，进入可换人的对练场。
- **月铸地图工具 · P07**　打开 [EclipseRoom.unity](Assets/Scenes/EclipseRoom.unity) 并按 Play，在 **MoonForge → 房间工作区** 读取 [06-MoonSeal](Design/MapEditor/Rooms/06-MoonSeal.json)。可画自由轮廓、设门和开关、调整禁放区，任选一个出生位点「Play 临时试玩」。踩月印解封，空格试射，门口按 E 出门，R 重置。双端演武场发布版不含地图编辑工具，见[工作区说明](Design/MapEditor/PLAN.md)和[路线试玩](Design/MapEditor/M1.md)。

## 旧版生存模式

<details>
<summary>展开查看 GASDemo 的操作、强化、开发记录和早期职业设计</summary>

Unity 6000.7.1f1 / URP，俯视角 2.5D 猫猫战士生存原型。

打开 `Assets/Scenes/GASDemo.unity` 后 Play。怪物从屏幕外随机出现并追击，随生存时间增加数量和强度。击杀掉落经验，靠近自动拾取；升级暂停世界并从三张强化卡中选择一张。

当前场景为A版灰绿松林，包含9种景物预制体、树冠遮挡淡化、实体障碍与怪物绕行，并随玩家移动分块加载。其他三版概念图完整保留。

## 操作

| 输入 | 行为 |
| --- | --- |
| WASD / 方向键，Shift | 移动，奔跑 |
| 1 / 2 / 3 | 切换当前技能模式 |
| 鼠标左键，可长按 | 当前模式的普通释放，冷却结束后继续施放 |
| 鼠标右键 | 模式1血怒 / 模式3无敌 |
| 模式2长按右键，松开 | 蓄力弧光斩；满蓄释放附加流血并获得6秒猩红刃 |
| R | 独立释放环月终斩 |
| 升级时点击或1 / 2 / 3 | 选择卡牌 |
| F1，T | 属性与经验调试面板，测试恢复/复活 |

技能1直线拔刀每第三次向所有斩击方向产生旋风并击飞；右键消耗一半当前生命，暂时提高移速、吸血和攻速。技能2左键扇形斩，右键蓄力时减速，命中敌人返还蓄力斩冷却。技能3左键位移并在实际落点造成范围伤害与击飞，右键暂时无敌；左右键释放后均可在0.7秒内穿过敌方单位，墙体仍然阻挡。大招是360度环斩，不依赖当前模式。

左右键各有独立冷却，均受冷却缩减影响。切换模式保留血怒、猩红刃、已经施加的流血和无敌；切换会取消尚未释放的蓄力并解除减速。旧的 Q/E/F/空格技能绑定已由本次重构替换。

伤害数字已改为固定屏幕字号的粗体描边文字；暴击数字更大、金色弹出；镜头震动为0.14秒短脉冲，最小间隔0.45秒，密集暴击合并且不续时。

玩家和近战/远程AI已统一使用C版柔墨接触影：脚底较深、边缘轻柔，击飞时缩淡，AI死亡时随身体消散；攻击特效统一为A版米白纸刃、炭黑干笔和断笔排线。八种独立攻击/受击音效和60秒原创森林BGM已接入；音乐交叉淡化循环，升级时降低音量。

玩家受击时角色会红色闪烁；生命低于35%时出现黑红屏幕边框，随血量减少而加深。技能1基础间隔0.75秒，技能2左键冷却1.5秒；技能3落点半径3米，大招半径7.5米，相关范围强化继续生效。弧光基础范围4.1米；基础左键伤害2＞3＞1、频率1＞3＞2，技能3基础间隔1.1秒，满级冷却路线降低25%。

怪物受击会闪白并轻微击退，死亡时逐渐消散、散出碎屑并掉落一次经验。普通远程余烬术士12秒后可出场，独立间隔14～8秒，前三分钟最多4只，之后最多7只；发射前有瞄准提示，子弹可以侧移躲避或借墙阻挡，近身会后退。

普通经验按战斗时间结算，目标每分钟约3～4次普通升级：后期清怪更快时降低单球收益，短暂漏捡可追赶，未用额度最多保留半级；小数累计，飘字显示实际入账经验。时间本身不发经验，仍需击杀并拾取。45秒后出现14～28只低血量快速掠袭集群：预警后锁定玩家当时位置，从屏幕外穿越到另一侧，成员仅掉落2经验。第2、4、6、8分钟出现慢速高血量弹幕精英，蓄势后交替发射三段扇形与双圈环形弹幕；击杀直接升一级、回复全部生命与能量、清除负面状态并重置冷却，随后选择一张独立特殊卡，不额外掉落经验球。四只定时精英全部击杀后再经过120秒进入Boss战；较晚击杀会延后Boss，不刷新第五只精英。Boss登场后的生存时间继续累计，选卡时仍暂停。2技能右键重击现在可以斩碎攻击扇形内的敌弹，墙体仍可阻挡清弹。

普通近战、普通远程和精英属于追踪类：离开当前视野额外7米后，将迁移到玩家另一侧的屏幕外，保留血量、状态与冷却。掠袭集群不参与迁移。新增原创“枯木盾卫”：75秒后周期性从四周形成高密度圆形包围圈：常规视口96只，按圆周长适配至192只，锁定预警中心；停止圆左右贴近画面边缘、上下超出横屏画面；可以击杀打开缺口，逃离后不会转为追踪。盾卫生成后原地停留5秒，之后以0.45米/秒移动、0.28米/秒缩圈；步伐按实际行走距离推进，稳定朝向，攻击不再造成水平击退，并免疫击飞；到达停止圆后停留60秒，再以0.16米/秒继续缩圈。

M3空心朽木重装怪：高生命，基础移速0.75，后期刷新间隔逐渐缩短至6秒、在场上限逐步升至12；免疫击飞与击退，并会消耗命中它的飓风。枯木盾卫同样格挡飓风，其他NPC可穿过盾卫，玩家仍会被阻挡。三种精英均免疫击飞，按灰烬鹿祭司、荒钟行者、缚灯蛾后轮换，拥有独立待机/步行/施法外观与屏幕方向指针、距离标记，特殊奖励使用金色双边框和紫色底色。

游戏中的近战怪已替换为M1荆棘鬣犬，远程怪替换为R1余烬鸦巫；两者都有8方向待机、移动及挥爪/施法动作。所有六版怪物人设继续保留。

玩家现已持有太刀与刀鞘，三个技能的左右键和大招均有八方向分件动作：拔刀、强化第三刀、血怒、横扫、蓄力与重斩、突进与落地回旋、防御、大招旋身。动作随实际技能触发；高攻速会缩短普攻收招，蓄力期间的大招结束后恢复蓄力姿态。肩颈与围巾会跟随躯干，双手握刀与旋身遮挡经过4800组姿态采样检查。

## 强化

基础属性有移速、生命回复、生命上限、防御力、攻击力、吸血、暴击率、暴击伤害、技能冷却缩减九类，最多持有五类，每类最高3级。

技能1/2/3各两条强化路线，最高3级；大招仍有两条5级路线。最多持有五条技能路线；满级包含位移命中短时减伤、弧光范围增幅与大招双斩等效果。八方长刃同时提升方向与距离，裂伤弧光同时提升弧斩与流血，疾风回旋同时提升位移冷却与落点爆发。满槽后仅提供已有未满级路线。

普通技能双路线均3级后，精英奖励优先给出对应进化：十二向每刀飓风、扩大加速且流血的普通弧光与满蓄飞行斩、扩大击飞并衔接全程无敌的空中连斩。另有回归基本功、珠光护手、歌利亚巨人、回响释放、破阵者、血刃壁垒、三式轮转与绝境反击八张通用特殊卡，本局不重复且不占普通槽位。空中连斩在位移命中后再次左键触发，独立4秒冷却；角色与幻影仍受实体场景和Boss边界约束。

疾风回旋3级改为「疾风护体」：落点每命中一名敌人获得8%减伤，最多40%，持续3秒；再次有效命中刷新时间并保留较高减伤值，落空不刷新。该效果不再产生护盾，切换模式仍生效，并有独立图标和扇形倒计时；与血刃壁垒的吸血护盾配合，伤害先减免再由护盾吸收。

血刃壁垒现在以暗红墨线、炭黑外缘和米白高光包围角色；吸收伤害时闪动，破盾时碎散，随体型缩放。生命条下方使用独立金边护盾条显示数值与填充量；技能3减伤以金边图标与扇形倒计时固定在生命信息下方。

HUD已替换为精简图标布局：普通冷却使用内扇形，特殊冷却使用外环；经验集成左上角色信息，蓄力条跟随脚下，Buff以图标和扇形计时。升级采用紧凑三卡和按实机亮度校准的黑色暗幕。

蚀月蛛母使用约3.9秒渐进登场：全场怪物消散、不掉经验，镜头平滑拉远后Boss展开；体型约占屏幕宽度的一半并置于上方，血条保持可见。Boss免疫控制，四招改为持续多轮长矛、旋转缺口弹环、连锁大蛛网和广域三连镰足，招式间仅保留短恢复。回响释放会先从玩家位置向前移动，再停顿后复刻攻击，切换技能保持排队的招式。

击败Boss后显示「重新开始」按钮，点击可完整重置本局并开始新的生存挑战。

## 开发与验证

- [v45：胜利界面与重新开始](Design/UI/Victory-v1/README.md)

- [v44：蛛母渐进登场、放大体型与持续攻势](Design/Combat/SpiderAssault-v2/README.md)

- [v43：朽木与盾卫格挡飓风、延迟回响、连续暴击震动节流](Design/Combat/EliteControlEcho-v1/README.md)

- [v42：E1 / E2 / E3三种精英多方向实装](Design/Animation/Elites/v1/README.md)

- [精英怪独立外观 E1 / E2 / E3（全部已选择）](Design/Concepts/Enemies/Elites-v1/README.md)

- [v41：重装怪、精英方向与稀有卡牌、技能平衡](Design/Warrior/v16-heavy-enemies-elite-guidance/README.md)

- [v40：按战斗时间平衡每分钟升级次数](Design/Warrior/v15-time-paced-experience/README.md)

- [v39：均匀成长、精英后Boss与圆形包围圈](Design/Warrior/v14-even-growth-circular-siege/README.md)

- [v38：Stop dense encirclements at screen edges and verify combat revisions](Design/Warrior/v13-screen-perimeter/README.md)

- [v37：Move boss above arena focus and make its attacks visible and frequent](Design/Warrior/v12-boss-pressure/README.md)

- [v36：Fix cross-skill rage speed and retain heavy-arc bleeding empowerment](Design/Warrior/v11-cross-skill-buffs/README.md)

- [v35：Accelerate pre-boss growth and cap basic routes at three ranks](Design/Warrior/v10-preboss-growth/README.md)

- [v34：闭合护盾与独立护盾条](Design/Warrior/v9-shield-visibility/README.md)

- [v33：血刃壁垒特效、血条护盾量与减伤Buff栏](Design/Warrior/v8-barrier-presentation/README.md)

- [v32：技能3护盾改为疾风护体减伤](Design/Warrior/v7-wind-guard/README.md)

- [v31：精英专属奖励与三技能进化](Design/Warrior/v6-elite-specials/README.md)

- [v30：六条技能路线与三级强化](Design/Warrior/v5-merged-cards/README.md)

- [v29：蚀月蛛母五类攻击与三阶段](Design/Bosses/MoonSpider-Skills-v1/README.md)

- [v28：已选择B版蚀月蛛母，六姿态实装](Design/Bosses/MoonSpider-v1/README.md)

- [v27：Boss固定镜头、封锁边界与防越界](Design/Survival/v6-boss-arena/README.md)

- [v26：两分钟精英与十分钟Boss转场](Design/Survival/v5-boss-transition/README.md)

- [v25：1技能初始距离与3技能冷却/伤害](Design/Warrior/v4-baseline-balance/README.md)

- [v24：盾卫慢步、生成后停留与抗击退](Design/Survival/v4-warden-pacing/README.md)

- [v23：追踪怪离屏迁移与枯木盾卫包围圈](Design/Survival/v3-tracking-encirclement/README.md)

- [v22：经验曲线、远程节奏、掠袭集群、弹幕精英与重击清弹](Design/Survival/v2-encounters/README.md)

- [v21：玩家与AI阴影加深](Design/Rendering/Shadow-C-v2/README.md)

- [C柔墨接触影：玩家与AI实装](Design/Rendering/Shadow-C-v1/README.md)

- [风格化脚下阴影三版效果图（C已实装，A/B保留）](Design/Rendering/Shadow-Concepts/v1/README.md)

- [A枯墨纸刃攻击特效（含此前投影方案）](Design/VFX/Implementation/A-v1/README.md)
- [初版音效/BGM实装与试听](Design/Audio/v1/README.md)

- [玩家攻击特效三版概念预览（A已选择，B/C保留）](Design/VFX/Concepts/v1/README.md)

- [抗锯齿与手绘攻击特效实装](Design/Rendering/Ink-v1/README.md)

- [HUD编辑器显示修复与两次Play验证](Design/HUD/Implementation/v2-renderer-fix/README.md)

- [精简HUD与紧凑升级菜单实装](Design/HUD/Implementation/v1/README.md)

- [升级卡牌菜单效果图（紧凑尺寸＋深色暗幕）](Design/HUD/UpgradeMenu/v2-dark-backdrop/README.md)
- [已确认的精简HUD效果图：图标双CD](Design/HUD/Concepts/v2-compact/README.md)
- [首轮HUD效果图 A/B/C/D](Design/HUD/Concepts/v1/README.md)

- [A松林场景与物件实装](Design/Environments/Pine-v1/README.md)
- [四版背景概念（A已选择，B/C/D保留）](Design/Environments/v1/README.md)

- [玩家技能分件与旋身检查](Design/Animation/PlayerSkills/v2-pose-audit/README.md)
- [首版玩家技能动作](Design/Animation/PlayerSkills/v1/README.md)
- [当前M1/R1多方向动画与游戏形象](Design/Animation/Enemies/v1/README.md)
- [怪物受击反馈与远程攻击](Design/Enemies/v1/README.md)
- [玩家受伤反馈与技能节奏](Design/Warrior/v3/README.md)
- [暴击、穿过单位与多向旋风](Design/Warrior/v2/README.md)
- [战士技能与卡牌数值](Design/Warrior/v1/README.md)
- [能力框架](Design/GAS/README.md)
- [此前的自动刷怪与弧光斩](Design/Survival/v1/README.md)
- [此前的直线拔刀](Design/Combat/Iaido-v1/README.md)
- [此前的经验与升级](Design/Progression/v1/README.md)

![新版升级界面](Design/HUD/Implementation/v1/hud-upgrade-menu.png)

核心逻辑186项；Windows完整战斗回归（v44）848项、Editor Play 27项通过。最新报告位于 Design/Combat/SpiderAssault-v2/Verification。

```powershell
dotnet run --project Design/GAS/Tests/AbilitySystem.Tests.csproj --configuration Release
# Unity 6000.7.1f1:
Unity.exe -batchmode -projectPath <项目> -executeMethod RogueLike25D.Editor.ProjectVerification.Run -logFile <日志>
# 生成的 Windows 程序:
SootGAS.exe -warrior-verify <报告目录> -logFile <日志>
```

核心测试需要 .NET 10 SDK。旧的四组游戏整合脚本已归档为文本，避免旧玩法断言与新模式冲突；当前整合入口为 `-warrior-verify`。正常运行不会启动验证脚本。

仓库保存 Assets、Packages、ProjectSettings、美术/设计资料和测试。Unity缓存、生成的独立程序、机器日志、重复预览帧与临时备份不进入版本库。原始四版人设继续保留。

这是单机原型，本局经验和强化暂不跨运行保存。已验证的每次完整更新会独立提交并同步推送。

## G1 灰尾枪手

新增角色选择界面，保留煤球剑士。灰尾使用机枪、霰弹枪、连锁炸药桶与持续炮击，弹匣独立、切换后继续换弹；机枪动态准心与真实散布同步，右键压枪收紧上限。两名角色的技能及特殊卡池独立，枪手不包含回响释放。

[操作、A 方案数值、卡牌、素材与验证记录](Design/Characters/Gunner/v1/README.md)。本次仅同步源码与素材，没有发布新安装包。

## 猫猫新职业设计稿

魔法师（元素反应）、提灯祈医（可单人通关的联机治疗方向）、机械师（炮台与跟随构装）各三版外形，并有每职业八条普通强化、三张技能进化、六张特殊卡设计。[查看外形与完整卡牌](Design/Characters/ClassTrio/v1/README.md)。目前为待选择的设计稿，尚未接入游戏。

法师已另行展开：[三相术士详细技能、卡牌与联动设计](Design/Characters/Mage/v1/README.md)，包含八条三级路线、三张进化、六张专属特殊卡和四种五槽构筑；仍为设计稿。

枪手已应用 [v2 数值与操作反馈更新](Design/Characters/Gunner/v2/README.md)：提高伤害、稳定移动步态、霰弹滑退、独立发射音效、放大并实体化炸药桶。本次未发布新安装包。

枪手伤害已再次提高，当前系数与验证见 [v3 数值更新](Design/Characters/Gunner/v3/README.md)。

枪手另有 [火药游侠重设计提案](Design/Characters/Gunner/Redesign-v1/README.md)：基础破片、接力装填、轰退突围、快投回枪与可靠炮击。该提案尚未接入，当前运行时仍为 v3。

</details>
