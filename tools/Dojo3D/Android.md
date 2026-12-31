# 月泉台演武场 · Android

横屏运行，使用 ARM64 测试签名 APK。只有月泉台，桌面项目保留两个场地。

- 在演武设置或编织页上方换人。选择星轨术士后，技能 1 默认为短杖五式，技能 2 为护盾，技能 3 起飞并可再次升空，技能 4 地面跃迁、空中冲刺。进入技能 1 的预设可直接试用「星核坍缩」。详见 [短杖配方](README.md#星轨术士与太刀剑士)。
- 左摇杆移动。右侧 1～4 对应四条可编辑连段。轻触辅助瞄准，按住拖动调方向。出招时浮出实际动作名。
- 顶部中央切换木桩和月卫、调整数量、复位或模拟受击。「按键布局」可交换双手位置、缩放技能键。
- 右上进入编织。先切换「技能1」至「技能4」，点格子再点词条，或把词条直接拖入格子。同格叠加或融合，分格连续释放。
- 拖单行只移动这一行，拖顶部把手移动整格。拖到两格之间可以插入。选中一行后用加减调数量，或移除整行。超过三行点格头翻页。离开编织会保存配置。

## 复现构建

使用 Windows、Unity 6000.7.1f1、Android Build Support 及匹配的 SDK、NDK、OpenJDK。使用新目录作为构建副本，避免改动正在使用的桌面工程。资源被移除或改名后请换空目录重新生成。

```powershell
./tools/Dojo3D/Build-DojoAndroid.ps1 -Editor 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe' -ProjectPath 'E:\Unity\DojoAndroidStage'
```

脚本仅复制演武场依赖及选定的音频，拒绝打入额外场景和断崖贴图。输出在副本的 `Build/Moonwell-Dojo3D-Android-v2.apk`，构建日志为 `DojoAndroidBuild.log`。开发验证可用 `-dojo3dVerify -dojo3dTouchOnly` 在桌面开发播放器运行虚拟触控用例。
