# CRATER ARENA 001 Unity 6 URP 场景结构

场景路径为 `Assets/Scenes/CraterArena001.unity`。`Assets/Editor/CraterArena001Builder.cs` 负责生成场景，地图根节点使用 Blender 导出的 `Assets/Art/CraterArena001/Blender/CraterArena001_Map.fbx`。打开 Unity 后运行菜单 `RogueLike25D/Build Crater Arena 001` 即可创建和更新场景。

## 场景层级

```text
CRATER ARENA 001 - Wild Meteor Crater
├── Blender imported CRATER ARENA 001
│   ├── CraterGround_24m
│   ├── Perimeter and middle props
│   ├── Crater rim debris
│   └── Exposed roots and dry vegetation
├── Unity crater rim color accent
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
- 中央陨石坑由多圈地形网格组成，中心低于外圈，环带有独立的颜色强调。
- 中央开放区不放置大型障碍物。
- 中间区域放置中型岩石、少量根系、枯草和灌木。
- 外围区域放置大型岩石、树桩、倒木和密集植被。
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
