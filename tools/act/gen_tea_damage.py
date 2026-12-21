# 從使用者的 ACT 記錄檔產生 Simulant/Content/U5a/Data/TeaDamageData.cs（絕 亞歷山大殲滅戰依輸出扣血用，繁中服分支，2026-12-16）。
# 用法（在版本庫根目錄）：
#   python -I -X utf8 tools/act/gen_tea_damage.py <ACT 記錄檔> <開打時間 HH:MM:SS.fff> [輸出檔]
# 開打時間是那一場進入戰鬥的時間（260 行），例如使用者 2026-12-15 那份記錄檔的第 6 次開打。輸出檔預設寫到目前資料夾的 TeaDamageData.cs，確認後再複製到上面的位置。
# 記錄檔含其他玩家的名字（act_logs/ 不進版本庫）；這支指令稿只輸出職業編號與數字，不輸出名字與角色編號。
#
# 產生的資料（每 1 秒一格，時間以各階段的零點起算，見 TeaSchedule.cs）：
#   每個首領：血量上限、零點、紀錄裡第一次與最後一次被打的時間、全隊的累計傷害（由首領血量的下降算出，含寵物、持續傷害與極限技）、
#   各小隊位置的累計直接傷害（角色自己的技能與普攻命中）。
#   各職業每個技能直接命中首領一次的平均傷害（所有開打、所有首領），以及職業與位置的平均。
# 小隊位置：MT＝第一次被有生命活水普攻的坦克、ST＝另一位坦克；H1＝白魔／占星、H2＝學者／賢者；DPS 依近戰、遠程、法系，同類依職業編號排序。
# 有生命活水在活水之手出現時血量分一半給它（〔記錄檔〕21.9 秒 2.93M → 1.41M），這一下不算傷害（單次下降超過血量上限 30% 的視為分血）。
import sys, collections, math

if len(sys.argv) < 3:
    sys.exit('用法：gen_tea_damage.py <ACT 記錄檔> <開打時間 HH:MM:SS.fff> [輸出檔]')
LOG, START = sys.argv[1], sys.argv[2]
OUT = sys.argv[3] if len(sys.argv) > 3 else 'TeaDamageData.cs'

def hms(x):
    h, m, s = x.split(':'); h = int(h)
    if h < 12: h += 24   # 跨午夜
    return h * 3600 + int(m) * 60 + float(s)

T0 = hms(START)
# 各首領：鍵、BNpcBase、BNpcName 以外的分辨方式、階段零點（TeaSchedule）、時間範圍（開打後秒數，用來分開 P2 與 P3 的殘暴正義號、巡航驅逐者）。
TARGETS = [
    ('LivingLiquid',     11335, 0.0,    (0, 96)),
    ('BruteJustice',     11340, 96.78,  (96, 278)),
    ('CruiseChaser',     11342, 96.78,  (96, 278)),
    ('AlexanderPrime',   11347, 278.63, (278, 581)),
    ('BruteJusticeP3',   11340, 278.63, (481, 581)),
    ('CruiseChaserP3',   11342, 278.63, (481, 581)),
    # P4 這一場在時間切時還剩約 1.3%：不勾依輸出扣血時照它播放；勾選時改用 tools/fflogs/gen_tea_p4_damage.py 產生的 PerfectAlexander（TeaDamageDataP4.cs，2026-12-19）。
    ('PerfectAlexanderLog', 11349, 581.68, (581, 2000)),
]
BOSS_BASES = {base for _, base, _, _ in TARGETS}
# 只看開打後這麼多秒內的資料（記錄檔裡同一個晚上還有其他開打）。絕 亞歷山大殲滅戰到時間切約 1000 秒。
WINDOW = 1100
TANK = {19, 21, 32, 37}; PURE = {24, 33}; BARRIER = {28, 40}
MELEE = {20, 22, 30, 34, 39, 41}; RANGED = {23, 31, 38}; CASTER = {25, 27, 35, 42}

