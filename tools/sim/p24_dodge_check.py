# 絕伊甸 P2 永久冰晶：檢查正點隊員躲圓圈與出血區域的路線（P24AbsoluteZero.CardinalDodges，繁中服分支 2026-12-12）。
# 座標以自己方位為 0 度，光水晶在 15 米、斜點隊友在 9.5 米 ±45 度；跑速 6、衝刺 7.8 米／秒，直線移動。
# 用法：python tools/sim/p24_dodge_check.py，印出最小安全距離（米）與卡住的項目。
import math, itertools
SPEED=6.0
def P(r,a): # a degrees from duty dir; return 2D (x along tangent, y radial) -> use polar
    t=math.radians(a); return (r*math.sin(t), r*math.cos(t))
def d(p,q): return math.hypot(p[0]-q[0],p[1]-q[1])
CRYSTAL=P(15,0); DIAG=[P(9.5,45),P(9.5,-45)]
def pos_at(moves,t):
    # moves: list of (start_time, dest); straight at SPEED from current pos
    cur=moves[0][1]; ct=moves[0][0]
    for i,mv in enumerate(moves[1:]):
        st,dest=mv[0],mv[1]
        if t<st: break
        # position at st
        sp=moves[i+1][2] if len(moves[i+1])>2 else SPEED
        seg=d(cur,dest)
        # but next move may start before arrival: handled since we recompute cur at next start
        nxt=moves[i+2][0] if i+2<len(moves) else 1e9
        end=min(t,nxt)
        f=min(1,(end-st)*sp/seg) if seg>0 else 1
        cur=(cur[0]+(dest[0]-cur[0])*f, cur[1]+(dest[1]-cur[1])*f)
        if t<nxt: return cur
    return cur
def check(moves,ray_lead,deaths_end,verbose=False,t_end=70):
    CR=10.5
    storms=[42.85,46.15,49.50,52.76,56.05,59.35]; rays=[52.93,54.99,57.04]
    hz=[]; worst=99; why=None
    for s in storms:
        if s>deaths_end: continue
        c=pos_at(moves,s); 
        if d(c,CRYSTAL)>CR: return None,'storm bait lost %.1f'%s
        if min(d(c,q) for q in DIAG)<7.6: return None,'storm near diagonal %.1f'%s
        hz.append(('S',c,s+3.3,s+3.3))
    for r in rays:
        if r>deaths_end: continue
        c=pos_at(moves,r)
        if d(c,CRYSTAL)>CR: return None,'ray bait lost %.1f'%r
        if min(d(c,q) for q in DIAG)<4.6: return None,'ray near diagonal %.1f'%r
        hz.append(('V',c,r+0.7,r+8))
    t=42.0
    while t<t_end:
        p=pos_at(moves,t)
        for k,c,a,b in hz:
            if k=='S' and abs(t-a)<0.026:
                m=d(p,c)-7; 
                if m<worst: worst,why=m,('S',a)
            if k=='V' and a<=t<=b:
                m=d(p,c)-4
                if m<worst: worst,why=m,('V',a)
        t+=0.05
    return worst,why
if __name__=='__main__':
    pass

if __name__=='__main__':
    base=[(0,P(19,-12)),(42.85,P(19,12)),(46.15,P(19,-12)),(49.50,P(19,12))]
    dodges=[(52.76,(11,0)),(54.99,(18,-32)),(57.04,(19.5,-4)),(59.35,(12,-28))]
    for death in (57.12,58.82,59.22,61.62):
        m=list(base)+[(t,P(*q),7.8) for t,q in dodges if t<death]+[(65.2,P(12,0),6.0)]
        print('光水晶倒下 %.2f 秒：' % death, check(m,0,death))
