from PIL import Image,ImageDraw
from pathlib import Path
p=Path(__file__).resolve().parents[1] / 'Assets/Resources/BuildingIcons'
p.mkdir(parents=True, exist_ok=True)
for i in range(8):
 im=Image.new('RGBA',(128,128),(0,0,0,0)); d=ImageDraw.Draw(im); outline='#ecd7a3'; wood='#bf8951'; straw='#d8bd81'; dark='#594331'; stone='#b0a28c'
 d.ellipse((5,5,123,123),fill='#2d251d',outline='#a88961',width=3)
 if i<2:
  d.polygon([(16,91),(32,56),(54,32),(76,32),(99,57),(112,91)],fill=straw if i==0 else wood,outline=outline,width=3)
  d.line([(26,89),(54,40),(67,34),(96,89)],fill=dark,width=3);d.polygon([(55,91),(55,73),(64,64),(73,73),(73,91)],fill=dark,outline=outline,width=2)
 elif i==2:
  d.polygon([(23,75),(31,46),(65,30),(99,46),(106,75)],fill=straw,outline=outline,width=3);d.rectangle((28,72,100,94),fill=wood,outline=outline,width=3);d.line((35,77,93,77),fill=dark,width=3);d.line((35,85,93,85),fill=dark,width=3)
 elif i==3:
  d.polygon([(19,61),(65,30),(109,61)],fill=straw,outline=outline,width=3);d.rectangle((28,60,99,93),fill=wood,outline=outline,width=3);d.line((35,77,92,77),fill=dark,width=5);d.rectangle((51,67,76,77),fill=stone,outline=outline,width=2)
 elif i==4:
  d.ellipse((22,79,106,99),fill=stone,outline=outline,width=3);d.polygon([(45,84),(54,63),(57,70),(67,40),(75,65),(81,55),(86,84)],fill='#db914c',outline=outline,width=3);d.line((38,91,90,82),fill=wood,width=5)
 elif i==5:
  d.line((35,92,35,39,93,39,93,92),fill=wood,width=7);d.line((37,42,91,42),fill=outline,width=3);d.ellipse((43,57,61,93),fill=stone,outline=outline,width=3);d.ellipse((69,57,87,93),fill=stone,outline=outline,width=3)
 elif i==6:
  d.line((28,99,28,35),fill=wood,width=7);d.line((100,99,100,35),fill=wood,width=7);d.line((27,46,101,46),fill=outline,width=5);d.line((27,68,101,68),fill=outline,width=5)
  for x in (39,56,73,90):d.ellipse((x-5,50,x+5,61),fill='#a84632',outline=outline,width=2)
 else:
  d.ellipse((27,77,103,99),fill=wood,outline=outline,width=3);d.polygon([(40,76),(48,57),(67,52),(84,69),(78,80)],fill=stone,outline=outline,width=3);d.polygon([(76,48),(84,37),(98,46),(90,55)],fill=stone,outline=outline,width=2)
 im.save(p/f'{i}.png')
