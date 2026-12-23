"""
LOBBY 던전 1 아트 생성 스크립트 (피그마 파일 'LOBBY - 던전 1 아트' 와 같은 팔레트, 같은 도형 구성)
출력: out/Textures, out/Workers, out/Icons, out/UI
"""
import math
import os
import shutil
import sys

import cairocffi as cairo

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
FONT = "Noto Sans CJK KR"


def hx(h, a=1.0):
    h = h.lstrip("#")
    return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)


def surface(w, h):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)
    return s, cairo.Context(s)


def save(s, sub, name):
    d = os.path.join(OUT, sub)
    os.makedirs(d, exist_ok=True)
    s.write_to_png(os.path.join(d, name + ".png"))


def rect(c, x, y, w, h, col, r=0):
    c.set_source_rgba(*col)
    if r <= 0:
        c.rectangle(x, y, w, h)
    else:
        r = min(r, w / 2, h / 2)
        c.new_sub_path()
        c.arc(x + w - r, y + r, r, -math.pi / 2, 0)
        c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
        c.arc(x + r, y + h - r, r, math.pi / 2, math.pi)
        c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi)
        c.close_path()
    c.fill()


def ell(c, x, y, w, h, col, a0=0, a1=2 * math.pi):
    c.save()
    c.translate(x + w / 2, y + h / 2)
    c.scale(w / 2, h / 2)
    if a0 == 0 and a1 == 2 * math.pi:
        c.arc(0, 0, 1, 0, 2 * math.pi)
    else:
        c.move_to(0, 0)
        c.arc(0, 0, 1, a0, a1)
        c.close_path()
    c.restore()
    c.set_source_rgba(*col)  # restore() 가 색을 되돌리므로 채우기 직전에 지정
    c.fill()


def poly(c, pts, col):
    c.set_source_rgba(*col)
    c.move_to(*pts[0])
    for p in pts[1:]:
        c.line_to(*p)
    c.close_path()
    c.fill()


def rot_rect(c, cx, cy, w, h, deg, col, r=0):
    c.save()
    c.translate(cx, cy)
    c.rotate(math.radians(deg))
    rect(c, -w / 2, -h / 2, w, h, col, r)
    c.restore()


def text(c, s, cx, cy, size, col, bold=True):
    c.select_font_face(FONT, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD if bold else cairo.FONT_WEIGHT_NORMAL)
    c.set_font_size(size)
    xb, yb, w, h, _, _ = c.text_extents(s)
    c.set_source_rgba(*col)
    c.move_to(cx - w / 2 - xb, cy - h / 2 - yb)
    c.show_text(s)


class Rng:
    def __init__(self, seed):
        self.s = seed

    def __call__(self):
        self.s = (self.s * 16807) % 2147483647
        return self.s / 2147483647


# ---------------------------------------------------------------------------
# 텍스처 (피그마 01 Textures 페이지와 같은 구성)
# ---------------------------------------------------------------------------

