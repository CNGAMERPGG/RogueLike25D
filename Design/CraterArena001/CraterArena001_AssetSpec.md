# CRATER ARENA 001 资产交付规格

这份规格把概念图、真实模型、Unity 场景和运行画面分开。概念图只是视觉参考，Unity 场景由可编辑网格、材质、碰撞体和脚本组成。

## 当前仓库交付

| 类别 | 文件 | 用途 |
|---|---|---|
| Unity 场景 | `Assets/Scenes/CraterArena001.unity` | 可运行的第一间战斗房间 |
| Unity 真实网格 | `Assets/Art/CraterArena001/Meshes/*.asset` | 地面、岩石、树桩、树根、枯草和灌木 |
| Unity 材质 | `Assets/Art/CraterArena001/Materials/*.mat` | URP 手绘色块材质 |
| 独立贴图 | `Assets/Art/CraterArena001/Textures/*.png` | 可单独编辑的颜色贴图 |
| 可复用 Prefab | `Assets/Art/CraterArena001/Prefabs/*.prefab` | 场景实例和后续房间复用 |
| Blender 建模脚本 | `Design/CraterArena001/blender_generate_crater_arena.py` | 在 Blender 中生成可编辑模型并导出 OBJ |
| 移动脚本 | `Assets/Scripts/CraterArena/PlayerMovement.cs` | CharacterController、WASD、方向键、对角线归一化 |
| 摄像机脚本 | `Assets/Scripts/CraterArena/CameraFollow.cs` | 固定斜俯视、平滑跟随、边界限制 |

## 资产预算

| 资产 | 尺寸 | 面数目标 | UV | 贴图 |
|---|---:|---:|---|---|
| `CraterGround_24m` | 24m × 24m × 0.62m | 64 三角形 | 平面和侧面分岛 | 512² |
| `CraterRock_A/B` | 2.7m 以内 | 70–110 三角形 | 环绕展开 | 256² |
| `CraterRock_C/D` | 4.4m 以内 | 110–160 三角形 | 环绕展开 | 256² |
| `CraterStump` | 2m × 2m × 1.15m | 90 三角形 | 侧面和顶部分岛 | 256² |
| `CraterRoot` | 2.8m 长 | 60–100 三角形 | 纵向展开 | 256² |
| `CraterGrassTuft` | 0.5m × 0.5m × 1.25m | 36 三角形 | 叶片分岛 | 128² |
| `CraterBush` | 1.6m × 1.3m × 1.1m | 100–140 三角形 | 叶团分岛 | 128² |

岩石、树桩和地面边缘使用 MeshCollider。枯草和灌木只保留渲染体积，避免占满玩家通道。每个 Prefab 的根节点枢轴在底面中心，便于后续随机布置。

## Blender 操作

1. 打开 Blender 4.x。
2. 运行 `blender_generate_crater_arena.py`。
3. 检查 `Assets/Art/CraterArena001/Blender/CraterArena001_Assets.blend`。
4. 在 Blender 中继续修改拓扑或材质后，导出同名 OBJ 到 `Assets/Art/CraterArena001/Blender`。
5. Unity 中重新导入模型，并将更新后的网格替换到同名 Prefab 的 MeshFilter。

## Unity 操作

1. 打开 `Assets/Scenes/CraterArena001.unity`。
2. 点击 Play。
3. 使用 WASD 或方向键移动占位角色。
4. 观察摄像机保持固定斜俯视并限制在 24m 房间范围内。
5. 在 Scene 视图中可单独选择 Ground、Rock、Stump、Root、Grass 和 Bush Prefab 编辑。

## Inspector 配置

玩家对象 `Player Placeholder - 1.7m` 使用 `CharacterController`，`Height = 1.7`、`Radius = 0.32`、`Center = (0, 0.85, 0)`、`Step Offset = 0.25`、`Slope Limit = 45`。`CraterPlayerMovement` 使用 `Move Speed = 4.5`、`Gravity = -24`、`Grounded Stick = -2`。

摄像机对象 `Crater Arena Camera` 使用 Orthographic，`Orthographic Size = 13.5`、`Near Clip = 0.1`、`Far Clip = 100`、`Pitch = 52`、`Offset = (0, 15, -13)`、`Follow Sharpness = 7`、`Arena Half Extents = (11.2, 11.2)`。Target 指向玩家对象，摄像机不提供自由旋转输入。

环境使用暖色方向光，方向光开启 Soft Shadows，强度约 1.1。冷色点光作为环境填充，避免地面暗部变成纯黑。所有岩石和树桩 Prefab 带 MeshCollider，地面 Prefab 带非凸 MeshCollider，玩家只使用 CharacterController。

## 运行测试

1. 运行菜单 `RogueLike25D/Build Crater Arena 001`，确认 Console 输出 `CRATER ARENA 001 build completed`。
2. 打开 `Assets/Scenes/CraterArena001.unity` 并点击 Play。
3. 按住 W、A、S、D 或方向键，确认角色可以在中央开放区移动，斜向移动速度不会变快。
4. 走向岩石、树桩和地图边缘，确认 CharacterController 被碰撞体挡住。
5. 让角色走到四个方向，确认摄像机平滑跟随并保持固定俯视角度。
6. 选择 `File > Build Profiles`，把 `CraterArena001.unity` 作为唯一测试场景构建一次 PC Standalone，重复第 3–5 步。

这轮环境没有有效 Unity Editor 许可证，因此批处理场景生成和运行截图尚未执行。源码级 C# 编译检查已通过，实际 Play 和 Standalone 画面需要在有许可证的 Unity 编辑器中完成。

## 美术基准

后续房间沿用本房间的低饱和旧色、深褐色不规则轮廓、手绘色块、泥土污渍、裂纹和真实三维体积标准。概念图不作为运行时资产替代品，运行时使用的模型和贴图均保存在项目目录中。
