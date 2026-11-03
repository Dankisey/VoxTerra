import sys
from PIL import Image, ImageDraw, ImageFont
cols=sys.argv[3:]; prefix=sys.argv[1]; out=sys.argv[2]
def font(n):
    for f in ('C:/Windows/Fonts/segoeuib.ttf','C:/Windows/Fonts/arialbd.ttf'):
        try: return ImageFont.truetype(f,n)
        except Exception: pass
    return ImageFont.load_default()
def label(src,dst,rows,rowh):
    im=Image.open(src).convert('RGB'); w,h=im.size
    top,left=70,190
    sheet=Image.new('RGB',(w+left,h+top),(20,22,26)); sheet.paste(im,(left,top))
    d=ImageDraw.Draw(sheet)
    for i,c in enumerate(cols):
        d.text((left+i*512+16,16),c,fill=(255,230,150),font=font(34))
        if i: d.line([(left+i*512,top),(left+i*512,h+top)],fill=(20,22,26),width=3)
    for j,r in enumerate(rows):
        d.text((12,top+j*rowh+rowh//2-20),r,fill=(200,220,255),font=font(30))
        if j: d.line([(left,top+j*rowh),(w+left,top+j*rowh)],fill=(20,22,26),width=3)
    sheet.save(dst)
label(prefix+'-Duel256-bodies.png',out+'-bodies-labeled.png',['Front','Side','Back'],704)
label(prefix+'-Duel256-faces.png',out+'-foot-views-labeled.png',['Foot 3/4 front','Foot side','Foot back','Foot top'],512)