def textures(figma_wall=None):
    if figma_wall and os.path.exists(figma_wall):
        os.makedirs(os.path.join(OUT, "Textures"), exist_ok=True)
        shutil.copy(figma_wall, os.path.join(OUT, "Textures", "T_D1_Wall.png"))
    else:
        s, c = surface(512, 512)
        rect(c, 0, 0, 512, 512, hx("#E9D6AA"))
        for i in range(8):
            rect(c, i * 64 + 20, 0, 24, 512, hx("#DDC58F"))
        for i in range(8):
            for j in range(8):
                if (i + j) % 2 == 0:
                    ell(c, i * 64 + 26, j * 64 + 24, 12, 16, hx("#C9AC72"))
        save(s, "Textures", "T_D1_Wall")

    # 바닥
    s, c = surface(512, 512)
    rect(c, 0, 0, 512, 512, hx("#3E2E1F"))
    tones = ["#6B5238", "#5E4730", "#735A3F", "#634B33"]
    offsets = [0, 128, 64, 192]
    for row in range(4):
        for k in range(-1, 3):
            px = offsets[row] + k * 256
            rect(c, px + 2, row * 128 + 2, 252, 124, hx(tones[(row + k + 4) % 4]))
            for g in range(3):
                rect(c, px + 20 + g * 70, row * 128 + 30 + g * 25, 120, 3, hx("#4E3A27", 0.35))
    save(s, "Textures", "T_D1_Floor")

    # 알 껍데기
    s, c = surface(512, 512)
    rect(c, 0, 0, 512, 512, hx("#FBF2DC"))
    rnd = Rng(12345)
    for _ in range(140):
        sz = 3 + rnd() * 9
        x, y = rnd() * 512, rnd() * 512
        col = "#E6D3A8" if rnd() < 0.5 else "#D8BF8C"
        a = 0.5 + rnd() * 0.5
        ell(c, x, y, sz, sz * (0.7 + rnd() * 0.5), hx(col, a))
    save(s, "Textures", "T_D1_EggShell")

    # 알 방 벽
    s, c = surface(512, 512)
    rect(c, 0, 0, 512, 512, hx("#BFA77A"))
    for i in range(4):
        rect(c, i * 128 + 6, 0, 116, 512, hx("#CDB78C"))
        rect(c, i * 128 + 6, 0, 20, 512, hx("#D9C59E"))
        rect(c, i * 128 + 104, 0, 18, 512, hx("#A99064"))
        for j in range(4):
            ell(c, i * 128 + 58, j * 128 + 58, 12, 12, hx("#8F7650"))
    save(s, "Textures", "T_D1_EggRoomWall")

    # 금속 문
    s, c = surface(256, 512)
    rect(c, 0, 0, 256, 512, hx("#2E3236"))
    rect(c, 16, 16, 224, 480, hx("#4A5157"), 6)
    rect(c, 32, 40, 192, 200, hx("#555D64"), 4)
    rect(c, 32, 268, 192, 200, hx("#555D64"), 4)
    rect(c, 78, 70, 100, 70, hx("#14181B"), 4)
    rect(c, 84, 76, 30, 58, hx("#3D4A52", 0.8))
    rect(c, 196, 250, 26, 40, hx("#B89A55"), 4)
    for x, y in [(26, 26), (218, 26), (26, 478), (218, 478), (26, 252), (218, 252)]:
        ell(c, x, y, 12, 12, hx("#7C858C"))
    rect(c, 0, 440, 256, 72, hx("#1C1F22", 0.25))
    save(s, "Textures", "T_D1_Door")

    # 투명 발판
    s, c = surface(256, 256)
    rect(c, 0, 0, 256, 256, hx("#7FD3F2"))
    rect(c, 8, 8, 240, 240, hx("#A8E5FA"))
    for i in range(1, 4):
        rect(c, i * 64 - 2, 8, 4, 240, hx("#E8FAFF", 0.8))
        rect(c, 8, i * 64 - 2, 240, 4, hx("#E8FAFF", 0.8))
    rect(c, 24, 24, 60, 14, hx("#FFFFFF", 0.7), 7)
    save(s, "Textures", "T_D1_HiddenPlatform")

    # 천장 (벽지보다 어두운 격자 판)
    s, c = surface(256, 256)
    rect(c, 0, 0, 256, 256, hx("#BFA67A"))
    for i in range(2):
        for j in range(2):
            rect(c, i * 128 + 6, j * 128 + 6, 116, 116, hx("#CBB488"), 4)
    save(s, "Textures", "T_D1_Ceiling")


# ---------------------------------------------------------------------------
# 알바 12명 (256x384, 투명 배경)
# ---------------------------------------------------------------------------

def hsv(h, s, v):
    i = int(h * 6)
    f = h * 6 - i
    p, q, t = v * (1 - s), v * (1 - f * s), v * (1 - (1 - f) * s)
    return [(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)][i % 6]