def decode(flags, value):
    """效果值 AABBCCDD：CC 有 0x40 時為 DD<<16|AA<<8|BB，否則 AA<<8|BB。旗標低位元組 3／5／6 是傷害（一般、格擋、招架）。"""
    try:
        f = int(flags, 16); v = value.rjust(8, '0')
    except ValueError:
        return 0
    if f & 0xFF not in (3, 5, 6):
        return 0
    aa, bb, cc, dd = (int(v[i:i + 2], 16) for i in (0, 2, 4, 6))
    return (dd << 16 | aa << 8 | bb) if cc & 0x40 else (aa << 8 | bb)

job = {}; base_of = {}; hp = collections.defaultdict(list); direct = collections.defaultdict(lambda: collections.defaultdict(list))
first_auto_target = None; acts = collections.defaultdict(lambda: collections.defaultdict(list))
in_pull = False
for line in open(LOG, encoding='utf-8'):
    a = line.rstrip('\n').split('|')
    if len(a) < 4:
        continue
    kind = a[0]
    try:
        t = hms(a[1][11:23]) - T0
    except (ValueError, IndexError):
        continue
    f = a[2:]
    if kind == '03' and len(f) > 8:
        if f[0].startswith('10'):
            try: job[f[0]] = int(f[2], 16)
            except ValueError: pass
        else:
            try: base_of[f[0]] = int(f[8])
            except ValueError: pass
        continue
    if kind in ('21', '22') and len(f) > 23:
        src, action, tgt = f[0], int(f[2], 16), f[4]
        b = base_of.get(tgt)
        if action == 0x4978 and first_auto_target is None and 0 <= t < 30 and tgt in job:
            first_auto_target = tgt
        if src in job and b in BOSS_BASES and -5 <= t <= WINDOW:
            amount = sum(decode(f[6 + 2 * i], f[7 + 2 * i]) for i in range(8))
            if amount > 0 and amount < 9999999:
                acts[job[src]][action].append(amount)
                if 0 <= t:
                    direct[(tgt, b)][src].append((t, amount))
        if b in BOSS_BASES and -5 <= t <= WINDOW and f[22]:
            try: hp[(tgt, b)].append((t, int(f[22]), int(f[23])))
            except ValueError: pass
    elif kind == '39' and len(f) > 3:
        b = base_of.get(f[0])
        if b in BOSS_BASES and -5 <= t <= WINDOW:
            try: hp[(f[0], b)].append((t, int(f[2]), int(f[3])))
            except ValueError: pass

# 小隊位置
present = sorted({src for d in direct.values() for src in d})
jobs = {i: job[i] for i in present}
tanks = [i for i in present if jobs[i] in TANK]
assert first_auto_target in tanks, '找不到 MT（有生命活水的第一下普攻）'
order = [first_auto_target] + [i for i in tanks if i != first_auto_target]
order += sorted([i for i in present if jobs[i] in PURE], key=jobs.get) + sorted([i for i in present if jobs[i] in BARRIER], key=jobs.get)
for group in (MELEE, RANGED, CASTER):
    order += sorted([i for i in present if jobs[i] in group], key=jobs.get)
assert len(order) == 8, f'小隊位置不是 8 人：{len(order)}'
slot_of = {i: s for s, i in enumerate(order)}

def cumulative(points, start, end, zero):
    """把 (時間, 傷害) 累加成每秒一格（第 i 格＝零點後 i 秒為止），從 start 到 end。"""
    n = int(math.ceil(end - zero)) + 1
    out = [0] * n; total = 0; points = sorted(points); k = 0
    for i in range(n):
        while k < len(points) and points[k][0] - zero <= i:
            total += points[k][1]; k += 1
        out[i] = total
    return out

