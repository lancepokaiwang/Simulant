# 從 FF Logs 公開通關紀錄產生 Simulant/Content/U5a/Data/TeaIncomingData.cs（繁中服分支，2026-12-19，絕亞首領傷害 P1）。
# 做法照 tools/fflogs/gen_fru_incoming.py（絕伊甸），這裡只寫不同的地方；設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md。
# 用法（在版本庫根目錄）：python -I -X utf8 tools/fflogs/gen_tea_incoming.py [資料夾 [輸出檔]]
#   資料夾預設 fflogs_data/tea（不進版本庫），輸出檔預設 Simulant/Content/U5a/Data/TeaIncomingData.cs。
#   配置 A～E 對應哪一場寫在 fflogs_data/tea_lineups.txt（本機，每行「A<Tab>場次前綴」）。
#   報告代碼、場次前綴、玩家名稱、本機路徑都不寫進資料檔，也不印在畫面上；畫面上各場用 log0～log14（照檔名排序）與配置名稱。
#
# 紀錄：資料夾裡全部的 *_info.json（目前 15 場 7.3 通關）。每場的 _enemy.json（名稱雖然叫 enemy，其實是全部事件）、_taken.json
#   （受到的傷害，有 unmitigatedAmount、multiplier）、_debuffs.json、_deaths.json 合併後去掉重複（同時間、同類型、同來源、同目標、
#   同技能、同 packetID、同數值的算同一筆；同一筆在不同檔案裡的欄位合併）。
# 職業：info 的 actors 的 subType。MT＝活水第一下普攻（18808）的 cast 對象；另一位坦克＝ST。H1＝白魔或占星，H2＝學者或賢者；
#   DPS 依近戰 → 遠程物理 → 法系排 D1～D4，同類照職業編號。
#
# P1 的兩段（設計文件〈P1 的時間對齊〉）：
#   P1A（開怪 → 限制器減檔）：模擬的零點＝開怪。每一場用第一次流體擺動（18864）的結算時間對齊模擬的 11.25 秒（TeaP1Data.FluidSwingAt[0]）〔推論〕：
#     模擬時間＝紀錄時間 − (那一場第一次流體擺動 − 11.25)。範圍＝紀錄的開怪到限制器減檔（P1B 零點）。
#     開怪前（對齊後小於 0）的項目放在 0 秒（同絕伊甸 P1）。
#     紀錄裡活水倒得比模擬慢的場次（模擬 65.56 倒下、68.69 限制器減檔），P1A 在模擬時間 68.69 之後還有項目；照紀錄的時間保留，
#     執行時到限制器減檔就停止 P1A，這些不會放。
#   P1B（限制器減檔 → P2）：零點＝正義飛踢（18516）的 cast − 28.09 秒（模擬 TeaP1Data.LimitCutAt 68.69；正義飛踢 − 第一發阿爾法之劍
#     每一場都是 18.58 ± 0.03 秒〔FF Logs〕）；結束＝正義飛踢。零點前施放、零點時還在的狀態放在 0 秒（同絕伊甸 P2～P5）。
#   出招計數（綁定）兩段各自從 1 數起。
#
# 規則（和絕伊甸不同的地方）：
# - 招式：P1_ABILITIES（設計文件的呼叫點）。自動挑出的清單（15 場裡至少 2 場、非持續傷害、打到隊員）和它不同時印出差異。
#   不收慢場才有的招式（使用者那場沒有，模擬也沒做）：EXCLUDED。0 傷害（無敵、迴避）沒有 unmitigatedAmount，不算樣本。
# - 物理或魔法：FF Logs 技能表的 type（128＝物理、1024＝魔法）〔FF Logs〕；另外照絕伊甸用 multiplier 比較兩種假設，
#   結果不同時印 WARNING，multiplier 明顯偏向另一種（平均誤差小 0.005 以上）時改用 multiplier 的結果。
# - 首領身上的狀態：來源是看得見的敵人（gameID < 1000000）時用它自己身上的；看不見的輔助角色（萬變水波等）用該段的主要首領
#   （P1A 有生命活水 11335、P1B 巡航驅逐者 11342）〔自訂〕。計畫的 Target −1＝P1 的任何一個敵人（活水、手、人偶、巡航驅逐者），
#   同一時間、同一施放者、同一狀態只留一筆（同絕伊甸）。
# - 減傷表：絕伊甸的表（等級 100）加上等級 80 的狀態〔攻略：等級 80 的技能說明〕，用 multiplier 驗證。
# - 寵物：寵物施放的狀態（例如熾天使的炽天的幕帘、召喚獸的守護之光）算給主人的位置〔自訂；絕伊甸的產生器不收寵物的狀態〕。
#   治療照絕伊甸：寵物的治療 Source −1（一定放）。
# - 死刑組（Buster）：絕亞 P1 的流體擺動一定打活水的仇恨目標（MT）、流體強襲打手的仇恨目標，不用換人，全部 0。
# - 出血：沒有。持續傷害（水毒 Dropsy）是慢場才有的，不收。
# - 招式傷害、護盾量、練習者治療量：15 場合併。招式傷害只用 P1（開怪到正義飛踢）；護盾量與治療量用整場（全部都是等級 80）。
# - 驗證用的紀錄倍率：multiplier 大於 1 時（FF Logs 的值不可信）改用實際扣血 ÷ 未減傷（rec_mult）。
# - 未減傷的比例不收「帶著先前留下的水屬性耐性大幅降低（1025）被魔法招式打到」的樣本（Log.water_vuln）。
# - 出招計數：Autos 另外加上不一定打到人的污染蒸氣與萬變水波本體；出招間隔只看模擬的範圍（P1A 到 68.69 秒），
#   並檢查 15 場在這個範圍裡的出招次數相同（目前 P1A 6 次、P1B 4 次）。
# - 假隊友計畫：每一組配置用它自己那一場。
import json, glob, collections, os, sys, statistics

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
D = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'fflogs_data', 'tea')
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(ROOT, 'Simulant', 'Content', 'U5a', 'Data', 'TeaIncomingData.cs')
LINEUP_FILE = os.path.join(ROOT, 'fflogs_data', 'tea_lineups.txt')


def err(*a):
    print(*a, file=sys.stderr)


JOB = {'Paladin': 19, 'Monk': 20, 'Warrior': 21, 'Dragoon': 22, 'Bard': 23, 'WhiteMage': 24, 'BlackMage': 25, 'Summoner': 27,
       'Scholar': 28, 'Ninja': 30, 'Machinist': 31, 'DarkKnight': 32, 'Astrologian': 33, 'Samurai': 34, 'RedMage': 35,
       'Gunbreaker': 37, 'Dancer': 38, 'Reaper': 39, 'Sage': 40, 'Viper': 41, 'Pictomancer': 42}
ROLE = {19: 'T', 21: 'T', 32: 'T', 37: 'T', 24: 'H1', 33: 'H1', 28: 'H2', 40: 'H2', 20: 'M', 22: 'M', 30: 'M', 34: 'M', 39: 'M', 41: 'M',
        23: 'R', 31: 'R', 38: 'R', 25: 'C', 27: 'C', 35: 'C', 42: 'C'}
JN = {19: '騎士', 20: '武僧', 21: '戰士', 22: '龍騎', 23: '吟遊詩人', 24: '白魔', 25: '黑魔', 27: '召喚', 28: '學者', 30: '忍者', 31: '機工',
      32: '暗騎', 33: '占星', 34: '武士', 35: '赤魔', 37: '絕槍', 38: '舞者', 39: '奪魂', 40: '賢者', 41: '毒蛇', 42: '繪靈'}

LIQUID, HAND, DOLL, RAGE, CHASER = 11335, 11336, 11338, 11337, 11342
P1_ENEMIES = {LIQUID, HAND, DOLL, RAGE, CHASER}
SEG_MAIN = {'A': LIQUID, 'B': CHASER}
FLUID_SWING = 18864
JUSTICE_KICK = 18516          # 0x4854
FLUID_SWING_SIM = 11.25       # TeaP1Data.FluidSwingAt[0]
LC_BEFORE_JK = 28.09          # 正義飛踢 − 限制器減檔（模擬 96.78 − 68.69）
COMBINED_DOTS = 500000
COMBINED_HOTS = 'Combined HoTs'
REGENERATION = 1302
AUTO_ATTACK = 18808
P1_ABILITIES = [18808, 18809, 19278, 18864, 18470, 18476, 18869, 18870, 18871, 18462, 18477, 18484, 19279]
P1_NAMES = {18808: '普攻（有生命活水）', 18809: '普攻（活水之手）', 19278: '普攻（狩獵人偶）', 18864: '流體擺動', 18470: '傾瀉',
            18476: '離別之手', 18869: '萬變水波（本體）', 18870: '萬變水波（龍捲）', 18871: '流體強襲', 18462: '污染蒸氣',
            18477: '苦痛之手', 18484: '阿爾法之劍', 19279: '超級摧毀者衝擊'}
