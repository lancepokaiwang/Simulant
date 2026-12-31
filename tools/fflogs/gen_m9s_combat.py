# 繁中服分支：從 FF Logs 公開擊殺紀錄產生第一層（致命美人）的依輸出扣血與首領傷害資料。
# 用法：python -I -X utf8 tools/fflogs/gen_m9s_combat.py <資料夾> <基準場次> <其他場次>...（場次＝檔名去掉 _info.json）
# 輸出到 stdout；驗證結果印在 stderr。場次代碼不要寫進提交的檔案。
import sys,os,re,json,collections,statistics as st
sys.stdout.reconfigure(encoding='utf-8',newline='\n'); sys.stderr.reconfigure(encoding='utf-8')
root,KEYS=sys.argv[1],sys.argv[2:]
here=os.path.dirname(os.path.abspath(__file__))
fru=open(os.path.join(here,'..','..','Simulant','Content','U7a','Data','FruIncomingData.cs'),encoding='utf-8').read()
MIT={int(a):(float(b),float(c)) for a,b,c in re.findall(r'\[(\d+)\] = new MitigationEntry\(([-\d.]+), ([-\d.]+)',fru)}
# 職業專屬技能 → ClassJob
JOBS={'Royal Authority':19,'Fell Cleave':21,'Drakesbane':22,'Glare III':24,'Fire IV':25,'Broil IV':28,'Souleater':32,'Fall Malefic':33,
      'Yukikaze':34,'Solid Barrel':37,'Cascade':38,'Void Reaping':39,'Dosis III':40,'Twinfang Bite':41}
TANK={19,21,32,37}; HEAL={24,28,33,40}; MELEE={22,34,39,41}
# 物理招式〔遊戲資料〕：技能表 AttackType 1～3，其餘（5）是魔法。不要用減傷倍率反推：沒有分辨力的時候會猜錯。
PHYSICAL={45931,45932,45963,48039}
BOSS='Vamp Fatale'; COMBINED={500000,500001}
# 首領的滿足（4727）每一層讓牠的傷害多 1%，過度滿足（4728）多 17%：招式傷害先還原成 0 層再取中位數，模擬時依當下的層數加回去。
# 小怪的招式與持續傷害不受影響。數值要和 M9SSchedule.SatietyDamage、M9SCombat.FromAdds 相同。
FROM_ADDS={45927,45928,45929,45930,45931,45932,45941,45963,45964,45965,45977,45978,45979,45992,45993,45994,45995,46857}
def satiety(ev):
    n=0; over=False; at={}
    for e in ev:
        t=e['type']; a=e.get('abilityGameID') or 0
        if a==1004727: n={'applybuff':1,'removebuff':0}.get(t,e.get('stack',n))
        elif a==1004728: over=t!='removebuff'
        elif a<1000000 and a not in FROM_ADDS:
            f=1.17 if over else 1+.01*n
            if t=='calculateddamage': at[e.get('packetID'),e.get('targetID')]=f
            elif t=='damage' and not e.get('tick'): e['satiety']=at.get((e.get('packetID'),e.get('targetID')),f)
class Log:
    def __init__(s,key):
        info=json.load(open(os.path.join(root,key+'_info.json'),encoding='utf-8-sig')); s.ev=json.load(open(os.path.join(root,key+'_events.json'),encoding='utf-8-sig'))
        t0=info['fight']['startTime']
        for e in s.ev: e['t']=(e['timestamp']-t0)/1000
        satiety(s.ev)
        s.ab={a['gameID']:a['name'] for a in info['masterData']['abilities']}; s.act={a['id']:a.get('name') for a in info['masterData']['actors']}
        s.owner={a['id']:a.get('petOwner') for a in info['masterData']['actors']}
        s.party=[e['sourceID'] for e in s.ev if e['type']=='combatantinfo']
        s.job={}
        for e in s.ev:
            if e['type']=='cast' and e.get('sourceID') in s.party and s.ab.get(e['abilityGameID']) in JOBS: s.job.setdefault(e['sourceID'],JOBS[s.ab[e['abilityGameID']]])
        assert len(s.job)==8,s.job
        s.hp=collections.Counter()
        for e in s.ev:
            if e['type'] in('damage','heal') and e.get('targetID') in s.party: s.hp[e['targetID']]=max(s.hp[e['targetID']],(e.get('targetResources')or{}).get('maxHitPoints',0))
