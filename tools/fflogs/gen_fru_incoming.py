# 從 tools/fflogs/fetch.ps1 抓回來的絕伊甸通關紀錄產生 Simulant/Content/U7a/Data/FruIncomingData.cs（繁中服分支，2026-12-15，首領傷害 P1）。
# 用法：在版本庫根目錄執行 python -I -X utf8 tools/fflogs/gen_fru_incoming.py [資料夾 [主要紀錄的報告代碼]]
#   沒給代碼時讀 fflogs_data/main_report.txt（這個檔案和資料夾都不進版本庫）。結果寫到 fflogs_data/FruIncomingData.cs，確認後複製到上面的位置。
#   驗證結果印在畫面上（stderr），不寫進資料檔。
# 紀錄：資料夾裡 encounterID 1079（絕伊甸）的全部紀錄（目前 9 場）；「參考那一場」＝主要紀錄（依輸出扣血用的同一場）。
# 職業依技能名稱判斷（SIG／ROLE，同 gen_fru_damage.py），MT 是 P1 第一次普攻（0x9CB4）的對象。
# P1 零點＝樂園絕技（0x9CDA／0x9CDB）開始讀條 − 31.11（同 gen_fru_damage.py）；P1 結束＝P1 首領（17819）倒下。
#
# 規則：
# - 招式傷害：P1 的 damage 事件，來源不是隊員、目標是隊員、unmitigatedAmount > 0，只收 P1_ABILITIES 與出血。
#   依目標的職能分成坦克和非坦克，取「未減傷 ÷ 目標血量上限」的中位數。某一欄沒有樣本時，用另一欄乘上
#   「兩欄都有樣本的招式的平均比例」，資料檔註解標〔推論〕。
# - 物理或魔法：每一招在所有樣本上分別用兩種假設，算減傷表相乘的倍率和紀錄的 multiplier 的平均誤差，取誤差小的；
#   兩種相同時（沒有物理、魔法減傷值不同的狀態的樣本）用魔法，標〔推論〕。
#   狀態從 applybuff／applydebuff／removebuff／removedebuff 追蹤（開場的 combatantinfo auras 當作已有的狀態），
#   以傷害的 calculateddamage（同 packetID、同目標）的時間取當下的狀態，因為減傷在讀條結算時就決定了；沒有時用 damage 的時間。
#   首領身上的狀態＝P1 首領（17819）身上的；P1 的場地技能由看不見的輔助角色發出，紀錄的倍率大多仍然套用首領身上的雪仇等。
#   例外〔FF Logs〕：罪壤斷那一段的罪火（40142）、弓形衝波（40143）、罪烈焰（40156）不套用首領身上的減傷（產生器同時比較
#   「算」和「不算」兩種，不算的誤差小 0.005 以上才改成不算），資料檔寫成 IgnoresBossMitigation。
#   出血每一跳的倍率等於同一個目標最近一次光焰圓光的倍率〔FF Logs〕：出血的減傷在光焰圓光命中時就決定了，所以出血用那一下的狀態驗證。
# - 減傷表（MITIGATION）以這個產生器為準，執行時不讀遊戲資料。數值照技能說明〔攻略〕；用紀錄驗證後補上或修正的寫在 MIT_NOTE。
#   有疑問、沒有加進表裡的（2026-12-15）：武僧的 Earth's Resolve（1180，金剛極意被打到後的效果，數值不確定）、
#   騎士的 Bulwark（77，只加格擋率）、戰士的 Nascent Flash 本人那一份（1857，只有回復）、等級 92 以前的舊減傷（Sentinel 74、
#   Vengeance 89、Nebula 1834、Heart of Stone 1840、Third Eye 1232，等級 100 用不到）。
#   表的限制：策動、行吟、防守之桑巴實際上不能疊加，堅角清汁和寄生清汁也不能疊加，表是單純相乘；干預與騎士的堅守的實際值依情況不同（見 MIT_NOTE）。
# 驗證比例（2026-12-15，9 場、P1 的 1391 個樣本）：98.1%（1364 個在 ±0.03 以內）。目標 ≥ 90%。
#   剩下的誤差（27 個）：出血 10 個（差 0.04～0.06，都有命運之輪＋武裝戍衛，原因不明）、有一場全大赦的減傷沒有生效 8 個、
#   表裡沒有任何減傷卻是 0.9 的 3 個（原因不明）、其他各 1 個（普攻、罪火、爆印、光焰圓光、罪火、罪烈焰）。
# - 護盾量（2026-12-15 控制者裁定，取代原本的「÷ 目標血量上限取最大值」）：absorbed 事件的 abilityGameID − 1000000 是護盾狀態。
#   每一次施放（apply 或 refresh 到 remove 為一次）被吸收的總量；只取「被打破」（remove 和最後一次 absorbed 同一時間）的那幾次，
#   9 場、坦克與非坦克合併，取中位數。單位是紀錄的血量（絕對值）〔FF Logs〕。執行時再乘上 HpScale（目標血量上限 ÷ MaxHp[位置]）。
#   原因：大多數護盾的量取決於施放者的威力，不是目標的血量上限（例如神祝祷：坦克 0.16 × 23.6 萬 ≈ 3.8 萬，非坦克 0.27 × 14.5 萬 ≈ 3.9 萬，
#   絕對值一致）。2026-12-15 使用者回報假隊友不夠痛：原本取全部樣本的第 90 百分位數，抓到的是暴擊、加成過的大盾
#   （均衡預後 p90 36,295，被打破那幾次的中位數約 2.3 萬），改成被打破那幾次的中位數。
#   參考那一場的計畫另外記每一次的實際大小（P1Statuses 的 Shield；被打破才知道，否則 0＝用這裡的中位數）。
#   限制〔推論〕：至黑之夜（目標血量 25%）這類依目標血量的護盾，坦克與非坦克合併後會介於兩者之間。
# - 假隊友計畫（參考那一場，0 ≤ P1 時間 < 首領倒下）：
#   P1Statuses：隊員施放、狀態在減傷表或護盾表裡的 apply／refresh（開場已有的 auras 當作 0 秒施放）。秒數用配對的 remove 算；
#   護盾用事件的 duration（remove 可能是被吸收完，不是到期）；開場已有的護盾用同一場這個狀態最長的 duration〔推論〕。目標是首領時 Target＝−1。
#   Buster：兩次連鎖爆印銘刻（0x9CE8）命中前 12 秒到命中之間，目標是被打的坦克的單體狀態，分別標 1、2。同一施放者、同一狀態在 ±0.5 秒內
#   也給了其他隊員的（節制、策動這類全隊技能）算一般的，不標（控制者裁定，2026-12-15）。
#   P1Casts：隊員的 cast，技能名稱和 P1Statuses 某個狀態名稱、或 P1Heals 某個非持續治療的技能名稱相同。
#   P1Heals：heal 事件，目標是隊員；Amount＝amount＋overheal。來源是隊員時 Source＝位置；其他非隊員 −1。
#   FF Logs 的 Combined HoTs 是同一時間、同一目標各個持續回復每一跳的加總，和個別的持續回復重複（同 Combined DoTs），不收。
#   自然回復（Regeneration，來源是本人）也收。
# - 出血：每次光焰圓光（0x9CEA）命中後，同一個目標的出血（0xF4DC7）每一跳相對命中的秒數，取最常見的跳數，9 場中位數。
#   紀錄裡同時有一份 Combined DoTs（0x7A120），扣血量和出血相同，是重複的，不算。
# - PlayerHeal：9 場（整場）隊員對隊員的 heal 事件，依職業和技能編號（持續回復是 1000000＋狀態編號），取 amount＋overheal 的平均，
#   樣本少於 3 次的不收、平均少於 100 的不收（例如占星 1000848 平均 1，是異常值）；自然回復不收。
# - PlannedHeal 多一個 Ability（紀錄的技能編號），用來分辨自然回復（RegenerationAbility）；實作計畫的介面沒有這個欄位。
import json,glob,collections,math,os,sys,statistics
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','fflogs_data','') if len(sys.argv)<2 else sys.argv[1]
if len(sys.argv)>2: CODE=sys.argv[2]
else:
    _f=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','fflogs_data','main_report.txt')
    if not os.path.exists(_f): sys.exit('缺少主要紀錄的報告代碼：用第二個參數，或寫在 fflogs_data/main_report.txt')
    CODE=open(_f,encoding='utf-8').read().strip()