# 慢場才有的招式（設計文件）：18469 萬變水波（第二輪）、18866 濺開、18471 排水、18464 還原複雜度；水毒（Dropsy）的持續傷害與
# 超火流星的自傷不是首領方的非持續傷害，本來就不收。
EXCLUDED = {18469, 18866, 18471, 18464}
# 不算出招的招式（IncomingPhase.Autos；執行時綁定的計數不含它們）：普攻，以及不一定打到人的污染蒸氣（人偶被打倒得早時第二、三次
# 沒有打到人：配置 A 那一場 50.3 秒那次沒打到、60.9 秒那次打到）、萬變水波本體（站對位置就打不到人，15 場只有 4 場有）。
# 這兩招算出招的話，紀錄和模擬的第幾次會對不上（2026-12-19）〔FF Logs〕〔自訂〕。
AUTOS = {'A': [18808, 18809, 19278, 18462, 18869], 'B': []}
SIM_LIMIT_CUT = 68.69         # TeaP1Data.LimitCutAt：P1A 在模擬裡的長度（出招間隔只看這個範圍）
SEGS = ['A', 'B']
SEG_LABEL = {'A': 'P1A（開怪 → 限制器減檔）', 'B': 'P1B（限制器減檔 → 正義飛踢）'}
# FF Logs 技能表的 type → 物理或魔法
KIND_OF_TYPE = {'128': 'Physical', '1024': 'Magical'}

# 減傷表：狀態 → (物理, 魔法, 加在首領身上, 特殊, 名稱)。絕伊甸（等級 100）的部分照 gen_fru_incoming.py；
# 等級 80 的部分照等級 80 的技能說明〔攻略〕，用紀錄驗證。
N, INV, FLOOR = 'None', 'Invulnerable', 'HpFloor'
MITIGATION = {
    # 職能技能
    1191: (0.20, 0.20, False, N, '鐵壁'),
    1193: (0.10, 0.10, True, N, '雪仇'),
    1195: (0.10, 0.05, True, N, '牽制'),
    1203: (0.05, 0.10, True, N, '昏亂'),
    # 騎士
    82: (0, 0, False, INV, '神聖領域'),
    74: (0.30, 0.30, False, N, '預警（等級 80）'),
    1856: (0.15, 0.15, False, N, '盾陣（等級 80）'),
    1174: (0.10, 0.10, False, N, '干預'),
    1176: (0.15, 0.15, False, N, '武裝戍衛（範圍內隊員）'),
    3829: (0.40, 0.40, False, N, '極致防禦'),
    2674: (0.15, 0.15, False, N, '聖盾陣'),
    2675: (0.15, 0.15, False, N, '騎士的堅守'),
    # 戰士
    409: (0, 0, False, FLOOR, '死鬥'),
    89: (0.30, 0.30, False, N, '復仇（等級 80）'),
    735: (0.10, 0.10, False, N, '原初的直覺（等級 80）'),
    1858: (0.10, 0.10, False, N, '原初的勇猛（對象）'),
    3832: (0.40, 0.40, False, N, '戮罪'),
    2678: (0.10, 0.10, False, N, '原初的血氣'),
    2679: (0.10, 0.10, False, N, '原初的血潮'),
    # 暗騎
    747: (0.30, 0.30, False, N, '暗影牆（等級 80）'),
    746: (0.10, 0.20, False, N, '棄明投暗'),
    1894: (0.05, 0.10, False, N, '暗黑布道'),
    810: (0, 0, False, FLOOR, '行屍走肉'),
    811: (0, 0, False, FLOOR, '死而不僵'),
    3255: (0, 0, False, FLOOR, '出死入生'),
    3835: (0.40, 0.40, False, N, '暗影衛'),
    2682: (0.10, 0.10, False, N, '獻奉'),
    # 絕槍
    1836: (0, 0, False, INV, '超火流星'),
    1834: (0.30, 0.30, False, N, '星雲（等級 80）'),
    1840: (0.15, 0.15, False, N, '石之心（等級 80）'),
    1832: (0.10, 0.10, False, N, '偽裝'),
    1839: (0.05, 0.10, False, N, '光之心'),
    3838: (0.40, 0.40, False, N, '大星雲'),
    2683: (0.15, 0.15, False, N, '剛玉之心'),
    2684: (0.15, 0.15, False, N, '剛玉之清'),
    # 白魔
    1873: (0.10, 0.10, False, N, '節制'),
    1219: (0, 0, False, N, '全大赦（告解）'),
    2708: (0.15, 0.15, False, N, '水流幕'),
    # 學者
    299: (0.10, 0.10, False, N, '野戰治療陣'),
    317: (0, 0.05, False, N, '異想的幻光'),
    1875: (0, 0.05, False, N, '熾天的幻光（熾天使）'),
    2711: (0.10, 0.10, False, N, '疾風怒濤之計（減傷的狀態，2712 是加速）'),
    # 占星
    849: (0.10, 0.10, False, N, '命運之輪'),
    3890: (0.10, 0.10, False, N, '世界樹之幹'),
    2717: (0.10, 0.10, False, N, '擢升'),
    3896: (0.10, 0.10, False, N, '太陽星座'),
    # 賢者
    2618: (0.10, 0.10, False, N, '堅角清汁'),
    2619: (0.10, 0.10, False, N, '寄生清汁'),
    3003: (0.10, 0.10, False, N, '整體論'),
    # 遠程物理
    1951: (0.10, 0.10, False, N, '策動（等級 80）'),
    1934: (0.10, 0.10, False, N, '行吟（等級 80）'),
    1826: (0.10, 0.10, False, N, '防守之桑巴（等級 80）'),
    860: (0.10, 0.10, True, N, '武裝解除'),
    # 近戰
    1232: (0.10, 0.10, False, N, '心眼（等級 80）'),
    1179: (0.20, 0.20, False, N, '金剛極意'),
    3853: (0.10, 0.10, False, N, '天眼通'),
    # 坦克的極限技（隊員身上）
    194: (0.20, 0.20, False, N, '盾牆'),
    195: (0.40, 0.40, False, N, '鋼鐵意志'),
    196: (0.80, 0.80, False, N, '終極堡壘'),
    863: (0.80, 0.80, False, N, '大地神的抒情戀歌'),
    864: (0.80, 0.80, False, N, '暗黑之力'),
    1931: (0.80, 0.80, False, N, '援護之魂'),
    # 法系
    2707: (0, 0.10, False, N, '抗死'),
}
# 驗證或說明（其餘：絕伊甸的照 gen_fru_incoming.py 的 MIT_NOTE，等級 80 的照技能說明〔攻略〕）
MIT_NOTE = {
    746: '〔FF Logs〕物理 10%（絕伊甸的紀錄驗證）',
    1894: '〔FF Logs〕物理 5%（絕伊甸的紀錄驗證）',
    1839: '〔FF Logs〕物理 5%（絕伊甸的紀錄驗證）',
    1219: '〔FF Logs〕等級 80 沒有減傷：紀錄裡帶著告解的樣本都不符 10%（絕伊甸等級 100 是 10%）；留在表裡（0），表示查過',
    1826: '〔FF Logs〕等級 80 是 10%（15% 的樣本大多差一個 0.95；等級 88 的特性才變 15%〔推論〕）',
    1934: '〔FF Logs〕等級 80 是 10%（同防守之桑巴）',
    1951: '〔推論〕同防守之桑巴、行吟，等級 80 是 10%（15 場沒有機工，沒有樣本）',
    2711: '〔FF Logs〕紀錄裡有 10% 減傷的是 2711（Desperate Measures），2712（Expedience）是加速',
    1179: '〔FF Logs〕武僧的金剛極意，絕伊甸的紀錄驗證 20%',
    1875: '〔FF Logs〕熾天使的幻光，絕伊甸的紀錄驗證魔法 5%',
    317: '〔FF Logs〕絕伊甸的紀錄驗證魔法 5%',
    2675: '〔推論〕見 gen_fru_incoming.py',
    1174: '〔推論〕騎士自己開著鐵壁或預警時實際上比較高，表裡用基本的 10%',
}
LV80 = {74, 1856, 89, 735, 747, 1834, 1840, 1232, 1826, 1934, 1951, 1219}
# 易傷的候選（名稱是 Vulnerability Up 或 Resistance Down、由敵人附加的）；數值由紀錄算，算出來沒有影響的不收（見 VULN 的計算）。
VULN_CAND = {695: '物理易傷', 1138: '魔法易傷', 1025: '水屬性耐性大幅降低'}
VULN_SAME = 50
WATER_DOWN = 1025


def load(path):
    return json.load(open(path, encoding='utf-8-sig'))


