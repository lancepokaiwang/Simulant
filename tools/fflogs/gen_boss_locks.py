# 繁中服分支：從 FF Logs 公開擊殺紀錄量出首領每一招出手後停在原地多久，才重新轉向或走向第一仇恨。
# 用法：python -I -X utf8 tools/fflogs/gen_boss_locks.py <資料夾> <場次>...（場次＝檔名去掉 _events.json；一次給完所有要量的場次）
# 輸出 C# 到 stdout，核對用的明細印在 stderr。場次代碼不要寫進提交的檔案。
#
# 做法：戰報每秒約有 20 筆首領與隊員的座標、面向。招式出手後首領的面向會停在原來的方向，停頓結束才轉回第一仇恨，
#   所以「開始轉動，而且 0.8 秒後面向第一仇恨（差 20 度內）」的那一刻就是停頓結束。
#   1 秒內的轉向與速度超過 12 米／秒的位移是招式自己的演出（起跳、衝刺），不算。
#   伺服器的停頓多半是 n.1 秒，客戶端晚 0.05～0.4 秒才看得到，所以取最早的一次、往下取到 n.1；
#   但不比最早的一次早超過 0.2 秒（次數少的招，往下取會早到將近 1 秒）。
#   1.5 秒內就恢復的要佔半數以上才算，否則是起跳落地時剛好轉到坦克的方向。
#   坦克偏離著、首領卻一路停到下一招開始的，停頓要接到下一招（再多留 0.2 秒，最多比最早恢復晚 0.1 秒）。
#   沒看到恢復的，取「第一仇恨已經偏離 15 度以上、首領還是不轉」最久撐到幾秒，不到 2.1 的（多半是下一招很快就來）用最常見的 2.1 秒〔推論〕。
import sys,os,json,math,bisect,collections
sys.stdout.reconfigure(encoding='utf-8',newline='\n'); sys.stderr.reconfigure(encoding='utf-8')
AUTO={43342,48039,47048,48639,48640,46085,46291,46367}
# 同一招的變體（兩隻首領各一個、左右或連段的第幾下），樣本合在一起算。
SAME=[{43887,43888},{43893,43894},{45081,45082},{45089,45090},{43915,43917},{45105,45106},{46369,46370,46371,46372},{46458,46459},{46456,46457},{46403,46404,46405},{46460,46461},{45902,45903,45904,45905},{46520,46521},{46156,46158},{45888,45889},{46114,46115},{46170,47037}]
root,keys=sys.argv[1],sys.argv[2:]
turn=lambda a,b:abs((a-b+math.pi)%(2*math.pi)-math.pi)
seen=collections.defaultdict(lambda:([],[],[])); name={}
class Track:
    def __init__(s): s.t=[]; s.v=[]
    def add(s,t,r):
        if not s.t or t>s.t[-1]: s.t.append(t); s.v.append((r['x']/100,r['y']/100,r.get('facing',0)/100))
    def at(s,t): return s.v[max(0,min(len(s.v),bisect.bisect_right(s.t,t))-1)]
