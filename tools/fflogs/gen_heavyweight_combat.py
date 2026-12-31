# 繁中服分支：從 FF Logs 公開擊殺紀錄產生 M10S 之後各層的依輸出扣血與首領傷害資料。做法同 gen_m9s_combat.py，首領與小怪由 CONFIG 指定。
# 用法：python -I -X utf8 tools/fflogs/gen_heavyweight_combat.py <層> <資料夾> <基準場次> <其他場次>...（場次＝檔名去掉 _info.json）
# 輸出到 stdout；驗證結果印在 stderr。場次代碼不要寫進提交的檔案。
import sys,os,re,json,collections,statistics as st
sys.stdout.reconfigure(encoding='utf-8',newline='\n'); sys.stderr.reconfigure(encoding='utf-8')
CONFIG={
    # 層：(命名空間, 首領 {變數: 名稱}, 小怪 {變數: 名稱})。同名的小怪依出現順序排成陣列。
    'M10S':('M10S',{'Red':'Red Hot','Blue':'Deep Blue'},{'Grave':'Watery Grave'}),
    'M11S':('M11S',{'Boss':'The Tyrant'},{}),
    'Door':('M12S',{'Boss':'Lindwurm'},{}),
    'Lord':('M12S',{'Boss':'Lindwurm'},{}),
    'Arkveld':('ArkveldEx',{'Boss':'Guardian Arkveld'},{}),   # 極 護鎖刃龍狩獵戰
}
# 會讓承受的傷害變多的狀態：算每一招的基準時先除掉。狀態 → 每層多幾成（None：倍率太大，帶著時的樣本不用）
AMPLIFY={'Arkveld':{1789:.15,4574:.05,2940:None,2941:None}}.get(sys.argv[1],{})
FLOOR,BOSSES,ADDS=CONFIG[sys.argv[1]]
root,KEYS=sys.argv[2],sys.argv[3:]
here=os.path.dirname(os.path.abspath(__file__))
fru=open(os.path.join(here,'..','..','Simulant','Content','U7a','Data','FruIncomingData.cs'),encoding='utf-8').read()
MIT={int(a):(float(b),float(c)) for a,b,c in re.findall(r'\[(\d+)\] = new MitigationEntry\(([-\d.]+), ([-\d.]+)',fru)}
# 職業專屬技能 → ClassJob
JOBS={'Royal Authority':19,'Fell Cleave':21,'Drakesbane':22,'Glare III':24,'Fire IV':25,'Broil IV':28,'Souleater':32,'Fall Malefic':33,
      'Yukikaze':34,'Solid Barrel':37,'Cascade':38,'Void Reaping':39,'Dosis III':40,'Twinfang Bite':41,'Bootshine':20,'Leaping Opo':20,'Armor Crush':30,'Aeolian Edge':30,'Burst Shot':23,'Refulgent Arrow':23,
      'Ruin III':27,'Umbral Impulse':27,'Jolt III':35,'Verthunder III':35,'Fire in Red':42}
