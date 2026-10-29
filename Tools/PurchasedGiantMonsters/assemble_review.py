"""Contact sheets composed only from actual native Unity camera renders."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent/'Review'
NAMES = ['GiantSpider', 'Broodmother', 'GiantScorpion', 'MantisStalker', 'DireWolf',
         'Hellhound', 'Basilisk', 'DreadBear', 'KingCobra', 'GiantCentipede', 'Sandworm', 'AbyssSerpent']
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 25)
title = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 38)
sheet = Image.new('RGB', (1760, 1390), '#e9edf3')
draw = ImageDraw.Draw(sheet)
draw.text((24, 20), 'Giant Monsters Pack V1 — imported into Unity', font=title, fill='#19232e')
draw.text((24, 71), 'Purchased models • 12 prefabs • 108 original animation clips • URP materials', font=font, fill='#44566a')
for i, name in enumerate(NAMES):
    image = Image.open(ROOT/(name+'_Unity.png')).convert('RGB')
    image.thumbnail((420, 360), Image.Resampling.LANCZOS)
    x, y = 20+i%4*435, 125+i//4*420
    sheet.paste(image, (x, y))
    draw.text((x+10, y+369), name, font=font, fill='#19232e')
sheet.save(ROOT/'Imported_Pack_Overview.png')

poses = Image.new('RGB', (1440, 1050), '#e9edf3')
draw = ImageDraw.Draw(poses)
for row, name in enumerate(['GiantSpider', 'DireWolf', 'Sandworm']):
    for col in range(4):
        image = Image.open(ROOT/(name+'_Death_'+str(col)+'.png'))
        poses.paste(image, (col*360, row*350))
    draw.text((12, row*350+315), name+' — Death', font=font, fill='#19232e')
poses.save(ROOT/'Death_Pose_Checks.png')