def events(data):
    if isinstance(data, dict):
        return data.get('events', [])
    return data


def ev_key(e):
    return (e['timestamp'], e['type'], e.get('sourceID'), e.get('targetID'), e.get('abilityGameID'), e.get('packetID'),
            e.get('tick'), e.get('amount'), e.get('stack'), e.get('sourceInstance'), e.get('targetInstance'))


class Log:
    def __init__(self, prefix, label):
        self.label = label
        info = load(os.path.join(D, prefix + '_info.json'))
        self.info = info
        merged = collections.OrderedDict()
        for suf in ('enemy', 'taken', 'debuffs', 'deaths'):
            p = os.path.join(D, prefix + '_' + suf + '.json')
            if not os.path.exists(p):
                continue
            for e in events(load(p)):
                k = ev_key(e)
                if k in merged:
                    merged[k].update(e)
                else:
                    merged[k] = dict(e)
        self.ev = sorted(merged.values(), key=lambda e: e['timestamp'])
        self.actors = {a['id']: a for a in info['actors']}
        self.gid = {a['id']: a['gameID'] for a in info['actors']}
        self.ab = {a['gameID']: a['name'] for a in info['abilities']}
        self.abtype = {a['gameID']: a.get('type') for a in info['abilities']}
        self.t0 = info['fight']['startTime']
        fp = info['fight']['friendlyPlayers']
        self.js = {i: JOB[self.actors[i]['subType']] for i in fp
                   if i in self.actors and self.actors[i]['type'] == 'Player' and self.actors[i]['subType'] in JOB}
        self.owner = {a['id']: a['petOwner'] for a in info['actors'] if a['type'] == 'Pet' and a.get('petOwner') in self.js}
        F = self.F
        self.jk = min(F(e) for e in self.ev if e['type'] == 'cast' and e.get('abilityGameID') == JUSTICE_KICK)
        fsw = [F(e) for e in self.ev if e['type'] == 'calculateddamage' and e.get('abilityGameID') == FLUID_SWING and e.get('targetID') in self.js]
        self.fs = min(fsw)
        self.lc = self.jk - LC_BEFORE_JK
        # 各段：紀錄的範圍（開怪起算的秒數）與零點
        self.rng = {'A': (0.0, self.lc), 'B': (self.lc, self.jk)}
        self.zero = {'A': self.fs - FLUID_SWING_SIM, 'B': self.lc}
        self.span = {s: self.rng[s][1] - self.zero[s] for s in SEGS}
        self.calc = {}
        for e in self.ev:
            if e['type'] == 'calculateddamage':
                self.calc[(e.get('packetID'), e.get('targetID'))] = e['timestamp']
        self.dcalc = {}
        for e in self.ev:
            if e['type'] == 'damage' and not e.get('tick'):
                c = self.calc.get((e.get('packetID'), e.get('targetID')))
                if c is not None:
                    self.dcalc[(e['timestamp'], e.get('targetID'), e.get('abilityGameID'))] = c
        self.ordered = sorted(self.ev, key=self.eff)
        self.enemy_ids = {i for i, a in self.actors.items() if a['gameID'] in P1_ENEMIES}
        # 水屬性耐性大幅降低（1025）：目標 → [(附加, 移除)]
        self.water = collections.defaultdict(list)
        open_ = {}
        for e in self.ev:
            if e.get('abilityGameID') != 1000000 + WATER_DOWN:
                continue
            if e['type'] in ('applydebuff', 'refreshdebuff'):
                if e['targetID'] in open_:
                    self.water[e['targetID']].append((open_.pop(e['targetID']), e['timestamp']))
                open_[e['targetID']] = e['timestamp']
            elif e['type'] == 'removedebuff' and e['targetID'] in open_:
                self.water[e['targetID']].append((open_.pop(e['targetID']), e['timestamp']))
        for t, a in open_.items():
            self.water[t].append((a, 1e18))

    def water_vuln(self, e):
        """這一下結算時，目標身上有先前另一下留下的水屬性耐性大幅降低（同時間附加的是這一下自己給的，不算）。
        只看魔法的招式（FF Logs 類型不是 128）：物理的順劈、普攻不受影響（TeaP1.cs〔記錄檔〕）。"""
        if self.abtype.get(e.get('abilityGameID')) == '128':
            return False
        ts = self.calc.get((e.get('packetID'), e.get('targetID')), e['timestamp'])
        return any(a < ts - VULN_SAME and r >= ts for a, r in self.water.get(e.get('targetID'), ()))

    def F(self, e, ts=None):
        return ((e['timestamp'] if ts is None else ts) - self.t0) / 1000

    def eff(self, e):
        if e['type'] == 'absorbed':
            return self.dcalc.get((e['timestamp'], e.get('targetID'), e.get('extraAbilityGameID')), e['timestamp'])
        if e['type'] == 'damage' and not e.get('tick'):
            return self.dcalc.get((e['timestamp'], e.get('targetID'), e.get('abilityGameID')), e['timestamp'])
        return e['timestamp']

    def Tz(self, e, seg, ts=None):
        return self.F(e, ts) - self.zero[seg]

    def seg_of(self, e, ts=None):
        t = self.F(e, ts)
        for s in SEGS:
            lo, hi = self.rng[s]
            if lo <= t < hi:
                return s
        return None

    def tank(self, a):
        return ROLE[self.js[a]] == 'T'

    def player_src(self, src):
        """隊員或隊員的寵物 → 隊員；其他 None。"""
        if src in self.js:
            return src
        return self.owner.get(src)

    def slots(self):
        js = self.js
        first = [e for e in self.ev if e['type'] == 'cast' and e.get('abilityGameID') == AUTO_ATTACK][0]['targetID']
        assert ROLE[js[first]] == 'T', self.label
        tanks = [s for s, j in js.items() if ROLE[j] == 'T']
        st = [s for s in tanks if s != first][0]
        pick = lambda r: [s for s, j in sorted(js.items(), key=lambda kv: (kv[1], kv[0])) if ROLE[j] == r]
        dps = pick('M') + pick('R') + pick('C')
        S = [first, st, (pick('H1') or pick('H2'))[0], (pick('H2') or pick('H1'))[-1]] + dps[:4]
        assert len(set(S)) == 8, (self.label, S)
        return S

    def hits(self):
        """P1（開怪到正義飛踢）的首領傷害，附上結算時目標與來源身上的狀態。回傳 (事件, 目標狀態, 首領狀態, 段, 全部敵人狀態的聯集)。"""
        act = collections.defaultdict(set)
        for e in self.ev:
            if e['type'] == 'combatantinfo':
                for a in e.get('auras', []):
                    act[e['sourceID']].add((a['ability'] - 1000000, a['source']))
        stev = [e for e in self.ev if e['type'] in ('applybuff', 'applydebuff', 'removebuff', 'removedebuff')]
        i = 0
        vt = {}
        dmg = []
        segs = []
        for e in self.ev:
            if e['type'] == 'damage' and e.get('targetID') in self.js and self.player_src(e.get('sourceID')) is None \
                    and e.get('abilityGameID') != COMBINED_DOTS:
                s = self.seg_of(e)
                if s:
                    dmg.append(e)
                    segs.append(s)
        snaps = sorted(((self.calc.get((e.get('packetID'), e['targetID']), e['timestamp']) if not e.get('tick') else e['timestamp']), k)
                       for k, e in enumerate(dmg))
        res = [None] * len(dmg)
        mains = {s: {a for a, g in self.gid.items() if g == SEG_MAIN[s]} for s in SEGS}
        for ts, k in snaps:
            while i < len(stev) and stev[i]['timestamp'] <= ts:
                s = stev[i]
                sid = s['abilityGameID'] - 1000000
                if s['type'] in ('applybuff', 'applydebuff'):
                    act[s['targetID']].add((sid, s.get('sourceID')))
                    if sid in VULN_CAND:
                        vt[(s['targetID'], sid, s.get('sourceID'))] = s['timestamp']
                else:
                    act[s['targetID']] = {x for x in act[s['targetID']] if not (x[0] == sid and x[1] == s.get('sourceID'))}
                i += 1
            e = dmg[k]
            seg = segs[k]
            src = e.get('sourceID')
            g = self.gid.get(src)
            if g is not None and g < 1000000 and src in self.actors:
                bst = frozenset(x[0] for x in act[src])
            else:
                bst = frozenset(x[0] for b in mains[seg] for x in act[b])
            ball = frozenset(x[0] for b in self.enemy_ids for x in act[b])
            t = e['targetID']
            tset = frozenset(x[0] for x in act[t] if not (x[0] in VULN_CAND and ts - vt.get((t, x[0], x[1]), -1e18) < VULN_SAME))
            res[k] = (e, tset, bst, seg, ball)
        return res


