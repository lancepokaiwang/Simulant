# 從 tools/fflogs/fetch.ps1 抓回來的絕 亞歷山大殲滅戰通關紀錄產生 Simulant/Content/U5a/Data/TeaDamageDataP4.cs（繁中服分支，2026-12-19）。
# 用法（在版本庫根目錄）：python -I -X utf8 tools/fflogs/gen_tea_p4_damage.py [資料夾] [輸出檔]
#   資料夾預設 fflogs_data/tea（不進版本庫），輸出檔預設 fflogs_data/TeaDamageDataP4.cs，確認後複製到上面的位置。
# 為什麼：使用者的 ACT 記錄檔那一場在 P4 時間切時完美亞歷山大還剩約 1.3%，照它扣血一定會全滅。
#   使用者要求「套用成功那幾場的輸出，確保無人失誤時可以過本」（2026-12-19），並選擇「P4 陣亡 ≤1 的平均」。
# 選場次：資料夾裡所有通關（kill）且有陣亡紀錄的場次中，完美亞歷山大可選中之後陣亡不超過 1 人的。報告代碼不寫進版本庫，也不輸出名字。
# 對齊：以完美亞歷山大第一次可選中為零點（〔FF Logs〕各場的技能時間差在 ±0.2 秒內），
#   對到使用者記錄檔的可選中時間 TeaP4Data.TargetableAt（P4 零點後 51.70 秒）。
# 全隊累計傷害：首領血量（每個傷害事件的 targetResources.hitPoints）的下降，含寵物、持續傷害與極限技。
# 各位置的直接傷害：玩家自己的技能命中（不含持續傷害、寵物、極限技），依職能取所有選中場次同職能玩家的平均：
#   MT、ST＝坦克；H1＝白魔、占星；H2＝學者、賢者；D1、D2＝近戰；D3＝遠程物理；D4＝法系。
# 倒下之後的延續〔推論〕：每一場打倒之後照它倒下前 30 秒的速度繼續累加，平均後全隊傷害到血量上限的時間約是各場倒下時間的平均；
#   不延續的話平均曲線要等到最慢的那一場才見底。
import glob, json, math, os, sys
D = sys.argv[1] if len(sys.argv) > 1 else os.path.join('fflogs_data', 'tea')
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join('fflogs_data', 'TeaDamageDataP4.cs')
PA = 11349
TARGETABLE_AT = 51.70   # TeaP4Data.TargetableAt
TAIL = 30
ROLE = {
    'Paladin': 'T', 'Warrior': 'T', 'DarkKnight': 'T', 'Gunbreaker': 'T',
    'WhiteMage': 'H1', 'Astrologian': 'H1', 'Scholar': 'H2', 'Sage': 'H2',
    'Monk': 'M', 'Dragoon': 'M', 'Ninja': 'M', 'Samurai': 'M', 'Reaper': 'M', 'Viper': 'M',
    'Bard': 'R', 'Machinist': 'R', 'Dancer': 'R',
    'BlackMage': 'C', 'Summoner': 'C', 'RedMage': 'C', 'Pictomancer': 'C',
}
SLOT_ROLE = ['T', 'T', 'H1', 'H2', 'M', 'M', 'R', 'C']


def load(path):
    return json.load(open(path, encoding='utf-8-sig'))


def events(data):
    if isinstance(data, dict):
        return data.get('events', [data])
    return data


def fight(code):
    info = load(os.path.join(D, code + '_info.json'))
    if not info['fight'].get('kill'):
        return None
    deaths_path = os.path.join(D, code + '_deaths.json')
    if not os.path.exists(deaths_path):
        return None
    actors = {a['id']: a for a in info['actors']}
    pa = {a['id'] for a in info['actors'] if a.get('gameID') == PA}
    ev = load(os.path.join(D, code + '_enemy.json'))
    shown = [e['timestamp'] for e in ev if e.get('type') == 'targetabilityupdate' and e.get('targetID') in pa and e.get('targetable') == 1]
    if not shown:
        return None
    t0 = min(shown)
    players = {i for i in info['fight']['friendlyPlayers'] if actors[i]['subType'] in ROLE}
    deaths = [e for e in events(load(deaths_path)) if e.get('type') == 'death' and e.get('targetID') in players and e['timestamp'] >= t0]
    if len(deaths) > 1:
        return None
    hits = [e for e in ev if e.get('type') == 'damage' and e.get('targetID') in pa and 'targetResources' in e]
    max_hp = max(e['targetResources']['maxHitPoints'] for e in hits)
    kill = min((e['timestamp'] for e in hits if e['targetResources']['hitPoints'] == 0), default=info['fight']['endTime'])
    end = (kill - t0) / 1000
    # 全隊：血量的下降（取到目前為止的最低血量）。
    total = []
    low = max_hp
    for e in sorted(hits, key=lambda e: e['timestamp']):
        hp = e['targetResources']['hitPoints']
        if hp < low:
            total.append(((e['timestamp'] - t0) / 1000, (low - hp) / max_hp))
            low = hp
    direct = {i: [] for i in players}
    for e in hits:
        if e.get('sourceID') in players and not e.get('tick'):
            direct[e['sourceID']].append(((e['timestamp'] - t0) / 1000, e['amount'] / max_hp))
    return dict(end=end, total=total, direct={i: (ROLE[actors[i]['subType']], pts) for i, pts in direct.items()}, deaths=len(deaths))


