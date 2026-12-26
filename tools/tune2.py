import json,os
os.chdir(r'D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Data')
def lines(name, fn):
    d=json.load(open(name+'.json',encoding='utf-8'))
    for x in d: fn(x)
    open(name+'.json','w',encoding='utf-8',newline='\n').write('[\n'+',\n'.join(json.dumps(x,ensure_ascii=False,separators=(',',':')) for x in d)+'\n]\n')
r5=lambda v:int(round(v/5.0)*5)
def b(x):
    if x['id']=='mine': x.update(metalRate=2.6,desc='Must stand on a metal deposit. Digs up 2.6 metal a second.')
    if x['id']=='factory': x.update(metalUse=2.5,desc='Turns 2.5 metal into 1 ship part every second.')
    if x['id'] in('power_fission','power_fusion','shield','laser','spaceport'): x.update(metal=r5(x['metal']*1.3),credits=r5(x['credits']*1.5))
lines('buildings',b)
def h(x):
    if not x.get('hidden'): x.update(credits=r5(x['credits']*1.5),parts=r5(x['parts']*1.35))
lines('hulls',h)
lines('components',lambda x:x.update(credits=r5(x['credits']*1.5),parts=r5(x['parts']*1.35)))
def g(x):
    for y in x['bodies']:
        if 'credits' in y: y['credits']=round(y['credits']*0.6,2)
lines('galaxy',g)
bal=json.load(open('balance.json')); bal['creditsPerPop']=0.008; bal['fleetUpkeep']=0.007; bal['armadaWaves']=[1700,2900,4300]; open('balance.json','w',newline='\n').write(json.dumps(bal,indent=1))
