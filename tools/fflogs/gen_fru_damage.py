# 從 tools/fflogs/fetch.ps1 抓回來的絕 光暗未來殲滅戰通關紀錄產生 Simulant/Content/U7a/Data/FruDamageData.cs（繁中服分支，2026-12-12）。
# 用法：在版本庫根目錄執行 python tools/fflogs/gen_fru_damage.py [資料夾 [主要紀錄的報告代碼]]（沒給代碼時讀 fflogs_data/main_report.txt，這個檔案和資料夾都不進版本庫），結果寫到 fflogs_data/FruDamageData.cs，確認後複製到上面的位置。
# 換主要紀錄時改 main_report.txt（或給第二個參數）；職業依技能名稱判斷（SIG），MT 是 P1 第一次普攻的對象。
# 階段零點：P1 以樂園絕技開始讀條＝31.11 秒對齊 P1Schedule、P2 四劍斬開始讀條往前 10.3 秒、P3 融合、P4 希瓦可選中、P5 潘多拉可選中。
# 產生 FruDamageData.cs（第二版）：首領血量與各位置的傷害取自一場紀錄（CODE），每個技能的平均傷害取自資料夾裡的所有紀錄（第三版起各階段首領分開算，2026-12-14）。
# 第四版（2026-12-14）：加上 P2 絕對零度的光水晶（LightCrystal）：主要紀錄裡各位置打光水晶的每秒直接傷害、其他來源每顆每秒的傷害、
# 最後一顆倒下與絕對零度開始讀條的時間；技能平均取所有紀錄裡打光水晶的命中，不算進全部首領合計的 acts。
# 第六版（2026-12-16）：永久冰晶也有倒下後的延續速度（見下面 tail 的註解）。
# 第五版（2026-12-15）：光水晶區塊多輸出主要紀錄四顆光水晶的死亡時間（recordDeathsAt，P2 零點起算、依先後），讓 P24 不必手抄。
import json,glob,collections,math,os,sys
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','fflogs_data','') if len(sys.argv)<2 else sys.argv[1]
# 主要紀錄的報告代碼不進版本庫：第二個參數，或 fflogs_data/main_report.txt（git 忽略）的第一行。
if len(sys.argv)>2: CODE=sys.argv[2]
else:
    _f=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','fflogs_data','main_report.txt')
    if not os.path.exists(_f): sys.exit('缺少主要紀錄的報告代碼：用第二個參數，或寫在 fflogs_data/main_report.txt')
    CODE=open(_f,encoding='utf-8').read().strip()
B=5
TAIL=15
# 依技能名稱判斷職業（ClassJob 編號）；寵物與召喚物不列入。
SIG={'Dragon Kick':20,'Spinning Edge':30,'Double Check':31,'Holy Spirit':19,'Hard Slash':32,'Broil IV':28,'Fire IV':25,'Glare III':24,
 'Fell Cleave':21,'Drakesbane':22,'Fall Malefic':33,'Hammer Stamp':42,'Keen Edge':37,'Topaz Rite':27,'Ruby Rite':27,'Twinfang Bite':41,
 'Cascade':38,'Hissatsu: Shinten':34,'Verthunder III':35,'Burst Shot':23,'Void Reaping':39,'Dosis III':40,'Heavy Swing':21,'Gekko':34,
 'Saber Dance':38,'Fast Blade':19,'Fountainfall':38,'Raiton':30}
ROLE={19:'T',21:'T',32:'T',37:'T',24:'H1',33:'H1',28:'H2',40:'H2',20:'M',22:'M',30:'M',34:'M',39:'M',41:'M',23:'R',31:'R',38:'R',25:'C',27:'C',35:'C',42:'C'}
# 劇情 NPC 打首領的技能，不算全隊的輸出，由預設自己演出（例如蓋婭的碎冰擊固定打永久冰晶血量上限的 50%，見 P24AbsoluteZero）。
SCRIPTED={0x9CB9}
BOSS={'P1':17819,'P2':17823,'IceVeil':17829,'P3':17831,'P4Usurper':17833,'P4Oracle':17835,'P5':17839}
# P2 絕對零度的光水晶：四顆是同一個 actor 的不同 instance（事件的 targetInstance）。絕對零度＝希瓦（17823）的 0x9D20。
LIGHT=17827
ABSOLUTE_ZERO=0x9D20
def load(code):
    ev=json.load(open(D+code+'_events.json',encoding='utf-8-sig')); info=json.load(open(D+code+'_info.json',encoding='utf-8-sig'))
    return ev,info