def workers():
    hats = ["#F4D03F", "#E8B931", "#E8B931", "#E67E22", "#E67E22", "#F39C12",
            "#C0392B", "#C0392B", "#5D6D7E", "#6C3483", "#1F618D", "#F5F5F5"]
    skin = hx("#EFC8A4")
    gray, wood, dark = hx("#7C858C"), hx("#8A6A44"), hx("#3A3A3A")
    for i in range(12):
        s, c = surface(256, 384)
        r, g, b = hsv(i / 12, 0.45, 0.85)
        body = (r, g, b, 1)
        arm = (r * 0.82, g * 0.82, b * 0.82, 1)
        hat = hx(hats[i])
        brim = (hat[0] * 0.82, hat[1] * 0.82, hat[2] * 0.82, 1)

        # 도구가 뒤에 있어야 하는 경우 (운석 불꽃)
        if i == 9:
            poly(c, [(196, 112), (246, 150), (214, 186)], hx("#F39C12"))

        ell(c, 68, 348, 120, 22, (0, 0, 0, 0.25))
        rect(c, 96, 268, 26, 82, hx("#3B3B44"), 8)
        rect(c, 134, 268, 26, 82, hx("#3B3B44"), 8)
        rect(c, 88, 336, 38, 18, hx("#2A2420"), 6)
        rect(c, 130, 336, 38, 18, hx("#2A2420"), 6)
        rect(c, 52, 160, 30, 95, arm, 14)
        if i == 9:  # 운석 소환사: 오른팔을 들어 올림
            rect(c, 174, 110, 30, 95, arm, 14)
        else:
            rect(c, 174, 160, 30, 95, arm, 14)
        rect(c, 78, 150, 100, 135, body, 24)
        rect(c, 100, 160, 56, 52, (1, 1, 1, 0.18), 8)
        rect(c, 104, 170, 48, 28, hx("#F5F0E6"), 4)
        text(c, f"{i + 1:02d}", 128, 184, 18, hx("#222222"))
        ell(c, 54, 245, 26, 26, skin)
        if i == 9:
            ell(c, 176, 196, 26, 26, skin)
        else:
            ell(c, 176, 245, 26, 26, skin)
        rect(c, 116, 138, 24, 16, hx("#D9AE88"), 4)
        ell(c, 88, 62, 80, 86, skin)
        # 무표정한 눈 (감정이 지워진 피험자)
        rect(c, 106, 106, 14, 4, hx("#3A2A22"), 2)
        rect(c, 136, 106, 14, 4, hx("#3A2A22"), 2)
        ell(c, 82, 44, 92, 62, hat, math.pi, 2 * math.pi)
        rect(c, 74, 72, 108, 10, brim, 5)

        if i == 0:  # 병아리: 부리 + 숟가락
            poly(c, [(122, 116), (134, 116), (128, 126)], hx("#E67E22"))
            rect(c, 186, 200, 6, 60, wood, 3)
            ell(c, 180, 190, 18, 24, gray)
        elif i == 1:  # 망치
            rect(c, 184, 180, 10, 90, wood, 4)
            rect(c, 164, 168, 50, 26, gray, 4)
        elif i == 2:  # 곡괭이
            rect(c, 184, 170, 10, 100, wood, 4)
            c.save()
            c.set_source_rgba(*gray)
            c.set_line_width(12)
            c.set_line_cap(cairo.LINE_CAP_ROUND)
            c.arc(189, 210, 42, math.radians(200), math.radians(340))
            c.stroke()
            c.restore()
        elif i == 3:  # 드릴
            rect(c, 170, 228, 58, 34, hx("#D9A441"), 8)
            rect(c, 180, 252, 16, 30, dark, 4)
            poly(c, [(226, 234), (254, 245), (226, 256)], gray)
        elif i == 4:  # 착암기
            rect(c, 166, 192, 52, 10, dark, 5)
            rect(c, 180, 196, 24, 100, hx("#6C7A89"), 6)
            rect(c, 189, 294, 6, 40, gray, 2)
        elif i == 5:  # 굴착기 버킷
            rot_rect(c, 200, 200, 14, 110, -20, hx("#F39C12"), 4)
            poly(c, [(206, 124), (252, 130), (244, 170), (214, 166)], hx("#D68910"))
        elif i == 6:  # 철거 쇠공
            rect(c, 188, 200, 4, 60, dark)
            ell(c, 168, 252, 48, 48, hx("#2C2C2C"))
            ell(c, 180, 262, 12, 8, (1, 1, 1, 0.4))
        elif i == 7:  # 다이너마이트
            for k in range(3):
                rect(c, 172 + k * 14, 222, 12, 42, hx("#C0392B"), 3)
            rect(c, 170, 236, 44, 6, hx("#F5F0E6"))
            rect(c, 192, 204, 3, 20, dark)
            pts = []
            for k in range(12):
                rad = 11 if k % 2 == 0 else 4
                a = k * math.pi / 6
                pts.append((194 + math.cos(a) * rad, 198 + math.sin(a) * rad))
            poly(c, pts, hx("#F9E79F"))
        elif i == 8:  # 레이저
            rect(c, 172, 238, 52, 20, hx("#6C7A89"), 6)
            rect(c, 180, 254, 14, 22, dark, 3)
            rect(c, 222, 243, 34, 10, hx("#5CE1E6"), 5)
        elif i == 9:  # 운석
            ell(c, 166, 146, 52, 52, hx("#A04000"))
            ell(c, 178, 158, 14, 12, hx("#6E2C00"))
        elif i == 10:  # 시계
            ell(c, 172, 222, 52, 52, hx("#1F618D"))
            ell(c, 176, 226, 44, 44, hx("#F5F0E6"))
            rect(c, 196, 232, 4, 18, dark, 2)
            rect(c, 197, 246, 18, 4, dark, 2)
        elif i == 11:  # 기억의 파수꾼
            ell(c, 158, 208, 80, 80, hx("#A8E5FA", 0.3))
            ell(c, 172, 222, 52, 52, hx("#A8E5FA"))
            ell(c, 190, 238, 16, 16, hx("#FFFFFF"))
        save(s, "Workers", f"S_D1_Worker_{i + 1:02d}")


