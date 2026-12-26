import sys, glob, os; from PIL import Image, ImageDraw
T='D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Textures/'; n=sys.argv[2:] or sorted(os.path.basename(f)[5:-4] for f in glob.glob(T+'face_*.png')); s=int(sys.argv[1]); c=6 if s<300 else 4; im=Image.new('RGB',(c*s,((len(n)-1)//c+1)*s))
for i,x in enumerate(n): q=Image.open(T+f'face_{x}.png').convert('RGB').resize((s,s),Image.LANCZOS); ImageDraw.Draw(q).text((6,4),x,fill=(255,255,255)); im.paste(q,(i%c*s,i//c*s))
im.save('D:/ClaudeCode/MansLastStand/Logs/faces.jpg',quality=88)