SIG={'Dragon Kick':20,'Spinning Edge':30,'Double Check':31,'Holy Spirit':19,'Hard Slash':32,'Broil IV':28,'Fire IV':25,'Glare III':24,
 'Fell Cleave':21,'Drakesbane':22,'Fall Malefic':33,'Hammer Stamp':42,'Keen Edge':37,'Topaz Rite':27,'Ruby Rite':27,'Twinfang Bite':41,
 'Cascade':38,'Hissatsu: Shinten':34,'Verthunder III':35,'Burst Shot':23,'Void Reaping':39,'Dosis III':40,'Heavy Swing':21,'Gekko':34,
 'Saber Dance':38,'Fast Blade':19,'Fountainfall':38,'Raiton':30}
ROLE={19:'T',21:'T',32:'T',37:'T',24:'H1',33:'H1',28:'H2',40:'H2',20:'M',22:'M',30:'M',34:'M',39:'M',41:'M',23:'R',31:'R',38:'R',25:'C',27:'C',35:'C',42:'C'}
JN={19:'騎士',20:'武僧',21:'戰士',22:'龍騎',23:'吟遊詩人',24:'白魔',25:'黑魔',27:'召喚',28:'學者',30:'忍者',31:'機工',32:'暗騎',33:'占星',34:'武士',35:'赤魔',37:'絕槍',38:'舞者',39:'奪魂',40:'賢者',41:'毒蛇',42:'繪靈'}
P1_BOSS=17819
BUSTER=0x9CE8; GLORY=0x9CEA
BLEED=1002951          # 0xF4DC7，出血（狀態 2951）
COMBINED_DOTS=500000   # 0x7A120，FF Logs 合併的持續傷害，和出血重複
COMBINED_HOTS='Combined HoTs'
REGENERATION=1302      # 自然回復
P1_ABILITIES=[40116,40145,40147,40149,40159,40160,40167,40168,40169,40170,40156,40142,40143,40124,40125,40126,40135]
P1_NAMES={40116:'普攻',40145:'暴風破',40147:'罪煙',40149:'罪火',40159:'罪雷',40160:'罪雷',40167:'罪煙',40168:'連鎖爆印銘刻',
 40169:'爆印',40170:'光焰圓光',40156:'罪烈焰',40142:'罪火',40143:'弓形衝波',40124:'爆炸',40125:'爆炸',40126:'爆炸',40135:'爆炸',BLEED:'出血'}
