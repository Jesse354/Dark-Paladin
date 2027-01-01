"""Composite body + bone preview passes written by build_rig.py into previews/rig_front.png and rig_side.png."""
import os
from PIL import Image
PREV = os.path.join(os.path.dirname(os.path.abspath(__file__)), "previews")
for v in ("front", "side"):
    b = os.path.join(PREV, f"_body_{v}.png")
    k = os.path.join(PREV, f"_bones_{v}.png")
    out = Image.alpha_composite(Image.open(b).convert("RGBA"), Image.open(k).convert("RGBA")).convert("RGB")
    out.save(os.path.join(PREV, f"rig_{v}.png"))
    os.remove(b); os.remove(k)
    print("wrote", f"rig_{v}.png", out.size)
