"""External preview from serialized TS3 meshes and actual final DDS atlases."""
import math
from PIL import Image,ImageDraw,ImageFont
from preview_trade_assets import render,BASE
def main():
 folder=BASE/'local_ts3_clothing_objects';panels=[('ClothingRack','Perchero de ropa'),('ClothingRackPremium','Perchero de ropa de lujo'),('ClothingDressRack','Perchero de vestidos'),('ClothingDressRackPremium','Perchero de vestidos de lujo'),('FittingBooth','Probador colonial'),('FittingBoothModern','Probador moderno'),('ClothingParcel','Prendas'),('ClothingStepStool','Banquito infantil')]
 out=Image.new('RGB',(1440,825),'white');draw=ImageDraw.Draw(out);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
 for i,(label,title)in enumerate(panels):
  x=i%4*360;y=i//4*400;out.paste(render(label,math.pi+.35,math.radians(-20),folder),(x,y+30));draw.text((x+10,y+6),title,font=font,fill='black')
 draw.text((10,806),'Mallas originales convertidas; vista externa, no es una captura de TS3.',font=font,fill='black')
 path=BASE/'build/clothing_assets_preview.png';out.save(path);print(path)
if __name__=='__main__':main()