blocks = []
for key, base, zero, (lo, hi) in TARGETS:
    ents = [e for e in hp if e[1] == base and any(lo <= p[0] < hi for p in hp[e])]
    if not ents:
        print('沒有資料：', key); continue
    # 同一種首領同一段時間只會有一隻（可選中的那隻）：取被打最多的那個實體。
    ent = max(ents, key=lambda e: sum(len(direct[e][s]) for s in direct[e]))
    trace = sorted(p for p in hp[ent] if lo <= p[0] < hi)
    max_hp = max(p[2] for p in trace)
    dmg = []; prev = None
    for t, cur, mx in trace:
        if prev is not None and cur < prev:
            drop = prev - cur
            if drop <= 0.3 * max_hp:
                dmg.append((t, drop))
        prev = cur
    hits = [(t, a, s) for s, lst in direct[ent].items() for t, a in lst if lo <= t < hi]
    first = min(t for t, _, _ in hits); last = max(p[0] for p in trace)
    total = cumulative(dmg, first, last, zero)
    slots = [cumulative([(t, a) for t, a, s in hits if slot_of.get(s) == k], first, last, zero) for k in range(8)]
    blocks.append((key, max_hp, zero, first - zero, last - zero, total, slots))
    print(f'{key}: 血量 {max_hp}，零點 {zero}，{first - zero:.1f}～{last - zero:.1f} 秒，紀錄的總傷害 {total[-1]}（{100 * total[-1] / max_hp:.2f}%）')

job_avg = {j: round(sum(sum(v) for v in d.values()) / sum(len(v) for v in d.values())) for j, d in acts.items()}
def arr(xs): return 'new[] { ' + ', '.join(str(x) for x in xs) + ' }'
with open(OUT, 'w', encoding='utf-8') as w:
    w.write('// 這個檔案由 tools/act/gen_tea_damage.py 從使用者 2026-12-15 的繁中服 ACT 記錄檔（第 6 次開打）產生，請不要手動修改數值。\n')
    w.write('using System.Collections.Generic;\n\nnamespace Simulant.Content.U5a.Data\n{\n')
    w.write('    /// <summary>絕 亞歷山大殲滅戰依輸出扣血的資料（繁中服分支新增，2026-12-16）。說明見 TeaDamageShare.cs。P4 完美亞歷山大：PerfectAlexanderLog 是記錄檔那一場（不勾依輸出扣血時用），勾選時用 TeaDamageDataP4.cs（FF Logs，2026-12-19）。</summary>\n')
    w.write('    internal static partial class TeaDamageData\n    {\n')
    w.write('        /// <summary>每一格代表的秒數。第 i 格是階段零點後 i 秒為止的累計傷害。</summary>\n        internal const int BucketSeconds = 1;\n')
    w.write('        /// <summary>記錄檔那一場的職業，依小隊位置（MT、ST、H1、H2、D1、D2、D3、D4）。</summary>\n')
    w.write('        internal static readonly uint[] SlotJob = new uint[] { ' + ', '.join(str(jobs[i]) for i in order) + ' };\n\n')
    for key, max_hp, zero, first, last, total, slots in blocks:
        w.write(f'        internal static readonly TeaDamageTarget {key} = new TeaDamageTarget("{key}", {max_hp}, {zero}, {first:.2f}, {last:.2f},\n')
        w.write('            ' + arr(total) + ',\n            new[]\n            {\n')
        for s in slots:
            w.write('                ' + arr(s) + ',\n')
        w.write('            });\n\n')
    w.write('        /// <summary>各職業每個技能直接命中首領一次的平均傷害（所有開打、所有首領），索引為職業編號、技能編號。</summary>\n')
    w.write('        internal static readonly Dictionary<uint, Dictionary<uint, int>> ActionDamage = new Dictionary<uint, Dictionary<uint, int>>\n        {\n')
    for j in sorted(acts):
        items = ', '.join(f'[{a}] = {round(sum(v) / len(v))}' for a, v in sorted(acts[j].items()) if len(v) >= 3)
        w.write(f'            [{j}] = new Dictionary<uint, int> {{ {items} }},\n')
    w.write('        };\n\n')
    w.write('        /// <summary>各職業直接命中一次的平均傷害（技能不在 ActionDamage 時用）。</summary>\n')
    w.write('        internal static readonly Dictionary<uint, int> JobAverage = new Dictionary<uint, int>\n        {\n')
    for j in sorted(job_avg):
        w.write(f'            [{j}] = {job_avg[j]},\n')
    w.write('        };\n    }\n}\n')
print('已寫入', OUT)
