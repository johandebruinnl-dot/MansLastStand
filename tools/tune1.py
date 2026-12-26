import json,re,sys,os
os.chdir(r'D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Data')
def lines(name, fn):
    d=json.load(open(name+'.json',encoding='utf-8')); 
    for x in d: fn(x)
    open(name+'.json','w',encoding='utf-8',newline='\n').write('[\n'+',\n'.join(json.dumps(x,ensure_ascii=False,separators=(',',':')) for x in d)+'\n]\n')
mul={1:2.0,2:2.3,3:1.9,4:1.75,5:1.6}
def r5(v): return int(round(v/5.0)*5)
lines('techs',lambda x: x.update(cost=r5(x['cost']*mul[x['era']])))
def b(x):
    if x['id']=='mine': x.update(metalRate=3.0,desc='Must stand on a metal deposit. Digs up 3 metal a second.')
    if x['id']=='factory': x.update(partsRate=1.0,metalUse=3.0,desc='Turns 3 metal into 1 ship part every second.')
    if x['id']=='exchange': x.update(creditsRate=2.0,desc='Opens the market and earns 2 credits a second.')
lines('buildings',b)
def h(x):
    if not x.get('hidden'): x.update(metal=r5(x['metal']*1.4),credits=r5(x['credits']*1.8))
lines('hulls',h)
def c(x): x.update(metal=r5(x['metal']*1.3),credits=r5(x.get('credits',0)+x['parts']*0.8))
lines('components',c)
bal=json.load(open('balance.json')); bal['creditsPerPop']=0.010; bal['fleetUpkeep']=0.004; bal['unitUpkeep']=0.12
bal['yard'].update(metal=900,credits=600); open('balance.json','w',newline='\n').write(json.dumps(bal,indent=1))