logs=[Log(k) for k in KEYS]; L=logs[0]
isenemy=lambda l,x: x not in l.party and l.act.get(x) in(BOSS,'Coffinmaker','Fatal Flail','Deadly Doornail','Charnel Cell')
# ── 位置：MT 是第一次普攻的對象；H1 占星、H2 學者；D1／D2 兩個近戰誰先是推定；D3 遠程、D4 法系 ──
mt=next(e['targetID'] for e in L.ev if e['type']=='damage' and e.get('targetID') in L.party and isenemy(L,e.get('sourceID')))
pick=lambda js:[p for p in L.party if L.job[p] in js]
st_=[p for p in pick(TANK) if p!=mt]
S=[mt]+st_+pick({33,24})+pick({28,40})+pick(MELEE)+pick({38})+pick({25})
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
boss=emit('Boss','首領',g[(BOSS,None)] if (BOSS,None) in g else [v for k,v in g.items() if k[0]==BOSS][0],5)
coffin=emit('Coffin','棺材機',[v for k,v in g.items() if k[0]=='Coffinmaker'][0],1)
fl=sorted([v for k,v in g.items() if k[0]=='Fatal Flail'],key=lambda v:v[0]['t'])
waves=[[v for v in fl if a<v[0]['t']<a+17] for a in(296,314,332.5)]
flails=[]
for w,v in enumerate(waves):
    assert len(v)==2
    v.sort(key=lambda x:x[0]['targetResources']['y'])
    for side,x in enumerate(v): flails.append(emit('F',f'第 {w+1} 波{"北" if side==0 else "南"}連枷',x,1))
nails=[emit('N',f'第 {i+1} 波鐵釘',v,1) for i,v in enumerate(sorted([v for k,v in g.items() if k[0]=='Deadly Doornail'],key=lambda v:v[0]['t']))]
cells=collections.defaultdict(list)
for l in logs:
    for e in l.ev:
        if e['type']=='damage' and l.act.get(e.get('targetID'))=='Charnel Cell' and e.get('sourceID') in l.party and e['amount']>0:
            j=l.job[e['sourceID']]; cells['T' if j in TANK else 'H' if j in HEAL else 'D'].append(e['targetResources']['maxHitPoints'])
cellhp={k:collections.Counter(v).most_common(1)[0][0] for k,v in cells.items()}
print('籠子血量',{k:dict(collections.Counter(v)) for k,v in cells.items()},file=sys.stderr)
# 每個職業每個技能一下的平均（三場合計，不含持續傷害）
acts=collections.defaultdict(lambda:collections.defaultdict(list)); heals=collections.defaultdict(lambda:collections.defaultdict(list))
for l in logs:
    for e in l.ev:
        if e.get('sourceID') not in l.party or e.get('abilityGameID') in COMBINED: continue
        if e['type']=='damage' and not e.get('tick') and isenemy(l,e.get('targetID')) and e['amount']>0: acts[l.job[e['sourceID']]][e['abilityGameID']].append(e['amount'])
        if e['type']=='heal' and e.get('targetID') in l.party: heals[l.job[e['sourceID']]][e['abilityGameID']].append(e['amount']+e.get('overheal',0))
avgd=lambda d,lo:{j:{a:round(sum(v)/len(v)) for a,v in sorted(x.items()) if len(v)>=lo} for j,x in sorted(d.items())}
A=avgd(acts,2); H=avgd(heals,3)
jobavg={j:round(sum(map(sum,x.values()))/sum(map(len,x.values()))) for j,x in acts.items()}
# ── 首領傷害 ──
ratio=collections.defaultdict(lambda:([],[])); kind=collections.defaultdict(lambda:[0,0]); good=allr=0
for l in logs:
    on=collections.defaultdict(set); snap={}
    for e in l.ev:
        t=e['type']; x=(e.get('abilityGameID')or 0)-1000000
        if t in('applybuff','applydebuff','refreshbuff','refreshdebuff'): on[e['targetID']].add(x)
        elif t in('removebuff','removedebuff'): on[e['targetID']].discard(x)
        elif t=='calculateddamage' and e.get('targetID') in l.party:
            b=set()
            for y in list(on):
                if isenemy(l,y): b|=on[y]
            snap[(e.get('packetID'),e['targetID'])]=on[e['targetID']]|b
        elif t=='damage' and e.get('targetID') in l.party and e.get('sourceID') not in l.party and e['abilityGameID'] not in COMBINED:
            u=e.get('unmitigatedAmount') or 0
            if u<=0: continue
            r=u/l.hp[e['targetID']]/e.get('satiety',1)
            if r<3: ratio[e['abilityGameID']][0 if l.job[e['targetID']] in TANK else 1].append(r)
            s=snap.get((e.get('packetID'),e['targetID']))
            if s is None or not e.get('multiplier') or e.get('tick'): continue
            err=[]
            for k in(0,1):
                m=1
                for y in s:
                    if y in MIT: m*=1-MIT[y][k]
                err.append(abs(m-e['multiplier'])); kind[e['abilityGameID']][k]+=err[k]
            allr+=1; good+=min(err)<.03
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
            e=z[1]; i=S.index(e['targetID']); h=fr[e['abilityGameID']]; ids={a[0] for a in active if a[1] in(i,-1) and a[2]>=t}
            m=1
            for y in ids:
                if y in MIT: m*=1-MIT[y][0 if h[3] else 1]
            d=(h[1] if i<2 else h[2])*L.hp[S[i]]*m*e.get('satiety',1)
            for y in led:
                if y[1]==i and y[2]>=t and d>0: u=min(d,y[3]); y[3]-=u; d-=u
            hp[i]-=d
            if hp[i]<=0: dead.append((round(t,1),i,h[0],round(hp[i]))); hp[i]=L.hp[S[i]]*.5
            low[i]=min(low[i],hp[i]/L.hp[S[i]])
    print('重演最低血量比例',[round(x,2) for x in low],'陣亡',dead,file=sys.stderr)