def jobs(ev,info):
    ab={a['gameID']:a['name'] for a in info['masterData']['abilities']}
    seen=collections.defaultdict(set)
    for e in ev:
        if e['type']=='damage' and not e.get('tick'):
            n=ab.get(e.get('abilityGameID'))
            if n in SIG: seen[e['sourceID']].add(SIG[n])
    return {s:list(j)[0] for s,j in seen.items() if len(j)==1}
# 每個技能的平均（所有紀錄）：acts 是全部首領合計，pacts 是各階段首領分開算（2026-12-14 新增）。
# 全部首領合計的平均比 P1 這種團輔密集的階段低，照抄紀錄的打法也打不到紀錄的份（P1 騎士只有 96.5%，ST 回報），
# 所以練習者的每一下先用同一個首領的平均，樣本不足時才用全部首領的平均。
acts=collections.defaultdict(lambda: collections.defaultdict(list))
pacts=collections.defaultdict(lambda: collections.defaultdict(lambda: collections.defaultdict(list)))
# 光水晶的技能平均（2026-12-14）另外收集，不加進 acts／pacts：光水晶的防禦和首領不同，混進去會改變既有首領的平均。
cacts=collections.defaultdict(lambda: collections.defaultdict(list))
clogs=0
BOSS_NAME={g:n for n,g in BOSS.items()}
for f in sorted(glob.glob(D+'*_events.json')):
    code=os.path.basename(f)[:-12]; ev,info=load(code); gid={a['id']:a['gameID'] for a in info['masterData']['actors']}
    js=jobs(ev,info)
    for e in ev:
        if e['type']=='damage' and not e.get('tick') and e.get('sourceID') in js and gid.get(e.get('targetID')) in BOSS.values() and e.get('amount',0)>0:
            acts[js[e['sourceID']]][e['abilityGameID']].append(e['amount'])
            pacts[BOSS_NAME[gid[e['targetID']]]][js[e['sourceID']]][e['abilityGameID']].append(e['amount'])
    hit=False
    for e in ev:
        if e['type']=='damage' and not e.get('tick') and e.get('sourceID') in js and gid.get(e.get('targetID'))==LIGHT and e.get('amount',0)>0:
            cacts[js[e['sourceID']]][e['abilityGameID']].append(e['amount']); hit=True
    clogs+=hit
