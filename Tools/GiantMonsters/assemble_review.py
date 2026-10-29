from pathlib import Path
import json
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(__file__).parent
OUT=ROOT/'Review'
data=json.loads((ROOT/'manifest.json').read_text())
def font(size,bold=False):
    return ImageFont.truetype('C:/Windows/Fonts/'+('segoeuib.ttf' if bold else 'segoeui.ttf'),size)

w,h,gap,header=520,452,18,122
sheet=Image.new('RGB',(4*w+5*gap,3*h+4*gap+header),(247,249,252));draw=ImageDraw.Draw(sheet)
draw.text((gap+8,22),'GIANT MONSTERS — 12 MODELS',font=font(38,True),fill=(26,32,41))
draw.text((gap+10,76),'Original cubic meshes  •  12 rigs  •  108 animation actions',font=font(21),fill=(77,90,107))
for i,m in enumerate(data['models']):
    x=gap+(i%4)*(w+gap);y=header+gap+(i//4)*(h+gap)
    draw.rounded_rectangle((x,y,x+w,y+h),radius=10,fill=(233,237,244),outline=(212,219,229),width=2)
    im=Image.open(OUT/(m['id']+'.png')).convert('RGB');im.thumbnail((w-10,h-63))
    sheet.paste(im,(x+(w-im.width)//2,y+4+(h-63-im.height)//2))
    title=m['id'].replace('_',' ');tw=draw.textlength(title,font=font(24,True));draw.text((x+(w-tw)/2,y+h-51),title,font=font(24,True),fill=(42,49,60))
sheet.save(OUT/'Giant_Monsters_Overview.png')

samples=[('00_Giant_Spider','Walk'),('03_Mantis_Stalker','Skill'),('04_Dire_Wolf','Run'),('07_Dread_Bear','Attack'),('08_King_Cobra','Roar'),('11_Abyss_Serpent','Skill')]
tiles=[]
for sid,clip in samples:
    images=[]
    for frame in range(16):
        src=Image.open(OUT/f'{sid}__{clip}_{frame:02d}.png').convert('RGB');canvas=Image.new('RGB',(400,360),(236,240,246));canvas.paste(src,(0,0))
        d=ImageDraw.Draw(canvas);label=sid.replace('_',' ')+' / '+clip;tw=d.textlength(label,font=font(17,True));d.text(((400-tw)/2,328),label,font=font(17,True),fill=(32,42,54));images.append(canvas)
    item=next(m for m in data['models'] if m['id']==sid);duration=next(c['duration'] for c in item['clips'] if c['name']==clip)
    images[0].save(OUT/f'{sid}__{clip}.gif',save_all=True,append_images=images[1:],duration=round(duration*1000/16),loop=0,optimize=False)
    tiles.append(images)
frames=[]
for i in range(16):
    canvas=Image.new('RGB',(1240,810),(247,249,252));d=ImageDraw.Draw(canvas);d.text((20,15),'ANIMATION SAMPLES',font=font(27,True),fill=(26,32,41))
    for j,images in enumerate(tiles):canvas.paste(images[i],(10+(j%3)*410,65+(j//3)*370))
    frames.append(canvas)
frames[0].save(OUT/'Animation_Preview.gif',save_all=True,append_images=frames[1:],duration=140,loop=0,optimize=False)
print('Created overview, six individual animation GIFs and combined animation preview.')