# 減傷表：狀態 → (物理, 魔法, 加在首領身上, 特殊, 名稱與出處)。〔攻略〕＝技能說明（7.x）。
N,INV,FLOOR='None','Invulnerable','HpFloor'
MITIGATION={
 # 職能技能
 1191:(0.20,0.20,False,N,'鐵壁'),
 1193:(0.10,0.10,True,N,'雪仇'),
 1195:(0.10,0.05,True,N,'牽制'),
 1203:(0.05,0.10,True,N,'昏亂'),
 # 騎士
 82:(0,0,False,INV,'神聖領域'),
 3829:(0.40,0.40,False,N,'極致防禦'),
 2674:(0.15,0.15,False,N,'聖盾陣'),
 2675:(0.15,0.15,False,N,'騎士的堅守'),
 1174:(0.10,0.10,False,N,'干預'),
 1176:(0.15,0.15,False,N,'武裝戍衛（範圍內隊員）'),
 # 戰士
 409:(0,0,False,FLOOR,'死鬥'),
 3832:(0.40,0.40,False,N,'戮罪'),
 2678:(0.10,0.10,False,N,'原初的血氣'),
 2679:(0.10,0.10,False,N,'原初的血潮'),
 1858:(0.10,0.10,False,N,'原初的勇猛（對象）'),
 # 暗騎
 3835:(0.40,0.40,False,N,'暗影衛'),
 746:(0.10,0.20,False,N,'棄明投暗'),
 2682:(0.10,0.10,False,N,'獻奉'),
 1894:(0.05,0.10,False,N,'暗黑布道'),
 810:(0,0,False,FLOOR,'行屍走肉'),
 811:(0,0,False,FLOOR,'死而不僵'),
 3255:(0,0,False,FLOOR,'出死入生'),
 # 絕槍
 1836:(0,0,False,INV,'超火流星'),
 3838:(0.40,0.40,False,N,'大星雲'),
 1832:(0.10,0.10,False,N,'偽裝'),
 1839:(0.05,0.10,False,N,'光之心'),
 2683:(0.15,0.15,False,N,'剛玉之心'),
 2684:(0.15,0.15,False,N,'剛玉之清'),
 # 白魔
 1873:(0.10,0.10,False,N,'節制'),
 2708:(0.15,0.15,False,N,'水流幕'),
 1219:(0.10,0.10,False,N,'全大赦（告解）'),
 # 學者
 299:(0.10,0.10,False,N,'野戰治療陣'),
 2711:(0.10,0.10,False,N,'疾風怒濤之計（減傷的狀態，2712 是加速）'),
 317:(0,0.05,False,N,'異想的幻光'),
 1875:(0,0.05,False,N,'熾天的幻光（熾天使）'),
 # 占星
 849:(0.10,0.10,False,N,'命運之輪'),
 2717:(0.10,0.10,False,N,'擢升'),
 3890:(0.10,0.10,False,N,'世界樹之幹'),
 3896:(0.10,0.10,False,N,'太陽星座'),
 # 賢者
 2618:(0.10,0.10,False,N,'堅角清汁'),
 2619:(0.10,0.10,False,N,'寄生清汁'),
 3003:(0.10,0.10,False,N,'整體論'),
 # 遠程物理
 1951:(0.15,0.15,False,N,'策動'),
 1934:(0.15,0.15,False,N,'行吟'),
 1826:(0.15,0.15,False,N,'防守之桑巴'),
 860:(0.10,0.10,True,N,'武裝解除'),
 # 近戰
 3853:(0.10,0.10,False,N,'天眼通'),
 1179:(0.20,0.20,False,N,'金剛極意'),
 # 坦克的極限技（隊員身上）
 194:(0.20,0.20,False,N,'盾牆'),
 195:(0.40,0.40,False,N,'鋼鐵意志'),
 196:(0.80,0.80,False,N,'終極堡壘'),
 863:(0.80,0.80,False,N,'大地神的抒情戀歌'),
 864:(0.80,0.80,False,N,'暗黑之力'),
 1931:(0.80,0.80,False,N,'援護之魂'),
 # 法系
 2707:(0,0.10,False,N,'抗死'),
}
# 用紀錄驗證後補上或修正的（其餘照技能說明）
MIT_NOTE={
 746:'〔FF Logs〕物理 10%：原本只算魔法時，普攻（物理）有這個狀態的樣本都剛好差一個 0.9，改成 10% 後相符',
 1894:'〔FF Logs〕物理 5%：原本只算魔法時，普攻（物理）有這個狀態的樣本都剛好差一個 0.95，改成 5% 後相符',
 1839:'〔FF Logs〕物理 5%：原本只算魔法時，普攻（物理）有這個狀態的樣本差一個 0.95，改成 5% 後相符',
 1219:'〔FF Logs〕7.x 全大赦附帶的減傷；九場裡有一場（10 筆）不符，其餘相符',
 2711:'〔FF Logs〕紀錄裡有 10% 減傷的是 2711（Desperate Measures），2712（Expedience）是加速',
 1179:'〔FF Logs〕武僧的金剛極意，紀錄驗證 20%',
 1875:'〔FF Logs〕熾天使的幻光，紀錄驗證魔法 5%',
 317:'〔FF Logs〕紀錄驗證魔法 5%',
 2675:'〔推論〕自己的聖盾陣給 15%；騎士用干預給別人時紀錄比較像 10%，表裡只能有一個值，用 15%（對被保護的人有利）',
 1174:'〔推論〕騎士自己開著鐵壁或極致防禦時紀錄比較像 20%，表裡用基本的 10%',
}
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
def codes():
    out=[]
    for f in sorted(glob.glob(D+'*_info.json')):
        info=json.load(open(f,encoding='utf-8-sig'))
        if info['fight'].get('encounterID')==1079: out.append(os.path.basename(f)[:-10])
    return out

class Log:
    def __init__(self,code):
        self.code=code; ev,info=load(code); self.ev=ev; self.info=info
        self.gid={a['id']:a['gameID'] for a in info['masterData']['actors']}
        self.ab={a['gameID']:a['name'] for a in info['masterData']['abilities']}
        self.js=jobs(ev,info); self.t0=info['fight']['startTime']
        us=[e for e in ev if e['type']=='begincast' and e.get('abilityGameID') in (0x9CDA,0x9CDB)][0]['timestamp']
        self.p1=(us-self.t0)/1000-31.11
        self.end=[self.T(e) for e in ev if e['type']=='death' and self.gid.get(e.get('targetID'))==P1_BOSS][0]
        self.boss={a['id'] for a in info['masterData']['actors'] if a['gameID']==P1_BOSS}
        self.calc={}
        for e in ev:
            if e['type']=='calculateddamage': self.calc[(e.get('packetID'),e.get('targetID'))]=e['timestamp']
        # 伺服器結算時間：FF Logs 的 damage 是畫面顯示傷害的時間，比結算（calculateddamage）晚，P1 大多約 0.62 秒、光焰圓光約 0.96 秒。
        # 結算之後才上的盾吃不到這一下（2026-12-15 查證：79.32 秒重上的均衡預後完整留到光焰圓光，罪煙 78.92 結算、79.45 顯示，吃的是前一次的盾）〔FF Logs〕。
        # absorbed 沒有 packetID：用同一時間、同一目標、同一招的 damage 對回去。
        self.dcalc={}
        for e in ev:
            if e['type']=='damage' and not e.get('tick'):
                c=self.calc.get((e.get('packetID'),e.get('targetID')))
                if c is not None: self.dcalc[(e['timestamp'],e.get('targetID'),e.get('abilityGameID'))]=c
        # 事件依「生效時間」排序：吸收與非持續的傷害用結算時間，其他照原本的時間（排序穩定，同時間維持原順序）。
        self.ordered=sorted(ev,key=self.eff)
    def eff(self,e):
        if e['type']=='absorbed': return self.dcalc.get((e['timestamp'],e.get('targetID'),e.get('extraAbilityGameID')),e['timestamp'])
        if e['type']=='damage' and not e.get('tick'): return self.dcalc.get((e['timestamp'],e.get('targetID'),e.get('abilityGameID')),e['timestamp'])
        return e['timestamp']
    def T(self,e,ts=None): return ((e['timestamp'] if ts is None else ts)-self.t0)/1000-self.p1
    def tank(self,a): return ROLE[self.js[a]]=='T'
    def slots(self):
        js=self.js
        first=[e for e in self.ev if e['type']=='cast' and e.get('abilityGameID')==0x9CB4][0]['targetID']
        tanks=[s for s,j in js.items() if ROLE[j]=='T']; st=[s for s in tanks if s!=first][0]
        pick=lambda r: sorted(s for s,j in js.items() if ROLE[j]==r)
        dps=pick('M')+pick('R')+pick('C')
        S=[first,st,(pick('H1') or pick('H2'))[0],(pick('H2') or pick('H1'))[-1]]+dps[:4]
        assert len(set(S))==8,(js,S)
        return S
    def hits(self):
        """P1 的首領傷害事件（含被護盾整個吸收、沒有 unmitigatedAmount 的），附上結算時目標與首領身上的狀態。"""
        act=collections.defaultdict(set)  # 對象 → {(狀態, 施放者)}
        for e in self.ev:
            if e['type']=='combatantinfo':
                for a in e.get('auras',[]): act[e['sourceID']].add((a['ability']-1000000,a['source']))
        # 以時間排序的狀態事件，用來在結算時間點重建狀態
        stev=[e for e in self.ev if e['type'] in ('applybuff','applydebuff','removebuff','removedebuff')]
        out=[]; i=0
        dmg=[e for e in self.ev if e['type']=='damage' and e.get('targetID') in self.js and e.get('sourceID') not in self.js
             and e.get('abilityGameID')!=COMBINED_DOTS and 0<=self.T(e)<self.end]
        snaps=sorted(((self.calc.get((e.get('packetID'),e['targetID']),e['timestamp']) if not e.get('tick') else e['timestamp']),k) for k,e in enumerate(dmg))
        res=[None]*len(dmg)
        glory={}  # 目標 → 最近一次光焰圓光結算時的狀態；出血的減傷在附加時就決定了（紀錄驗證）
        for ts,k in snaps:
            while i<len(stev) and stev[i]['timestamp']<=ts:
                s=stev[i]; sid=s['abilityGameID']-1000000
                if s['type'] in ('applybuff','applydebuff'): act[s['targetID']].add((sid,s.get('sourceID')))
                else: act[s['targetID']]={x for x in act[s['targetID']] if not (x[0]==sid and x[1]==s.get('sourceID'))}
                i+=1
            e=dmg[k]
            snap=(frozenset(x[0] for x in act[e['targetID']]),frozenset(x[0] for b in self.boss for x in act[b]))
            if e['abilityGameID']==GLORY: glory[e['targetID']]=snap
            if e['abilityGameID']==BLEED and e['targetID'] in glory: snap=glory[e['targetID']]
            res[k]=(e,)+snap
        return res