# 主要紀錄
ev,info=load(CODE); gid={a['id']:a['gameID'] for a in info['masterData']['actors']}; t0=info['fight']['startTime']
T=lambda e:(e['timestamp']-t0)/1000
js=jobs(ev,info)
firstAuto=[e for e in ev if e['type']=='cast' and e.get('abilityGameID')==0x9CB4][0]['targetID']
tanks=[s for s,j in js.items() if ROLE[j]=='T']; mt=firstAuto; st=[s for s in tanks if s!=mt][0]
def pick(role): return sorted([s for s,j in js.items() if ROLE[j]==role])
h1=pick('H1')+pick('H2')
melee=pick('M'); rng=pick('R'); cas=pick('C')
dps=melee+rng+cas
SLOT=[mt,st,(pick('H1') or pick('H2'))[0],(pick('H2') or pick('H1'))[-1]]+dps[:4]
assert len(set(SLOT))==8, (js,SLOT)
SLOT_JOB=[js[s] for s in SLOT]
def bc(ids): return [T(e) for e in ev if e['type']=='begincast' and e.get('abilityGameID') in ids]
p2=bc({0x9CFF})[0]-10.3
junc=[T(e) for e in ev if e['type']=='cast' and e.get('abilityGameID')==0x9D22][0]
p4=[T(e) for e in ev if e['type']=='targetabilityupdate' and gid.get(e.get('sourceID'))==17833 and e.get('targetable')==1][0]
p5=[T(e) for e in ev if e['type']=='targetabilityupdate' and gid.get(e.get('sourceID'))==17839 and e.get('targetable')==1][0]
# P1 以樂園絕技開始讀條對齊本分支的 P1Schedule（UtopianSkyAt = 31.11）
us=bc({0x9CDA,0x9CDB})[0]; p1=us-31.11
ZERO={'P1':p1,'P2':p2,'IceVeil':p2,'P3':junc,'P4Usurper':p4,'P4Oracle':p4,'P5':p5}
out=[]
for name,g in BOSS.items():
    zero=ZERO[name]
    d=[e for e in ev if e['type']=='damage' and gid.get(e.get('targetID'))==g and 'targetResources' in e]
    mx=max(e['targetResources']['maxHitPoints'] for e in d)
    hp=sorted((T(e)-zero,e['targetResources']['hitPoints']) for e in d)
    end=hp[-1][0]; n=int(math.ceil(end/B))+1
    total=[]
    for i in range(n):
        prev=[h for (tt,h) in hp if tt<=i*B]; total.append(mx-(prev[-1] if prev else mx))
    total[-1]=mx-hp[-1][1]
    for i in range(1,n): total[i]=max(total[i],total[i-1])
    # 劇情 NPC 的傷害從全隊的累計傷害裡扣掉。
    for e in d:
        if e.get('abilityGameID') in SCRIPTED:
            ts=T(e)-zero
            for i in range(n):
                if i*B>=ts or i==n-1: total[i]-=e['amount']
            print('//',name,'scripted hit 0x%X at %.2f: %d'%(e['abilityGameID'],ts,e['amount']),file=sys.stderr)
    direct=[]
    for s in SLOT:
        pts=sorted((T(e)-zero,e['amount']) for e in d if e.get('sourceID')==s and not e.get('tick'))
        c=[0]*n; acc=0; j=0
        for i in range(n):
            while j<len(pts) and pts[j][0]<=i*B: acc+=pts[j][1]; j+=1
            c[i]=acc
        c[-1]=acc+sum(a for tt,a in pts[j:]); direct.append(c)
    # 紀錄裡被隊伍打倒的首領（2026-12-14，使用者要求）：倒下後模擬隊員照倒下前 TAIL 秒的速度繼續打，
    # 練習者的份不夠時首領晚一點倒，和實戰一樣。P2／P3 沒有被打倒，不延續。
    # TAIL 取 15 秒：30 秒會含到 P4 首領消失的時段（命中之間空 10 秒）；15 秒內最長空檔約 3 秒、沒有極限技。
    # 第六版（2026-12-16，使用者回報永久冰晶剩 0～1% 還是全滅）：永久冰晶在紀錄裡是被蓋婭的碎冰擊打碎的（隊伍打到剩 48.9%），
    # 原本不延續，模擬的血量比紀錄慢一點時，碎冰擊之後只剩練習者在打。實戰隊伍會一直打到無盡冰河讀完（9 場有 2 場是隊伍補完），
    # 所以也延續；速度用碎冰擊前 TAIL 秒全隊的傷害（total 已扣掉碎冰擊，不能用 hitPoints 的最後一點）。
    tail=None
    killed_by_script=name=='IceVeil'
    if total[-1]>=mx or killed_by_script:
        prev=[h for (tt,h) in hp if tt<=end-TAIL]
        rate=((prev[-1] if prev else mx)-(mx-total[-1] if killed_by_script else hp[-1][1]))/TAIL
        rates=[sum(a for tt,a in pts if end-TAIL<tt<=end)/TAIL for pts in
               (sorted((T(e)-zero,e['amount']) for e in d if e.get('sourceID')==s and not e.get('tick')) for s in SLOT)]
        times=[tt for (tt,h) in hp if end-TAIL<tt<=end]
        gap=max(b-a for a,b in zip([end-TAIL]+times,times+[end]))
        if gap>3.5: print('// WARNING',name,'tail window has a %.1fs gap (boss untargetable?)'%gap,file=sys.stderr)
        assert sum(rates)<=rate, (name,sum(rates),rate)
        tail=(rate,rates)
        print('//',name,'tail %.0f/s direct %s gap %.2fs'%(rate,' '.join('%.0f'%r for r in rates),gap),file=sys.stderr)
    out.append((name,mx,end,total,direct,tail))
    print('//',name,mx,'end %.2f'%end,'logged %.1f%%'%(100*total[-1]/mx),file=sys.stderr)
