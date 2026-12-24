# RogueLike25D

Unity 6000.7.1f1 / URP，俯视角 2.5D 猫猫战士生存原型。

打开 `Assets/Scenes/GASDemo.unity` 后 Play。怪物从屏幕外随机出现并追击角色；数量、生命、伤害与移速随生存时间增强。击杀掉落经验，靠近拾取，升级后暂停并选择伤害、范围或频率强化。

## 操作

- WASD / 方向键移动，Shift 奔跑。
- 按住鼠标左键朝鼠标方向持续直线拔刀。
- **F：弧光斩**，朝角色当前面向释放高伤害弧形斩击，初始冷却 6 秒。
- Q 火球、空格冲刺、E 治疗、R 强化。
- 升级时点击卡片或按 1 / 2 / 3；三种强化同时影响普通攻击和弧光斩，频率强化会缩短主动冷却。
- F1 调试面板可加经验，T 恢复/复活。

## 开发资料

- [自动刷怪与弧光斩](Design/Survival/v1/README.md)
- [能力框架](Design/GAS/README.md)
- [直线拔刀](Design/Combat/Iaido-v1/README.md)
- [经验与升级](Design/Progression/v1/README.md)

![技能和共享强化界面](Design/Survival/v1/Verification/shared-upgrade-ui.png)

核心测试：

```powershell
dotnet run --project Design/GAS/Tests/AbilitySystem.Tests.csproj --configuration Release
```

需要 .NET 10 SDK。Unity 独立程序可分别用 `-survival-verify <目录>`、`-progression-verify <目录>`、`-sword-verify <目录>`、`-gas-verify <目录>` 执行实机检查；正常试玩不启用这些脚本。

仓库保存 Assets、Packages、ProjectSettings、美术/设计资料和测试。Unity 缓存、生成的独立程序、机器日志、重复预览帧与临时备份不进入版本库。原始四版人设继续保留。

这是单机原型，经验进度只保留在本次运行中。已验证的每次完整更新会独立提交并同步推送。
