# 猫猫战士技能动作 v1

沿用 A / Soot 的五套方向分件，以镜像构成八方向。新增太刀、空刀鞘与入鞘握柄；待机收刀、施放拔刀，避免两把刀同时出现。原角色和其他候选人设均保留。

| 动作 | 表现 |
| --- | --- |
| 1 左键 | 快速拔刀、手臂挥斩、肩腰扭转、收刀；第三击加强身体扭转与围巾甩动，沿用各方向旋风 |
| 1 右键 | 抽刀抱势、压低身体；血怒期间保持持刀战斗姿态 |
| 2 左键 | 扭腰横扫、刀锋随手臂划过扇面 |
| 2 右键 | 压低身体、架刀蓄力；满蓄力轻微刀锋震动；松开衔接大幅重斩与回收 |
| 3 左键 | 低姿态持刀突进、收腿、围巾与尾巴向后；实际到达落点后回旋斩与蹲身回收 |
| 3 右键 | 提刀防御，后续无敌期间保持持刀姿态 |
| R | 展臂环斩、角色连续切换方向表现旋身、围巾甩动与收刀；满级双段伤害分别触发动作冲量 |

动作由技能实际接受、松开蓄力、位移落地和大招伤害波事件驱动。维持已有伤害与冷却规则，拔刀在技能接受时开始；不额外添加施法锁定或伤害延迟。技能1收招随实际冷却缩短，连续攻击覆盖上一段姿态，不堆积动画队列。攻击期间朝向瞄准方向，收招后恢复移动朝向。

大招动作优先显示；蓄力期间施放大招不取消蓄力，大招结束后恢复蓄力姿态。切换取消未释放蓄力；死亡、眩晕、升级暂停均有恢复检查，死亡倾倒保留。

## 资料

- [右前方向错位修复与前后对比](alignment-fix.md)

- [八方向动作预览（10秒，无音轨）](player-skills-preview.mp4)：十种动作各1秒的归一化采样，便于比较方向，实际游戏时长由上表动作状态及冷却决定。
- [普通拔刀](player-pose-00.png)
- [弧光横扫](player-pose-03.png)
- [满蓄力](player-pose-04.png)
- [蓄力重斩](player-pose-05.png)
- [位移突进](player-pose-06.png)
- [落地回旋](player-pose-07.png)
- [环形终斩](player-pose-09.png)
- [完整实机报告](Verification/warrior-result.json)
- [Unity构建结果](Verification/editor-result.json)
- [武器素材生成记录](art-generation.md)

## 实现

`PlayerCombatAnimator` 在原 `SootPaperAnimator` 的待机/行走姿态之上施加骨骼偏移，并附着太刀与刀鞘；角色体型、现有身体素材与怪物动作继续复用。武器源图位于 `Assets/Art/Characters/Soot/Weapons/katana-parts.png`，编辑器自动构建精灵与材质到 Resources。使用原有 PaperCutout 着色器，武器也会参加玩家受伤闪红。

`PlayerActionVideo.Encode` 可把 `-warrior-verify` 输出的 PlayerFrames 转为原生 Unity 编码的无声 MP4：

```powershell
Unity.exe -batchmode -projectPath <项目> -executeMethod RogueLike25D.Editor.PlayerActionVideo.Encode -player-action-frames <报告目录/PlayerFrames> -logFile <日志>
```

逐帧中间图留在验证工作目录，不进入仓库。