# 光水晶（2026-12-14）：主要紀錄裡各位置的每秒直接傷害（該位置第一下到最後一下）、其他來源每顆每秒的傷害、倒下時間。
# 血量的總減少：有死亡事件的那顆算整條血；同一時間的多下命中 hitPoints 會沿用舊值（紀錄裡倒下的那下仍顯示剩幾百點），所以不用最後的 hitPoints。
# 其他來源＝血量的總減少 − 八個位置的直接傷害（寵物、持續傷害；FF Logs 把合併的持續傷害另外拆給各人的 simulated 命中，直接加總會重複算）。
cd=[e for e in ev if e['type']=='damage' and gid.get(e.get('targetID'))==LIGHT]
cmaxes=set(e['targetResources']['maxHitPoints'] for e in cd if 'targetResources' in e)
assert len(cmaxes)==1, cmaxes
cmx=cmaxes.pop()
cinst=sorted(set(e.get('targetInstance') for e in cd))
assert len(cinst)==4, cinst
cdeath={}
for e in ev:
    if e['type']=='death' and gid.get(e.get('targetID'))==LIGHT: cdeath.setdefault(e.get('targetInstance'),T(e)-p2)
assert len(cdeath)==4, cdeath
clost=0
for i in cinst:
    hps=[e['targetResources']['hitPoints'] for e in cd if e.get('targetInstance')==i and 'targetResources' in e]
    clost+=cmx if i in cdeath else cmx-min(hps)
caz=[T(e)-p2 for e in ev if e['type']=='begincast' and e.get('abilityGameID')==ABSOLUTE_ZERO and gid.get(e.get('sourceID'))==17823][0]
cfirst=min(T(e) for e in cd)-p2; clast=max(T(e) for e in cd)-p2
# 各位置第一下打到光水晶的時間（2026-12-14 控制者裁定）：以 P24 的時間（絕對零度開始讀條為 0）表示，模擬隊員從這時才開始打。
# 沒打到光水晶的位置（速度為 0）用任一顆第一次被打的時間。
crate=[]; cstart=[]; cdirect=0
for k,s in enumerate(SLOT):
    pts=sorted((T(e)-p2,e['amount']) for e in cd if e.get('sourceID')==s and not e.get('tick'))
    span=pts[-1][0]-pts[0][0] if len(pts)>1 else 0
    if pts and span<=0: print('// WARNING LightCrystal slot %d has %d direct hit(s) without a time span, rate 0'%(k,len(pts)),file=sys.stderr)
    crate.append(sum(a for tt,a in pts)/span if span>0 else 0.0); cdirect+=sum(a for tt,a in pts)
    cstart.append((pts[0][0] if pts else cfirst)-caz)
cother=clost-cdirect
if cother<0:
    print('// WARNING LightCrystal direct damage exceeds the HP lost by %d, other rate 0'%-cother,file=sys.stderr); cother=0
cother_rate=cother/(clast-cfirst)/4
clast_death=max(cdeath.values())
print('// LightCrystal',cmx,'rates',' '.join('%s %.0f'%(n,r) for n,r in zip(['MT','ST','H1','H2','D1','D2','D3','D4'],crate)),
      'start (P24)',' '.join('%.2f'%t for t in cstart),
      'other %.0f/s per crystal (%d of %d HP lost, hit %.2f-%.2f)'%(cother_rate,cother,clost,cfirst,clast),
      'deaths',' '.join('%.2f'%t for t in sorted(cdeath.values())),'last %.2f absolute zero %.2f (P24 %.2f)'%(clast_death,caz,clast_death-caz),
      'averages from %d logs'%clogs,file=sys.stderr)
