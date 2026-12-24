# 本次交付验证

Unity 6000.7.1f1 / Windows x64 / Mono / URP，2026-12-23。

* 核心测试：42 / 42 通过，直接编译主项目内的 Core 源文件。
* 编辑器编译与独立程序构建：通过，BuildReport 编译错误数 0。
* 实机集成检查：26 / 26 通过，异常/错误列表为空。
* 新场景、预制体与数据资产的 GUID 引用检查：缺失数 0。
* 清晰版：5 个源视角、45 个部件、8 个运动方向；待机/行走各 24 帧循环。已查看引擎导出的预览和实际场景渲染。

实机检查真实执行了施法、消耗与冷却门控、近战伤害、投射物碰撞、周期灼烧、CharacterController 冲刺、临时无敌、治疗、攻击/移速增益及到期还原、护盾、眩晕打断、死亡门控和复活。测试截图使用 URP RenderRequest 离屏渲染，包含游戏世界，不包含 IMGUI HUD。

原始记录位于 `Verification/editor-result.json`、`Verification/runtime-result.json`、`Tests/test-results.json`。`Verification/gas-world.png` 是独立程序实际渲染结果。

试玩程序：`E:\Unity\Builds\Soot-GAS-v1\SootGAS.exe`。场景：`Assets/Scenes/GASDemo.unity`。