TANK={19,21,32,37}; HEAL={24,28,33,40}; MELEE={20,22,30,34,39,41}; RANGED={23,31,38}; JOBS.update({'Heated Clean Shot':31,'Blazing Shot':31,'Heat Blast':31})
# 物理招式〔遊戲資料〕：技能表 AttackType 1～3，其餘（5）是魔法。不要用減傷倍率反推：沒有分辨力的時候會猜錯。
PHYSICAL={44486,46085,46086,46091,46092,46095,46096,46107,46108,46109,46111,46113,46122,46133,46367,46398,46464,46518,47082,47559,47760,48639,48640,43342,43889,43890,43895,43896,43900,43903,43909,43910,43935,43956,43957,43959,43960,44792,44805,44806,44812,45077,45078,45079,45080,45083,45084,45086,45087,45091,45092,45094,45095,45099,45101}
COMBINED={500000,500001}
ITEMS={44247}   # 副本專用的回復藥：補滿自己的血，不是職業的治療；記進 PlayerHeal 會把補血量改成別人的平均
class Log:
    def __init__(s,key):
        info=json.load(open(os.path.join(root,key+'_info.json'),encoding='utf-8-sig')); s.ev=json.load(open(os.path.join(root,key+'_events.json'),encoding='utf-8-sig'))
        t0=info['fight']['startTime']
        for e in s.ev: e['t']=(e['timestamp']-t0)/1000
        s.ab={a['gameID']:a['name'] for a in info['masterData']['abilities']}; s.act={a['id']:a.get('name') for a in info['masterData']['actors']}
        s.owner={a['id']:a.get('petOwner') for a in info['masterData']['actors']}
        s.party=list(dict.fromkeys(e['sourceID'] for e in s.ev if e['type']=='combatantinfo'))
        s.job={}
        for e in s.ev:
            if e['type']=='cast' and e.get('sourceID') in s.party and s.ab.get(e['abilityGameID']) in JOBS: s.job.setdefault(e['sourceID'],JOBS[s.ab[e['abilityGameID']]])
        assert len(s.job)==8,s.job
        s.hp=collections.Counter()
        for e in s.ev:
            if e['type'] in('damage','heal') and e.get('targetID') in s.party: s.hp[e['targetID']]=max(s.hp[e['targetID']],(e.get('targetResources')or{}).get('maxHitPoints',0))
logs=[Log(k) for k in KEYS]; L=logs[0]
isenemy=lambda l,x: x not in l.party and l.act.get(x) in set(BOSSES.values())|set(ADDS.values())
# ── 位置：MT 是第一次普攻的對象；H1 純補（白魔、占星）、H2 盾補（學者、賢者）；D1／D2 兩個近戰誰先是推定；D3 遠程、D4 法系 ──
mt=next(e['targetID'] for e in L.ev if e['type']=='damage' and e.get('targetID') in L.party and isenemy(L,e.get('sourceID')))
if L.job[mt] not in TANK:   # 第一下是全體攻擊時，改用前 60 秒挨打次數最多的坦克
    mt=collections.Counter(e['targetID'] for e in L.ev if e['type']=='damage' and e['t']<60 and e.get('targetID') in L.party and isenemy(L,e.get('sourceID')) and L.job[e['targetID']] in TANK).most_common(1)[0][0]
pick=lambda js:[p for p in L.party if L.job[p] in js]
st_=[p for p in pick(TANK) if p!=mt]
S=[mt]+st_+pick({33,24})+pick({28,40})+pick(MELEE)+pick(RANGED)+pick(set(range(50))-TANK-HEAL-MELEE-RANGED)
assert len(set(S))==8
# ── 扣血 ──
def targets():
    g=collections.defaultdict(list)
    for e in L.ev:
        if e['type']=='damage' and e['abilityGameID'] not in COMBINED and isenemy(L,e.get('targetID')): g[(L.act[e['targetID']],e.get('targetInstance'))].append(e)
    return g
def curve(evs,maxhp,start,end,step):
    n=int((end-start)/step+.9999)+1; total=[0]*n; direct=[[0]*n for _ in S]
    for e in evs:
        i=min(n-1,max(0,int((e['t']-start)/step+.9999)))
        total[i]+=e['amount']
        if not e.get('tick') and e['sourceID'] in S: direct[S.index(e['sourceID'])][i]+=e['amount']
    def acc(a):
        o=[];c=0
        for x in a: c+=x; o.append(c)
        return o
    total=acc(total); direct=[acc(x) for x in direct]
    print(f'  總傷害 {total[-1]} 血量 {maxhp}',file=sys.stderr)
    return total,direct
g=targets(); out=[]
def arr(a): return '"'+','.join(map(str,a))+'"'
def emit(name,doc,evs,step):
    maxhp=max(e['targetResources']['maxHitPoints'] for e in evs); start=0 if name=='Boss' else round(evs[0]['t']-.5,2); end=evs[-1]['t']
    tot,dr=curve(evs,maxhp,start,end,step)
    return f'            // {doc}\n            new DamageCurve({maxhp}, {start}, {end:.2f}, {step},\n                {arr(tot)},\n                '+',\n                '.join(arr(x) for x in dr)+')'