# ---------------------------------------------------------------------------
# 상점 아이콘 8개 (128x128)
# ---------------------------------------------------------------------------

def icons():
    bg, frame, glyph = hx("#2B2118"), hx("#D9A441"), hx("#F3E6C8")
    names = ["Damage", "AttackSpeed", "Critical", "Burning", "BurningDuration", "MoveSpeed", "Jump", "Reveal"]
    for idx, n in enumerate(names):
        s, c = surface(128, 128)
        rect(c, 4, 4, 120, 120, frame, 22)
        rect(c, 10, 10, 108, 108, bg, 18)
        if n == "Damage":  # 망치
            rot_rect(c, 64, 70, 12, 70, 35, hx("#B08A5A"), 4)
            rot_rect(c, 52, 50, 56, 28, 35, glyph, 5)
        elif n == "AttackSpeed":  # 겹친 화살 2개
            for dx in (-14, 14):
                poly(c, [(44 + dx, 38), (74 + dx, 64), (44 + dx, 90)], glyph)
        elif n == "Critical":  # 별
            pts = []
            for k in range(10):
                rad = 40 if k % 2 == 0 else 17
                a = -math.pi / 2 + k * math.pi / 5
                pts.append((64 + math.cos(a) * rad, 66 + math.sin(a) * rad))
            poly(c, pts, hx("#F4D03F"))
        elif n in ("Burning", "BurningDuration"):  # 불꽃
            poly(c, [(64, 22), (92, 66), (88, 92), (64, 104), (40, 92), (36, 66)], hx("#E67E22"))
            poly(c, [(64, 50), (78, 76), (74, 94), (64, 98), (54, 94), (50, 76)], hx("#F9E79F"))
            if n == "BurningDuration":  # 작은 시계
                ell(c, 74, 74, 36, 36, frame)
                ell(c, 78, 78, 28, 28, bg)
                rect(c, 91, 82, 3, 12, glyph)
                rect(c, 91, 91, 10, 3, glyph)
        elif n == "MoveSpeed":  # 속도선 + 화살표
            for k, w in enumerate((30, 44, 30)):
                rect(c, 24 + (44 - w), 44 + k * 16, w, 6, glyph, 3)
            poly(c, [(72, 36), (104, 64), (72, 92)], glyph)
        elif n == "Jump":  # 위 화살표 + 발판
            rect(c, 56, 52, 16, 40, glyph, 3)
            poly(c, [(36, 58), (64, 26), (92, 58)], glyph)
            rect(c, 30, 98, 68, 8, frame, 4)
        elif n == "Reveal":  # 눈
            ell(c, 22, 42, 84, 46, glyph)
            ell(c, 46, 47, 36, 36, hx("#5CE1E6"))
            ell(c, 56, 57, 16, 16, bg)
        save(s, "Icons", f"I_D1_{idx}_{n}")


