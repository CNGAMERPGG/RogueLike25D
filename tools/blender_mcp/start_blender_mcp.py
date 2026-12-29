"""Load the downloaded MCP bridge into this Blender process.

Run this with Blender's ``--python`` option.  In an interactive Blender
session the bridge is serviced by a timer.  In background mode it uses the
blocking loop, which is useful for a dedicated headless Blender worker.
"""

from __future__ import annotations

import json
import importlib.util
import os
import sys
from pathlib import Path

import bpy  # type: ignore


ROOT = Path(__file__).resolve().parents[2]
ADDON_CANDIDATES = (
    ROOT / ".tools" / "blender_mcp_runtime" / "blender_mcp_addon",
    ROOT / ".tools" / "blender_mcp_addon_release",
)
ADDON_ROOT = next((path for path in ADDON_CANDIDATES if (path / "__init__.py").is_file()), None)
if ADDON_ROOT is None:
    raise RuntimeError(
        "The Blender MCP add-on copy was not found under .tools. "
        "Install mcp-1.0.3.zip first."
    )

spec = importlib.util.spec_from_file_location(
    "blender_mcp_addon",
    ADDON_ROOT / "__init__.py",
    submodule_search_locations=[str(ADDON_ROOT)],
)
if spec is None or spec.loader is None:
    raise RuntimeError(f"Could not load Blender MCP add-on from {ADDON_ROOT}")
addon = importlib.util.module_from_spec(spec)
sys.modules["blender_mcp_addon"] = addon
spec.loader.exec_module(addon)
from blender_mcp_addon import execute_interactive, mcp_to_blender_server  # noqa: E402


HOST = os.environ.get("BLENDER_MCP_HOST", "127.0.0.1")
PORT = int(os.environ.get("BLENDER_MCP_PORT", "9876"))
mcp_to_blender_server.start(HOST, PORT)

if os.environ.get("BLENDER_MCP_TEST_ONLY") == "1":
    print("MCP_BRIDGE_BIND " + json.dumps({"running": mcp_to_blender_server.is_running(),
                                             "host": HOST, "port": PORT}), flush=True)
    mcp_to_blender_server.stop()
    print("MCP_BRIDGE_STOP " + json.dumps({"running": mcp_to_blender_server.is_running()}), flush=True)
elif bpy.app.background:
    from blender_mcp_addon import execute_blocking
    print("MCP_BRIDGE_RUNNING " + json.dumps({"host": HOST, "port": PORT}), flush=True)
    execute_blocking.run()
else:
    bpy.app.timers.register(execute_interactive.run, first_interval=0.1, persistent=True)
    print("MCP_BRIDGE_RUNNING " + json.dumps({"host": HOST, "port": PORT}), flush=True)
