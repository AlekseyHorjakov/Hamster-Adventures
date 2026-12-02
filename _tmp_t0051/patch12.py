# -*- coding: utf-8 -*-
"""Патч gen_floor11 -> gen_floor12: тоньше промоина, камень вкопан в ком грунта."""
import io, os
d = os.path.dirname(__file__)
src = io.open(os.path.join(d, "gen_floor11.py"), encoding="utf-8").read()

src = src.replace("_gully(canvas, rnd, cx-70, cy+2, 220, 15, tilt=6)",
                  "_gully(canvas, rnd, cx-70, cy+2, 230, 8, tilt=6)")
src = src.replace("_gully(canvas, rnd, cx+110, cy-4, 190, 12, tilt=-5)",
                  "_gully(canvas, rnd, cx+120, cy-4, 200, 6, tilt=-5)")
src = src.replace("dd.line(top, fill=C['out']+(255,), width=3, joint=\"curve\")",
                  "dd.line(top, fill=C['out']+(255,), width=2, joint=\"curve\")")

old = "    contact_shadow(canvas, cx+6, cy+int(st.height*0.46), int(st.width*0.56), int(st.height*0.24), 120)"
new = """    emb = Image.new('L', canvas.size, 0)
    ImageDraw.Draw(emb).ellipse([cx-int(st.width*0.62), cy+int(st.height*0.06),
                                 cx+int(st.width*0.62), cy+int(st.height*0.54)], fill=255)
    canvas.paste(Image.new('RGBA', canvas.size, C['mid']+(255,)), (0, 0), emb.filter(ImageFilter.GaussianBlur(18)))
    contact_shadow(canvas, cx+6, cy+int(st.height*0.46), int(st.width*0.56), int(st.height*0.24), 125)"""
assert old in src
src = src.replace(old, new)
io.open(os.path.join(d, "gen_floor12.py"), "w", encoding="utf-8").write(src)
print("patched -> gen_floor12.py")
