import os
from PIL import Image, ImageDraw

OUT_DIR = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio\references"
os.makedirs(OUT_DIR, exist_ok=True)

def draw_pose_sheet(out_path, cell=256):
    # 4 columns x 2 rows
    W, H = cell * 4, cell * 2
    img = Image.new("RGBA", (W, H), (255, 255, 255, 255))
    draw = ImageDraw.Draw(img)

    # Biomechanical 8-frame East walk cycle (facing right +X)
    # (pelvis_dy, torso_lean_deg, left_thigh_deg, left_knee_deg, right_thigh_deg, right_knee_deg, front_arm_deg, front_forearm_deg, back_arm_deg)
    # Angles: 0 = straight down, + = forward (+X), - = backward (-X)
    import math

    frames = [
        # F0: Contact A (Left leg forward heel strike, Right leg back push-off)
        (  3,  6,  28,  -6, -24, -18,  28,  55, -22),
        # F1: Down A (Left planted absorbing weight, Right lifting)
        (  8,  7,  14, -16, -10, -45,  24,  58, -12),
        # F2: Passing A (Left vertical support, Right swinging forward knee bent)
        ( -2,  5,  -4,  -6,  18, -58,  26,  62,   0),
        # F3: High Point A (Left push-off, Right reaching forward)
        ( -4,  6, -18, -12,  32, -16,  32,  60,  10),
        # F4: Contact B (Right leg forward heel strike, Left leg back push-off)
        (  3,  6, -24, -18,  28,  -6,  34,  58, -18),
        # F5: Down B (Right planted absorbing weight, Left lifting)
        (  8,  7, -10, -45,  14, -16,  30,  62, -10),
        # F6: Passing B (Right vertical support, Left swinging forward knee bent)
        ( -2,  5,  18, -58,  -4,  -6,  28,  60,   4),
        # F7: High Point B (Right push-off, Left reaching forward)
        ( -4,  6,  32, -16, -18, -12,  26,  54,  -8),
    ]

    s = cell / 256.0
    ground_y = int(220 * s)

    def limb(p, angle_deg, length):
        rad = math.radians(angle_deg)
        return (p[0] + math.sin(rad) * length, p[1] + math.cos(rad) * length)

    for idx, (dy, lean, lt, lk, rt, rk, fa, ffa, ba) in enumerate(frames):
        ox = (idx % 4) * cell
        oy = (idx // 4) * cell
        cx = ox + int(128 * s)

        # Ground line
        draw.line([(ox + 16*s, oy + ground_y), (ox + cell - 16*s, oy + ground_y)], fill=(180, 180, 180, 255), width=max(1, int(2*s)))

        hip = (cx, oy + int((145 + dy) * s))
        neck = (hip[0] + math.sin(math.radians(lean)) * 38 * s, hip[1] - math.cos(math.radians(lean)) * 38 * s)
        head = (neck[0] + 2 * s, neck[1] - 20 * s)

        # Right/Back leg (Blue - distinct color!)
        r_knee = limb(hip, rt, 34 * s)
        r_foot = limb(r_knee, rt + rk, 34 * s)
        draw.line([hip, r_knee, r_foot], fill=(30, 90, 220, 255), width=max(2, int(6*s)))
        draw.line([r_foot, (r_foot[0] + 12*s, r_foot[1])], fill=(30, 90, 220, 255), width=max(2, int(5*s)))

        # Back arm (Purple)
        b_elbow = limb(neck, ba, 24 * s)
        b_hand = limb(b_elbow, ba + 20, 22 * s)
        draw.line([neck, b_elbow, b_hand], fill=(160, 50, 200, 255), width=max(2, int(4*s)))

        # Torso spine (Dark Gray)
        draw.line([hip, neck], fill=(40, 40, 40, 255), width=max(2, int(7*s)))

        # Left/Front leg (Red/Orange - distinct color!)
        l_knee = limb(hip, lt, 34 * s)
        l_foot = limb(l_knee, lt + lk, 34 * s)
        draw.line([hip, l_knee, l_foot], fill=(230, 60, 30, 255), width=max(2, int(6*s)))
        draw.line([l_foot, (l_foot[0] + 12*s, l_foot[1])], fill=(230, 60, 30, 255), width=max(2, int(5*s)))

        # Front conjuring arm (Green - arcane ready stance)
        f_elbow = limb(neck, fa, 24 * s)
        f_hand = limb(f_elbow, fa + ffa, 22 * s)
        draw.line([neck, f_elbow, f_hand], fill=(20, 190, 70, 255), width=max(2, int(5*s)))
        draw.ellipse([f_hand[0]-5*s, f_hand[1]-5*s, f_hand[0]+5*s, f_hand[1]+5*s], fill=(50, 255, 110, 255))

        # Head & Horns (Gold)
        r_h = 16 * s
        draw.ellipse([head[0]-r_h, head[1]-r_h, head[0]+r_h, head[1]+r_h], outline=(200, 150, 20, 255), width=max(2, int(3*s)))
        # Horns curve up
        draw.arc([head[0]-14*s, head[1]-34*s, head[0]+18*s, head[1]-4*s], start=160, end=350, fill=(220, 170, 30, 255), width=max(2, int(3*s)))

        # Frame label
        draw.text((ox + 8*s, oy + 8*s), f"F{idx}", fill=(80, 80, 80, 255))

    img.save(out_path)
    print("Saved pose sheet:", out_path, img.size)

if __name__ == "__main__":
    draw_pose_sheet(os.path.join(OUT_DIR, "pose_guide_walk_e_1024x512.png"), cell=256)
