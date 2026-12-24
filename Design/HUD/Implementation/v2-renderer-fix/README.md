# HUD编辑器显示修复

截图中的头像、图标和文字仍在，但面板、边框、生命／经验填充和冷却遮罩消失。编辑器日志给出了直接原因：`Skill 1`等自定义图形缺少`CanvasRenderer`，`GraphicRaycaster`因此抛出`MissingComponentException`。

当前UGUI版本的`Graphic`只声明`RectTransform`依赖。其延迟创建渲染器的代码在编辑器中遇到Unity对象的缺失引用时，没有得到有效渲染器；独立播放器的行为与此不同。此前只运行播放器验证，未覆盖这条编辑器路径。

## 修复

- `InkGraphic`明确声明`CanvasRenderer`依赖。
- `InkUI.Shape`先创建渲染器，再添加图形，确保注册与首次重绘时依赖已就绪。
- 图形启用时补齐旧实例缺失的渲染器，随后调用UGUI的正常启用流程。
- `InkGraphic`、`InkFocus`分别放入与类名一致的脚本文件，验证`MonoScript`绑定与序列化；扇形形状和填充量可正常序列化。

项目排序配置中空字符串序列已改用显式空字符串表示，修复Unity冷启动解析失败而丢失HUD排序层的问题。构建预检会检查HUD排序层，编辑器冷启动测试同时检查HUD与场景物件层。

## 验证

新增[编辑器Play模式验证器](../../../../Assets/Editor/GAS/HudEditorVerification.cs)，通过隔离项目的批处理编辑器运行。等待编辑器启动回调完成后，进入Play并检查渲染器、实际绘制像素、鼠标命中与升级菜单；随后退出并第二次进入Play，覆盖项目使用的关闭域重载设置。

编辑器13项检查通过；Windows播放器382项整合检查通过，包含新增的所有HUD图形渲染器依赖检查。4800组角色姿态回归通过。报告位于[Verification](Verification/)。

![编辑器首次Play](editor-hud-first-play.png)

![编辑器升级菜单](editor-upgrade-menu.png)

![编辑器第二次Play](editor-hud-second-play.png)

编辑器截图以自动测试Game视图的原生分辨率保存。新版试玩为`E:\Unity\Builds\Soot-Warrior-v16\SootGAS.exe`。

```powershell
Unity.exe -batchmode -projectPath <隔离验证项目> -executeMethod RogueLike25D.Editor.HudEditorVerification.Run -logFile EditorPlay.log
```

以上验证入口会在结束后退出编辑器，仅用于隔离批处理验证。