# ---------------------------------------------------------------------------
# UI 틀 (9분할용) 과 간판
# ---------------------------------------------------------------------------

def ui():
    # 상점 창 바탕 128x128, 테두리 32
    s, c = surface(128, 128)
    rect(c, 0, 0, 128, 128, hx("#C99A3B"), 20)
    rect(c, 6, 6, 116, 116, hx("#2B2118", 0.96), 16)
    rect(c, 12, 12, 104, 104, hx("#3A2C1F", 0.96), 12)
    for x, y in [(10, 10), (110, 10), (10, 110), (110, 110)]:
        ell(c, x, y, 8, 8, hx("#E8C77A"))
    save(s, "UI", "UI_D1_Panel")

    # 버튼 128x64, 테두리 20
    s, c = surface(128, 64)
    rect(c, 0, 0, 128, 64, hx("#8A6A2E"), 14)
    rect(c, 3, 3, 122, 58, hx("#D9A441"), 12)
    rect(c, 3, 3, 122, 26, hx("#E8C066"), 12)
    rect(c, 3, 46, 122, 15, hx("#B8862E"), 10)
    save(s, "UI", "UI_D1_Button")

    # 행 바탕 128x64, 테두리 16
    s, c = surface(128, 64)
    rect(c, 0, 0, 128, 64, hx("#F3E6C8", 0.10), 10)
    rect(c, 2, 2, 124, 60, hx("#F3E6C8", 0.04), 9)
    save(s, "UI", "UI_D1_Row")

    # 체력 바 틀 256x48, 테두리 20
    s, c = surface(256, 48)
    rect(c, 0, 0, 256, 48, hx("#5A4630"), 16)
    rect(c, 4, 4, 248, 40, hx("#1E1712"), 13)
    save(s, "UI", "UI_D1_HpFrame")

    # 체력 바 채움 64x32, 테두리 10
    s, c = surface(64, 32)
    rect(c, 0, 0, 64, 32, hx("#F2C14E"), 10)
    rect(c, 0, 0, 64, 12, hx("#F8DA8A"), 8)
    rect(c, 0, 22, 64, 10, hx("#D9A441"), 8)
    save(s, "UI", "UI_D1_HpFill")

    # 알 아이콘 (체력 바 왼쪽)
    s, c = surface(64, 64)
    ell(c, 14, 6, 36, 50, hx("#FBF2DC"))
    ell(c, 20, 14, 10, 14, (1, 1, 1, 0.7))
    c.set_source_rgba(*hx("#5A4630"))
    c.set_line_width(2)
    c.move_to(24, 34); c.line_to(30, 40); c.line_to(35, 33); c.line_to(41, 40)
    c.stroke()
    save(s, "UI", "UI_D1_EggIcon")

    # 간판: 상점 (512x256 나무판)
    s, c = surface(512, 256)
    rect(c, 0, 0, 512, 256, hx("#4E3A27"), 24)
    rect(c, 10, 10, 492, 236, hx("#7A5A36"), 18)
    for k in range(4):
        rect(c, 10, 40 + k * 52, 492, 4, hx("#5E4730", 0.6))
    for x, y in [(26, 26), (474, 26), (26, 218), (474, 218)]:
        ell(c, x, y, 12, 12, hx("#C9AC72"))
    text(c, "상점", 256, 108, 96, hx("#F8E7BE"))
    text(c, "능력 업그레이드", 256, 190, 36, hx("#E8C77A"))
    save(s, "Signs", "SG_D1_Shop")

    # 간판: 기억 용량 (1024x256 금속 명판)
    s, c = surface(1024, 256)
    rect(c, 0, 0, 1024, 256, hx("#3A2C1F"), 28)
    rect(c, 12, 12, 1000, 232, hx("#B89A55"), 20)
    rect(c, 26, 26, 972, 204, hx("#D9BE7A"), 14)
    text(c, "기억 용량", 512, 120, 110, hx("#3A2C1F"))
    text(c, "MEMORY CAPACITY  100,000,000", 512, 200, 30, hx("#5A4630"))
    save(s, "Signs", "SG_D1_MemoryCapacity")

    # 문패 바탕 (256x96)
    s, c = surface(256, 96)
    rect(c, 0, 0, 256, 96, hx("#2E3236"), 10)
    rect(c, 6, 6, 244, 84, hx("#E9DDC0"), 7)
    for x in (14, 234):
        ell(c, x, 42, 8, 8, hx("#7C858C"))
    save(s, "Signs", "SG_D1_Plate")

    # 입구 홀 안내판 (1024x512 게시판)
    s, c = surface(1024, 512)
    rect(c, 0, 0, 1024, 512, hx("#4E3A27"), 24)
    rect(c, 14, 14, 996, 484, hx("#A3855A"), 18)
    rect(c, 28, 28, 968, 456, hx("#C9AE7E"), 12)
    for x, y in [(70, 60), (940, 60), (70, 440), (940, 440)]:
        ell(c, x, y, 16, 16, hx("#B5442F"))
    save(s, "Signs", "SG_D1_Board")


