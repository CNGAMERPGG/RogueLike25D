# Rendering clarity adjustment

The Game view layout was configured with Low Resolution Aspect Ratios enabled and a 1.25x display zoom. The original camera orthographic size was 6.5. PC URP render scale was already 1.0; character textures were already uncompressed, without mipmaps, with a 2048 max import size (source atlases: 1254x1254).

Changes:
- PlayerController25D.cameraSize defaults to 4.2; Awake applies it to the follow camera.
- PC URP MSAA changed from 1 sample (off) to 4 samples. The PC renderer uses Forward+, which supports MSAA.
- The camera allows MSAA and disallows dynamic resolution.
- Original files are retained next to this note as *-before files.

Editor display settings still require user action: stop Play, open the Game view aspect dropdown, disable Low Resolution Aspect Ratios, and use 1x display zoom. A fixed resolution may use a fit scale below 1x if the Game view is smaller than the render target.

After importing, enter Play again. Camera Size is adjustable on the PlayerController25D component; it changes world framing, not texture resolution.
