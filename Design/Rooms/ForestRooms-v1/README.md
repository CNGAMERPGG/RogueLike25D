# 森林房间系统 v1

第一版实现包含五个连续的森林战斗房间。房间使用固定种子生成，地图由地板基底、地板覆盖层、墙体边界、门、装饰锚点和现有松林预制体组合而成。

## 测试场景

打开 `Assets/Scenes/ForestRoomsTest.unity` 后点击 Play。

- WASD 或方向键移动
- Space 或鼠标左键进行测试攻击
- R 重新生成同一种子下的五个房间

房间顺序为苔影入口、蕨叶渡口、根巢空地、荆棘回廊和古树祭坛。每个房间包含两波测试敌人。第一波和第二波都清空后，出口门才会打开。

## 视觉校准

测试镜头按当前房间锁定，进入下一房间时再平滑切换。这样一次只读一个战斗房间，门和边界不会与相邻房间混在同一画面里。地板采用基底图块加稀疏覆盖层，基底颜色按固定种子做低频随机变化，避免出现规则棋盘格。墙体保持一格边界，东西两侧在中心位置保留门洞。

当前测试资源位于 `Assets/Resources/Rooms/Forest/Art/`。`ForestFloorBase_HD.png` 是高清森林地面基底，`ForestWallStraight_HD.png` 是墙体基底，`ForestDecorAtlas_HD.png` 是 4×3 的十二格装饰图集。运行时按房间种子从图集中随机选择树桩、倒木、蕨叶、草丛、蘑菇、荆棘、树根、碎石、水洼、落叶和萤火装饰。代码仍保留程序化回退，素材暂时未导入时不会阻断房间系统。

## 可复用接口

`ForestRoomDefinition` 保存房间数据。

`ForestRoomInstance` 负责图块、边界、门和装饰。

`ForestRoomGate` 负责房间状态和波次事件。

外部角色或 AI 可以监听 `ForestRoomGate.SpawnWaveRequested`，生成自己的敌人后调用 `NotifyEnemySpawned`，敌人死亡时调用 `NotifyEnemyDefeated`。房间系统不依赖测试敌人的具体类。

## 验证

```powershell
Unity.exe -batchmode -projectPath C:\Demo\RogueLike25D -executeMethod RogueLike25D.Editor.ForestRoomsEditorVerification.Run -logFile C:\Demo\RogueLike25D\Logs\forest-rooms-editor.log
```

报告位于 `Design/Rooms/ForestRooms-v1/Verification/editor-result.json`。