if __name__ == "__main__" and "--v2" not in sys.argv:
    figma_wall = sys.argv[1] if len(sys.argv) > 1 else None
    textures(figma_wall)
    workers()
    icons()
    ui()
    print("done")


# ---------------------------------------------------------------------------
# v2: 금 간 알 단계 텍스처 (1024, 구 UV 1:1), 무기 아이콘, 단축 슬롯
# ---------------------------------------------------------------------------

def egg_base(c, size):
    rect(c, 0, 0, size, size, hx("#FBF2DC"))
    rnd = Rng(777)
    for _ in range(420):
        sz = 4 + rnd() * 14
        x, y = rnd() * size, rnd() * size
        col = "#E6D3A8" if rnd() < 0.5 else "#D8BF8C"
        ell(c, x, y, sz, sz * (0.7 + rnd() * 0.5), hx(col, 0.5 + rnd() * 0.5))


def crack_path(rnd, x, y, ang, length, step):
    pts = [(x, y)]
    travelled = 0.0
    while travelled < length:
        ang += (rnd() - 0.5) * 1.1          # 지그재그
        s = step * (0.6 + rnd() * 0.8)
        x += math.cos(ang) * s
        y += math.sin(ang) * s
        pts.append((x, y))
        travelled += s
    return pts


def draw_crack(c, pts, width, size):
    # 가로로 이어지는 텍스처라 좌우로 한 번씩 더 그린다
    for dx in (-size, 0, size):
        # 1) 갈라진 틈의 그림자
        c.set_line_join(cairo.LINE_JOIN_MITER)
        c.set_line_cap(cairo.LINE_CAP_ROUND)
        c.set_source_rgba(*hx("#3A2716", 0.95))
        c.set_line_width(width)
        c.move_to(pts[0][0] + dx, pts[0][1])
        for p in pts[1:]:
            c.line_to(p[0] + dx, p[1])
        c.stroke()
        # 2) 위쪽 가장자리 밝은 선 (껍질 두께)
        c.set_source_rgba(1, 0.98, 0.92, 0.55)
        c.set_line_width(max(1.0, width * 0.3))
        c.move_to(pts[0][0] + dx + 1.5, pts[0][1] - 1.5)
        for p in pts[1:]:
            c.line_to(p[0] + dx + 1.5, p[1] - 1.5)
        c.stroke()