for key in keys:
    ev=json.load(open(os.path.join(root,key+'_events.json'),encoding='utf-8-sig')); ev.sort(key=lambda e:e['timestamp'])
    info=json.load(open(os.path.join(root,key+'_info.json'),encoding='utf-8-sig')); name.update({a['gameID']:a['name'] for a in info['masterData']['abilities']})
    tracks=collections.defaultdict(Track); autos=collections.defaultdict(list); acts=collections.defaultdict(list)
    for e in ev:
        t=e['timestamp']/1000
        for who in 'source','target':
            r=e.get(who+'Resources')
            if r and 'x' in r: tracks[e.get(who+'ID')].add(t,r)
        if e['type'] in('cast','begincast'):
            if e['abilityGameID'] in AUTO:
                if e['type']=='cast': autos[e['sourceID']].append((t,e['targetID']))
            else: acts[e['sourceID']].append((t,e['type'],e['abilityGameID']))
    for b,hits in autos.items():
        me=tracks[b]
        def error(t):   # 首領的面向和第一仇恨差多少；第一仇恨取時間最近的普攻目標
            who=tracks[min(hits,key=lambda h:abs(h[0]-t))[1]].at(t); at=me.at(t)
            return turn(at[2],math.atan2(who[1]-at[1],who[0]-at[0]))
        moves=[]   # 起、訖、距離；靜止 0.35 秒以上才算新的一段
        for i in range(1,len(me.t)):
            p,q=me.v[i-1],me.v[i]; d=math.hypot(p[0]-q[0],p[1]-q[1])
            if d>.08 or turn(p[2],q[2])>.04:
                if moves and me.t[i]-moves[-1][1]<.35: moves[-1][1]=me.t[i]; moves[-1][2]+=d
                else: moves.append([me.t[i],me.t[i],d])
        for n,(t,kind,a) in enumerate(acts[b]):
            if kind!='cast': continue
            end=next((x[0] for x in acts[b][n+1:] if x[0]>t+.02),t+99)
            stop=min(end,t+25); own=[m for m in moves if t+.02<m[0]<stop]
            dash=max((m[1] for m in own if m[2]>.5 and m[2]/max(m[1]-m[0],.15)>12),default=t)
            free=next((m[0] for m in own if m[0]>max(t+1,dash+.2) and error(min(m[0]+.8,stop))<math.radians(20)),None)
            if free: seen[a][0].append(free-t)
            until=free or stop
            off=[x-t for x in me.t[bisect.bisect_left(me.t,max(t+.1,dash)):bisect.bisect_left(me.t,until)] if error(x)>math.radians(15)]
            if off: seen[a][1].append(max(off))
            # 坦克偏離著、一路停到下一招（或下一次讀條）開始：停頓至少有這麼長。
            if off and not free and max(off)>=until-t-.25: seen[a][2].append(until-t)
print('''// 繁中服分支：由 tools/fflogs/gen_boss_locks.py 產生，不要手改。
using System.Collections.Generic;

namespace Simulant.Content.HeavyweightShared
{
    /// <summary>
    /// 首領每一招出手後停在原地幾秒，才重新轉向或走向第一仇恨〔FF Logs〕。做法和原作者的 ActionDef.Lock 相同，普攻不停。
    /// 後面的數字是「看到恢復的次數／最早一次」；標 ≥ 的沒看到恢復，數字是坦克偏離後首領仍不轉的最久秒數，
    /// 不到 2.1 秒的與沒有資料的用最常見的 2.1 秒〔推論〕。
    /// 「停到下一招」是坦克已經偏離、首領仍一路停到下一招開始的最長秒數；秒數比它短，首領會在兩招的空隙轉頭去找第一仇恨。
    /// </summary>
    internal static class BossLocks
    {
        /// <summary>最常見的停頓；表裡沒有的招式用它〔推論〕。</summary>
        internal const float Usual = 2.1f;

        internal static float Of(uint action) => Seconds.TryGetValue(action, out var seconds) ? seconds : Usual;

        internal static readonly IReadOnlyDictionary<uint, float> Seconds = new Dictionary<uint, float>
        {''')
# 紀錄裡沒出現的變體也印出來，否則會退回 2.1 秒。
for a in sorted(set(seen)|{x for g in SAME if g&set(seen) for x in g}):
    group=next((g for g in SAME if a in g),{a})
    free=sorted(x for g in group for x in seen[g][0]); held=[x for g in group for x in seen[g][1]]; whole=[x for g in group for x in seen[g][2]]
    if sum(x<1.5 for x in free)*2<len(free): free=[x for x in free if x>=1.5]
    if free: lock=max(math.floor(free[0]-.1)+.1,free[0]-.2,1.1); note='%d 次／%.2f'%(len(free),free[0])
    elif held: lock=max(2.1,math.floor(max(held)*10)/10); note='≥%.1f，%d 次'%(max(held),len(held))
    else: lock=2.1; note='沒有資料'
    # 停到下一招才接得上：差 0.1 秒，首領就會在兩招之間的空隙轉向第一仇恨。多留 0.2 秒，但最多比看到恢復的那一刻晚 0.1 秒。
    chain=[x for x in whole if not free or x<=free[0]]
    if chain and max(chain)+.2>lock: lock=min(max(chain)+.2,free[0]+.1 if free else 99); note+='；停到下一招 %.2f'%max(chain)
    print('            [%d] = %.2ff, // %s'%(a,lock,note)); print(a,name.get(a),'%.2f'%lock,note,' '.join('%.2f'%x for x in free[:14]),'| 偏離仍不動最久',' '.join('%.2f'%x for x in sorted(held)[-3:]),file=sys.stderr)
print('''        };
    }
}''')