def field(name,doc,groups,step,many):
    groups=sorted(groups,key=lambda v:v[0]['t'])
    if not groups: raise SystemExit('沒有 '+name)
    if many: out.append(f'        /// <summary>{doc}</summary>\n        internal static readonly DamageCurve[] {name} =\n        {{\n'+',\n'.join(emit('Add',f'第 {i+1} 隻',v,step) for i,v in enumerate(groups))+'\n        }};\n'.replace('}}','}'))
    else: out.append(f'        internal static readonly DamageCurve {name} =\n'+emit('Boss',doc,groups[0],step)+';\n')
for var,n in BOSSES.items(): field(var,n,[sum((v for k,v in g.items() if k[0]==n),[])],5,False)
for var,n in ADDS.items(): field(var,n,[v for k,v in g.items() if k[0]==n],1,True)
# 每個職業每個技能一下的平均（全部場次合計，不含持續傷害）
acts=collections.defaultdict(lambda:collections.defaultdict(list)); heals=collections.defaultdict(lambda:collections.defaultdict(list))
for l in logs:
    for e in l.ev:
        if e.get('sourceID') not in l.party or e.get('abilityGameID') in COMBINED: continue
        if e['type']=='damage' and not e.get('tick') and isenemy(l,e.get('targetID')) and e['amount']>0: acts[l.job[e['sourceID']]][e['abilityGameID']].append(e['amount'])
        if e['type']=='heal' and e.get('targetID') in l.party and e.get('abilityGameID') not in ITEMS: heals[l.job[e['sourceID']]][e['abilityGameID']].append(e['amount']+e.get('overheal',0))
avgd=lambda d,lo:{j:{a:round(sum(v)/len(v)) for a,v in sorted(x.items()) if len(v)>=lo} for j,x in sorted(d.items())}
A=avgd(acts,2); H=avgd(heals,3)
jobavg={j:round(sum(map(sum,x.values()))/sum(map(len,x.values()))) for j,x in acts.items()}
# ── 首領傷害 ──
ratio=collections.defaultdict(lambda:([],[])); kind=collections.defaultdict(lambda:[0,0]); allr=0; kinds=collections.defaultdict(lambda:([0,0],[0,0])); fit=collections.defaultdict(lambda:[0,0])
for l in logs:
    on=collections.defaultdict(dict); snap={}; layers=collections.Counter()   # 狀態 → 最晚到什麼時候；有的減益沒有移除的紀錄
    for e in l.ev:
        t=e['type']; x=(e.get('abilityGameID')or 0)-1000000
        if t in('applybuff','applydebuff','refreshbuff','refreshdebuff'): on[e['targetID']][x]=e['t']+(e['duration']/1000+1 if e.get('duration') else 9999)
        elif t in('removebuff','removedebuff'): on[e['targetID']].pop(x,None)
        if t in('applydebuffstack','removedebuffstack') and x in AMPLIFY: layers[(e['targetID'],x)]=e['stack']
        elif t=='applydebuff' and x in AMPLIFY: layers[(e['targetID'],x)]=1
        if t=='calculateddamage' and e.get('targetID') in l.party:
            b=set()   # 首領身上的減益；不是首領本體放的招式（部位、球、蛇頭）不吃，見下面的 IGNORE
            for y in list(on):
                if isenemy(l,y): b|={x for x,z in on[y].items() if z>=e['t']}
            snap[(e.get('packetID'),e['targetID'])]=({x for x,z in on[e['targetID']].items() if z>=e['t']},b,{y:max(1,layers[(e['targetID'],y)]) for y in AMPLIFY})
        elif t=='damage' and e.get('targetID') in l.party and e.get('sourceID') not in l.party and e['abilityGameID'] not in COMBINED:
            u=e.get('unmitigatedAmount') or 0
            if u<=0: continue
            r=u/l.hp[e['targetID']]
            s=snap.get((e.get('packetID'),e['targetID']))
            boost=1   # 判定那一刻身上有的才算；同一下附加的不算
            for y,more in AMPLIFY.items():
                if s and y in s[0]: boost=99 if more is None else boost*(1+more*s[2][y])
            r/=boost if boost<99 else .001
            if r<3: ratio[e['abilityGameID']][0 if l.job[e['targetID']] in TANK else 1].append(r)
            if s is None or not e.get('multiplier') or e.get('tick'): continue
            for w in(0,1):
                err=[]
                for k in(0,1):
                    m=1
                    for y in(s[0]|s[1] if w else s[0]):
                        if y in MIT: m*=1-MIT[y][k]
                    err.append(min(abs(m-e['multiplier']),abs(m*boost-e['multiplier']))); kinds[e['abilityGameID']][w][k]+=err[k]
                fit[e['abilityGameID']][w]+=min(err)<.03
            allr+=1
