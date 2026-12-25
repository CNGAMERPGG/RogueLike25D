# v42 三种精英的独立外观与多方向动作

E1灰烬鹿祭司、E2荒钟行者、E3缚灯蛾后均制作正式素材。每种五个方向，各有待机、行走、施法三套姿势，左右镜像覆盖八方向。行走按真实位移推进，施法由真实GAS施法/释放状态驱动，暂停时保持姿势。Sprite以足部为锚，伸手、木槌和悬灯不改变脚底位置。鹿祭司与钟行者的后斜视图已校正为背部，鹿祭司的半透明背景已重新生成清除。

第2/4/6/8分钟的四只精英按E1、E2、E3、E1轮换。三者保留原有高生命、慢速、追踪迁移、三段扇形与双圈弹幕；击杀直接升一级、恢复状态并选择金边紫底特殊卡，不再额外掉经验球。该版聚焦外观，不调整现有精英数值或控制抗性。普通R1鸦巫和M3空心朽木素材保持。

精英从初始化起就创建独立纸片角色，不先生成普通鸦巫再换皮。血条、指针和受击飘字使用新头顶锚点；闪白、死亡消散、C接触影与迁移后的步伐重置均支持新角色。

![三种精英与普通鸦巫](elite-pair-in-forest.png)

![八方向待机](elite-pair-eight-directions.png)

![八方向步行](elite-pair-walk-poses.png)

![八方向施法](elite-pair-cast-poses.png)

原画候选三版完整保留。使用内置imagegen生成透明原图，Unity直接切分Sprite矩形，未程序修改PNG。素材位于 [E1](../../../../Assets/Resources/Enemies/Elites/AshAntler/E1-atlas.png)、[E2](../../../../Assets/Resources/Enemies/Elites/HollowBell/E2-atlas.png)、[E3](../../../../Assets/Resources/Enemies/Elites/LanternMoth/E3-atlas.png)。完整提示词含修正步骤见 [prompts.json](prompts.json)，源文件一致性见 [image-manifest.json](image-manifest.json)。
核心 177 项、Windows完整回归 811 项、Editor Play 27 项通过。