def egg_crack_textures():
    size = 1024
    # 단계마다 같은 금 위에 더 그린다 (단계 2 는 단계 1 금을 포함)
    seeds = [101, 202, 303]
    per_stage = [3, 6, 10]
    for stage in range(4):
        s, c = surface(size, size)
        egg_base(c, size)
        for k in range(stage):
            rnd = Rng(seeds[k])
            for n in range(per_stage[k]):
                # 구의 옆면(위도 25~80%) 에서 시작, 위아래로 갈라진다
                x = rnd() * size
                y = size * (0.3 + rnd() * 0.45)
                ang = (rnd() * 2 - 1) * math.pi
                main = crack_path(rnd, x, y, ang, 160 + rnd() * 220 + k * 60, 18)
                draw_crack(c, main, 5 + k * 1.5, size)
                # 가지
                for b in range(2 + k * 2):
                    i = int(rnd() * (len(main) - 1))
                    bx, by = main[i]
                    br = crack_path(rnd, bx, by, ang + (rnd() - 0.5) * 2.4, 50 + rnd() * 90, 12)
                    draw_crack(c, br, 3 + k, size)
            if k == 2:
                # 마지막 단계: 껍질 조각이 떨어져 나간 구멍 (안쪽이 어둡다)
                for h in range(6):
                    cx, cy = rnd() * size, size * (0.35 + rnd() * 0.4)
                    r = 18 + rnd() * 26
                    pts = []
                    for a in range(9):
                        t = a / 9 * 2 * math.pi
                        rr = r * (0.6 + rnd() * 0.6)
                        pts.append((cx + math.cos(t) * rr, cy + math.sin(t) * rr * 0.8))
                    poly(c, pts, hx("#2A1A0E"))
                    inner = [(cx + (px - cx) * 0.6, cy + (py - cy) * 0.6) for px, py in pts]
                    poly(c, inner, hx("#120B05"))
        save(s, "Textures", f"T_D1_Egg_{stage}")


def weapon_icons():
    bg, frame = hx("#2B2118"), hx("#D9A441")
    for idx, n in enumerate(["Driver", "Pickaxe", "Drill"]):
        s, c = surface(128, 128)
        rect(c, 4, 4, 120, 120, frame, 22)
        rect(c, 10, 10, 108, 108, bg, 18)
        if n == "Driver":
            rot_rect(c, 48, 80, 22, 50, 45, hx("#F4D03F"), 8)
            rot_rect(c, 50, 78, 8, 46, 45, hx("#2B2B2B"), 3)
            rot_rect(c, 80, 48, 7, 52, 45, hx("#C9CED3"), 2)
            rot_rect(c, 98, 30, 10, 6, 45, hx("#9BA3AA"), 1)
        elif n == "Pickaxe":
            rot_rect(c, 60, 70, 10, 84, 35, hx("#9A7146"), 4)
            c.save()
            c.set_source_rgba(*hx("#C9CED3"))
            c.set_line_width(13)
            c.set_line_cap(cairo.LINE_CAP_ROUND)
            c.arc(78, 62, 40, math.radians(205), math.radians(330))
            c.stroke()
            c.restore()
        elif n == "Drill":
            rect(c, 26, 42, 60, 30, hx("#E67E22"), 8)
            rect(c, 40, 66, 20, 34, hx("#2B2B2B"), 5)
            rect(c, 30, 96, 40, 14, hx("#3D3D3D"), 4)
            rect(c, 84, 50, 12, 14, hx("#7C858C"), 3)
            poly(c, [(96, 51), (116, 57), (96, 63)], hx("#C9CED3"))
        save(s, "Icons", f"I_D1_W{idx}_{n}")


def slot_frame():
    s, c = surface(96, 96)
    rect(c, 0, 0, 96, 96, hx("#F3E6C8"), 16)
    rect(c, 5, 5, 86, 86, hx("#1E1712", 0.85), 12)
    save(s, "UI", "UI_D1_Slot")


if __name__ == "__main__" and "--v2" in sys.argv:
    egg_crack_textures()
    weapon_icons()
    slot_frame()
    print("v2 done")