replay()
# ── 輸出 ──
w=print
w('// 這個檔案由 tools/fflogs/gen_m9s_combat.py 從 FF Logs 三場公開擊殺紀錄產生，請不要手動修改數值。')
w('// 首領與小怪被打的過程、隊友的減傷與治療取自其中擊殺較慢（約 604 秒）、沒有人陣亡的一場；')
w('// 招式傷害、每個技能的平均傷害與治療量是三場合計。資料只有職業與小隊位置，不含玩家名稱。')
w('using System.Collections.Generic;\nusing Simulant.Content.HeavyweightShared;\n\nnamespace Simulant.Content.M9S.Data\n{')
w('    /// <summary>繁中服分支：第一層的依輸出扣血與首領傷害資料。時間以開怪為零點。</summary>\n    internal static class M9SCombatData\n    {')
w('        /// <summary>基準場次的職業（ClassJob）與血量上限，依 MT、ST、H1、H2、D1、D2、D3、D4。D1／D2 誰是誰是推定。</summary>')
w('        internal static readonly uint[] Jobs = { %s };'%', '.join(str(L.job[p]) for p in S)); w('        internal static readonly uint[] MaxHp = { %s };'%', '.join(str(L.hp[p]) for p in S))
w('        /// <summary>籠子的血量，依關在裡面的人是坦克、補師、輸出。</summary>'); w('        internal static readonly uint[] CellHp = { %d, %d, %d };'%(cellhp['T'],cellhp['H'],cellhp['D'])); w()
w('        internal static readonly DamageCurve Boss =\n'+boss+';\n'); w('        internal static readonly DamageCurve Coffinmaker =\n'+coffin+';\n')
w('        /// <summary>索引是 波 × 2 ＋（北 0、南 1）。</summary>\n        internal static readonly DamageCurve[] Flails =\n        {\n'+',\n'.join(flails)+'\n        };\n')
w('        internal static readonly DamageCurve[] Doornails =\n        {\n'+',\n'.join(nails)+'\n        };\n')
def table(name,doc,d):
    w(f'        /// <summary>{doc}</summary>\n        internal static readonly Dictionary<uint, Dictionary<uint, int>> {name} = PlanText.Table(')
    w(',\n'.join('            "%d:%s"'%(j,','.join(f'{a}={v}' for a,v in x.items())) for j,x in d.items())+');\n')
table('ActionDamage','各職業每個技能打一下的平均傷害（含暴擊、直擊）。',A)
w('        internal static readonly Dictionary<uint, int> JobAverage = new Dictionary<uint, int>\n        {\n            '+', '.join(f'[{j}] = {v}' for j,v in sorted(jobavg.items()))+'\n        };\n')
table('PlayerHeal','各職業每個技能的平均治療量（含溢補）；持續回復的鍵是 1000000＋狀態編號。',H)
w('        /// <summary>護盾能吸收的量（這三場的血量單位）。</summary>\n        internal static readonly Dictionary<ushort, double> ShieldSize = new Dictionary<ushort, double>\n        {\n            '+', '.join(f'[{x}] = {v}' for x,v in sorted(SIZE.items()))+'\n        };\n')
w('        /// <summary>每一招未減傷、首領滿足 0 層時的傷害 ÷ 目標血量上限的中位數。只有一欄有樣本時，另一欄用全部招式的平均比例換算〔推論〕。</summary>\n        internal static readonly Dictionary<uint, IncomingHit> Hits = new Dictionary<uint, IncomingHit>\n        {')
for a,t,n,ph,nt,nn in hits: w(f'            [{a}] = new IncomingHit({t:.3f}, {n:.3f}, {"true" if ph else "false"}), // 坦克 {nt} 筆、其他 {nn} 筆')
w('        };\n')
def chunk(name,doc,typ,rows,parse):
    w(f'        /// <summary>{doc}</summary>\n        internal static readonly {typ}[] {name} = PlanText.{parse}(')
    lines=[';'.join(rows[i:i+12]) for i in range(0,len(rows),12)]
    w(',\n'.join('            "'+x+'"' for x in lines)+');\n')
num=lambda x:('%.2f'%x).rstrip('0').rstrip('.')
chunk('Statuses','隊友的減傷與護盾：時間,施放者,對象（−1 是首領）,狀態,秒數,這一次護盾實際吸收的量（0 是沒被打破）。','PlannedBuff',[','.join((num(p[0]),str(p[1]),str(p[2]),str(p[3]),num(p[4]),str(p[5]))) for p in plan],'Buffs')
chunk('Heals','隊友的治療（含溢補），每半秒合計：時間,施放者,對象,量。','PlannedCure',[','.join((num(h[0]),str(h[1]),str(h[2]),str(h[3]))) for h in heal],'Cures')
w('    }\n}')
print('計畫',len(plan),'治療',len(heal),file=sys.stderr)