def rec_mult(e):
    """紀錄的倍率：FF Logs 的 multiplier；大於 1 時改用 (amount＋absorbed＋overkill) ÷ unmitigatedAmount。
    〔FF Logs〕15 場 P1 有約 70 筆 multiplier 是 1.3、1.88、3.44 這類大於 1 的值，可是 P1 沒有任何增傷狀態，實際扣血（含吸收）÷ 未減傷
    和減傷表算的相符；multiplier ≤ 1 的照用（格擋的 hitType 20 實際扣血比較少，multiplier 不算格擋，和減傷表一致）〔自訂〕。"""
    m = e['multiplier']
    if m > 1.0001 and e.get('unmitigatedAmount'):
        return (e.get('amount', 0) + e.get('absorbed', 0) + e.get('overkill', 0)) / e['unmitigatedAmount']
    return m


def predict(kind, tst, bst):
    m = 1.0
    for s in tst:
        v = MITIGATION.get(s)
        if v and not v[2]:
            if v[3] == INV:
                return 0.0
            m *= 1 - (v[0] if kind == 'Physical' else v[1])
    for s in bst:
        v = MITIGATION.get(s)
        if v and v[2]:
            m *= 1 - (v[0] if kind == 'Physical' else v[1])
    return m


# ── 讀紀錄 ──
prefixes = sorted(os.path.basename(f)[:-len('_info.json')] for f in glob.glob(os.path.join(D, '*_info.json')))
LOGS = [Log(p, 'log%d' % k) for k, p in enumerate(prefixes)]
LINEUP_PREFIX = collections.OrderedDict()
for line in open(LINEUP_FILE, encoding='utf-8-sig').read().splitlines():
    if '\t' in line:
        name, pre = line.split('\t', 1)
        LINEUP_PREFIX[name.strip()] = pre.strip()
assert list(LINEUP_PREFIX) == ['A', 'B', 'C', 'D', 'E'], list(LINEUP_PREFIX)
BY_PREFIX = dict(zip(prefixes, LOGS))
LINEUP_LOG = collections.OrderedDict((n, BY_PREFIX[p]) for n, p in LINEUP_PREFIX.items())
err('// 紀錄 %d 場；配置 %s' % (len(LOGS), '、'.join('%s＝%s' % (n, L.label) for n, L in LINEUP_LOG.items())))
for L in LOGS:
    err('//   %s：第一次流體擺動 %.2f（位移 %+.2f）、限制器減檔 %.2f（模擬時間 %.2f）、正義飛踢 %.2f' % (
        L.label, L.fs, -L.zero['A'], L.lc, L.lc - L.zero['A'], L.jk))


def aname(a):
    if a in P1_NAMES:
        return P1_NAMES[a]
    for X in LOGS:
        if X.ab.get(a):
            return X.ab[a]
    return str(a)


# ── 招式 ──
SEEN = collections.defaultdict(set)
CNT = collections.Counter()
for k, L in enumerate(LOGS):
    for e in L.ev:
        if e['type'] != 'damage' or e.get('targetID') not in L.js or L.player_src(e.get('sourceID')) is not None or e.get('tick'):
            continue
        if L.seg_of(e) is None:
            continue
        SEEN[e['abilityGameID']].add(k)
        CNT[e['abilityGameID']] += 1
auto_list = sorted(a for a, ks in SEEN.items() if len(ks) >= 2 and a not in EXCLUDED)
err('// P1 自動挑出的招式（至少 2 場，不含 EXCLUDED）：%s' % ' '.join(map(str, auto_list)))
if set(auto_list) != set(P1_ABILITIES):
    err('//   和 P1_ABILITIES 不同（仍用 P1_ABILITIES）：只在 P1_ABILITIES %s；只在自動清單 %s' % (
        sorted(set(P1_ABILITIES) - set(auto_list)), sorted(set(auto_list) - set(P1_ABILITIES))))
for a in sorted(SEEN):
    err('//   %6d %-22s %2d 場 %4d 下%s' % (a, aname(a), len(SEEN[a]), CNT[a],
                                       '（不收：慢場）' if a in EXCLUDED else '' if a in P1_ABILITIES else '（不收）'))
WANT = set(P1_ABILITIES)
samples = []  # (log, e, 目標狀態, 首領狀態, 段, 全部敵人狀態)
ALLHITS = []  # 招式的全部命中（含被護盾整個吸收、沒有 unmitigatedAmount 的），分辨單吃或和隊員一起吃用
for L in LOGS:
    for e, tst, bst, seg, ball in L.hits():
        if e['abilityGameID'] in WANT and not e.get('tick'):
            ALLHITS.append((L, e))
        if e['abilityGameID'] in WANT and e.get('unmitigatedAmount', 0) > 0:
            samples.append((L, e, tst, bst, seg, ball))
# 未減傷的比例不收「目標身上帶著先前另一下留下的水屬性耐性大幅降低（1025）」的樣本〔FF Logs〕：
# 這個狀態放大的是魔法（水屬性）招式的 unmitigatedAmount 本身（multiplier 不變），例如看不見的萬變水波打 MT（剛吃完流體強襲）時約 2.2 倍血量，
# 沒有這個狀態的坦克約 0.25 倍。模擬自己處理這個狀態（TeaP1.cs：模擬的 401，有無敵時觸發死而不僵，沒有時陣亡），這裡只收一般的傷害。
ratio = collections.defaultdict(lambda: {'T': [], 'N': []})
WATER_SKIP = collections.Counter()
for L, e, tst, bst, seg, ball in samples:
    if L.water_vuln(e):
        WATER_SKIP[e['abilityGameID']] += 1
        continue
    ratio[e['abilityGameID']]['T' if L.tank(e['targetID']) else 'N'].append(e['unmitigatedAmount'] / e['targetResources']['maxHitPoints'])
err('// 帶著水屬性耐性大幅降低、不算比例的樣本：%s' % ('、'.join('%d×%d' % kv for kv in sorted(WATER_SKIP.items())) or '—'))
both = [statistics.median(r['N']) / statistics.median(r['T']) for a, r in ratio.items() if r['N'] and r['T']]
NT_RATIO = sum(both) / len(both)
err('// 非坦克÷坦克的比例：%.3f（%d 招的平均）' % (NT_RATIO, len(both)))
ABIL = {}
for a in sorted(WANT):
    r = ratio.get(a)
    if not r:
        err('// WARNING 招式 %d 沒有樣本' % a)
        continue
    n = statistics.median(r['N']) if r['N'] else None
    t = statistics.median(r['T']) if r['T'] else None
    note = []
    if n is None:
        n = t * NT_RATIO
        note.append('非坦克〔推論〕＝坦克 × %.3f' % NT_RATIO)
    if t is None:
        t = n / NT_RATIO
        note.append('坦克〔推論〕＝非坦克 ÷ %.3f' % NT_RATIO)
    if WATER_SKIP[a]:
        note.append('不算帶著水屬性耐性大幅降低的 %d 筆' % WATER_SKIP[a])
    ABIL[a] = dict(n=n, t=t, kind=None, ignore=False, note=note, base=list(note), cn=len(r['N']), ct=len(r['T']), tp=None)
# 坦克單獨吃與和隊員一起吃（同絕伊甸；兩邊各至少 5 筆、中位數差 1.5 倍以上才分開）
# 和絕伊甸不同：同一次有沒有隊員一起被打到，用全部的命中判斷（含被護盾整個吸收的）。只用有樣本的命中時，
# 全體技能（苦痛之手、離別之手）裡非坦克整個被盾吸收的那幾次會被誤判成坦克單吃〔FF Logs〕。
_byhit = collections.defaultdict(list)
for L, e in ALLHITS:
    _byhit[(id(L), e['abilityGameID'])].append((L, e))
_alone = collections.defaultdict(list)
_withp = collections.defaultdict(list)
for (_, a), xs in _byhit.items():
    xs.sort(key=lambda x: x[1]['timestamp'])
    cl = []
    for x in xs:
        if cl and x[1]['timestamp'] - cl[-1][-1][1]['timestamp'] < 300:
            cl[-1].append(x)
        else:
            cl.append([x])
    for c in cl:
        tanks = [e for L, e in c if L.tank(e['targetID'])]
        party = len(tanks) < len(c)
        for e in tanks:
            if not e.get('unmitigatedAmount') or L.water_vuln(e):
                continue
            v = e['unmitigatedAmount'] / e['targetResources']['maxHitPoints']
            (_withp if party else _alone)[a].append(v if party else v * len(tanks))
for a, A in ABIL.items():
    if len(_alone[a]) >= 5 and len(_withp[a]) >= 5:
        ma, mw = statistics.median(_alone[a]), statistics.median(_withp[a])
        if max(ma, mw) / max(1e-9, min(ma, mw)) > 1.5:
            A['t'] = ma
            A['tp'] = mw
            A['base'].append('坦克單獨吃 %d 筆（兩位坦克一起吃時 × 人數）、和隊員一起吃 %d 筆（%.4f）分開算' % (len(_alone[a]), len(_withp[a]), mw))
            A['note'] = list(A['base'])