def predict(kind,tst,bst):
    m=1.0
    for s in tst:
        v=MITIGATION.get(s)
        if v and not v[2]:
            if v[3]==INV: return 0.0
            m*=1-(v[0] if kind=='Physical' else v[1])
    for s in bst:
        v=MITIGATION.get(s)
        if v and v[2]: m*=1-(v[0] if kind=='Physical' else v[1])
    return m

LOGS=[Log(c) for c in codes()]
assert any(L.code==CODE for L in LOGS), '主要紀錄不在資料夾裡'
print('// logs',len(LOGS),file=sys.stderr)
WANT=set(P1_ABILITIES)|{BLEED}
samples=[]  # (log, e, 目標狀態, 首領狀態)
for L in LOGS:
    for e,tst,bst in L.hits():
        if e['abilityGameID'] in WANT and e.get('unmitigatedAmount',0)>0: samples.append((L,e,tst,bst))
# 招式傷害
ratio=collections.defaultdict(lambda:{'T':[],'N':[]})
for L,e,tst,bst in samples:
    ratio[e['abilityGameID']]['T' if L.tank(e['targetID']) else 'N'].append(e['unmitigatedAmount']/e['targetResources']['maxHitPoints'])
both=[statistics.median(r['N'])/statistics.median(r['T']) for r in ratio.values() if r['N'] and r['T']]
NT_RATIO=sum(both)/len(both)
ABIL={}
for a in sorted(WANT):
    r=ratio.get(a)
    if not r: print('// WARNING ability %d has no samples'%a,file=sys.stderr); continue
    n=statistics.median(r['N']) if r['N'] else None; t=statistics.median(r['T']) if r['T'] else None
    note=[]
    if n is None: n=t*NT_RATIO; note.append('非坦克〔推論〕＝坦克 × %.3f'%NT_RATIO)
    if t is None: t=n/NT_RATIO; note.append('坦克〔推論〕＝非坦克 ÷ %.3f'%NT_RATIO)
    ABIL[a]=dict(n=n,t=t,kind=None,ignore=False,note=note,cn=len(r['N']),ct=len(r['T']))
# 物理或魔法，以及首領身上的減傷算不算：四種組合取平均誤差最小的。
# 首領身上的減傷（雪仇、牽制、昏亂、武裝解除）預設算；不算的誤差要小 0.005 以上才改成不算〔FF Logs〕。
# 紀錄：罪壤斷那一段的罪火（40142）、弓形衝波（40143）、罪烈焰（40156）由另外的輔助角色發出，首領身上的雪仇等不會減輕。
def err_of(xs,kind,ignore):
    return sum(abs(predict(kind,tst,frozenset() if ignore else bst)-e['multiplier']) for e,tst,bst in xs)/max(1,len(xs))
for a,A in ABIL.items():
    xs=[(e,tst,bst) for L,e,tst,bst in samples if e['abilityGameID']==a and 'multiplier' in e]
    err={(k,f):err_of(xs,k,f) for k in ('Physical','Magical') for f in (False,True)}
    best=lambda f: min(err[('Magical',f)],err[('Physical',f)])
    A['ignore']=best(True)<best(False)-0.005
    f=A['ignore']
    if abs(err[('Physical',f)]-err[('Magical',f)])<1e-12:
        A['kind']='Magical'; A['note'].append('物理或魔法〔推論〕：沒有能分辨的樣本，用魔法')
    else:
        A['kind']='Physical' if err[('Physical',f)]<err[('Magical',f)] else 'Magical'
    print('// kind %7d %-9s ignoreBoss=%-5s phys %.4f mag %.4f (boss ignored: phys %.4f mag %.4f) n=%d'%(
        a,A['kind'],f,err[('Physical',False)],err[('Magical',False)],err[('Physical',True)],err[('Magical',True)],len(xs)),file=sys.stderr)
def pred_of(e,tst,bst):
    A=ABIL[e['abilityGameID']]
    return predict(A['kind'],tst,frozenset() if A['ignore'] else bst)
# 驗證
ok=0; tot=0; bad=collections.Counter(); per=collections.defaultdict(lambda:[0,0])
for L,e,tst,bst in samples:
    if 'multiplier' not in e or e['abilityGameID'] not in ABIL: continue
    p=pred_of(e,tst,bst); tot+=1; per[e['abilityGameID']][1]+=1
    if abs(p-e['multiplier'])<=0.03: ok+=1; per[e['abilityGameID']][0]+=1
    else:
        nm=lambda x:L.ab.get(1000000+x,str(x))
        bad[(e['abilityGameID'],round(e['multiplier'],2),round(p,2),tuple(sorted(nm(x) for x in tst if x in MITIGATION)),tuple(sorted(nm(x) for x in bst if x in MITIGATION)))]+=1
