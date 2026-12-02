from PIL import Image
import os
R = r"D:\dev\Hamster-Adventures\Hamster Adventures"
A = os.path.join(R,"Assets","Art","Level01","Arena")
E = os.path.join(R,"Docs","Evidence","T-0051")
OUT = os.path.join(R,"_tmp_t0042_verdict","crops")
os.makedirs(OUT, exist_ok=True)

def crop(src, box, scale, name):
    im = Image.open(src).convert("RGBA")
    c = im.crop(box)
    c = c.resize((int(c.width*scale), int(c.height*scale)), Image.NEAREST)
    p = os.path.join(OUT, name)
    c.save(p)
    print(name, c.size)

crop(os.path.join(A,"ArenaFloor_Plane_A.png"), (120,120,320,300), 3, "A_rock_zoom.png")
crop(os.path.join(A,"ArenaFloor_Plane_A.png"), (390,30,560,170), 3, "A_ring_zoom.png")
crop(os.path.join(A,"ArenaFloor_Plane_A.png"), (880,250,1180,320), 3, "A_edge_zoom.png")
crop(os.path.join(E,"floor_seam_test.png"), (1900,0,2200,320), 2, "seam_AB_zoom.png")