def err_of(xs, kind, ignore):
    return sum(abs(predict(kind, tst, frozenset() if ignore else bst) - rec_mult(e)) for e, tst, bst in xs) / max(1, len(xs))


def decide_kinds(verbose):
    for a, A in ABIL.items():
        xs = [(e, tst, bst) for L, e, tst, bst, seg, ball in samples if e['abilityGameID'] == a and 'multiplier' in e]
        er = {(k, f): err_of(xs, k, f) for k in ('Physical', 'Magical') for f in (False, True)}
        best = lambda f: min(er[('Magical', f)], er[('Physical', f)])
        A['ignore'] = best(True) < best(False) - 0.005
        f = A['ignore']
        A['note'] = list(A['base'])
        typ = KIND_OF_TYPE.get(next((X.abtype.get(a) for X in LOGS if X.abtype.get(a)), None))
        by_mult = None
        if abs(er[('Physical', f)] - er[('Magical', f)]) >= 1e-12:
            by_mult = 'Physical' if er[('Physical', f)] < er[('Magical', f)] else 'Magical'
        if typ is None:
            A['kind'] = by_mult or 'Magical'
            A['note'].append('物理或魔法〔推論〕：FF Logs 沒有類型，用 multiplier%s' % ('' if by_mult else '（分辨不出來，用魔法）'))
        else:
            A['kind'] = typ
            other = 'Magical' if typ == 'Physical' else 'Physical'
            if er[(other, f)] < er[(typ, f)] - 0.005:
                A['kind'] = other
                A['note'].append('物理或魔法〔FF Logs〕：技能類型是%s，multiplier 比較像%s，用 multiplier' % (
                    '物理' if typ == 'Physical' else '魔法', '物理' if other == 'Physical' else '魔法'))
            if verbose and by_mult and by_mult != typ:
                err('// WARNING 招式 %d：FF Logs 類型 %s，multiplier 比較像 %s（誤差 物理 %.4f 魔法 %.4f）' % (
                    a, typ, by_mult, er[('Physical', f)], er[('Magical', f)]))
        A['kind_src'] = 'type' if typ else 'mult'
        A['agree'] = by_mult is None or by_mult == A['kind']
        if verbose:
            err('// kind %6d %-9s FF Logs 類型 %-8s multiplier %-8s ignoreBoss=%-5s phys %.4f mag %.4f (boss ignored: phys %.4f mag %.4f) n=%d' % (
                a, A['kind'], typ, by_mult or '—', f, er[('Physical', False)], er[('Magical', False)], er[('Physical', True)],
                er[('Magical', True)], len(xs)))


decide_kinds(False)


# 易傷：同絕伊甸，但類型不看名稱，物理、魔法兩類分別算（倍率 ÷ 不算易傷的預測，中位數；和 1 差不到 0.03 的當作 0）。
def _pred_wo(e, tst, bst, kind):
    A = ABIL[e['abilityGameID']]
    return predict(kind, tst - set(VULN_CAND), frozenset() if A['ignore'] else bst)


VULN = {}
for sid, name in sorted(VULN_CAND.items()):
    hit = [(e, tst, bst) for L, e, tst, bst, seg, ball in samples if sid in tst and 'multiplier' in e and e['abilityGameID'] in ABIL]
    pct = {}
    cnts = {}
    meds = {}
    for k in ('Physical', 'Magical'):
        xs = [rec_mult(e) / _pred_wo(e, tst, bst, k) for e, tst, bst in hit if ABIL[e['abilityGameID']]['kind'] == k and _pred_wo(e, tst, bst, k) > 0]
        f = statistics.median(xs) if xs else 1.0
        pct[k] = 0.0 if abs(f - 1) < 0.03 else round(1 - f, 2)
        cnts[k] = len(xs)
        meds[k] = f
    abil = collections.Counter(e['abilityGameID'] for e, tst, bst in hit)
    err('// 易傷 %d %s：物理 %d 筆 中位數 %.3f、魔法 %d 筆 中位數 %.3f → 物理 %.2f、魔法 %.2f；招式 %s' % (
        sid, name, cnts['Physical'], meds['Physical'], cnts['Magical'], meds['Magical'], pct['Physical'], pct['Magical'],
        '、'.join('%d×%d' % kv for kv in sorted(abil.items())) or '—'))
    if pct['Physical'] or pct['Magical']:
        VULN[sid] = (pct, cnts, meds)
        MITIGATION[sid] = (pct['Physical'], pct['Magical'], False, N, name)
        MIT_NOTE[sid] = '〔FF Logs〕易傷：先前另一下留下的易傷被打到時，倍率 ÷ 不算易傷的預測，物理 %d 筆（中位數 %.3f）、魔法 %d 筆（中位數 %.3f）' % (
            cnts['Physical'], meds['Physical'], cnts['Magical'], meds['Magical'])
decide_kinds(True)


def pred_of(e, tst, bst):
    A = ABIL[e['abilityGameID']]
    return predict(A['kind'], tst, frozenset() if A['ignore'] else bst)


# ── 驗證 ──
ok = tot = 0
bad = collections.Counter()
per = collections.defaultdict(lambda: [0, 0])
SEG_OK = collections.defaultdict(lambda: [0, 0])
alt_ok = 0
st_ok = collections.defaultdict(lambda: [0, 0])  # 狀態 → [符合, 全部]（有這個狀態的樣本）
for L, e, tst, bst, seg, ball in samples:
    if 'multiplier' not in e or e['abilityGameID'] not in ABIL:
        continue
    p = pred_of(e, tst, bst)
    tot += 1
    per[e['abilityGameID']][1] += 1
    SEG_OK[seg][1] += 1
    m = rec_mult(e)
    good = abs(p - m) <= 0.03
    A = ABIL[e['abilityGameID']]
    if abs(predict(A['kind'], tst, frozenset() if A['ignore'] else ball) - m) <= 0.03:
        alt_ok += 1
    for s in (tst | bst):
        if s in MITIGATION:
            st_ok[s][1] += 1
            if good:
                st_ok[s][0] += 1
    if good:
        ok += 1
        per[e['abilityGameID']][0] += 1
        SEG_OK[seg][0] += 1
    else:
        nm = lambda x: L.ab.get(1000000 + x, str(x))
        bad[(seg, e['abilityGameID'], round(m, 2), round(p, 2), tuple(sorted(nm(x) for x in tst if x in MITIGATION)),
             tuple(sorted(nm(x) for x in bst if x in MITIGATION)))] += 1
PCT = 100 * ok / tot
err('// VALIDATION %d/%d = %.1f%% within ±0.03（P1）' % (ok, tot, PCT))
for s in SEGS:
    o, t = SEG_OK[s]
    err('// VALIDATION %s %d/%d = %.1f%%' % (SEG_LABEL[s], o, t, 100 * o / max(1, t)))
err('// 參考：首領身上的狀態改用「P1 全部敵人的聯集」時 %d/%d = %.1f%%' % (alt_ok, tot, 100 * alt_ok / tot))
for a, (o, t) in sorted(per.items()):
    err('//   %6d %-18s %d/%d' % (a, aname(a), o, t))
FAILING = []
err('// 各狀態（有這個狀態的樣本裡符合的比例）：')
for s, (o, t) in sorted(st_ok.items()):
    flag = ''
    if t >= 3 and o / t < 0.8:
        flag = '  ← 不符'
        FAILING.append((s, o, t))
    err('//   %5d %-24s %d/%d%s' % (s, MITIGATION[s][4], o, t, flag))
err('// 誤差最大的狀態組合（段, 招式, 紀錄倍率, 預測倍率, 目標身上表裡的狀態, 首領身上表裡的狀態）：')
for k, v in sorted(bad.items(), key=lambda kv: (-abs(kv[0][2] - kv[0][3]) * kv[1], kv[0]))[:25]:
    err('//   x%d' % v, k)
# 表裡等級 80 的狀態在紀錄裡有沒有樣本
for s in sorted(LV80 | {1176, 1219, 1826, 1934, 1873, 849, 3890, 299, 2618, 2619, 3003}):
    if s not in st_ok:
        err('// 注意：減傷表的 %d %s 在 P1 的樣本裡沒有出現，沒有驗證' % (s, MITIGATION[s][4]))