PCT=100*ok/tot
print('// VALIDATION %d/%d = %.1f%% within ±0.03'%(ok,tot,PCT),file=sys.stderr)
for a,(o,t) in sorted(per.items()): print('//   %7d %s %d/%d'%(a,P1_NAMES[a],o,t),file=sys.stderr)
print('// 誤差最大的狀態組合（招式, 紀錄倍率, 預測倍率, 目標身上表裡的狀態, 首領身上表裡的狀態）：',file=sys.stderr)
for k,v in sorted(bad.items(),key=lambda kv:(-abs(kv[0][1]-kv[0][2])*kv[1]))[:15]:
    print('//   x%d'%v,k,file=sys.stderr)

# 護盾量：每一次施放（apply／refresh 到 remove）被吸收的總量（紀錄的血量）。
# 只有「被打破」（remove 和最後一次 absorbed 同一時間＝用完）的那幾次才是完整大小；9 場合併取這些的中位數〔FF Logs〕。
# 使用者回報（2026-12-15）：原本取全部樣本的第 90 百分位數，會抓到暴擊、加成過的大盾（均衡預後 36,295，一般約 2.2 萬），假隊友太不痛。
# 參考那一場的計畫另外記每一次的實際大小（見 P1Statuses 的 Shield）；這裡的中位數給練習者自己開的盾、和紀錄裡沒被打破的那幾次用。
SHIELD_ALL=collections.defaultdict(list); SHIELD_FULL=collections.defaultdict(list); SHIELD_NAME={}
for L in LOGS:
    cur={}  # (目標, 狀態, 施放者) → [吸收總量, 最後一次吸收的時間]
    def close(k,ts=None):
        v=cur.pop(k,None)
        if v and v[0]>0:
            SHIELD_ALL[k[1]].append(v[0])
            if ts is not None and v[1]==ts: SHIELD_FULL[k[1]].append(v[0])
    # 依生效時間：吸收算給結算當時身上的那一次（結算後才重上的盾不算）。
    for e in L.ordered:
        t=e['type']
        if t in ('applybuff','refreshbuff','removebuff'):
            k=(e.get('targetID'),e['abilityGameID']-1000000,e.get('sourceID'))
            close(k,e['timestamp'] if t=='removebuff' else None)
            if t!='removebuff': cur[k]=[0,None]
        elif t=='absorbed' and e.get('targetID') in L.js and e['abilityGameID']-1000000 not in MITIGATION:
            # 行屍走肉、死鬥這類（減傷表裡的 HpFloor）在紀錄裡也是 absorbed，不是護盾。
            sid=e['abilityGameID']-1000000; k=(e['targetID'],sid,e.get('sourceID'))
            v=cur.setdefault(k,[0,None]); v[0]+=e.get('amount',0); v[1]=e['timestamp']  # 顯示時間，和 remove 比對是否被打破
            SHIELD_NAME[sid]=L.ab.get(e['abilityGameID'],str(sid))
    for k in list(cur): close(k)
def med(xs): return int(round(statistics.median(xs)))
SHIELD={sid:med(SHIELD_FULL[sid] or v) for sid,v in SHIELD_ALL.items()}
SHIELD_N={sid:len(SHIELD_FULL[sid]) for sid in SHIELD_ALL}
for sid in sorted(SHIELD): print('// shield %5d %-28s median %6d max %6d (用完 %d／全部 %d)'%(sid,SHIELD_NAME.get(sid,'?'),SHIELD[sid],max(SHIELD_ALL[sid]),SHIELD_N[sid],len(SHIELD_ALL[sid])),file=sys.stderr)

# 參考那一場
R=[L for L in LOGS if L.code==CODE][0]
SLOT=R.slots(); SL={a:i for i,a in enumerate(SLOT)}
SLOT_JOB=[R.js[a] for a in SLOT]
def mode(xs): return collections.Counter(xs).most_common(1)[0][0]
MAXHP=[]
for a in SLOT:
    hp=[e['targetResources']['maxHitPoints'] for e in R.ev if e.get('targetID')==a and 'targetResources' in e and 0<=R.T(e)<R.end]
    MAXHP.append(mode(hp))
KNOWN=set(MITIGATION)|set(SHIELD)
# 減傷、護盾狀態的施放
plan=[]
pending={}  # (目標, 狀態, 施放者) → plan 的索引（等 remove）
absorbed={}  # 同上 → [這一次被吸收的總量, 最後一次吸收的時間]；remove 和最後一次吸收同一時間＝被打破，總量就是完整大小
def add_plan(at,src,tgt,sid,dur,key):
    plan.append([max(0.0,at),SL[src],tgt,sid,dur,0,key,0]); pending[key]=len(plan)-1; absorbed[key]=[0,None]
for e in R.ev:
    if e['type']=='combatantinfo':
        for a in e.get('auras',[]):
            sid=a['ability']-1000000
            if sid in KNOWN and a['source'] in SL and e['sourceID'] in SL:
                add_plan(0.0,a['source'],SL[e['sourceID']],sid,None,(e['sourceID'],sid,a['source']))
for e in R.ordered:  # 依生效時間（見 Log.eff）：吸收算給結算當時身上的那一次
    t=e['type']; tt=R.T(e)
    if R.T(e,R.eff(e))>=R.end: break
    if t=='absorbed':
        v=absorbed.get((e.get('targetID'),e.get('abilityGameID',0)-1000000,e.get('sourceID')))
        if v is not None: v[0]+=e.get('amount',0); v[1]=e['timestamp']
        continue
    if t not in ('applybuff','applydebuff','refreshbuff','refreshdebuff','removebuff','removedebuff'): continue
    sid=e['abilityGameID']-1000000; src=e.get('sourceID'); tgt=e.get('targetID')
    key=(tgt,sid,src)
    if t.startswith('remove'):
        k=pending.pop(key,None)
        if k is not None and plan[k][4] is None: plan[k][4]=tt-plan[k][0]
        v=absorbed.pop(key,None)
        if k is not None and sid in SHIELD and v and v[0]>0 and v[1]==e['timestamp']: plan[k][7]=v[0]
        continue
    if sid not in KNOWN or src not in SL: continue
    if tgt in SL: ti=SL[tgt]
    elif R.gid.get(tgt)==P1_BOSS: ti=-1
    else: continue
    k=pending.pop(key,None)
    if k is not None and plan[k][4] is None: plan[k][4]=tt-plan[k][0]
    dur=e.get('duration')
    add_plan(tt,src,ti,sid,(dur/1000.0 if (sid in SHIELD and dur) else None),key)
    if not(sid in SHIELD and dur): plan[-1][4]=None
