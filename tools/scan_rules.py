import glob
import os
import re

project_root = r'D:\projectKomgraf'
roots = [
    os.path.join(project_root, 'unity', 'Assets', 'Scripts'),
    os.path.join(project_root, 'unity', 'Assets', 'Editor'),
    os.path.join(project_root, 'unity', 'Assets', 'Shaders'),
    os.path.join(project_root, 'unity', 'Assets', 'Tests'),
]
files = []
for r in roots:
    files.extend(glob.glob(os.path.join(r, '**', '*.cs'), recursive=True))
    files.extend(glob.glob(os.path.join(r, '**', '*.shader'), recursive=True))

chits = []
bad_chars = []
for f in files:
    s = open(f, encoding='utf-8').read()
    for i, line in enumerate(s.splitlines(), 1):
        t = re.sub(r'"(\\.|[^"\\])*"', '""', line)
        if '//' in t or '/*' in t or '*/' in t:
            chits.append((os.path.relpath(f, project_root), i, line.strip()[:90]))
    if f.endswith('.cs'):
        for ch in s:
            o = ord(ch)
            if o > 127 and ch not in ('\u2022', '\u00b0', '\u2014', '\u00d7'):
                bad_chars.append((os.path.basename(f), hex(o), repr(ch)))

art_root = os.path.join(project_root, 'unity', 'Assets')
blender_exts = {'.fbx', '.blend', '.glb', '.gltf', '.obj', '.dae'}
blender_assets = []
for dirpath, _, filenames in os.walk(art_root):
    for fn in filenames:
        low = fn.lower()
        _, ext = os.path.splitext(low)
        if ext in blender_exts or (low.startswith('t_alchemist_') and ext == '.png'):
            blender_assets.append(os.path.relpath(os.path.join(dirpath, fn), project_root))

blender_assets.sort()
print('SCANNED_FILES=', len(files))
print('COMMENT_HITS=', len(chits), chits[:15])
print('TMP_BAD_CHARS=', len(bad_chars), bad_chars[:15])
print('BLENDER_ASSETS_REMAINING=', len(blender_assets))
for item in blender_assets[:60]:
    print('  -', item)