IGNORE={a for a,(own,both) in fit.items() if own>both}
for a in fit: kind[a]=kinds[a][0 if a in IGNORE else 1]
good=sum(map(max,fit.values()))
print(f'減傷倍率相符 {good}/{allr}',file=sys.stderr)
pairs=[(st.median(v[0]),st.median(v[1])) for v in ratio.values() if len(v[0])>2 and len(v[1])>2]; k=st.median(b/a for a,b in pairs)
print(f'非坦克／坦克 比例中位數 {k:.2f}',file=sys.stderr)
hits=[]
for a,(T,N) in sorted(ratio.items()):
    t=st.median(T) if T else st.median(N)/k; n=st.median(N) if N else st.median(T)*k
    phys=a in PHYSICAL
    hits.append((a,t,n,phys,len(T),len(N)))
# ── 隊友的計畫 ──
plan=[]; open_={}
def tgt(e): return S.index(e['targetID']) if e['targetID'] in S else (-1 if isenemy(L,e['targetID']) else None)
absorbed=collections.defaultdict(list); last={}
shield_ids={e['abilityGameID']-1000000 for l in logs for e in l.ev if e['type']=='absorbed'}
inst=[]
def shields(l):
    cur={}; res=[]
    for e in l.ev:
        x=(e.get('abilityGameID')or 0)-1000000
        if x not in shield_ids or e.get('targetID') not in l.party: continue
        q=(x,e.get('sourceID'),e['targetID'])
        if e['type'] in('applybuff','refreshbuff'):
            if q in cur: res.append(cur[q])
            cur[q]=dict(q=q,at=e['t'],sum=0,last=-9,broken=False)
        elif e['type']=='absorbed':
            if q not in cur: cur[q]=dict(q=q,at=0,sum=0,last=-9,broken=False)
            cur[q]['sum']+=e['amount']; cur[q]['last']=e['t']
        elif e['type']=='removebuff' and q in cur:
            c=cur.pop(q); c['broken']=c['sum']>0 and abs(e['t']-c['last'])<.6; res.append(c)
    return res+list(cur.values())
size=collections.defaultdict(lambda:([],[]))
for l in logs:
    for c in shields(l):
        if c['sum']>0: size[c['q'][0]][0 if c['broken'] else 1].append(c['sum'])
