# 森林房间系统 v1

第一版实现包含五个连续的森林战斗房间。房间使用固定种子生成，地图由地板基底、地板覆盖层、墙体边界、门、装饰锚点和现有松林预制体组合而成。

## 测试场景

打开 `Assets/Scenes/ForestRoomsTest.unity` 后点击 Play。

- WASD 或方向键移动
- Space 或鼠标左键进行测试攻击
- R 重新生成同一种子下的五个房间

房间顺序为苔影入口、蕨叶渡口、根巢空地、荆棘回廊和古树祭坛。每个房间包含两波测试敌人。第一波和第二波都清空后，出口门才会打开。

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
