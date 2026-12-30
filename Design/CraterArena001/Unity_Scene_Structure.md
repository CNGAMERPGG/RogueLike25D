# CRATER ARENA 001 Unity 6 URP 场景结构

场景路径为 `Assets/Scenes/CraterArena001.unity`。`Assets/Editor/CraterArena001Builder.cs` 负责生成场景，地图碰撞几何使用 Blender 导出的 `Assets/Art/CraterArena001/Blender/CraterArena001_Concept_Map.fbx`，最终视觉层使用用户提供的概念图纹理 `Assets/Art/CraterArena001/Textures/CraterArena001_ConceptFloor.png`。打开 Unity 后运行菜单 `RogueLike25D/Build Crater Arena 001` 即可创建和更新场景。

## 场景层级

```text
CRATER ARENA 001 - Wild Meteor Crater
├── Blender imported CRATER ARENA 001
│   ├── Rectangular playable floor and cliff layers
│   ├── Perimeter boulders and meteor boulder
│   ├── Dead trees, roots and broken stumps
│   └── Dry grass and ground cracks
├── Concept art floor detail
├── Playable area boundary
│   └── Playable center landing zone
├── Unity vegetation clusters
│   ├── Unity dry grass clusters
│   └── Unity thorn bushes
├── Player Placeholder - 1.7m
│   ├── Low poly placeholder body
│   └── Placeholder head
├── Crater Arena Camera
├── Warm overcast key light
└── Cool ambient fill
```

## 场景空间

- 地面目标尺寸约 `24m × 24m`，最终轮廓为不规则多边形。
- 地图尺寸约为 `24m × 24m`，地面边缘保留约 `0.62m` 的三维厚度。
- 中央开放地面使用概念图视觉层，保留原图的拼接地面、裂缝和污渍。
- Blender FBX 的方形断崖、岩石、枯树、树桩和草丛保留为碰撞与可编辑几何。
- `Playable area boundary` 将玩家限制在中央矩形可玩区域内，半尺寸约为 `11.3m × 6.15m`，概念图本身不影响碰撞。
- 边界区域由地面侧面、岩石断面、根系和自然堆积物形成三维厚度。

## Prefab 结构

每个环境 Prefab 使用相同的结构。

```text
CraterRock_A
├── Ink outline
└── Hand painted body
```

`Hand painted body` 引用真实三维网格和 URP 材质。`Ink outline` 使用略微扩张的背壳网格和深褐色材质，便于检查外轮廓。岩石、树桩和地面 Prefab 带碰撞体。草簇默认不带碰撞体，灌木只在形成边界读形时添加简化碰撞。

## 玩家对象

`Player Placeholder - 1.7m` 使用 `CharacterController`。

| 属性 | 数值 |
|---|---:|
| Height | 1.7 |
| Radius | 0.32 |
| Center | `(0, 0.85, 0)` |
| Step Offset | 0.25 |
| Slope Limit | 45 |
| Move Speed | 4.5 |
| Gravity | -24 |
| Grounded Stick | -2 |

移动脚本为 `PlayerMovement.cs`，使用 Unity Input System 的 `Keyboard.current`，支持 WASD 和方向键，输入向量使用 `ClampMagnitude` 处理对角线速度。
脚本会把玩家位置限制在可玩半径 `10.55m` 内，避免走出陨石坑地面碰撞范围。

## 摄像机对象

`Crater Arena Camera` 使用 Orthographic Camera 和 `CameraFollow.cs`。

| 属性 | 数值 |
|---|---:|
| Position Offset | `(0, 15, -13)` |
| Pitch | `52°` |
| Orthographic Size | `13.5` |
| Follow Sharpness | `7` |
| Arena Half Extents | `(11.2, 11.2)` |
| Near Clip | `0.1` |
| Far Clip | `100` |

摄像机不提供自由旋转输入。LateUpdate 中对目标位置进行边界限制，再用指数平滑跟随。

## 光照和色彩

- 环境模式为 Trilight。
- 天空环境使用中性偏暖灰色。
- 方向光使用接近中性的颜色、Soft Shadows 和约 `1.1` 强度。
- 点光使用低强度冷色填充，避免接触阴影变成纯黑。
- 材质 Smoothness 约为 `0.05`，Metallic 为 `0`。
- 颜色贴图使用 sRGB，优先保留手绘色块和污渍关系。
- Unity 材质使用 URP Unlit，概念图纹理负责最终画面，Blender 几何材质负责碰撞对象和编辑预览。

## 生成和检查

1. 确认项目使用 Unity `6000.7.1f1` 和现有 URP。
2. 运行 `RogueLike25D/Build Crater Arena 001`。
3. 检查 `Assets/Art/CraterArena001/Meshes`、`Materials`、`Textures` 和 `Prefabs` 是否生成。
4. 打开 `Assets/Scenes/CraterArena001.unity`。
5. 运行 `RogueLike25D/Verify Crater Arena 001`。
6. 检查 `Design/CraterArena001/Verification/editor-result.json` 和 `unity-crater-preview.png`。
7. Play 模式下使用 WASD 或方向键移动玩家。
8. 进行 PC Standalone 构建，再重复移动和摄像机检查。

场景只包含环境、玩家占位角色、摄像机和环境光照，不包含敌人、战斗、技能、UI、联机和房间流程。