SIZE={x:round(st.median(b) if b else max(u)) for x,(b,u) in size.items()}
real={(c['q'],round(c['at'],3)):c['sum'] for c in shields(L) if c['broken']}
seen0=set()
for i,e in enumerate(L.ev):
    x=(e.get('abilityGameID')or 0)-1000000
    if x not in MIT and x not in SIZE: continue
    if e['type'] in('applybuff','applydebuff','refreshbuff','refreshdebuff') and e.get('sourceID') in S:
        t=tgt(e)
        if t is None: continue
        dur=(e.get('duration') or 0)/1000
        if x not in SIZE:   # 地面與光環類會提早消失，用實際移除的時間
            for f in L.ev[i+1:]:
                if f['t']-e['t']>dur+.5: break
                if f.get('abilityGameID')==e['abilityGameID'] and f.get('targetID')==e['targetID'] and f.get('sourceID')==e['sourceID'] and f['type'] in('removebuff','removedebuff','refreshbuff','refreshdebuff'):
                    dur=f['t']-e['t']+(.3 if f['type'][:2]=='re' and 'refresh' in f['type'] else 0); break
        if dur<=0: continue
        sh=real.get(((x,e['sourceID'],e['targetID']),round(e['t'],3)),0)
        plan.append((round(e['t'],2),S.index(e['sourceID']),t,x,round(dur,2),sh)); seen0.add((x,e['sourceID'],e['targetID']))
    elif e['type'] in('removebuff','removedebuff') and e.get('sourceID') in S and (x,e['sourceID'],e['targetID']) not in seen0:
        t=tgt(e); seen0.add((x,e['sourceID'],e['targetID']))   # 開怪前就有的
        if t is not None: plan.append((0,S.index(e['sourceID']),t,x,round(e['t'],2),0))
plan.sort()
agg=collections.Counter()
for e in L.ev:
    if e['type']=='heal' and e.get('targetID') in S and e['abilityGameID'] not in COMBINED:
        s=e['sourceID'] if e['sourceID'] in S else L.owner.get(e['sourceID'])
        # 小仙女等寵物沒有寫主人時算學者的〔推論〕
        s=S.index(s) if s in S else 3
        agg[(int(e['t']*2)/2+.25,s,S.index(e['targetID']))]+=e['amount']+e.get('overheal',0)
heal=sorted((t,s,x,a) for (t,s,x),a in agg.items() if a>0)
# ── 離線核對：用計畫重演基準場次，看有沒有人死 ──
def replay():
    hp=[L.hp[p] for p in S]; low=[1]*8; dead=[]; fr=dict((h[0],h) for h in hits); led=[]
    q=[(t,0,('s',)+p) for p in plan for t in[p[0]]]+[(h[0],1,('h',)+h) for h in heal]
    q+=[(e['t'],2,('d',e)) for e in L.ev if e['type']=='damage' and e.get('targetID') in S and e.get('sourceID') not in S and e['abilityGameID'] not in COMBINED and e['abilityGameID'] in fr]
    q.sort(key=lambda z:z[:2]); active=[]
    for t,_,z in q:
        if z[0]=='s':
            _,at,s,x,sid,dur,sh=z; active.append((sid,x,at+dur))
            if sid in SIZE:
                led=[y for y in led if not(y[0]==sid and y[1]==x and y[4]==s)]; led.append([sid,x,at+dur,sh or SIZE[sid],s])
        elif z[0]=='h': hp[z[3]]=min(L.hp[S[z[3]]],hp[z[3]]+z[4])
        else:
            e=z[1]; i=S.index(e['targetID']); h=fr[e['abilityGameID']]; ids={a[0] for a in active if a[1] in((i,) if e['abilityGameID'] in IGNORE else (i,-1)) and a[2]>=t}
            m=1
            for y in ids:
                if y in MIT: m*=1-MIT[y][0 if h[3] else 1]
            d=(h[1] if i<2 else h[2])*L.hp[S[i]]*m
            for y in led:
                if y[1]==i and y[2]>=t and d>0: u=min(d,y[3]); y[3]-=u; d-=u
            hp[i]-=d
            if hp[i]<=0: dead.append((round(t,1),i,h[0],round(hp[i]))); hp[i]=L.hp[S[i]]*.5
            low[i]=min(low[i],hp[i]/L.hp[S[i]])
    print('重演最低血量比例',[round(x,2) for x in low],'陣亡',dead,file=sys.stderr)
