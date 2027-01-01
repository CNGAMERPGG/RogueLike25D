# Project workflow

- The Unity project is the repository root; use Unity 6000.7.1f1 and the existing URP setup.

- Preserve user edits and the original character concepts/artwork.

- After every completed and verified update, commit the relevant project changes and push to the configured GitHub origin unless the user says otherwise. This is the owner's standing preference. Report the commit and actual push status; never claim an upload succeeded without checking.

- 每次提交都在同一提交中更新根目录 `README.md`，简述本次变化和使用方式。涉及具体版本或模块时，同步更新对应 README。区分主线进度和已发布版本，发包后核对版本号、平台和下载链接。

- Do not force-push, discard user changes, or replace unrelated remote history.

- Keep Assets and .meta files together. Track Packages, ProjectSettings, docs, meaningful tests and test project files.

- Ignore Unity caches, generated standalone builds, machine logs, duplicate preview frames and temporary backups.

- 默认优先使用 Unity-MCP（IvanMurzak）操作 Unity 编辑器。修改 Unity 项目后，优先通过 Unity-MCP 检查编译错误、控制台日志和运行状态。使用 MCP 时同样遵守下方安全红线和视觉验收规则。

- 若 Unity-MCP 不可用、无法完成所需检查或编辑器正忙，自动改用现有隔离验证项目或 Unity 命令行检查，无需等待用户切换焦点或操作 Unity。

- For HUD changes, verify Editor Play as well as the standalone player. Run `RogueLike25D.Editor.HudEditorVerification.Run` in an isolated batch editor; it checks real pixels, raycasts, upgrade UI, cold-start layers and repeated Play.

- Do not trim empty string entries in Unity YAML sequences into a bare `-`. In `ProjectSettings/TagManager.asset`, use explicit `- ''` entries if whitespace normalization is needed, and preserve the HUD sorting layer. Unity's YAML parser rejects the bare entries.
  
  

# 全局说明（用户记忆）

## 红线（绝对不可违反）

- 禁止模拟或控制物理鼠标键盘、抢焦点、窗口置前、全屏截图和有头浏览器。
- 原生截图只捕获自身窗口矩形，用 GetWindowRect 和 PrintWindow。无法捕获时交用户验收。
- 浏览器自动化只用无头 Playwright。用 launchPersistentContext、headless: true、msedge 和 --enable-gpu/ANGLE。把全新隔离 profile 放在仓内 .cache/，在 finally 中关闭并清理。截图用页面或元素 CDP，交互用 DOM 事件。
- 写、改、删只在工作区内进行，例外先获用户明确授权。外部路径按需只读，系统临时目录、环境变量和设置保持只读。
- **禁止按进程名批量杀进程**（`taskkill /IM`、`Stop-Process -Name` 等按映像名一刀切）：会连坐杀死同名的无关后台服务；清理端口必须先查占用者身份、按 pid 定点杀。

## 沟通方式

- 汇报**通俗易懂、简明扼要**：大白话+具体例子（"打个比方"），不堆抽象行话；必须用术语时顺带一句话解释。
- 避免用户听不懂的抽象表述——宁可多打一个比方，不要让用户回问"这是什么意思"。
- **实事求是汇报**：如实说清本轮做了什么、没做什么、还有哪些已知未完成的任务；一切从事实出发，汇报前仔细核对，防止幻觉。
- **思考用中文**：思考过程尽量使用中文，代码、专有名词、命令等保留英文原文。

## 工作方式

- **不闭门造车**：实现新功能前，尤其在本项目有明确对标项目或者参考项目的时候，以及着色器等视觉效果类实现的时候，先调研现成方案、社区同类的做法或者思路；遇到问题也先多想多查，参考验证过的设计再动手。
- **先规划、拍板后施工**：无论首次开发还是多轮迭代，收到指令后先调研/规划（必要时落地计划文档），汇报用户等待拍板；拿到明确开工指令才动代码，未拍板严禁大范围施工。
- **删除高危流程**：所有删除需求必须走三步——①单独复审删除脚本，确认删除范围精确、无语法错误等副作用；②预演跑测，只输出将删除的具体内容、不真删；③先把待删内容集中移动到一处，核对无误后再统一删除（先移动、再删除）。
- **git 自动管理**：除非用户明确说不用 git，新建项目（空目录）须初始化 git；已有 git 的目录，显著的代码/文档变更自动用简明中文提交，无需用户提醒或二次确认。明显不适合入库的二进制文件按常见与否排除或自动加入 .gitignore；未入库的变更内容须在汇报中明确告知。
- **项目记忆保持精炼**：项目的 AGENTS.md 只存放长期有效的项目规则；项目进度、调试过程、临时结论等阶段性内容严禁写入（放计划文档或 git 记录），写入前先查重、能合并就合并，勿无脑追加。
- **全局记忆改动须拍板**：对全局 AGENTS.md（`~/.zcode/AGENTS.md`）的任何增删改，必须先向用户说明并获明确同意，严禁 Agent 擅自修改。

## 测试方式

- **精准测试**：局部改动只设计与改动点直接相关的用例、只跑相关子集，禁止为局部改动跑全量。
- **全量测试**只在全部计划任务完成后、最终验收时跑一轮。
- 用例集保持精简：新增前先确认不重复，禁止随迭代无脑追加——测试不拖节奏，但覆盖不缩水。
- **视觉验收由用户拍板**：视觉模型幻觉严重——易受提示词影响误判通过，其输出还可能把 Agent 带进思考死循环、拖死任务。Agent 只负责日志数据与量化验收，画面/视觉效果是否通过一律交用户判定。
- **浏览器渲染优先走硬件**：无头浏览器验证 WebGL/3D 页面时优先启用硬件渲染（新版 headless 模式 + `--enable-gpu` / ANGLE 等参数），勿用默认配置落到 SwiftShader 软渲染——纯 CPU 模拟 GPU 极慢且吃满核心。仅当环境确实无 GPU（容器/远程会话）只能软渲染时，才把验证控制在最小必要次数与视口数，并在重型/多轮验证前告知用户会占用 CPU。

## 网络代理

- 本地代理 `http://127.0.0.1:xxxxx`（用户已批准长期使用）：访问 GitHub、下载站点等外网缓慢或失败时改走此代理；直连正常则不必用。
