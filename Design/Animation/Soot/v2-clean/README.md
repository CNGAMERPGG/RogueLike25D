# 清晰版猫猫 A

生成模式：imagegen edit。参考图为保留的五张原版部件图，逐视角编辑。完整提示词与源输出记录见 [prompts.json](prompts.json)。

保留轮廓、服装、配色、九部件布局和八方向运动映射，移除密集排线与噪点。Unity 用 PaperCutout 材质渲染：内部实色、轮廓裁切、AlphaToMask 关闭。贴图无压缩、无 mipmap，保持原始分辨率。

引擎导出的预览：soot-idle-8directions.gif 与 soot-walk-8directions.gif；各 24 帧、10 fps、2.4 秒循环。原版艺术与四个人设继续保留。
