# 月泉演武场 3D

直接打开 `Assets/Scenes/MoonwellDojo3D.unity`，或者在 Unity 顶部选择 `RogueLike25D → Open Moonwell Dojo 3D`，然后 Play。原版月泉的初始加点界面也提供入口。场景不依赖战役、刷怪或存档进度。

| 操作 | 效果 |
|---|---|
| WASD / 鼠标 | 移动 / 瞄准 |
| 左键、右键 | 独立的连招栏，点按一招，长按连续释放 |
| 空格 | 跳跃，腾空后可再跳一次 |
| 左 Shift | 沿移动方向闪避，静止时朝鼠标闪避 |
| Tab 或 B | 暂停并编排左右键，可分别设 1–6 格。关闭后保存在本机 |
| T / R | 添加木桩（最多 12 个）/ 复位角色、木桩和统计 |
| F | 0.65 秒后模拟一次来袭，倒计时快结束时使用格挡可练习完美格挡 |
| Esc | 关闭配招，或回到月泉开局 |

## 试招

- 先用默认左键练横斩、逆横斩、上挑、下劈。按住右键试蓄力接逆横斩。进配招窗口将第二格换成上挑，即可试突进居合。普通横斩和逆横斩之间不会自动收刀。
- 同格融合在「闪避融合」「跳跃融合」中直接选。对比「闪避＋突刺」与两个独立格子的「闪避 → 突刺」。单独跳跃和闪避每级增加 15% 基础高度或距离，满级 ×1.75，动作时长不变。组合技基于原先缩短的融合动作。
- 前 3 个木桩可试单体和范围命中。配招面板可减少或增设木桩。模拟试挡只响应 F，不会自行攻击。

## 维护

游戏只读取已提交的 `Assets/Resources/Dojo3D/Soot.bytes`。每个动作使用同一骨架的局部姿态、根运动和出刀区间。帧间插值、输入缓冲、位移、木桩判定和表现都在 Unity 执行。

修改模型或动作后，在本目录运行 `npm install --ignore-scripts --no-package-lock`、`npm run bake`。离线生成脚本读取本地 source 下的原型源文件。二进制采用小端，版本号 305，由 Bake.cjs 与 DojoActor.cs 共同维护。改动格式时需同时升级两侧。保留原 .meta 文件。

独立验证使用一份隔离工程。Unity 命令行参数为 `-batchmode -quit -projectPath <工程路径> -executeMethod Moonwell.Dojo3D.Editor.Dojo3DVerification.Build`。运行生成的 `Build/DojoCheck/DojoCheck.exe -batchmode -dojo3dVerify -logFile <路径>`。测试需要图形设备，在进程内创建虚拟输入，检查渲染、试招、位移与统计。它不保存配招。测试构建将演武场临时排在首位，不修改正常启动顺序。
