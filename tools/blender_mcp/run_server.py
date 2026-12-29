"""Start the project-local Blender MCP stdio server.

The downloaded source and the offline compatibility packages are kept under
``.tools`` so they do not become Unity project assets.  This entry point keeps
the MCP client command short and stable.
"""

from __future__ import annotations

import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
COMPAT = ROOT / ".tools" / "mcp_compat"
SOURCE = ROOT / ".tools" / "blender_mcp" / "mcp"
if not SOURCE.is_dir():
    SOURCE = ROOT / ".tools" / "blender_mcp-main" / "mcp"

if not SOURCE.is_dir():
    raise SystemExit(
        "Blender MCP source was not found. Extract blender_mcp-main.zip to "
        f"{ROOT / '.tools' / 'blender_mcp'} first."
    )

sys.path.insert(0, str(COMPAT))
sys.path.insert(1, str(SOURCE))

from blmcp import main  # noqa: E402


if __name__ == "__main__":
    raise SystemExit(main())