# ── 護盾量（同絕伊甸；15 場整場） ──
SHIELD_ALL = collections.defaultdict(list)
SHIELD_FULL = collections.defaultdict(list)
SHIELD_NAME = {}
for L in LOGS:
    cur = {}

    def close(k, ts=None):
        v = cur.pop(k, None)
        if v and v[0] > 0:
            SHIELD_ALL[k[1]].append(v[0])
            if ts is not None and v[1] == ts:
                SHIELD_FULL[k[1]].append(v[0])

    for e in L.ordered:
        t = e['type']
        if t in ('applybuff', 'refreshbuff', 'removebuff'):
            k = (e.get('targetID'), e['abilityGameID'] - 1000000, e.get('sourceID'))
            close(k, e['timestamp'] if t == 'removebuff' else None)
            if t != 'removebuff':
                cur[k] = [0, None]
        elif t == 'absorbed' and e.get('targetID') in L.js and e['abilityGameID'] - 1000000 not in MITIGATION:
            sid = e['abilityGameID'] - 1000000
            k = (e['targetID'], sid, e.get('sourceID'))
            v = cur.setdefault(k, [0, None])
            v[0] += e.get('amount', 0)
            v[1] = e['timestamp']
            SHIELD_NAME[sid] = L.ab.get(e['abilityGameID'], str(sid))
    for k in list(cur):
        close(k)


def med(xs):
    return int(round(statistics.median(xs)))


SHIELD = {sid: med(SHIELD_FULL[sid] or v) for sid, v in SHIELD_ALL.items()}
SHIELD_N = {sid: len(SHIELD_FULL[sid]) for sid in SHIELD_ALL}
for sid in sorted(SHIELD):
    err('// 護盾 %5d %-28s 中位數 %6d 最大 %6d（用完 %d／全部 %d）' % (sid, SHIELD_NAME.get(sid, '?'), SHIELD[sid], max(SHIELD_ALL[sid]),
                                                           SHIELD_N[sid], len(SHIELD_ALL[sid])))
KNOWN = set(MITIGATION) | set(SHIELD)

# ── 出招間隔（同絕伊甸 P2～P5 的找法，兩段各自） ──
ANCHOR_WINDOW = 2.0
HITGAP_LO = 0.3
HITGAP_HI = 3.0
HIT_COUNTS = {}


def seg_hit_times(L, seg):
    want = set(ABIL) - set(AUTOS[seg])
    return sorted(L.Tz(e, seg, L.eff(e)) for e in L.ev if e['type'] == 'damage' and not e.get('tick') and e.get('targetID') in L.js
                  and L.player_src(e.get('sourceID')) is None and e.get('abilityGameID') in want and L.seg_of(e, L.eff(e)) == seg)


HIT_GAP = {}
for seg in SEGS:
    window = SIM_LIMIT_CUT if seg == 'A' else 1e9
    gaps = []
    for L in LOGS:
        ts = [t for t in seg_hit_times(L, seg) if t < window]
        gaps += [b - a for a, b in zip(ts, ts[1:]) if HITGAP_LO <= b - a <= HITGAP_HI]
    pts = [HITGAP_LO] + sorted(gaps) + [HITGAP_HI]
    lo, hi = max(zip(pts, pts[1:]), key=lambda x: (x[1] - x[0], -x[0]))
    HIT_GAP[seg] = round((lo + hi) / 2, 2)
    err('// %s 出招間隔：模擬範圍內 %d 個間隔在 [%.1f, %.1f] 秒（%s）；最寬的空白 %.2f～%.2f，中點 %.2f' % (
        SEG_LABEL[seg], len(gaps), HITGAP_LO, HITGAP_HI, ' '.join('%.2f' % g for g in sorted(gaps)), lo, hi, HIT_GAP[seg]))
    # 檢查：15 場在模擬範圍內的出招次數要相同，綁定的第幾次才對得上
    counts = collections.Counter()
    for L in LOGS:
        ts = [t for t in seg_hit_times(L, seg) if t < window]
        n = 0
        last = None
        for t in ts:
            if last is None or t - last > HIT_GAP[seg]:
                n += 1
            last = t
        counts[n] += 1
    err('//   模擬範圍內的出招次數（次數: 場數）：%s%s' % (dict(sorted(counts.items())), '' if len(counts) == 1 else '  ← WARNING 各場不同'))
    HIT_COUNTS[seg] = dict(counts)


def anchor(hits, at, shown=False):
    best = None
    for n, fc, lc, fd, ld in hits:
        first, last = (fd, ld) if shown else (fc, lc)
        if at <= first:
            d = first - at
        elif at >= last:
            d = at - last
        else:
            d = 0.0
        off = at - first
        if d <= ANCHOR_WINDOW and (best is None or d < best[0]):
            best = (d, n, off)
    return best[1:] if best else None


def mode(xs):
    c = collections.Counter(xs)
    top = max(c.values())
    return min(x for x, n in c.items() if n == top)


def build_seg(R, SL, seg):
    """一組配置那一場一段的計畫（時間以該段零點起算）。"""
    span = R.span[seg]
    lo, hi = R.rng[seg]
    first_seg = seg == 'A'
    plan = []
    pending = {}
    absorbed = {}

    def add_plan(at, src, tgt, sid, dur, key):
        plan.append([max(0.0, at) if first_seg else at, SL[src], tgt, sid, dur, 0, key, 0, 0, None])
        pending[key] = len(plan) - 1
        absorbed[key] = [0, None, 0]

    if first_seg:
        for e in R.ev:
            if e['type'] == 'combatantinfo':
                for a in e.get('auras', []):
                    sid = a['ability'] - 1000000
                    src = R.player_src(a['source'])
                    if sid in KNOWN and src in SL and e['sourceID'] in SL:
                        add_plan(0.0, src, SL[e['sourceID']], sid, None, (e['sourceID'], sid, a['source']))
    for e in R.ordered:
        t = e['type']
        tt = R.Tz(e, seg)
        if R.F(e, R.eff(e)) >= hi:
            break
        if t == 'absorbed':
            v = absorbed.get((e.get('targetID'), e.get('abilityGameID', 0) - 1000000, e.get('sourceID')))
            if v is not None:
                v[0] += e.get('amount', 0)
                v[1] = e['timestamp']
                if R.F(e, R.eff(e)) < lo:
                    v[2] += e.get('amount', 0)
            continue
        if t not in ('applybuff', 'applydebuff', 'refreshbuff', 'refreshdebuff', 'removebuff', 'removedebuff'):
            continue
        sid = e['abilityGameID'] - 1000000
        rsrc = e.get('sourceID')
        tgt = e.get('targetID')
        key = (tgt, sid, rsrc)
        if t.startswith('remove'):
            k = pending.pop(key, None)
            if k is not None and plan[k][4] is None:
                plan[k][4] = tt - plan[k][0]
            v = absorbed.pop(key, None)
            if k is not None and sid in SHIELD and v and v[0] > 0 and v[1] == e['timestamp']:
                plan[k][7] = v[0]
                plan[k][8] = v[2]
            if k is not None:
                plan[k][9] = tt
            continue
        src = R.player_src(rsrc)
        if sid not in KNOWN or src not in SL:
            continue
        if tgt in SL:
            ti = SL[tgt]
        elif R.gid.get(tgt) in P1_ENEMIES:
            ti = -1
        else:
            continue
        k = pending.pop(key, None)
        if k is not None and plan[k][4] is None:
            plan[k][4] = tt - plan[k][0]
        if k is not None:
            plan[k][9] = tt
        dur = e.get('duration')
        add_plan(tt, src, ti, sid, (dur / 1000.0 if (sid in SHIELD and dur) else None), key)
        if not (sid in SHIELD and dur):
            plan[-1][4] = None
    for k, i in pending.items():
        if plan[i][4] is None:
            plan[i][4] = span - plan[i][0]
    carried = 0
    if not first_seg:
        kept = []
        for p in plan:
            if p[0] >= 0:
                kept.append(p)
                continue
            end = p[0] + p[4]
            if end <= 0 or (p[9] is not None and p[9] <= 0):
                continue
            kept.append([0.0, p[1], p[2], p[3], end, 0, p[6], max(0, p[7] - p[8]) if p[7] > 0 else 0, 0, None])
            carried += 1
        plan[:] = kept
    else:
        maxdur = collections.defaultdict(float)
        for e in R.ev:
            if e['type'] in ('applybuff', 'refreshbuff') and e.get('duration'):
                s = e['abilityGameID'] - 1000000
                maxdur[s] = max(maxdur[s], e['duration'] / 1000.0)
        # 開場已有的護盾沒有 duration：用同一場這個狀態最長的 duration〔推論〕（同絕伊甸）
        aura_keys = set()
        for e in R.ev:
            if e['type'] == 'combatantinfo':
                for a in e.get('auras', []):
                    aura_keys.add((e['sourceID'], a['ability'] - 1000000, a['source']))
        for p in plan:
            if p[6] in aura_keys and p[0] == 0.0 and p[3] in SHIELD and maxdur[p[3]] > 0:
                p[4] = maxdur[p[3]]
    seen = set()
    S = []
    for p in sorted(plan, key=lambda p: (p[0], p[1], p[2], p[3])):
        k = (round(p[0], 2), p[1], p[2], p[3])
        if k in seen:
            continue
        seen.add(k)
        S.append(p)
    # 治療
    H = []
    for e in R.ev:
        if e['type'] != 'heal' or e.get('targetID') not in SL:
            continue
        f = R.F(e)
        if not lo <= f < hi:
            continue
        tt = R.Tz(e, seg)
        if first_seg:
            tt = max(0.0, tt)
        src = e.get('sourceID')
        name = R.ab.get(e['abilityGameID'], '')
        if name == COMBINED_HOTS:
            continue
        si = SL[src] if src in SL else -1
        H.append((tt, si, SL[e['targetID']], e.get('amount', 0) + e.get('overheal', 0), bool(e.get('tick')), e['abilityGameID']))
    H.sort(key=lambda h: (h[0], h[1], h[2]))
    # 出招
    hits = []
    want = set(ABIL) - set(AUTOS[seg])
    for e in sorted((e for e in R.ev if e['type'] == 'damage' and not e.get('tick')), key=R.eff):
        if e.get('targetID') not in SL or R.player_src(e.get('sourceID')) is not None:
            continue
        if e.get('abilityGameID') not in want:
            continue
        if R.seg_of(e, R.eff(e)) != seg:
            continue
        tc = R.Tz(e, seg, R.eff(e))
        td = R.Tz(e, seg)
        if hits and tc - hits[-1][2] <= HIT_GAP[seg]:
            h = hits[-1]
            h[2] = tc
            h[3] = min(h[3], td)
            h[4] = max(h[4], td)
        else:
            hits.append([len(hits) + 1, tc, tc, td, td])
    # 演出
    names = {R.ab.get(1000000 + p[3]) for p in S} | {R.ab.get(h[5]) for h in H if not h[4] and h[1] >= 0}
    names.discard(None)
    C = []
    for e in R.ev:
        if e['type'] != 'cast' or e.get('sourceID') not in SL:
            continue
        f = R.F(e)
        if not lo <= f < hi or R.ab.get(e['abilityGameID']) not in names:
            continue
        tt = R.Tz(e, seg)
        if first_seg:
            tt = max(0.0, tt)
        C.append((tt, SL[e['sourceID']], e['abilityGameID'], SL.get(e.get('targetID'), -1)))
    C.sort()
    return dict(S=S, H=H, C=C, hits=hits, carried=carried)


