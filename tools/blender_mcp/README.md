# Blender MCP 本地启动

项目的 Blender MCP 下载内容放在 `.tools`，不会进入 Unity 资源目录。

先启动 Blender 桥接端。在 PowerShell 中运行以下命令，随后 Blender 会打开并监听本机 `127.0.0.1:9876`。

```powershell
.\tools\blender_mcp\start_blender_mcp.ps1
```

再启动 MCP stdio 服务。把 `tools/blender_mcp/mcp-config.json` 的内容填入所用 MCP 客户端的服务器配置即可。也可以直接运行以下命令查看服务是否能正常列出工具。

```powershell
@'{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}'@ |
  .\tools\blender_mcp\run_server.cmd
```

当前 ChatGPT 网页会话不会自动读取本机的 MCP 配置，所以本地服务启动后，需要在支持本地 MCP 的客户端中加载 `mcp-config.json`。Blender 插件和服务仍然可以在本机独立运行。