for k,i in pending.items():
    if plan[i][4] is None: plan[i][4]=R.end-plan[i][0]
# 開場已有的護盾沒有 duration：用同一場這個狀態最長的 duration（remove 可能是被吸收完）〔推論：開怪前剛施放、還有完整的持續時間〕。
maxdur=collections.defaultdict(float)
for e in R.ev:
    if e['type'] in ('applybuff','refreshbuff') and e.get('duration'): maxdur[e['abilityGameID']-1000000]=max(maxdur[e['abilityGameID']-1000000],e['duration']/1000.0)
for p in plan:
    if p[0]==0.0 and p[3] in SHIELD and maxdur[p[3]]>0: p[4]=maxdur[p[3]]
# 同一時間、同一施放者、同一狀態打到首領的多個角色只留一筆
seen=set(); P1S=[]
for p in sorted(plan,key=lambda p:(p[0],p[1],p[2],p[3])):
    k=(round(p[0],2),p[1],p[2],p[3])
    if k in seen: continue
    seen.add(k); P1S.append(p)
# 兩次連鎖爆印銘刻
bh=[]
for e in R.ev:
    if e['type']=='damage' and e.get('abilityGameID')==BUSTER and e.get('targetID') in SL and 0<=R.T(e)<R.end:
        # 伺服器結算時間（見 Log.eff）：模擬的命中和結算對齊。
        if not bh or R.T(e,R.eff(e))-bh[-1][0]>5: bh.append((R.T(e,R.eff(e)),SL[e['targetID']]))
assert len(bh)==2, bh
for p in P1S:
    for i,(at,tgt) in enumerate(bh):
        if p[2]==tgt and at-12<=p[0]<=at and not any(q is not p and q[1]==p[1] and q[3]==p[3] and q[2]!=p[2] and q[2]>=0 and abs(q[0]-p[0])<=0.5 for q in P1S):
            p[5]=i+1
# 治療（綁定在下面，等 HITS 算好）
P1H=[]
for e in R.ev:
    if e['type']!='heal' or e.get('targetID') not in SL: continue
    tt=R.T(e)
    if not 0<=tt<R.end: continue
    src=e.get('sourceID'); name=R.ab.get(e['abilityGameID'],'')
    if name==COMBINED_HOTS: continue  # 個別持續回復的加總，重複
    si=SL[src] if src in SL else -1
    P1H.append((tt,si,SL[e['targetID']],e.get('amount',0)+e.get('overheal',0),bool(e.get('tick')),e['abilityGameID']))
P1H.sort(key=lambda h:(h[0],h[1],h[2]))
# 綁定到招式（2026-12-15 使用者回報光焰圓光不痛）：模擬的出招和紀錄差零點幾秒時，緊貼某一招的護盾、減傷、治療會先後顛倒，
# 所以把它們綁在那一招上，執行時看模擬實際打下來的那一次。
# 時間基準：模擬的出招和伺服器結算（calculateddamage）對齊（使用者的日誌和紀錄的結算時間差 0.2 秒內）。
#   狀態：和結算時間比（結算後才上的盾吃不到這一下）。
#   治療：紀錄的治療時間是顯示時間（比結算晚，中位數約 1.16 秒），和傷害的顯示時間比，維持「先扣血還是先補血」的順序。
# 首領的出招（不含普攻與出血、不分技能）依結算時間分次：和上一下相隔超過 ANCHOR_GAP 秒算下一次。
# 不分技能的原因：罪壤斷每一波是火還是雷是隨機的，同一技能的次數在模擬和紀錄不一定相同；不分技能時 P1 兩邊都是 16 次、一一對應
# （2026-12-15 用使用者的兩場日誌核對）。執行時 IncomingHit 用同樣的規則計數。
# 計畫項目離某一次出招在 ANCHOR_WINDOW 秒以內時，記下（第幾次、相對那一次第一下的秒數）：負的＝之前（執行時最晚在那一次結算前放），
# 正的＝之後（執行時從模擬的第一下起算）。死刑那一組（Buster≠0）、持續回復每一跳、自然回復不綁。〔自訂〕
ANCHOR_GAP=1.0; ANCHOR_WINDOW=2.0
HITS=[]  # [第幾次, 結算的第一下, 結算的最後一下, 顯示的第一下, 顯示的最後一下]
for e in sorted((e for e in R.ev if e['type']=='damage' and not e.get('tick')),key=R.eff):
    if e.get('targetID') not in SL or e.get('sourceID') in SL: continue
    a=e.get('abilityGameID')
    if a not in P1_ABILITIES or a==40116: continue
    tc=R.T(e,R.eff(e)); td=R.T(e)
    if not 0<=tc<R.end: continue
    if HITS and tc-HITS[-1][2]<=ANCHOR_GAP:
        h=HITS[-1]; h[2]=tc; h[3]=min(h[3],td); h[4]=max(h[4],td)
    else: HITS.append([len(HITS)+1,tc,tc,td,td])
def anchor(at,shown=False):
    best=None
    for n,fc,lc,fd,ld in HITS:
        first,last=(fd,ld) if shown else (fc,lc)
        if at<=first: d=first-at
        elif at>=last: d=at-last
        else: d=0.0
        off=at-first
        if d<=ANCHOR_WINDOW and (best is None or d<best[0]): best=(d,n,off)
    return best[1:] if best else None
print('// 綁定用的出招：%d 次（結算）%s'%(len(HITS),' '.join('%.2f'%h[1] for h in HITS)),file=sys.stderr)
ANCH_S=sum(1 for p in P1S if p[5]==0 and anchor(p[0]))
ANCH_H=sum(1 for h in P1H if not h[4] and h[5]!=REGENERATION and anchor(h[0],True))
print('// 綁定到招式：狀態 %d、治療 %d'%(ANCH_S,ANCH_H),file=sys.stderr)
# 演出：名稱和計畫裡的狀態、或非持續治療的技能相同的施放
names={R.ab.get(1000000+p[3]) for p in P1S}|{R.ab.get(h[5]) for h in P1H if not h[4] and h[1]>=0}
names.discard(None)
P1C=[]
for e in R.ev:
    if e['type']!='cast' or e.get('sourceID') not in SL: continue
    tt=R.T(e)
    if not 0<=tt<R.end or R.ab.get(e['abilityGameID']) not in names: continue
    P1C.append((tt,SL[e['sourceID']],e['abilityGameID'],SL.get(e.get('targetID'),-1)))
