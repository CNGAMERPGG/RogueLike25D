# RogueLike25D

Unity 6000.7.1f1 / URP，俯视角 2.5D 猫猫战士生存原型。

打开 `Assets/Scenes/GASDemo.unity` 后 Play。怪物从屏幕外随机出现并追击，随生存时间增加数量和强度。击杀掉落经验，靠近自动拾取；升级暂停世界并从三张强化卡中选择一张。

## 操作

| 输入 | 行为 |
| --- | --- |
| WASD / 方向键，Shift | 移动，奔跑 |
| 1 / 2 / 3 | 切换当前技能模式 |
| 鼠标左键，可长按 | 当前模式的普通释放，冷却结束后继续施放 |
| 鼠标右键 | 模式1血怒 / 模式3无敌 |
| 模式2长按右键，松开 | 蓄力弧光斩；蓄满附加流血 |
| R | 独立释放环月终斩 |
| 升级时点击或1 / 2 / 3 | 选择卡牌 |
| F1，T | 属性与经验调试面板，测试恢复/复活 |

技能1直线拔刀每第三次向所有斩击方向产生旋风并击飞；右键消耗一半当前生命，暂时提高移速、吸血和攻速。技能2左键扇形斩，右键蓄力时减速，命中敌人返还蓄力斩冷却。技能3左键位移并在实际落点造成范围伤害与击飞，右键暂时无敌；左右键释放后均可在0.7秒内穿过敌方单位，墙体仍然阻挡。大招是360度环斩，不依赖当前模式。

左右键各有独立冷却，均受冷却缩减影响。切换模式保留血怒、已经施加的流血和无敌；切换会取消尚未释放的蓄力并解除减速。旧的 Q/E/F/空格技能绑定已由本次重构替换。

伤害数字已改为固定屏幕字号的粗体描边文字；暴击数字更大、金色弹出，并触发短促镜头震动。

## 强化

基础属性有移速、生命回复、生命上限、防御力、攻击力、吸血、暴击率、暴击伤害、技能冷却缩减九类，最多持有五类，每类最高5级。

技能强化共有十一条路线，最多持有五条，每条最高5级。满级路线包含位移命中护盾、弧光范围增幅、大招连续双斩等效果。满槽后只会提供已持有且未满级的路线。已删除原来的通用攻击范围/攻击频率卡；范围和攻速改由相应技能强化与血怒提供。

## 开发与验证

- [当前战斗反馈、多向旋风与验证](Design/Warrior/v2/README.md)
- [战士技能与卡牌数值](Design/Warrior/v1/README.md)
- [能力框架](Design/GAS/README.md)
- [此前的自动刷怪与弧光斩](Design/Survival/v1/README.md)
- [此前的直线拔刀](Design/Combat/Iaido-v1/README.md)
- [此前的经验与升级](Design/Progression/v1/README.md)

![新版升级界面](Design/Warrior/v1/Verification/warrior-upgrades.png)

核心逻辑：94项测试。当前 Windows 实机整合：140项检查；包括伤害、增益、控制、切换、UI、经验和刷怪。完整报告位于上方战士设计目录。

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