def curve(points, end, length):
    """每秒一格的累計（第 k 格＝零點後 k 秒為止），倒下（end）之後照倒下前 TAIL 秒的速度延續。"""
    points = sorted(points)
    out = []
    acc = 0.0
    j = 0
    for k in range(length):
        while j < len(points) and points[j][0] <= min(k, end):
            acc += points[j][1]
            j += 1
        out.append(acc)
    last = int(math.floor(end))
    if last < length:
        start = max(0, last - TAIL)
        rate = (out[last] - out[start]) / max(1, last - start)
        for k in range(last + 1, length):
            out[k] = out[last] + rate * (k - last)
    return out


codes = sorted(os.path.basename(p)[:-len('_info.json')] for p in glob.glob(os.path.join(D, '*_info.json')))
fights = [f for f in (fight(c) for c in codes) if f]
if not fights:
    sys.exit('沒有符合條件的場次')
LENGTH = int(math.ceil(max(f['end'] for f in fights))) + 60
totals = [curve(f['total'], f['end'], LENGTH) for f in fights]
average_total = [sum(t[k] for t in totals) / len(totals) for k in range(LENGTH)]
cross = next(k for k in range(LENGTH) if average_total[k] >= 1)
by_role = {}
for f in fights:
    for role, pts in f['direct'].values():
        by_role.setdefault(role, []).append(curve(pts, f['end'], LENGTH))
role_avg = {r: [sum(c[k] for c in cs) / len(cs) for k in range(LENGTH)] for r, cs in by_role.items()}

MAX_HP = 7535109   # 〔記錄檔〕與〔FF Logs〕相同
shift = int(round(TARGETABLE_AT))   # 曲線以 1 秒一格；零點差的小數部分（0.30 秒）併入第一格。
n = shift + cross + 2


def phase(values, cap=None):
    out = [0] * n
    for k in range(n):
        tau = k - shift
        if tau < 0:
            continue
        v = values[min(tau, LENGTH - 1)] * MAX_HP
        out[k] = int(round(min(v, cap) if cap is not None else v))
    for k in range(1, n):
        out[k] = max(out[k], out[k - 1])
    return out


total = phase(average_total, cap=MAX_HP)
slots = [phase(role_avg[r]) for r in SLOT_ROLE]
first = next(k for k in range(n) if total[k] > 0)
ends_at = shift + cross
share = sum(s[-1] for s in slots) / total[-1]
print(f'場次 {len(fights)}：倒下 ' + ', '.join(f"{f['end']:.1f}" for f in sorted(fights, key=lambda f: f['end'])) +
      f'；陣亡 ' + ', '.join(str(f['deaths']) for f in fights))
print(f'平均倒下（可選中後）{sum(f["end"] for f in fights) / len(fights):.1f} 秒；平均曲線見底 {cross} 秒＝P4 {ends_at} 秒；直接傷害佔 {share:.3f}')
for r in ('T', 'H1', 'H2', 'M', 'R', 'C'):
    print(f'  {r}: {len(by_role.get(r, []))} 人，到見底為止 {role_avg[r][cross] * 100:.1f}%')


def arr(xs):
    return 'new[] { ' + ', '.join(str(x) for x in xs) + ' }'


with open(OUT, 'w', encoding='utf-8', newline='\r\n') as w:
    w.write('// 這個檔案由 tools/fflogs/gen_tea_p4_damage.py 從 FF Logs 的絕 亞歷山大殲滅戰通關紀錄產生，請不要手動修改數值。\n')
    w.write('namespace Simulant.Content.U5a.Data\n{\n')
    w.write('    internal static partial class TeaDamageData\n    {\n')
    w.write('        /// <summary>\n')
    w.write('        /// 完美亞歷山大（P4）：〔FF Logs〕' + f'{len(fights)} 場通關紀錄（P4 陣亡不超過 1 人）的平均，以首領可選中對齊記錄檔的可選中時間（P4 {TARGETABLE_AT:.2f} 秒）。\n')
    w.write('        /// 使用者的記錄檔那一場在時間切時還剩約 1.3%，照它扣血一定全滅；使用者要求改用過本場次的輸出（繁中服分支，2026-12-19）。\n')
    w.write('        /// 各位置的直接傷害是同職能玩家的平均（坦克、純治療、盾治療、近戰、遠程物理、法系），不是哪一位玩家的實際輸出。\n')
    w.write(f'        /// 各場倒下的時間（可選中後）{min(f["end"] for f in fights):.1f}～{max(f["end"] for f in fights):.1f} 秒；平均曲線在 P4 {ends_at} 秒見底（倒下後的延續是〔推論〕，見產生器的說明）。\n')
    w.write('        /// </summary>\n')
    w.write(f'        internal static readonly TeaDamageTarget PerfectAlexander = new TeaDamageTarget("PerfectAlexander", {MAX_HP}, 581.68, {first:.2f}, {ends_at:.2f},\n')
    w.write('            ' + arr(total) + ',\n            new[]\n            {\n')
    for s in slots:
        w.write('                ' + arr(s) + ',\n')
    w.write('            },\n            "FF Logs 通關紀錄同職能同一段時間的平均");\n    }\n}\n')
print('已寫入', OUT)