P1C.sort()
# 出血：光焰圓光命中後同一目標每一跳的秒數
seqs=[]
for L in LOGS:
    gl=collections.defaultdict(list); tk=collections.defaultdict(list)
    for e in L.ev:
        if e['type']!='damage' or e.get('targetID') not in L.js or not 0<=L.T(e)<L.end: continue
        if e.get('abilityGameID')==GLORY: gl[e['targetID']].append(L.T(e))
        elif e.get('abilityGameID')==BLEED: tk[e['targetID']].append(L.T(e))
    for tgt,hs in gl.items():
        hs=sorted(hs)
        for i,h in enumerate(hs):
            nxt=hs[i+1] if i+1<len(hs) else h+20
            seqs.append([t-h for t in sorted(tk[tgt]) if h<t<=min(nxt,h+20)])
TICKS=mode(len(s) for s in seqs)
BLEED_OFF=[statistics.median(s[i] for s in seqs if len(s)==TICKS) for i in range(TICKS)]
print('// bleed ticks %d (%d of %d sequences) offsets %s'%(TICKS,sum(len(s)==TICKS for s in seqs),len(seqs),' '.join('%.2f'%x for x in BLEED_OFF)),file=sys.stderr)
# 練習者的治療量
PH=collections.defaultdict(lambda:collections.defaultdict(list))
for L in LOGS:
    for e in L.ev:
        if e['type']=='heal' and e.get('sourceID') in L.js and e.get('targetID') in L.js and e['abilityGameID']!=REGENERATION:
            PH[L.js[e['sourceID']]][e['abilityGameID']].append(e.get('amount',0)+e.get('overheal',0))

# 輸出 FruIncomingData.cs
SN=['MT','ST','H1','H2','D1','D2','D3','D4']
# 資料檔註解用的中文名稱（FF Logs 的英文名稱 → 繁中服名稱）；不確定的不列，註解寫成「狀態 編號」「技能 編號」。
ZH={'Addle':'昏亂','Afflatus Rapture':'狂喜之心','Aquaveil':'水流幕','Assize':'法令','Blackest Night':'至黑之夜',
 'Carve and Spit':'精雕怒斬','Catalyze':'激勵','Crest of Time Borrowed':'神秘紋','Dark Mind':'棄明投暗','Dark Missionary':'暗黑布道',
 'Divine Benison':'神祝禱','Divine Veil':'聖光幕簾','Eukrasian Diagnosis':'均衡診斷','Eukrasian Prognosis':'均衡預後',
 'Eukrasian Prognosis II':'均衡預後II','Feint':'牽制','Galvanize':'鼓舞','Guardian':'極致防禦','Hallowed Ground':'神聖領域',
 'Holos':'整體論','Holy Sheltron':'聖盾陣','Holy Spirit':'聖靈','Intersection':'天星交錯','Intervention':'干預','Ixochole':'靈橡清汁',
 'Kerachole':'堅角清汁','Life Surge':'龍劍','Manaward':'魔罩','Neutral Sect':'中間學派','Oblation':'獻奉','Pneuma':'魂靈風息',
 'Rampart':'鐵壁','Reprisal':'雪仇','Second Wind':'內丹','Shadowed Vigil':'暗影衛','Shade Shift':'殘影','Brutal Shell':'殘暴彈',
 'Shake It Off':'擺脫','Souleater':'噬魂斬','Tactician':'策動','Taurochole':'寄生清汁','Temperance':'節制','Tetragrammaton':'神名',
 'Radiant Aegis':'守護之光','Improvised Finish':'即興表演結束','Tempera Coat':'坦培拉塗層','Tempera Grassa':'油性坦培拉塗層',
 'The Spire':'建築神之塔'}
def en_status(sid):
    for L in LOGS:
        n=L.ab.get(1000000+sid)
        if n: return n
    return '?'
def zh_status(sid):
    if sid in MITIGATION: return MITIGATION[sid][4]
    return ZH.get(SHIELD_NAME.get(sid) or en_status(sid)) or '狀態 %d'%sid
def zh_action(aid):
    return ZH.get(R.ab.get(aid)) or '技能 %d'%aid
def f4(x): return '%.4f'%x
O=['// 這個檔案由 tools/fflogs/gen_fru_incoming.py 從 FF Logs 公開通關紀錄產生（繁中服分支，2026-12-15，首領傷害 P1），請不要手動修改數值。',
 '// 來源〔FF Logs〕：招式傷害、護盾量、出血、練習者的治療量取 %d 場絕伊甸通關紀錄；假隊友的計畫、血量上限取其中一場（日野打法，1117 秒通關）。'%len(LOGS),
 '// 減傷表的原始值寫在產生器裡〔攻略〕，執行時不讀遊戲資料。資料只有職業與小隊位置，不含玩家名稱。',
 '// 驗證：P1 樣本裡，減傷表算出的倍率和紀錄的 multiplier 差在 ±0.03 以內的比例 %.1f%%（%d／%d）。'%(PCT,ok,tot),
 '// 位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4（那一場：%s）。時間：P1 零點（開怪）起算的秒數。'%'、'.join(JN[j] for j in SLOT_JOB),
 'using System.Collections.Generic;','using Simulant.Simulation.Incoming;','','namespace Simulant.Content.U7a.Data','{',
 '    /// <summary>絕伊甸 P1 的首領傷害資料（繁中服分支新增）。型別見 FruIncomingTypes.cs。</summary>',
 '    internal static class FruIncomingData','    {',
 '        /// <summary>自然回復（Regeneration）在紀錄裡的技能編號；PlannedHeal.Ability 是這個值時，練習者本人的不放（改用外掛自己的自然回復）。</summary>',
 '        internal const uint RegenerationAbility = %d;'%REGENERATION,'',
 '        /// <summary>參考那一場八個位置的血量上限（P1 最常見的值），順序 MT ST H1 H2 D1 D2 D3 D4。</summary>',
 '        internal static readonly double[] MaxHp = { %s };'%', '.join(str(h) for h in MAXHP),'',
 '        /// <summary>',
 '        /// 每一招：未減傷傷害 ÷ 目標血量上限的中位數（非坦克、坦克），物理或魔法。鍵＝遊戲技能編號；出血是紀錄的編號（BleedAbility）。',
 '        /// IgnoresBossMitigation：紀錄裡首領身上的雪仇、牽制、昏亂不會減輕這一招〔FF Logs〕。',
 '        /// </summary>',
 '        internal static readonly Dictionary<uint, IncomingAbility> Abilities = new Dictionary<uint, IncomingAbility>','        {']