JN={19:'騎士',20:'武僧',21:'戰士',22:'龍騎',23:'吟遊詩人',24:'白魔',25:'黑魔',27:'召喚',28:'學者',30:'忍者',31:'機工',32:'暗騎',33:'占星',34:'武士',35:'赤魔',37:'絕槍',38:'舞者',39:'奪魂',40:'賢者',41:'毒蛇',42:'繪靈'}
arr=lambda a:'{ '+', '.join(str(int(x)) for x in a)+' }'
L=['// 這個檔案由 tools/fflogs/gen_fru_damage.py 從 FF Logs 公開通關紀錄產生（2026-12-12；2026-12-14 加上各階段首領分開算的技能平均與倒下後的延續速度），請不要手動修改數值。',
 '// 首領血量與各位置的傷害：一場日野打法的通關紀錄（1117 秒，P1 在狂暴讀條 56% 時打倒）。每個技能的平均傷害：九場通關紀錄，',
 '// 各階段首領分開算（FruDamageTarget 的 actionDamage），樣本少於 3 次的技能用全部首領合計的平均（ActionDamage）。',
 '// 被隊伍打倒的首領（與被蓋婭碎冰擊打碎的永久冰晶）另有 tailTotal／tailDirect：倒下前 %d 秒全隊每秒的傷害與各位置每秒的直接傷害，紀錄結束後照這個速度繼續扣。'%TAIL,
 '// P2 絕對零度的光水晶（LightCrystal，2026-12-14 加上）：同一場的各位置每秒直接傷害與其他來源的速度；技能平均取 %d 場紀錄裡打光水晶的命中，不算進 ActionDamage。'%clogs,
 '// 資料只有職業與小隊位置，不含玩家名稱。',
 'using System.Collections.Generic;','','namespace Simulant.Content.U7a.Data','{',
 '    /// <summary>絕 光暗未來殲滅戰通關紀錄裡各階段首領的累計傷害與每個小隊位置的直接傷害（繁中服分支新增）。用法見 FruDamageShare。</summary>',
 '    internal static class FruDamageData','    {',
 '        /// <summary>每一格代表的秒數。第 i 格是該階段零點後 i × 5 秒為止的累計值；最後一格是紀錄結束（LogEndsAt）時的累計值。</summary>',
 '        internal const int BucketSeconds = %d;'%B,
 '        /// <summary>那一場的職業（ClassJob），依小隊位置 MT、ST、H1、H2、D1、D2、D3、D4：%s。MT 是 P1 第一次普攻的對象；D1／D2 兩個近戰誰是誰是推定的。</summary>'%'、'.join(JN[j] for j in SLOT_JOB),
 '        internal static readonly uint[] SlotJob = %s;'%arr(SLOT_JOB)]