replay()
# ── 輸出 ──
w=print
w(f'// 這個檔案由 tools/fflogs/gen_heavyweight_combat.py 從 FF Logs {len(KEYS)} 場公開紀錄產生，請不要手動修改數值。')
w('// 首領與小怪被打的過程、隊友的減傷與治療取自其中擊殺較慢的一場；')
w('// 招式傷害、每個技能的平均傷害與治療量是全部場次合計。資料只有職業與小隊位置，不含玩家名稱。')
w('using System.Collections.Generic;\nusing Simulant.Content.HeavyweightShared;\n\nnamespace Simulant.Content.'+FLOOR+'.Data\n{')
w('    /// <summary>繁中服分支：依輸出扣血與首領傷害資料。時間以開怪為零點。</summary>\n    internal static class '+(sys.argv[1])+'CombatData\n    {')
w('        /// <summary>基準場次的職業（ClassJob）與血量上限，依 MT、ST、H1、H2、D1、D2、D3、D4。D1／D2 誰是誰是推定。</summary>')
w('        internal static readonly uint[] Jobs = { %s };'%', '.join(str(L.job[p]) for p in S)); w('        internal static readonly uint[] MaxHp = { %s };'%', '.join(str(L.hp[p]) for p in S))
w(); w('\n'.join(out))
def table(name,doc,d):
    w(f'        /// <summary>{doc}</summary>\n        internal static readonly Dictionary<uint, Dictionary<uint, int>> {name} = PlanText.Table(')
    w(',\n'.join('            "%d:%s"'%(j,','.join(f'{a}={v}' for a,v in x.items())) for j,x in d.items())+');\n')
table('ActionDamage','各職業每個技能打一下的平均傷害（含暴擊、直擊）。',A)
w('        internal static readonly Dictionary<uint, int> JobAverage = new Dictionary<uint, int>\n        {\n            '+', '.join(f'[{j}] = {v}' for j,v in sorted(jobavg.items()))+'\n        };\n')
table('PlayerHeal','各職業每個技能的平均治療量（含溢補）；持續回復的鍵是 1000000＋狀態編號。',H)
w('        /// <summary>護盾能吸收的量（這幾場的血量單位）。</summary>\n        internal static readonly Dictionary<ushort, double> ShieldSize = new Dictionary<ushort, double>\n        {\n            '+', '.join(f'[{x}] = {v}' for x,v in sorted(SIZE.items()))+'\n        };\n')
w('        /// <summary>每一招未減傷的傷害 ÷ 目標血量上限的中位數。只有一欄有樣本時，另一欄用全部招式的平均比例換算〔推論〕。</summary>\n        internal static readonly Dictionary<uint, IncomingHit> Hits = new Dictionary<uint, IncomingHit>\n        {')
for a,t,n,ph,nt,nn in hits: w(f'            [{a}] = new IncomingHit({t:.3f}, {n:.3f}, {"true" if ph else "false"}), // 坦克 {nt} 筆、其他 {nn} 筆')
w('        };\n')
if IGNORE: w('        /// <summary>不吃首領身上減益（昏亂、牽制、血仇、武裝解除）的招式，由減傷倍率反推〔FF Logs〕。</summary>\n        internal static readonly uint[] IgnoreBossDebuffs = { '+', '.join(map(str,sorted(IGNORE)))+' };\n')
def chunk(name,doc,typ,rows,parse):
    w(f'        /// <summary>{doc}</summary>\n        internal static readonly {typ}[] {name} = PlanText.{parse}(')
    lines=[';'.join(rows[i:i+12]) for i in range(0,len(rows),12)]
    w(',\n'.join('            "'+x+'"' for x in lines)+');\n')
num=lambda x:('%.2f'%x).rstrip('0').rstrip('.')
chunk('Statuses','隊友的減傷與護盾：時間,施放者,對象（−1 是首領）,狀態,秒數,這一次護盾實際吸收的量（0 是沒被打破）。','PlannedBuff',[','.join((num(p[0]),str(p[1]),str(p[2]),str(p[3]),num(p[4]),str(p[5]))) for p in plan],'Buffs')
chunk('Heals','隊友的治療（含溢補），每半秒合計：時間,施放者,對象,量。','PlannedCure',[','.join((num(h[0]),str(h[1]),str(h[2]),str(h[3]))) for h in heal],'Cures')
w('    }\n}')
print('計畫',len(plan),'治療',len(heal),file=sys.stderr)