for a in sorted(ABIL):
    A=ABIL[a]
    note='；'.join(A['note'])
    O.append('            [%d] = new IncomingAbility(%s, %s, DamageKind.%s%s), // %s：樣本 非坦克 %d、坦克 %d%s'%(
        a,f4(A['n']),f4(A['t']),A['kind'],', ignoresBossMitigation: true' if A['ignore'] else '',P1_NAMES[a],A['cn'],A['ct'],('；'+note) if note else ''))
O+=['        };','',
 '        /// <summary>減傷表：狀態編號 → 物理、魔法減傷（0.10＝10%）。數值照技能說明〔攻略〕，例外寫在各行的註解。</summary>',
 '        internal static readonly Dictionary<ushort, MitigationEntry> Mitigations = new Dictionary<ushort, MitigationEntry>','        {']
for sid,(ph,mg,src,sp,nm) in MITIGATION.items():
    args=['%.2f'%ph,'%.2f'%mg]
    if src: args.append('onSource: true')
    if sp!=N: args.append('special: MitigationSpecial.%s'%sp)
    O.append('            [%d] = new MitigationEntry(%s), // %s%s'%(sid,', '.join(args),nm,MIT_NOTE.get(sid,'〔攻略〕')))
O+=['        };','',
 '        /// <summary>',
 '        /// 護盾狀態 → 完整護盾量（紀錄的血量，絕對值）：%d 場紀錄裡「被打破」（用完）的那幾次被吸收總量的中位數，坦克與非坦克合併〔FF Logs〕。'%len(LOGS),
 '        /// 給練習者自己開的盾、和計畫裡沒有實際大小（P1Statuses 的 Shield 為 0）的盾用。',
 '        /// 執行時用 ShieldSize[狀態] × HpScale(目標)，HpScale＝目標的血量上限 ÷ MaxHp[目標位置]。',
 '        /// </summary>',
 '        internal static readonly Dictionary<ushort, double> ShieldSize = new Dictionary<ushort, double>','        {']
for sid in sorted(SHIELD):
    O.append('            [%d] = %d, // %s，用完 %d 次／全部 %d 次（最大 %d）'%(sid,SHIELD[sid],zh_status(sid),SHIELD_N[sid],len(SHIELD_ALL[sid]),max(SHIELD_ALL[sid])))
O+=['        };','',
 '        /// <summary>參考那一場 P1 隊員施放的減傷、護盾、無敵（At, Source, Target, Status, Seconds, Buster），依時間排序。Target −1＝首領。</summary>',
 '        internal static readonly PlannedStatus[] P1Statuses =','        {']
for p in P1S:
    an=anchor(p[0]) if p[5]==0 else None
    sh=(', %d'%p[7]) if p[7]>0 else ''
    if an: sh=', %d, %d, %.2f'%(p[7],an[0],an[1])
    O.append('            new PlannedStatus(%.2f, %d, %d, %d, %.1ff, %d%s), // %s → %s %s'%(p[0],p[1],p[2],p[3],p[4],p[5],sh,SN[p[1]],SN[p[2]] if p[2]>=0 else '首領',zh_status(p[3])))
O+=['        };','',
 '        /// <summary>參考那一場 P1 隊員的技能施放（只有演出；At, Source, Action, Target），依時間排序。Target −1＝首領或範圍技能。</summary>',
 '        internal static readonly PlannedCast[] P1Casts =','        {']
for c in P1C:
    O.append('            new PlannedCast(%.2f, %d, %d, %d), // %s %s'%(c[0],c[1],c[2],c[3],SN[c[1]],zh_action(c[2])))
O+=['        };','',
 '        /// <summary>參考那一場 P1 的治療（At, Source, Target, Amount, Tick, Ability），依時間排序。Source −1＝非隊員（例如白魔放出的鈴）。不含 FF Logs 的 Combined HoTs（重複的加總）。</summary>',
 '        internal static readonly PlannedHeal[] P1Heals =','        {']
for h in P1H:
    an=anchor(h[0],True) if not h[4] and h[5]!=REGENERATION else None
    O.append('            new PlannedHeal(%.2f, %d, %d, %d, %s, %d%s),'%(h[0],h[1],h[2],h[3],'true' if h[4] else 'false',h[5],
             (', %d, %.2f'%an) if an else ''))
O+=['        };','',
 '        /// <summary>參考那一場兩次連鎖爆印銘刻命中的時間（P1 時間）。</summary>',
 '        internal static readonly double[] BusterHitAt = { %s };'%', '.join('%.2f'%b[0] for b in bh),
 '        /// <summary>那兩次被打的位置。</summary>',
 '        internal static readonly int[] BusterTarget = { %s };'%', '.join(str(b[1]) for b in bh),'',
 '        /// <summary>光焰圓光的出血在紀錄裡的編號（0xF4DC7）。</summary>',
 '        internal const uint BleedAbility = %d;'%BLEED,
 '        /// <summary>',
 '        /// 光焰圓光命中後出血每一跳的秒數（%d 場、%d 組裡最常見的 %d 跳，中位數）〔FF Logs〕。'%(len(LOGS),len(seqs),TICKS),
 '        /// 紀錄裡出血每一跳的倍率等於光焰圓光那一下的倍率：出血的減傷在光焰圓光命中時就決定了，之後開的減傷不影響。',
 '        /// </summary>',
 '        internal static readonly double[] BleedOffsets = { %s };'%', '.join('%.2f'%x for x in BLEED_OFF),'',
 '        /// <summary>練習者的治療量：[職業][技能編號（持續回復是 1000000＋狀態編號）] → 每次治療量（含溢出）的 %d 場平均，樣本少於 3 次或平均少於 100 的不收。</summary>'%len(LOGS),
 '        internal static readonly Dictionary<uint, Dictionary<uint, double>> PlayerHeal = new Dictionary<uint, Dictionary<uint, double>>','        {']
for j in sorted(PH):
    a={k:v for k,v in PH[j].items() if len(v)>=3 and sum(v)/len(v)>=100}
    if not a: continue
    O.append('            // %s'%JN[j])
    O.append('            [%d] = new Dictionary<uint, double> { %s },'%(j,', '.join('[%d] = %d'%(k,round(sum(v)/len(v))) for k,v in sorted(a.items()))))
O+=['        };','    }','}']
open(D+'FruIncomingData.cs','w',encoding='utf-8').write('\n'.join(O)+'\n')
print('// wrote',D+'FruIncomingData.cs',file=sys.stderr)
