# 生成小红书配图（1080x1440，3:4）。依赖 Pillow；提示窗截图由 `ZBGuide.exe render 路径 输出.png` 渲染。
# 用法：python tools/make_xhs_images.py <docs/images 目录> <输出目录>
import sys, os
from PIL import Image, ImageDraw, ImageFont

src, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
W, H = 1080, 1440
BG = (24, 24, 26)
ORANGE = (255, 160, 0)
TEXT = (232, 232, 232)
MUTE = (150, 150, 150)
F = r'C:\Windows\Fonts\msyh.ttc'
FB = r'C:\Windows\Fonts\msyhbd.ttc'


def font(size, bold=False):
    return ImageFont.truetype(FB if bold else F, size)


def canvas():
    im = Image.new('RGB', (W, H), BG)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 10], fill=ORANGE)
    return im, d


def paste_fit(im, path, box_w, x, y):
    t = Image.open(path).convert('RGB')
    s = box_w / t.width
    t = t.resize((int(t.width * s), int(t.height * s)), Image.LANCZOS)
    im.paste(t, (x, y))
    return y + t.height


def center(d, y, text, f, fill):
    w = d.textlength(text, font=f)
    d.text(((W - w) / 2, y), text, font=f, fill=fill)


def wrap(d, text, f, max_w):
    # 英文单词不拆开，中文标点不放在行首
    import re
    tokens = re.findall(r'[A-Za-z0-9_.+\-/()]+|\s|.', text)
    lines, cur = [], ''
    for t in tokens:
        if cur and d.textlength(cur + t, font=f) > max_w:
            if t in '，。、；：）」』！？,.;:)' :
                cur += t; t = ''
            lines.append(cur.rstrip()); cur = t.lstrip()
        else:
            cur += t
    if cur: lines.append(cur)
    return lines


def img(name):
    return os.path.join(src, name)


# 1 封面
im, d = canvas()
center(d, 110, 'ZBrush 按钮看不懂？', font(84, True), TEXT)
center(d, 225, '鼠标一停 · 按 Shift+Q', font(64, True), ORANGE)
center(d, 315, '马上弹出中文说明', font(64, True), ORANGE)
# 原生提示 vs 插件
d.text((70, 455), '原来的提示：', font=font(38), fill=MUTE)
d.rounded_rectangle([70, 510, 600, 580], radius=12, fill=(60, 60, 64))
d.text((95, 520), '移动经过编辑的对象', font=font(36), fill=TEXT)
d.text((70, 625), '装上插件后：', font=font(38), fill=MUTE)
paste_fit(im, img('Transform_Move_Edit.png'), 940, 70, 680)
center(d, 1300, '免费开源 · 支持 ZBrush 2022 / 2024 / 2025 / 2026', font(40), MUTE)
im.save(os.path.join(out, '1_封面.png'))

# 2、3 示例
for idx, (title, files) in enumerate([
        ('新手最容易懵的几个功能', ['Tool_Geometry_DynaMesh.png', 'Tool_Geometry_ZRemesher.png']),
        ('遮罩、提取、笔刷也有', ['Tool_SubTool_Extract.png', 'Tool_Masking_Mask_By_Cavity.png', 'Brush_ClayBuildup.png'])], start=2):
    im, d = canvas()
    center(d, 70, title, font(64, True), TEXT)
    y = 190
    for f in files:
        y = paste_fit(im, img(f), 960, 60, y) + 40
    im.save(os.path.join(out, '%d_示例.png' % idx))

# 4 功能
im, d = canvas()
center(d, 70, '它能做什么', font(68, True), TEXT)
items = [
    ('约 760 条中文说明', '子工具、几何体（DynaMesh / ZRemesher / 动态细分）、遮罩、多边形组、UV 与贴图烘焙、笔刷、渲染、首选项、常用 Z插件'),
    ('说人话', '不只是翻译按钮名：写清楚是干什么的、什么时候用、有哪些坑、快捷键是什么'),
    ('中英文界面都能用', '按 ZBrush 内部的按钮路径识别，和界面语言无关'),
    ('中文输入法不用切', '输入法开着中文也能直接按快捷键'),
    ('可开关、可改快捷键', '关掉后快捷键还给 ZBrush；改键时自动检查冲突'),
    ('说明可以自己改', '知识库是普通文本，改完立即生效'),
]
y = 200
for head, body in items:
    d.ellipse([70, y + 18, 90, y + 38], fill=ORANGE)
    d.text((110, y), head, font=font(46, True), fill=ORANGE)
    y += 66
    for line in wrap(d, body, font(36), 880):
        d.text((110, y), line, font=font(36), fill=TEXT)
        y += 52
    y += 30
im.save(os.path.join(out, '4_功能.png'))

# 5 安装
im, d = canvas()
center(d, 70, '安装和使用', font(68, True), TEXT)
steps = [
    ('1', '解压后关闭 ZBrush，双击 install.bat，自动装到电脑上的 ZBrush'),
    ('2', '打开 ZBrush，Z脚本 → 打开，选 zz_ZBGuide.txt 加载一次，以后自动加载'),
    ('3', '鼠标停在想了解的按钮上，按 Shift+Q'),
    ('4', '移开鼠标、点击或按 Esc 关闭说明'),
]
y = 210
for n, s in steps:
    d.ellipse([70, y, 140, y + 70], fill=ORANGE)
    center_x = 105 - d.textlength(n, font=font(44, True)) / 2
    d.text((center_x, y + 6), n, font=font(44, True), fill=BG)
    yy = y + 8
    for line in wrap(d, s, font(40), 830):
        d.text((170, yy), line, font=font(40), fill=TEXT)
        yy += 58
    y = max(y + 110, yy + 40)
d.rounded_rectangle([70, y + 40, W - 70, y + 260], radius=20, outline=ORANGE, width=3)
center(d, y + 75, '免费开源', font(48, True), ORANGE)
center(d, y + 150, 'G站搜索：zbrush-learning-guide', font(42), TEXT)
center(d, 1330, '纯文本说明可自己补充，欢迎一起完善', font(36), MUTE)
im.save(os.path.join(out, '5_安装.png'))
print('ok')