# ── 配置 ──
LINEUPS = collections.OrderedDict()
for name, R in LINEUP_LOG.items():
    SLOT = R.slots()
    SL = {a: i for i, a in enumerate(SLOT)}
    jobs = [R.js[a] for a in SLOT]
    maxhp = []
    for a in SLOT:
        hp = [e['targetResources']['maxHitPoints'] for e in R.ev if e.get('targetID') == a and 'targetResources' in e and 0 <= R.F(e) < R.jk]
        maxhp.append(mode(hp))
    segs = {seg: build_seg(R, SL, seg) for seg in SEGS}
    LINEUPS[name] = dict(R=R, jobs=jobs, maxhp=maxhp, segs=segs)
    err('// 配置 %s（%s）：%s；血量上限 %s' % (name, R.label, '／'.join(JN[j] for j in jobs), ' '.join(str(h) for h in maxhp)))
    for seg in SEGS:
        P = segs[seg]
        ns = sum(1 for p in P['S'] if anchor(P['hits'], p[0]))
        nh = sum(1 for h in P['H'] if not h[4] and h[5] != REGENERATION and anchor(P['hits'], h[0], True))
        err('//   %s：長度 %.2f 秒；出招 %d 次；狀態 %d（綁定 %d、對首領 %d%s）、演出 %d、治療 %d（綁定 %d）' % (
            SEG_LABEL[seg], R.span[seg], len(P['hits']), len(P['S']), ns, sum(p[2] == -1 for p in P['S']),
            ('、零點時已生效 %d' % P['carried']) if seg != 'A' else '', len(P['C']), len(P['H']), nh))
        err('//     出招（結算）%s' % ' '.join('%.2f' % h[1] for h in P['hits']))

# ── 練習者的治療量（15 場整場） ──
PHEAL = collections.defaultdict(lambda: collections.defaultdict(list))
for L in LOGS:
    for e in L.ev:
        if e['type'] == 'heal' and e.get('sourceID') in L.js and e.get('targetID') in L.js and e['abilityGameID'] != REGENERATION:
            PHEAL[L.js[e['sourceID']]][e['abilityGameID']].append(e.get('amount', 0) + e.get('overheal', 0))

# ── 輸出 ──
SN = ['MT', 'ST', 'H1', 'H2', 'D1', 'D2', 'D3', 'D4']
ZH = {'Addle': '昏亂', 'Afflatus Rapture': '狂喜之心', 'Blackest Night': '至黑之夜', 'Catalyze': '激勵', 'Crest of Time Borrowed': '神秘紋',
      'Dark Mind': '棄明投暗', 'Dark Missionary': '暗黑布道', 'Divine Benison': '神祝禱', 'Divine Veil': '聖光幕簾',
      'Eukrasian Diagnosis': '均衡診斷', 'Eukrasian Prognosis': '均衡預後', 'Feint': '牽制', 'Galvanize': '鼓舞',
      'Hallowed Ground': '神聖領域', 'Holos': '整體論', 'Intersection': '天星交錯', 'Intervention': '干預', 'Kerachole': '堅角清汁',
      'Manaward': '魔罩', 'Neutral Sect': '中間學派', 'Rampart': '鐵壁', 'Reprisal': '雪仇', 'Second Wind': '內丹',
      'Shade Shift': '殘影', 'Brutal Shell': '殘暴彈', 'Shake It Off': '擺脫', 'Taurochole': '寄生清汁', 'Temperance': '節制',
      'Radiant Aegis': '守護之光', 'Improvised Finish': '即興表演結束', 'Tempera Coat': '坦培拉塗層', 'The Spire': '建築神之塔',
      'Haima': '輸血', 'Panhaima': '泛輸血', 'Differential Diagnosis': '別離診斷', 'Holosakos': '整體論（護盾）',
      'Seraphic Veil': '炽天的幕帘', 'Sentinel': '預警', 'Vengeance': '復仇', 'Shadow Wall': '暗影牆', 'Nebula': '星雲',
      'Heart of Stone': '石之心', 'Third Eye': '心眼', 'Sheltron': '盾陣', 'Raw Intuition': '原初的直覺', 'Holmgang': '死鬥',
      'Living Dead': '行屍走肉', 'Superbolide': '超火流星', 'Camouflage': '偽裝', 'Heart of Light': '光之心'}


def en_status(sid):
    for L in LOGS:
        n = L.ab.get(1000000 + sid)
        if n:
            return n
    return None


def zh_status(sid):
    if sid in MITIGATION:
        return MITIGATION[sid][4]
    en = SHIELD_NAME.get(sid) or en_status(sid)
    return ZH.get(en) or ('狀態 %d（%s）' % (sid, en) if en else '狀態 %d' % sid)


def zh_action(R, aid):
    en = R.ab.get(aid)
    return ZH.get(en) or ('技能 %d（%s）' % (aid, en) if en else '技能 %d' % aid)


def f4(x):
    return '%.4f' % x


