# 從 fetch.ps1 抓回來的絕伊甸通關紀錄產生 Simulant/Content/U7a/Data/FruDamageData.cs（繁中服分支，2026-12-12）。
# 用法：在版本庫根目錄執行 python tools/fflogs/gen_fru_damage.py，結果寫到 fflogs_data/FruDamageData.cs，確認後複製到上面的位置。
# SLOT_SRC 是戰報內的玩家編號（不是名稱），依各人使用的技能判斷職業、依 P1 普攻對象判斷 MT／ST；換戰報時要重新判斷。
# TARGETS 的零點（秒）：P1 開怪、P2 四劍斬開始讀條往前 10.3 秒、P3 融合、P4 希瓦可選中、P5 潘多拉可選中。
import json,collections,math,sys
import os
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','fflogs_data','')
ev=json.load(open(D+'NfLqyMYT49VAgnpr_3_events.json',encoding='utf-8-sig'))
info=json.load(open(D+'NfLqyMYT49VAgnpr_3_info.json',encoding='utf-8-sig'))
t0=info['fight']['startTime']
T=lambda e:(e['timestamp']-t0)/1000
B=5
# 小隊位置 → 戰報內的玩家編號（依技能判斷職業；MT/ST 依 P1 普攻對象）
SLOT_SRC=[12,6,4,2,10,8,11,7]
SLOT_JOB=[37,32,33,28,34,30,38,42]   # GNB DRK AST SCH SAM NIN DNC PCT
PET={15:6,18:8,17:4}
TARGETS=[('P1',14,0.0),('P2',26,138.49),('IceVeil',35,138.49),('P3',40,406.08),('P4Usurper',44,587.13),('P4Oracle',47,587.13),('P5',51,829.89)]
out=[]
def arr(a): return '{ '+', '.join(str(int(x)) for x in a)+' }'
jobdmg=collections.defaultdict(lambda: collections.defaultdict(list))
for name,tid,zero in TARGETS:
    d=[e for e in ev if e['type']=='damage' and e.get('targetID')==tid]
    mx=max(e['targetResources']['maxHitPoints'] for e in d if 'targetResources' in e)
    hp=sorted((T(e)-zero,e['targetResources']['hitPoints']) for e in d if 'targetResources' in e)
    end=hp[-1][0]
    n=int(math.ceil(end/B))+1
    total=[]
    for i in range(n):
        t=i*B; prev=[h for (tt,h) in hp if tt<=t]
        total.append(mx-(prev[-1] if prev else mx))
    total[-1]=mx-hp[-1][1]
    for i in range(1,n): total[i]=max(total[i],total[i-1])
    direct=[]
    for s in range(8):
        src=SLOT_SRC[s]; c=[0]*n; acc=0
        pts=sorted((T(e)-zero,e['amount']) for e in d if e.get('sourceID')==src and not e.get('tick'))
        j=0
        for i in range(n):
            while j<len(pts) and pts[j][0]<=i*B: acc+=pts[j][1]; j+=1
            c[i]=acc
        c[-1]=acc+sum(a for tt,a in pts[j:])
        direct.append(c)
    for e in d:
        if e.get('sourceID') in SLOT_SRC and not e.get('tick') and e.get('amount',0)>0:
            s=SLOT_SRC.index(e['sourceID']); jobdmg[SLOT_JOB[s]][e['abilityGameID']].append(e['amount'])
    out.append((name,mx,end,total,direct))
    print('//',name,mx,'end %.2f'%end,'logged %.1f%%'%(100*total[-1]/mx),'direct share',[round(100*c[-1]/max(1,total[-1]),1) for c in direct],file=sys.stderr)
L=[]
L.append('// 這個檔案由 FF Logs 公開戰報的敵方事件產生（2026-12-12，tools/fflogs/fetch.ps1 抓取、產生腳本不在版本庫），請不要手動修改數值。')
L.append('// 戰報：一場 1088 秒的通關紀錄。資料只有職業與小隊位置，不含玩家名稱。')
L.append('using System.Collections.Generic;\n\nnamespace Simulant.Content.U7a.Data\n{')
L.append('    /// <summary>絕伊甸一場通關紀錄裡，各階段首領的累計傷害與每個小隊位置的直接傷害（繁中服分支新增）。用法見 FruDamageShare。</summary>')
L.append('    internal static class FruDamageData\n    {')
L.append('        /// <summary>每一格代表的秒數。第 i 格是該階段零點後 i × 5 秒為止的累計值。</summary>')
L.append('        internal const int BucketSeconds = %d;'%B)
L.append('        /// <summary>那一場的職業（ClassJob），依小隊位置 MT、ST、H1、H2、D1、D2、D3、D4：絕槍、暗騎、占星、學者、武士、忍者、舞者、繪靈。D1／D2 誰是誰是推定的。</summary>')
L.append('        internal static readonly uint[] SlotJob = %s;'%arr(SLOT_JOB))
for name,mx,end,total,direct in out:
    L.append('')
    L.append('        internal static readonly FruDamageTarget %s = new FruDamageTarget(%d, %s,'%(name,mx,('%.2f'%end)))
    L.append('            %s,'%('new[] '+arr(total)))
    L.append('            new[]\n            {')
    for c in direct: L.append('                new[] %s,'%arr(c))
    L.append('            });')
L.append('')
L.append('        /// <summary>各職業每個技能直接命中一次的平均傷害（對各階段首領），索引為職業編號、技能編號。</summary>')
L.append('        internal static readonly Dictionary<uint, Dictionary<uint, int>> ActionDamage = new Dictionary<uint, Dictionary<uint, int>>\n        {')
jobavg={}
for job,acts in jobdmg.items():
    allv=[v for vs in acts.values() for v in vs]; jobavg[job]=sum(allv)//len(allv)
    items=', '.join('[0x%X] = %d'%(a,sum(v)//len(v)) for a,v in sorted(acts.items()))
    L.append('            [%d] = new Dictionary<uint, int> { %s },'%(job,items))
L.append('        };')
L.append('        /// <summary>各職業直接命中的平均傷害。</summary>')
L.append('        internal static readonly Dictionary<uint, int> JobAverage = new Dictionary<uint, int> { %s };'%', '.join('[%d] = %d'%(j,v) for j,v in jobavg.items()))
L.append('        /// <summary>各小隊位置直接命中的平均傷害（練習者的職業不在紀錄裡時用）。</summary>')
L.append('        internal static readonly int[] SlotAverage = %s;'%arr([jobavg[j] for j in SLOT_JOB]))
L.append('    }\n}')
open(D+'FruDamageData.cs','w',encoding='utf-8').write('\n'.join(L)+'\n')
