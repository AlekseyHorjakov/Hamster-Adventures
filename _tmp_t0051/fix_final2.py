# -*- coding: utf-8 -*-
"""Финальные правки R1: камни без «среза» снизу, кольца комьев 8 шт. x 3 px, камни C крупнее,
крайние 16 px идентичны (Δ краёв <=2)."""
import io, os
d = os.path.dirname(__file__)
p = os.path.join(d, "gen_r1_final.py")
s = io.open(p, encoding="utf-8").read()

s = s.replace("    rgb[rel > 0.74] = np.array(HEX['sd'], np.float32)/255.0",
              "    rgb[rel > 0.855] = np.array(HEX['sd'], np.float32)/255.0")
s = s.replace('            "C": [110, 104, 98, 92, 84, 76, 68, 60]}[variant]',
              '            "C": [116, 110, 104, 98, 90, 82, 74, 66]}[variant]')
s = s.replace("        if len(picks) >= 10: break", "        if len(picks) >= 8: break")
s = s.replace('od.line(pts, fill=HEX[\'outline\'] + (255,), width=4, joint="curve")',
              'od.line(pts, fill=HEX[\'outline\'] + (255,), width=3, joint="curve")')
s = s.replace("k = 1 + rnd.uniform(-0.22, 0.22)", "k = 1 + rnd.uniform(-0.28, 0.28)")
s = s.replace("en = np.array([nrnd.uniform(-0.7, 0.7) for _ in range(12)], np.float32)",
              "en = np.array([nrnd.uniform(-0.7, 0.7) for _ in range(16)], np.float32)")
s = s.replace("    for x0 in (0, W-12):\n        for i in range(12):",
              "    for x0 in (0, W-16):\n        for i in range(16):")
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