for name,mx,end,total,direct,tail in out:
    L+=['','        internal static readonly FruDamageTarget %s = new FruDamageTarget(%d, %.2f,'%(name,mx,end),'            new[] %s,'%arr(total),'            new[]','            {']
    L+=['                new[] %s,'%arr(c) for c in direct]
    L+=['            },','            new Dictionary<uint, Dictionary<uint, int>>','            {']
    for job in sorted(pacts[name]):
        a={k:v for k,v in pacts[name][job].items() if len(v)>=3}
        if not a: continue
        L.append('                // %s'%JN[job])
        L.append('                [%d] = new Dictionary<uint, int> { %s },'%(job,', '.join('[0x%X] = %d'%(k,sum(v)//len(v)) for k,v in sorted(a.items()))))
    if tail:
        L+=['            },','            tailTotal: %d, tailDirect: new[] %s);'%(round(tail[0]),arr(round(r) for r in tail[1]))]
    else:
        L+=['            });']
L+=['','        /// <summary>',
 '        /// 繁中服分支（2026-12-14）：P2 絕對零度的四顆光水晶（gameID 17827）。用法見 FruCrystalDamage 與 LightCrystalData。',
 '        /// 各小隊位置的每秒直接傷害取那一場該位置打光水晶的第一下到最後一下，開始時間是那一場該位置的第一下（P24 的時間，絕對零度開始讀條為 0）；',
 '        /// 其他來源（寵物、持續傷害）是每顆每秒；倒下與絕對零度的時間以 P2 零點計。',
 '        /// 技能平均取 %d 場紀錄裡打光水晶的命中（樣本少於 3 次的技能照 FruDamageShare.DamageFor 的退回順序）。'%clogs,
 '        /// </summary>',
 '        internal static readonly FruCrystalDamage LightCrystal = new FruCrystalDamage(%d,'%cmx,
 '            new[] { %s },'%', '.join('%.1f'%r for r in crate),
 '            new[] { %s },'%', '.join('%.2f'%t for t in cstart),
 '            otherRate: %.1f, recordLastDeathAt: %.2f,'%(cother_rate,clast_death),
 '            recordDeathsAt: new[] { %s }, logAbsoluteZeroAt: %.2f,'%(', '.join('%.2f'%t for t in sorted(cdeath.values())),caz),
 '            actionDamage: new Dictionary<uint, Dictionary<uint, int>>','            {']
for job in sorted(cacts):
    a={k:v for k,v in cacts[job].items() if len(v)>=3}
    if not a: continue
    L.append('                // %s'%JN[job])
    L.append('                [%d] = new Dictionary<uint, int> { %s },'%(job,', '.join('[0x%X] = %d'%(k,sum(v)//len(v)) for k,v in sorted(a.items()))))
L+=['            });']
L+=['','        /// <summary>各職業每個技能直接命中一次的平均傷害（九場紀錄裡對各階段首領的傷害合計），索引為職業編號、技能編號。同一個首領的樣本不足時才用這份。</summary>',
 '        internal static readonly Dictionary<uint, Dictionary<uint, int>> ActionDamage = new Dictionary<uint, Dictionary<uint, int>>','        {']
avg={}
for job in sorted(acts):
    a=acts[job]; allv=[v for vs in a.values() for v in vs]; avg[job]=sum(allv)//len(allv)
    L.append('            // %s'%JN[job])
    L.append('            [%d] = new Dictionary<uint, int> { %s },'%(job,', '.join('[0x%X] = %d'%(k,sum(v)//len(v)) for k,v in sorted(a.items()) if len(v)>=3)))
L+=['        };','        /// <summary>各職業直接命中的平均傷害。</summary>',
 '        internal static readonly Dictionary<uint, int> JobAverage = new Dictionary<uint, int> { %s };'%', '.join('[%d] = %d'%(j,avg[j]) for j in sorted(avg)),
 '        /// <summary>各小隊位置直接命中的平均傷害（練習者的職業不在紀錄裡時用），取那一場同位置職業的平均。</summary>',
 '        internal static readonly int[] SlotAverage = %s;'%arr([avg[j] for j in SLOT_JOB]),'    }','}']
open(D+'FruDamageData.cs','w',encoding='utf-8').write('\n'.join(L)+'\n')
# 檢查（2026-12-14）：主要紀錄各位置照抄自己的打法，用上面的平均換算能打到紀錄的幾 %。
# 查表順序同 FruDamageShare.DamageFor：同一個首領（樣本 ≥ 3）→ 全部首領（樣本 ≥ 3）→ 職業平均。低於 100% 表示照抄也打不滿那一份。
def lookup(name,j,a):
    for v in (pacts[name][j].get(a,[]),acts[j].get(a,[])):
        if len(v)>=3: return sum(v)//len(v)
    return avg[j]
for name,g in BOSS.items():
    row=[]
    for i,s in enumerate(SLOT):
        hits=[e for e in ev if e['type']=='damage' and not e.get('tick') and e.get('sourceID')==s and gid.get(e.get('targetID'))==g and e.get('amount',0)>0]
        actual=sum(e['amount'] for e in hits)
        row.append('%s %.1f%%'%(['MT','ST','H1','H2','D1','D2','D3','D4'][i],100*sum(lookup(name,js[s],e['abilityGameID']) for e in hits)/actual) if actual else '-')
    print('// replicate',name,' '.join(row),file=sys.stderr)
# 光水晶：查表順序同 FruDamageShare.DamageFor(LightCrystal.Lookup, …)：光水晶（樣本 ≥ 3）→ 全部首領（樣本 ≥ 3）→ 職業平均。
def clookup(j,a):
    for v in (cacts[j].get(a,[]),acts[j].get(a,[])):
        if len(v)>=3: return sum(v)//len(v)
    return avg[j]
row=[]
for i,s in enumerate(SLOT):
    hits=[e for e in cd if not e.get('tick') and e.get('sourceID')==s and e.get('amount',0)>0]
    actual=sum(e['amount'] for e in hits)
    row.append('%s %.1f%%'%(['MT','ST','H1','H2','D1','D2','D3','D4'][i],100*sum(clookup(js[s],e['abilityGameID']) for e in hits)/actual) if actual else '-')
print('// replicate LightCrystal',' '.join(row),file=sys.stderr)
print('slots',[JN[j] for j in SLOT_JOB],'jobs covered',sorted(JN[j] for j in acts),file=sys.stderr)
