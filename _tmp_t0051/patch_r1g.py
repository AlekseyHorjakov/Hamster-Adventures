# -*- coding: utf-8 -*-
"""Патч gen_r1f -> gen_r1g (R1: цифры ТЗ §11): камни 5-8 %, контур 2-3 %, C темнее (D6), кромка темнее,
промоина B выразительнее."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1f.py"), encoding="utf-8").read()

# --- 1. камни: 5 средних (60-115 px) + 9 мелких => 5-8 % серого
old = """    mids = {"A": [(112, 0), (104, 1)], "B": [(92, 0), (78, 1)], "C": [(84, 0), (70, 1)]}[variant]
    xsf = {"A": (0.16, 0.55), "B": (0.26, 0.66), "C": (0.34, 0.60)}[variant]
    for (tw, si), fx in zip(mids, xsf):
        place_stone(stone_sprite(stones_lib[si], tw, 0.92),
                    int(fx*W), Y_FAR + int(PLANE*rnd.uniform(0.42, 0.64)))"""
new = """    mids = {"A": [112, 104, 88, 78, 70], "B": [104, 96, 84, 74, 66], "C": [96, 88, 80, 72, 64]}[variant]
    xsf = {"A": (0.13, 0.34, 0.55, 0.72, 0.88), "B": (0.18, 0.40, 0.62, 0.80, 0.92),
           "C": (0.22, 0.43, 0.60, 0.75, 0.90)}[variant]
    for i, tw in enumerate(mids):
        place_stone(stone_sprite(stones_lib[i % 2], tw, 0.86),
                    int(xsf[i]*W), Y_FAR + int(PLANE*rnd.uniform(0.30, 0.72)))"""
assert old in s; s = s.replace(old, new)

# --- 2. контур комьев: 12 колец, толщина 4
s = s.replace("        if len(picks) >= 11: break", "        if len(picks) >= 12: break")
s = s.replace("od.line(pts, fill=HEX['outline'] + (255,), width=3, joint=\"curve\")",
              "od.line(pts, fill=HEX['outline'] + (255,), width=4, joint=\"curve\")")

# --- 3. кромка темнее (норма 66-69) 
s = s.replace("P = np.where(yy >= 299, 67.0 - 1.2*np.clip((yy-299)/20.0, 0, 1), P)",
              "P = np.where(yy >= 299, 63.0 - 1.2*np.clip((yy-299)/20.0, 0, 1), P)")
s = s.replace("P = np.where((yy >= 271) & (yy < 299), 75.0 - 8.0*g2, P)",
              "P = np.where((yy >= 271) & (yy < 299), 75.0 - 12.0*g2, P)")

# --- 4. C: пятно темнее (D6: Δ>=4 luma) и площаднее (18-24 %)
s = s.replace("L = L*(1-pw) + (69.0 + 0.30*(L-75.0))*pw",
              "L = L*(1-pw) + (54.0 + 0.35*(L-75.0))*pw")

# --- 5. B: промоина глубже (ядро 46) 
s = s.replace("L = L*(1-gw) + (52.0 + 4.0*(L-75.0)/25.0)*gw",
              "L = L*(1-gw) + (46.0 + 5.0*(L-75.0)/25.0)*gw")
s = s.replace("L = L*(1-rw) + (98.0)*rw", "L = L*(1-rw) + (101.0)*rw")

# --- 6. трава на кромке: чуть выше и гарантированно различна по вариантам
s = s.replace("hgt = rnd.randint(8, 16)", "hgt = rnd.randint(10, 16)")
io.open(os.path.join(d, "gen_r1g.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1g.py")
