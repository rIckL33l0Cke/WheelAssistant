from PIL import Image,ImageDraw
for paused in (False,True):
 im=Image.new("RGBA",(256,256))
 d=ImageDraw.Draw(im)
 d.rounded_rectangle((29,3,226,252),95,fill='#FFBB50' if paused else '#23E3BA',outline='#112638',width=12)
 if paused:
  for x in (82,144):d.rounded_rectangle((x,72,x+30,183),12,fill='#112638')
 else:
  d.rounded_rectangle((107,38,148,119),20,fill='#112638')
  d.line([(73,153),(128,202),(183,153)],fill='#112638',width=27,joint='curve')
  for x,y in [(73,153),(128,202),(183,153)]:d.ellipse((x-13,y-13,x+13,y+13),fill='#112638')
 im.save(('pause' if paused else 'wheel')+'.ico',sizes=[(x,x) for x in [16,20,24,32,40,48,64,128,256]],bitmap_format='bmp')