O = ['// 這個檔案由 tools/fflogs/gen_tea_incoming.py 從 FF Logs 公開通關紀錄產生（繁中服分支，2026-12-19，絕亞首領傷害 P1），請不要手動修改數值。',
     '// 來源〔FF Logs〕：招式傷害、護盾量、練習者的治療量取 %d 場 7.3 絕亞通關紀錄；五組假隊友配置（A～E）的職業、血量上限與計畫各取其中一場。' % len(LOGS),
     '// 減傷表的原始值寫在產生器裡〔攻略〕（等級 80 的技能說明），執行時不讀遊戲資料。資料只有職業與小隊位置，不含玩家名稱。',
     '// 驗證：減傷表算出的倍率和紀錄的 multiplier 差在 ±0.03 以內的比例，P1 %.1f%%（%d／%d）；%s。' % (
         PCT, ok, tot, '、'.join('%s %.1f%%（%d／%d）' % ('P1' + s,100 * SEG_OK[s][0] / max(1, SEG_OK[s][1]), SEG_OK[s][0], SEG_OK[s][1]) for s in SEGS)),
     '// 位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。',
     '// 時間：P1A 以開怪起算（各場用第一次流體擺動對齊模擬的 %.2f 秒〔推論〕），P1B 以限制器減檔起算（紀錄＝正義飛踢 − %.2f 秒）。' % (FLUID_SWING_SIM, LC_BEFORE_JK),
     '// 紀錄裡活水倒得比模擬慢的場次，P1A 在模擬的限制器減檔（68.69 秒）之後還有項目；照紀錄的時間保留，執行時到限制器減檔就停止 P1A，不會放。',
     'using System.Collections.Generic;', 'using Simulant.Content.U7a.Data;', 'using Simulant.Simulation.Incoming;', '',
     'namespace Simulant.Content.U5a.Data', '{',
     '    /// <summary>絕亞 P1 的首領傷害資料（繁中服分支新增）。型別見 TeaIncomingTypes.cs 與 U7a 的 FruIncomingTypes.cs。</summary>',
     '    internal static class TeaIncomingData', '    {',
     '        /// <summary>自然回復（Regeneration）在紀錄裡的技能編號；PlannedHeal.Ability 是這個值時，練習者本人的不放（改用外掛自己的自然回復）。</summary>',
     '        internal const uint RegenerationAbility = %d;' % REGENERATION, '',
     '        /// <summary>',
     '        /// P1 每一招：未減傷傷害 ÷ 目標血量上限的中位數（非坦克、坦克，%d 場），物理或魔法（FF Logs 技能類型，用 multiplier 核對）。' % len(LOGS),
     '        /// 不收慢場才有的招式（萬變水波第二輪 18469、濺開 18866、排水 18471、還原複雜度 18464）與 0 傷害（無敵、迴避）。',
     '        /// IgnoresBossMitigation：紀錄裡首領身上的雪仇、牽制、昏亂不會減輕這一招〔FF Logs〕。',
     '        /// </summary>',
     '        internal static readonly Dictionary<uint, IncomingAbility> Abilities = new Dictionary<uint, IncomingAbility>', '        {']
for a in sorted(ABIL):
    A = ABIL[a]
    note = '；'.join(A['note'])
    O.append('            [%d] = new IncomingAbility(%s, %s, DamageKind.%s%s%s), // %s：樣本 非坦克 %d、坦克 %d%s' % (
        a, f4(A['n']), f4(A['t']), A['kind'], ', ignoresBossMitigation: true' if A['ignore'] else '',
        (', tankWithParty: %s' % f4(A['tp'])) if A['tp'] is not None else '', aname(a), A['cn'], A['ct'], ('；' + note) if note else ''))
O += ['        };', '',
      '        /// <summary>減傷表：狀態編號 → 物理、魔法減傷（0.10＝10%；負的是易傷）。數值照技能說明〔攻略〕，例外寫在各行的註解。</summary>',
      '        internal static readonly Dictionary<ushort, MitigationEntry> Mitigations = new Dictionary<ushort, MitigationEntry>', '        {']
for sid, (ph_, mg, src, sp, nm) in MITIGATION.items():
    args = ['%.2f' % ph_, '%.2f' % mg]
    if src:
        args.append('onSource: true')
    if sp != N:
        args.append('special: MitigationSpecial.%s' % sp)
    v = st_ok.get(sid)
    vs = '；紀錄 %d／%d 符合' % tuple(v) if v else ''
    O.append('            [%d] = new MitigationEntry(%s), // %s%s%s' % (sid, ', '.join(args), nm, MIT_NOTE.get(sid, '〔攻略〕'), vs))
O += ['        };', '',
      '        /// <summary>',
      '        /// 護盾狀態 → 完整護盾量（紀錄的血量，絕對值）：%d 場紀錄（整場）裡「被打破」（用完）的那幾次被吸收總量的中位數，坦克與非坦克合併〔FF Logs〕。' % len(LOGS),
      '        /// 給練習者自己開的盾、和計畫裡沒有實際大小（Statuses 的 Shield 為 0）的盾用。執行時再乘上 目標的血量上限 ÷ 配置的 MaxHp[目標位置]。',
      '        /// </summary>',
      '        internal static readonly Dictionary<ushort, double> ShieldSize = new Dictionary<ushort, double>', '        {']
for sid in sorted(SHIELD):
    O.append('            [%d] = %d, // %s，用完 %d 次／全部 %d 次（最大 %d）' % (sid, SHIELD[sid], zh_status(sid), SHIELD_N[sid], len(SHIELD_ALL[sid]), max(SHIELD_ALL[sid])))
O += ['        };', '',
      '        /// <summary>練習者的治療量：[職業][技能編號（持續回復是 1000000＋狀態編號）] → 每次治療量（含溢出）的 %d 場（整場）平均，樣本少於 3 次或平均少於 100 的不收。</summary>' % len(LOGS),
      '        internal static readonly Dictionary<uint, Dictionary<uint, double>> PlayerHeal = new Dictionary<uint, Dictionary<uint, double>>', '        {']
for j in sorted(PHEAL):
    a = {k: v for k, v in PHEAL[j].items() if len(v) >= 3 and sum(v) / len(v) >= 100}
    if not a:
        continue
    O.append('            // %s' % JN[j])
    O.append('            [%d] = new Dictionary<uint, double> { %s },' % (j, ', '.join('[%d] = %d' % (k, round(sum(v) / len(v))) for k, v in sorted(a.items()))))
O += ['        };']


def emit_phase(name, seg, LU):
    R = LU['R']
    P = LU['segs'][seg]
    hits = P['hits']
    out = ['',
           '        /// <summary>',
           '        /// 配置 %s 的 %s：那一場 %.2f 秒。出招 %d 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。' % (name, SEG_LABEL[seg], R.span[seg], len(hits)),
           '        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、',
           '        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。',
           '        /// </summary>',
           '        internal static readonly IncomingPhase P1%s_%s = new IncomingPhase(1, %.2f, // 出招間隔（秒）' % (seg, name, HIT_GAP[seg]),
           ('            new uint[] { %s }, // 不算出招：%s' % (', '.join('%d' % a for a in AUTOS[seg]), '、'.join(aname(a) for a in AUTOS[seg])))
           if AUTOS[seg] else '            new uint[0], // 不算出招：沒有',
           '            new double[] { %s },' % ', '.join('%.2f' % h[1] for h in hits),
           '            new PlannedStatus[]', '            {']
    for p in P['S']:
        an = anchor(hits, p[0]) if p[5] == 0 else None
        sh = (', %d' % p[7]) if p[7] > 0 else ''
        if an:
            sh = ', %d, %d, %.2f' % (p[7], an[0], an[1])
        out.append('                new PlannedStatus(%.2f, %d, %d, %d, %.1ff, %d%s), // %s → %s %s' % (
            p[0], p[1], p[2], p[3], p[4], p[5], sh, SN[p[1]], SN[p[2]] if p[2] >= 0 else '首領', zh_status(p[3])))
    out += ['            },', '            new PlannedCast[]', '            {']
    for c in P['C']:
        out.append('                new PlannedCast(%.2f, %d, %d, %d), // %s %s' % (c[0], c[1], c[2], c[3], SN[c[1]], zh_action(R, c[2])))
    out += ['            },', '            new PlannedHeal[]', '            {']
    for h in P['H']:
        an = anchor(hits, h[0], True) if not h[4] and h[5] != REGENERATION else None
        out.append('                new PlannedHeal(%.2f, %d, %d, %d, %s, %d%s),' % (h[0], h[1], h[2], h[3], 'true' if h[4] else 'false', h[5],
                                                                             (', %d, %.2f' % an) if an else ''))
    out += ['            });']
    return out


for name, LU in LINEUPS.items():
    for seg in SEGS:
        O += emit_phase(name, seg, LU)
O += ['',
      '        /// <summary>',
      '        /// 五組假隊友配置（A～E，設計文件〈五組配置〉）：職業與血量上限（那一場 P1 最常見的值），順序 MT ST H1 H2 D1 D2 D3 D4。',
      '        /// 放在各段資料的後面：靜態欄位照文字順序初始化，Lineups 要用到上面的 P1A_*／P1B_*。',
      '        /// </summary>',
      '        internal static readonly TeaLineup[] Lineups =', '        {']
for name, LU in LINEUPS.items():
    O.append('            // 配置 %s：%s' % (name, '、'.join(JN[j] for j in LU['jobs'])))
    O.append('            new TeaLineup("%s", new uint[] { %s }, new double[] { %s }, P1A_%s, P1B_%s),' % (
        name, ', '.join(str(j) for j in LU['jobs']), ', '.join(str(h) for h in LU['maxhp']), name, name))
O += ['        };', '    }', '}']
text = '\n'.join(O) + '\n'
for p in prefixes:
    assert p not in text and p.split('_')[0] not in text, '資料檔裡出現了報告代碼'
assert ROOT not in text and ROOT.replace('\\', '/') not in text
with open(OUT, 'w', encoding='utf-8', newline='\r\n') as f:
    f.write(text)
err('// 寫入 %s（%d 行）' % (os.path.relpath(OUT, ROOT), len(O)))
