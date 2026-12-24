# RogueLike25D

Unity 6000.7.1f1 / URP，俯视角 2.5D 猫猫战士原型。

打开 `Assets/Scenes/GASDemo.unity` 后 Play。项目已有八方向切纸角色、GAS 风格能力系统、朝鼠标方向的直线拔刀普攻，以及经验掉落/拾取与升级三选一。

- WASD / 方向键移动，Shift 奔跑。
- 按住鼠标左键持续拔刀。
- Q 火球、空格冲刺、E 治疗、R 强化。
- 升级时点击卡片或按 1 / 2 / 3，选择伤害、范围或频率强化。
- F1 调试面板可加经验，T 恢复/复活。

开发文档：`Design/GAS/README.md`、`Design/Combat/Iaido-v1/README.md`、`Design/Progression/v1/README.md`。

仓库保存 Assets、Packages、ProjectSettings、设计资料及测试源码。Unity 缓存、打包结果、机器日志、重复预览帧和临时备份由 .gitignore 排除。原始美术与四个人设保留。

核心测试：

```powershell
dotnet run --project Design/GAS/Tests/AbilitySystem.Tests.csproj --configuration Release
```

这是当前运行内的单机原型，经验进度在重新启动时重置。
