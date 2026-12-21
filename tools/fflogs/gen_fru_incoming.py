# 從 tools/fflogs/fetch.ps1 抓回來的絕 光暗未來殲滅戰通關紀錄產生 Simulant/Content/U7a/Data/FruIncomingData.cs（繁中服分支，2026-12-15，首領傷害 P1；
# 同日延伸成 P1～P5 的階段表）。
# 用法：在版本庫根目錄執行 python -I -X utf8 tools/fflogs/gen_fru_incoming.py [資料夾 [主要紀錄的報告代碼]]
#   沒給代碼時讀 fflogs_data/main_report.txt（這個檔案和資料夾都不進版本庫）。結果寫到 fflogs_data/FruIncomingData.cs，確認後複製到上面的位置。
#   驗證結果印在畫面上（stderr），不寫進資料檔。stderr 不印報告代碼，各場用 log0～log8（照檔名排序）。
# 紀錄：資料夾裡 encounterID 1079（絕 光暗未來殲滅戰）的全部紀錄（目前 9 場）；「參考那一場」＝主要紀錄（依輸出扣血用的同一場）。
# 職業依技能名稱判斷（SIG／ROLE，同 gen_fru_damage.py），MT 是 P1 第一次普攻（0x9CB4）的對象。
#
# 階段表（PHASES；2026-12-15，零點同 gen_fru_damage.py 與 docs/開發說明/08-首領時間軸對照.md）：
#   P1 零點＝樂園絕技（0x9CDA／0x9CDB）開始讀條 − 31.11；結束＝P1 首領（17819）倒下。
#   P2 零點＝四劍斬第一擊（0x9CFF）開始讀條 − 10.3；結束＝P3 零點。主要首領＝0x9CFF 的施放者（從紀錄查，9 場都是 17823）。
#   P3 零點＝融合（0x9D22）的 cast；結束＝P4 零點。主要首領＝暗之巫女 17831。
#   P4 零點＝冰巫女（17833）第一次可以選中；結束＝P5 零點。主要首領＝冰巫女 17833，第二個首領＝暗之巫女 17835。
#   P5 零點＝潘多拉（17839）第一次可以選中；結束＝潘多拉倒下（紀錄裡沒有潘多拉的 death 事件時用戰鬥結束時間〔FF Logs：9 場都沒有〕）。
#   P1 的結束（首領倒下）比 P2 零點晚約 1.9 秒〔FF Logs〕：兩個範圍重疊。事件算在第一個包含它的階段（P1 優先），
#   所以 P1 和以前完全相同；P2 的計畫仍從 P2 零點起算（全程時，P1 在模擬切到 P2 時還沒放的計畫不再放，見開發說明 09）。
#   每一場都算各階段零點，紀錄的時間一律以該階段零點起算。
#
# 規則：
# - 招式：每個階段取 9 場裡「非隊員來源、打到隊員、非持續傷害、在該階段範圍內」的 damage 的技能編號，至少 2 場出現的才收；
#   P1 固定用 P1_ABILITIES（自動挑出的清單不同時印出差異，仍用 P1_ABILITIES；差異：40124 只有 1 場有）。
#   普攻：清單裡 FF Logs 名稱是 Attack（日文紀錄是「攻撃」）的招式，另加 EXTRA_AUTOS〔FF Logs〕。普攻不算出招。
# - 招式傷害：全場（P1～P5）的 damage 事件，來源不是隊員、目標是隊員、unmitigatedAmount > 0，只收各階段的招式與出血。
#   依目標的職能分成坦克和非坦克，取「未減傷 ÷ 目標血量上限」的中位數。某一欄沒有樣本時，用另一欄乘上
#   「兩欄都有樣本的招式的平均比例」，資料檔註解標〔推論〕。這個比例只用 P1 的招式算（2.406），P1 的資料才會和延伸前相同；
#   全場的招式算出來的比例印在 stderr 供參考〔自訂〕。
# - 物理或魔法：每一招在所有樣本上分別用兩種假設，算減傷表相乘的倍率和紀錄的 multiplier 的平均誤差，取誤差小的；
#   兩種相同時（沒有物理、魔法減傷值不同的狀態的樣本）用魔法，標〔推論〕。
#   狀態從 applybuff／applydebuff／removebuff／removedebuff 追蹤（開場的 combatantinfo auras 當作已有的狀態），
#   以傷害的 calculateddamage（同 packetID、同目標）的時間取當下的狀態，因為減傷在讀條結算時就決定了；沒有時用 damage 的時間。
#   首領身上的狀態＝該階段主要首領身上的（P1 是 17819）；場地技能由看不見的輔助角色發出，紀錄的倍率大多仍然套用首領身上的雪仇等。
#   P4 有兩個首領：來源是暗之巫女（17835）本身、或名稱和暗之巫女相同的輔助角色（紀錄裡輔助角色用首領的名字）時，用暗之巫女身上的；
#   其他用冰巫女（17833）身上的〔自訂〕。P4 每一招另外印「用冰巫女／暗之巫女／都不算」三種的誤差，給接上模擬時判斷。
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
#   P2～P5 的驗證比例分階段印在 stderr，結果寫在 docs/開發說明/09-首領傷害與減傷.md 的〈階段表〉。
# - 護盾量（2026-12-15 控制者裁定，取代原本的「÷ 目標血量上限取最大值」）：absorbed 事件的 abilityGameID − 1000000 是護盾狀態。
#   每一次施放（apply 或 refresh 到 remove 為一次）被吸收的總量；只取「被打破」（remove 和最後一次 absorbed 同一時間）的那幾次，
#   9 場、坦克與非坦克合併，取中位數。單位是紀錄的血量（絕對值）〔FF Logs〕。執行時再乘上 HpScale（目標血量上限 ÷ MaxHp[位置]）。
#   原因：大多數護盾的量取決於施放者的威力，不是目標的血量上限（例如神祝祷：坦克 0.16 × 23.6 萬 ≈ 3.8 萬，非坦克 0.27 × 14.5 萬 ≈ 3.9 萬，
#   絕對值一致）。2026-12-15 使用者回報假隊友不夠痛：原本取全部樣本的第 90 百分位數，抓到的是暴擊、加成過的大盾
#   （均衡預後 p90 36,295，被打破那幾次的中位數約 2.3 萬），改成被打破那幾次的中位數。
#   參考那一場的計畫另外記每一次的實際大小（各階段 Statuses 的 Shield；被打破才知道，否則 0＝用這裡的中位數）。
#   限制〔推論〕：至黑之夜（目標血量 25%）這類依目標血量的護盾，坦克與非坦克合併後會介於兩者之間。
# - 假隊友計畫（參考那一場，每個階段各自做，0 ≤ 階段時間 < 該階段結束；P1 另外收零點前的事件，時間算 0）：
#   Statuses：隊員施放、狀態在減傷表或護盾表裡的 apply／refresh（開場已有的 auras 當作 0 秒施放，只屬於 P1）。秒數用配對的 remove 算；
#   護盾用事件的 duration（remove 可能是被吸收完，不是到期）；開場已有的護盾用同一場這個狀態最長的 duration〔推論〕。
#   目標是該階段主要首領時 Target＝−1，P4 的暗之巫女（17835）＝−2，其他非隊員目標不收。
#   P2～P5：零點前施放、零點時還在的狀態放在 0 秒（剩下的秒數與護盾量，見 build_phase）。
#   出招清單的間隔每個階段不同（HIT_GAP，見 phase_gaps）；易傷見 VULN。
#   Buster（只有 P1）：兩次連鎖爆印銘刻（0x9CE8）命中前 12 秒到命中之間，目標是被打的坦克的單體狀態，分別標 1、2。同一施放者、同一狀態在 ±0.5 秒內
#   也給了其他隊員的（節制、策動這類全隊技能）算一般的，不標（控制者裁定，2026-12-15）。
#   Casts：隊員的 cast，技能名稱和同一階段 Statuses 某個狀態名稱、或 Heals 某個非持續治療的技能名稱相同。
#   Heals：heal 事件，目標是隊員；Amount＝amount＋overheal。來源是隊員時 Source＝位置；其他非隊員 −1。
#   FF Logs 的 Combined HoTs 是同一時間、同一目標各個持續回復每一跳的加總，和個別的持續回復重複（同 Combined DoTs），不收。
#   自然回復（Regeneration，來源是本人）也收。
# - 出血（只有 P1）：每次光焰圓光（0x9CEA）命中後，同一個目標的出血（0xF4DC7）每一跳相對命中的秒數，取最常見的跳數，9 場中位數。
#   紀錄裡同時有一份 Combined DoTs（0x7A120），扣血量和出血相同，是重複的，不算。
# - 其他持續傷害：每個階段把首領方的持續傷害（出血與 Combined DoTs 以外）依招式印在 stderr，只報告，不做（2026-12-15 計畫）。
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
# 階段表（見檔頭）。main＝主要首領（計畫的 Target −1）；P2 的 main 從紀錄查（0x9CFF 的施放者），先放 None。second＝第二個首領（Target −2）。
P2_START=0x9CFF; P3_START=0x9D22; P4_BOSS=17833; P4_SECOND=17835; P5_BOSS=17839
PHASES={1:dict(main=P1_BOSS,second=None,label='絕命戰士'),2:dict(main=None,second=None,label='冰巫女'),
 3:dict(main=17831,second=None,label='暗之巫女'),4:dict(main=P4_BOSS,second=P4_SECOND,label='冰巫女與暗之巫女'),5:dict(main=P5_BOSS,second=None,label='潘多拉')}
# 普攻的名稱（英文、日文紀錄）。P4 的 40178 是巨龍（17834）的普攻，名稱也是 Attack，一起當普攻〔FF Logs〕。
AUTO_NAMES={'attack','攻撃'}
# 名稱不是 Attack 的普攻：P5 潘多拉放 0x9CB2，約 0.7 秒後由輔助角色對仇恨前兩名結算 0x9CB3（40115，FF Logs 名稱 unknown_9cb3）
# 〔FF Logs〕，見 docs/開發說明/08-首領時間軸對照.md 的 P5。
EXTRA_AUTOS={5:{0x9CB3}}
# P2～P5 招式的繁中名稱（資料檔註解用）：照 tools/fflogs/align_fru.py 的 NAMES_LATE 與 U7a/Enums.cs（簡中轉繁中〔推論〕，未和繁中客戶端逐一核對）。
# 沒列的寫 FF Logs 的英文名稱。程式以技能編號對應，不看名稱。
NAMES={40176:'普攻（P2）',40185:'閃光護甲',40188:'光之海嘯（失控扇形）',40191:'四劍斬第一擊',40192:'四劍斬第二擊',40197:'鑽石星塵',
 40199:'冰石',40206:'光之海嘯（扇形）',40207:'天降一擊',40209:'罪神聖（分攤）',40211:'神聖射線（結算）',40212:'光之失控',40213:'侵蝕光',
 40217:'光爆',40218:'光流侵蝕',40222:'強放逐（分攤）',40223:'分裂強放逐',40333:'絕對零度',
 40182:'至黑之舞（死刑）',40183:'至黑之舞（跳躍）',40226:'融合',40235:'罪熔毀（初始）',40264:'普攻（P3）',40266:'時間壓縮·絕',
 40271:'黑暗狂水（分攤）',40274:'暗炎噴發（結算）',40276:'黑暗爆炎',40277:'黑暗神聖',40278:'暗影之眼',40282:'脈衝星震波',
 40287:'破盾一擊（結算）',40289:'碎靈一擊（結算）',40290:'黑色光環',40335:'記憶終結（全體）',
 40174:'忘卻的此岸',40177:'普攻（P4）',40178:'普攻（P4 巨龍）',40190:'光之波動（引導）',40239:'光與暗的龍詩（光）',40241:'聖龍吐息',
 40248:'死亡輪迴（光結算）',40250:'無盡頓悟（光結算）',40280:'黑暗暴風',40281:'寂滅',40284:'真夜舞蹈（最遠）',40285:'真夜舞蹈（最近）',
 40298:'時間結晶（暗）',40303:'死亡輪迴（暗結算）',40332:'神聖之翼（擊退）',
 39879:'光與暗的孤翼（遠連線）',39880:'光與暗的孤翼（近連線）',40115:'普攻（P5 結算）',40306:'光塵之劍',40311:'死亡輪迴（分攤1）',
 40312:'死亡輪迴（分攤2）',40314:'光與暗的孤翼（光扇形）',40315:'光與暗的孤翼（暗扇形）',40317:'光之波濤（直線）',40318:'暗之波濤（直線）',
 40320:'爆炸（塔）',40326:'潘多拉魔盒'}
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
# 易傷（2026-12-15 控制者裁定）：減傷表裡用負的比例（−1.00＝傷害 ×2；IncomingMath 照樣乘 1 − 比例）。
# 這裡只列狀態與受影響的類型（照狀態名稱 Physical Vulnerability Up），數值由紀錄算（見 VULN 的計算）：
#   受影響的類型＝「該類型的招式、或物理魔法分辨不出來的招式」帶著這個狀態被打時，紀錄倍率 ÷ 不算易傷的預測倍率的中位數；
#   另一個類型有分辨得出來的招式的樣本時同樣算，沒有時當作不影響〔推論：2940 的紀錄裡魔法招式都不受影響〕。和 1 差不到 0.03 的當作 0。
# 只收「先前另一下留下」的易傷：同一下自己附加的（附加時間和這一下的結算時間差 VULN_SAME 毫秒以內，例如暴風破每一下都給物理易傷）
# 不算在這一下的狀態裡〔FF Logs：P1 暴風破 72 筆帶著自己給的 2940，倍率都是 1.0〕。
# 其他名稱有 Vulnerability／Resistance Down 的狀態（2941 魔法易傷、3323、4164、4383 等）紀錄裡倍率都是 1.0（不影響這些招式），不收。
VULN={4162:('Physical','物理易傷（P2 四劍斬第一擊給坦克，15 秒）'),2940:('Physical','物理易傷')}
VULN_SAME=50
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
        self.name={a['id']:a.get('name') for a in info['masterData']['actors']}
        us=[e for e in ev if e['type']=='begincast' and e.get('abilityGameID') in (0x9CDA,0x9CDB)][0]['timestamp']
        self.p1=(us-self.t0)/1000-31.11
        self.end=[self.T(e) for e in ev if e['type']=='death' and self.gid.get(e.get('targetID'))==P1_BOSS][0]
        self.boss={a['id'] for a in info['masterData']['actors'] if a['gameID']==P1_BOSS}
        # 各階段零點（戰鬥開始起算的秒數）與長度（見檔頭的階段表）
        F=lambda e:(e['timestamp']-self.t0)/1000
        s2=[e for e in ev if e['type']=='begincast' and e.get('abilityGameID')==P2_START][0]
        self.p2boss=self.gid.get(s2['sourceID'])
        z3=[F(e) for e in ev if e['type']=='cast' and e.get('abilityGameID')==P3_START][0]
        z4=[F(e) for e in ev if e['type']=='targetabilityupdate' and self.gid.get(e.get('sourceID'))==P4_BOSS and e.get('targetable')==1][0]
        z5=[F(e) for e in ev if e['type']=='targetabilityupdate' and self.gid.get(e.get('sourceID'))==P5_BOSS and e.get('targetable')==1][0]
        d5=[F(e) for e in ev if e['type']=='death' and self.gid.get(e.get('targetID'))==P5_BOSS]
        self.p5death=bool(d5)
        e5=d5[0] if d5 else (info['fight']['endTime']-self.t0)/1000
        self.zero={1:self.p1,2:F(s2)-10.3,3:z3,4:z4,5:z5}
        self.span={1:self.end,2:z3-self.zero[2],3:z4-z3,4:z5-z4,5:e5-z5}
        self.mains={1:P1_BOSS,2:self.p2boss,3:PHASES[3]['main'],4:P4_BOSS,5:P5_BOSS}
        acts=info['masterData']['actors']
        self.bossids={ph:({a['id'] for a in acts if a['gameID']==self.mains[ph]},
                          {a['id'] for a in acts if PHASES[ph]['second'] and a['gameID']==PHASES[ph]['second']}) for ph in PHASES}
        # 第二個首領（P4 暗之巫女）在這一場的名稱：輔助角色用首領的名字，用來分辨來源屬於哪一個首領
        self.secname={ph:{self.name[i] for i in self.bossids[ph][1]} for ph in PHASES}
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
    def Tz(self,e,ph,ts=None):
        """階段時間：該階段零點起算的秒數（P1 和 T 相同）。"""
        return ((e['timestamp'] if ts is None else ts)-self.t0)/1000-self.zero[ph]
    def phase_of(self,e,ts=None):
        """事件屬於哪一個階段（第一個包含它的，P1 優先；都不包含時 None）。"""
        for ph in PHASES:
            if 0<=self.Tz(e,ph,ts)<self.span[ph]: return ph
        return None
    def second_of(self,src,ph):
        """傷害來源屬於第二個首領（P4 暗之巫女）：首領本身，或名稱相同的輔助角色（不是主要首領本身）。"""
        if not PHASES[ph]['second']: return False
        g=self.gid.get(src)
        return g==PHASES[ph]['second'] or (g!=self.mains[ph] and self.name.get(src) in self.secname[ph])
    def caster(self,src,ph):
        """stderr 用的施放者標記：遊戲裡的 gameID；輔助角色（紀錄的 gameID 很大）用名稱相同的首領標成「輔助→gameID」。"""
        g=self.gid.get(src)
        if g is None: return '環境'
        if g<1000000: return str(g)
        for i in self.bossids[ph][0]|self.bossids[ph][1]:
            if self.name.get(i)==self.name.get(src): return '輔助→%d'%self.gid[i]
        return '輔助：%s'%self.name.get(src)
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
        """P1～P5 的首領傷害事件（含被護盾整個吸收、沒有 unmitigatedAmount 的），附上結算時目標與首領身上的狀態。
        回傳 (事件, 目標的狀態, 首領的狀態, 階段, 主要首領的狀態, 第二個首領的狀態)；首領的狀態＝來源屬於第二個首領時用第二個的，否則主要首領的。"""
        act=collections.defaultdict(set)  # 對象 → {(狀態, 施放者)}
        for e in self.ev:
            if e['type']=='combatantinfo':
                for a in e.get('auras',[]): act[e['sourceID']].add((a['ability']-1000000,a['source']))
        # 以時間排序的狀態事件，用來在結算時間點重建狀態
        stev=[e for e in self.ev if e['type'] in ('applybuff','applydebuff','removebuff','removedebuff')]
        out=[]; i=0
        vt={}  # 易傷：(對象, 狀態, 施放者) → 附加的時間，用來排除同一下自己附加的
        dmg=[]; phs=[]
        for e in self.ev:
            if e['type']=='damage' and e.get('targetID') in self.js and e.get('sourceID') not in self.js and e.get('abilityGameID')!=COMBINED_DOTS:
                ph=self.phase_of(e)
                if ph: dmg.append(e); phs.append(ph)
        snaps=sorted(((self.calc.get((e.get('packetID'),e['targetID']),e['timestamp']) if not e.get('tick') else e['timestamp']),k) for k,e in enumerate(dmg))
        res=[None]*len(dmg)
        glory={}  # 目標 → 最近一次光焰圓光結算時的狀態；出血的減傷在附加時就決定了（紀錄驗證）
        for ts,k in snaps:
            while i<len(stev) and stev[i]['timestamp']<=ts:
                s=stev[i]; sid=s['abilityGameID']-1000000
                if s['type'] in ('applybuff','applydebuff'):
                    act[s['targetID']].add((sid,s.get('sourceID')))
                    if sid in VULN: vt[(s['targetID'],sid,s.get('sourceID'))]=s['timestamp']
                else: act[s['targetID']]={x for x in act[s['targetID']] if not (x[0]==sid and x[1]==s.get('sourceID'))}
                i+=1
            e=dmg[k]; ph=phs[k]; mains,secs=self.bossids[ph]
            bm=frozenset(x[0] for b in mains for x in act[b]); bs=frozenset(x[0] for b in secs for x in act[b])
            t=e['targetID']
            tset=frozenset(x[0] for x in act[t] if not (x[0] in VULN and ts-vt.get((t,x[0],x[1]),-1e18)<VULN_SAME))
            snap=(tset,bs if self.second_of(e.get('sourceID'),ph) else bm)
            if e['abilityGameID']==GLORY: glory[e['targetID']]=snap
            if e['abilityGameID']==BLEED and e['targetID'] in glory: snap=glory[e['targetID']]
            res[k]=(e,)+snap+(ph,bm,bs)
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
# P2 的主要首領：四劍斬第一擊（0x9CFF）的施放者〔FF Logs〕
_p2=sorted({L.p2boss for L in LOGS})
assert len(_p2)==1, _p2
PHASES[2]['main']=_p2[0]
print('// P2 主要首領 gameID（0x9CFF 開始讀條的施放者）：%d（%d 場相同）'%(_p2[0],len(LOGS)),file=sys.stderr)
for k,L in enumerate(LOGS):
    print('// 零點 log%d%s：%s；P5 結束＝%s'%(k,'（參考）' if L.code==CODE else '',
        '　'.join('P%d %.2f～%.2f（%.2f 秒）'%(ph,L.zero[ph],L.zero[ph]+L.span[ph],L.span[ph]) for ph in PHASES),
        '潘多拉倒下' if L.p5death else '戰鬥結束（沒有潘多拉的 death 事件）'),file=sys.stderr)
    print('//   P1 結束比 P2 零點晚 %.2f 秒（重疊，P1 優先）'%(L.zero[1]+L.span[1]-L.zero[2]),file=sys.stderr)
def aname(a):
    """stderr 與資料檔註解用的招式名稱：P1_NAMES、NAMES，都沒有時用 FF Logs 的名稱。"""
    if a in P1_NAMES: return P1_NAMES[a]
    if a in NAMES: return NAMES[a]
    for X in LOGS:
        if X.ab.get(a): return X.ab[a]
    return str(a)
# 各階段的招式：非隊員來源、打到隊員、非持續傷害、在該階段範圍內，至少 2 場出現的
PH_SEEN=collections.defaultdict(lambda:collections.defaultdict(set)); PH_CNT=collections.defaultdict(collections.Counter)
PH_CASTER=collections.defaultdict(lambda:collections.defaultdict(collections.Counter))
TICK=collections.defaultdict(lambda:collections.defaultdict(list)); TICK_LOGS=collections.defaultdict(lambda:collections.defaultdict(set))
TICK_BY_LOG=collections.defaultdict(list)
for k,L in enumerate(LOGS):
    for e in L.ev:
        if e['type']!='damage' or e.get('targetID') not in L.js or e.get('sourceID') in L.js: continue
        ph=L.phase_of(e)
        if not ph: continue
        a=e.get('abilityGameID')
        if e.get('tick'):
            if a not in (BLEED,COMBINED_DOTS): TICK[ph][a].append(e); TICK_LOGS[ph][a].add(k); TICK_BY_LOG[k].append(e)
            continue
        PH_SEEN[ph][a].add(k); PH_CNT[ph][a]+=1; PH_CASTER[ph][a][L.caster(e.get('sourceID'),ph)]+=1
PH_ABIL={ph:sorted(a for a,ks in PH_SEEN[ph].items() if len(ks)>=2) for ph in PHASES}
_auto1=set(PH_ABIL[1])
if _auto1!=set(P1_ABILITIES):
    print('// P1 自動挑出的招式和 P1_ABILITIES 不同（仍用 P1_ABILITIES）：只在 P1_ABILITIES %s；只在自動清單 %s'%(
        sorted(set(P1_ABILITIES)-_auto1),sorted(_auto1-set(P1_ABILITIES))),file=sys.stderr)
PH_ABIL[1]=list(P1_ABILITIES)
def logs_name(a):
    """FF Logs 名稱表裡的名稱（第一場有的；有些紀錄是日文）。"""
    return next((X.ab[a] for X in LOGS if X.ab.get(a)),'')
AUTOS={ph:sorted({a for a in PH_ABIL[ph] if logs_name(a).lower() in AUTO_NAMES}|(EXTRA_AUTOS.get(ph,set())&set(PH_ABIL[ph]))) for ph in PHASES}
assert 40116 in AUTOS[1], AUTOS[1]
for ph in PHASES:
    print('// ===== P%d（%s）招式 %d 個，普攻 %s'%(ph,PHASES[ph]['label'],len(PH_ABIL[ph]),' '.join('%d'%a for a in AUTOS[ph])),file=sys.stderr)
    for a in PH_ABIL[ph]:
        print('//   %7d %-20s %d 場 %4d 下 施放者 %s%s'%(a,aname(a),len(PH_SEEN[ph][a]),PH_CNT[ph][a],
            '、'.join('%s×%d'%kv for kv in PH_CASTER[ph][a].most_common()),'（普攻）' if a in AUTOS[ph] else ''),file=sys.stderr)
    # 持續傷害：只報告，不做
    if TICK[ph]:
        for a,es in sorted(TICK[ph].items()):
            un=[e.get('unmitigatedAmount',0) for e in es]; am=[e.get('amount',0)+e.get('absorbed',0) for e in es]
            hp=[e.get('amount',0)/e['targetResources']['maxHitPoints'] for e in es if e.get('targetResources')]
            print('//   持續傷害 %7d %-20s %d 場 %4d 跳，平均扣血（含吸收）%.0f、平均未減傷 %.0f、平均扣血÷血量上限 %.4f'%(a,aname(a),len(TICK_LOGS[ph][a]),len(es),
                sum(am)/len(am),sum(un)/len(un),sum(hp)/max(1,len(hp))),file=sys.stderr)
            for k in sorted(TICK_LOGS[ph][a]):
                L=LOGS[k]; mine=[e for e in es if e in TICK_BY_LOG[k]]
                tgt=collections.Counter(e['targetID'] for e in mine)
                print('//     log%d：%d 跳，%d 人，階段時間 %.1f～%.1f'%(k,len(mine),len(tgt),min(L.Tz(e,ph) for e in mine),max(L.Tz(e,ph) for e in mine)),file=sys.stderr)
    else: print('//   持續傷害：沒有（出血與 Combined DoTs 以外）',file=sys.stderr)
WANT=set(a for ph in PHASES for a in PH_ABIL[ph])|{BLEED}
P1_WANT=set(P1_ABILITIES)|{BLEED}
samples=[]  # (log, e, 目標狀態, 首領狀態, 階段, 主要首領狀態, 第二個首領狀態)
for L in LOGS:
    for e,tst,bst,ph,bm,bs in L.hits():
        if e['abilityGameID'] in WANT and e.get('unmitigatedAmount',0)>0: samples.append((L,e,tst,bst,ph,bm,bs))
# 招式傷害
ratio=collections.defaultdict(lambda:{'T':[],'N':[]})
for L,e,tst,bst,ph,bm,bs in samples:
    ratio[e['abilityGameID']]['T' if L.tank(e['targetID']) else 'N'].append(e['unmitigatedAmount']/e['targetResources']['maxHitPoints'])
# 坦克與非坦克的比例只用 P1 的招式（見檔頭）；全場的印出來參考
both=[statistics.median(r['N'])/statistics.median(r['T']) for a,r in ratio.items() if a in P1_WANT and r['N'] and r['T']]
NT_RATIO=sum(both)/len(both)
_all=[statistics.median(r['N'])/statistics.median(r['T']) for r in ratio.values() if r['N'] and r['T']]
print('// 非坦克÷坦克的比例：P1 的招式 %.3f（用這個）；全場 %.3f（%d 招，參考）'%(NT_RATIO,sum(_all)/len(_all),len(_all)),file=sys.stderr)
ABIL={}
for a in sorted(WANT):
    r=ratio.get(a)
    if not r: print('// WARNING ability %d has no samples'%a,file=sys.stderr); continue
    n=statistics.median(r['N']) if r['N'] else None; t=statistics.median(r['T']) if r['T'] else None
    note=[]
    if n is None: n=t*NT_RATIO; note.append('非坦克〔推論〕＝坦克 × %.3f'%NT_RATIO)
    if t is None: t=n/NT_RATIO; note.append('坦克〔推論〕＝非坦克 ÷ %.3f'%NT_RATIO)
    ABIL[a]=dict(n=n,t=t,kind=None,ignore=False,note=note,base=list(note),guess=False,cn=len(r['N']),ct=len(r['T']),tp=None)
# 坦克單獨吃與和隊員一起吃分開算（2026-12-15 使用者回報：P4 死亡輪迴假 ST 和六人分攤卻吃 0.69 倍血量）。
# 同一招在 0.3 秒內的傷害算同一次；這一次只有坦克時比例 × 坦克人數（換成一人單吃的量，兩位坦克一起吃時約一半），有隊員時照原值。
# 兩邊各至少 5 筆、中位數差 1.5 倍以上才分開：坦克＝單獨吃的量，TankWithParty＝和隊員一起吃的量〔FF Logs〕。目前只有死亡輪迴（光、暗結算）。
_byhit=collections.defaultdict(list)
for L,e,tst,bst,ph,bm,bs in samples: _byhit[(id(L),e['abilityGameID'])].append((L,e))
_alone=collections.defaultdict(list); _withp=collections.defaultdict(list)
for (_,a),xs in _byhit.items():
    xs.sort(key=lambda x:x[1]['timestamp']); cl=[]
    for x in xs:
        if cl and x[1]['timestamp']-cl[-1][-1][1]['timestamp']<300: cl[-1].append(x)
        else: cl.append([x])
    for c in cl:
        tanks=[e for L,e in c if L.tank(e['targetID'])]
        party=len(tanks)<len(c)
        for e in tanks:
            v=e['unmitigatedAmount']/e['targetResources']['maxHitPoints']
            (_withp if party else _alone)[a].append(v if party else v*len(tanks))
for a,A in ABIL.items():
    # 兩邊都要至少 5 筆：神聖之翼（40332）單獨只有 1 筆（只是剛好只打到坦克，不是分攤），不分開。
    if len(_alone[a])>=5 and len(_withp[a])>=5:
        ma,mw=statistics.median(_alone[a]),statistics.median(_withp[a])
        if max(ma,mw)/max(1e-9,min(ma,mw))>1.5:
            A['t']=ma; A['tp']=mw
            A['base'].append('坦克單獨吃 %d 筆（兩位坦克一起吃時 × 人數）、和隊員一起吃 %d 筆（%.4f）分開算'%(len(_alone[a]),len(_withp[a]),mw))
            A['note']=list(A['base'])
# 真夜舞蹈（最近）40285（2026-12-16）：九場紀錄都是同一個坦克開無敵連吃兩下，身上帶著第一下的物理受傷加重（2940），
# unmitigatedAmount 約是血量上限的 37 倍，不是這一招本來的傷害（使用者回報選「MT → ST」時 ST 吃到 860 萬）。
# 坦克欄改用另外查的〔FF Logs〕通關排行（encounter 1079，fightRankings 前兩頁）96 場裡由另一個坦克吃第二下、
# 身上沒有受傷加重的 6 筆：未減傷 ÷ 血量上限 1.075～1.344，中位數 1.2158（同期第一下 76 筆的中位數 1.1794）。
# 同一個坦克再吃時由減傷表的 2940 加重。非坦克照一般規則由坦克欄推得〔推論〕。
DANCE_SECOND,DANCE_SECOND_TANK,DANCE_SECOND_N=40285,1.2158,6
if DANCE_SECOND in ABIL:
    A=ABIL[DANCE_SECOND]
    A['t']=DANCE_SECOND_TANK; A['n']=DANCE_SECOND_TANK*NT_RATIO; A['ct']=DANCE_SECOND_N; A['cn']=0
    A['base']=['坦克〔FF Logs〕＝通關排行 96 場裡換手吃第二下（沒有受傷加重）的中位數，九場紀錄都帶著受傷加重不能用',
               '非坦克〔推論〕＝坦克 × %.3f'%NT_RATIO]
    A['note']=list(A['base'])
# 物理或魔法，以及首領身上的減傷算不算：四種組合取平均誤差最小的。
# 首領身上的減傷（雪仇、牽制、昏亂、武裝解除）預設算；不算的誤差要小 0.005 以上才改成不算〔FF Logs〕。
# 紀錄：罪壤斷那一段的罪火（40142）、弓形衝波（40143）、罪烈焰（40156）由另外的輔助角色發出，首領身上的雪仇等不會減輕。
def err_of(xs,kind,ignore):
    return sum(abs(predict(kind,tst,frozenset() if ignore else bst)-e['multiplier']) for e,tst,bst in xs)/max(1,len(xs))
def decide_kinds(verbose):
    for a,A in ABIL.items():
        xs=[(e,tst,bst) for L,e,tst,bst,ph,bm,bs in samples if e['abilityGameID']==a and 'multiplier' in e]
        err={(k,f):err_of(xs,k,f) for k in ('Physical','Magical') for f in (False,True)}
        best=lambda f: min(err[('Magical',f)],err[('Physical',f)])
        A['ignore']=best(True)<best(False)-0.005
        f=A['ignore']; A['note']=list(A['base'])
        A['guess']=abs(err[('Physical',f)]-err[('Magical',f)])<1e-12
        if A['guess']:
            A['kind']='Magical'; A['note'].append('物理或魔法〔推論〕：沒有能分辨的樣本，用魔法')
        else:
            A['kind']='Physical' if err[('Physical',f)]<err[('Magical',f)] else 'Magical'
        if verbose:
            print('// kind %7d %-9s ignoreBoss=%-5s phys %.4f mag %.4f (boss ignored: phys %.4f mag %.4f) n=%d'%(
                a,A['kind'],f,err[('Physical',False)],err[('Magical',False)],err[('Physical',True)],err[('Magical',True)],len(xs)),file=sys.stderr)
# 第一次：減傷表還沒有易傷，先決定各招的物理或魔法（易傷的數值要用）
decide_kinds(False)
# 易傷的數值（見 VULN 的說明）
def _pred_wo(e,tst,bst,kind):
    A=ABIL[e['abilityGameID']]
    return predict(kind,tst-set(VULN),frozenset() if A['ignore'] else bst)
P1_BEFORE=[(predict('Physical',tst,bst),predict('Magical',tst,bst)) for L,e,tst,bst,ph,bm,bs in samples if ph==1]
for sid,(typ,name) in VULN.items():
    other='Magical' if typ=='Physical' else 'Physical'
    hit=[(e,tst,bst) for L,e,tst,bst,ph,bm,bs in samples if sid in tst and 'multiplier' in e and e['abilityGameID'] in ABIL]
    aff=[e['multiplier']/_pred_wo(e,tst,bst,typ) for e,tst,bst in hit if (ABIL[e['abilityGameID']]['kind']==typ or ABIL[e['abilityGameID']]['guess']) and _pred_wo(e,tst,bst,typ)>0]
    oth=[e['multiplier']/_pred_wo(e,tst,bst,other) for e,tst,bst in hit if ABIL[e['abilityGameID']]['kind']==other and not ABIL[e['abilityGameID']]['guess'] and _pred_wo(e,tst,bst,other)>0]
    pct={}
    for k,xs in ((typ,aff),(other,oth)):
        f=statistics.median(xs) if xs else 1.0
        pct[k]=0.0 if abs(f-1)<0.03 else round(1-f,2)
    abil=collections.Counter(e['abilityGameID'] for e,tst,bst in hit)
    MITIGATION[sid]=(pct['Physical'],pct['Magical'],False,N,name)
    MIT_NOTE[sid]='〔FF Logs〕易傷：%s樣本 %d 筆（倍率 ÷ 不算易傷的預測，中位數 %.3f），%s樣本 %d 筆%s'%(
        '物理' if typ=='Physical' else '魔法',len(aff),statistics.median(aff) if aff else 1.0,
        '魔法' if typ=='Physical' else '物理',len(oth),('（中位數 %.3f）'%statistics.median(oth)) if oth else '（沒有，當作不影響〔推論〕）')
    print('// 易傷 %d %s：%s %d 筆 中位數 %.3f；%s %d 筆 中位數 %s → 物理 %.2f、魔法 %.2f；招式 %s'%(sid,name,typ,len(aff),
        statistics.median(aff) if aff else 1.0,other,len(oth),('%.3f'%statistics.median(oth)) if oth else '—',pct['Physical'],pct['Magical'],
        '、'.join('%d×%d'%kv for kv in sorted(abil.items()))),file=sys.stderr)
P1_AFTER=[(predict('Physical',tst,bst),predict('Magical',tst,bst)) for L,e,tst,bst,ph,bm,bs in samples if ph==1]
_chg=sum(1 for x,y in zip(P1_BEFORE,P1_AFTER) if x!=y)
print('// 加上易傷後 P1 樣本的預測改變：%d 筆（應該是 0）'%_chg,file=sys.stderr)
assert _chg==0, 'P1 的預測因為易傷改變了'
# 第二次：減傷表有易傷之後的物理或魔法（印出來的是這一次）
decide_kinds(True)
def pred_of(e,tst,bst):
    A=ABIL[e['abilityGameID']]
    return predict(A['kind'],tst,frozenset() if A['ignore'] else bst)
# P4：每一招分別用冰巫女、暗之巫女身上的狀態、和都不算，算平均誤差（給接上模擬時判斷雪仇等該算哪一個首領）
print('// P4 首領身上的減傷該算哪一個（平均誤差；招式, 用冰巫女, 用暗之巫女, 都不算, 樣本數, 有雪仇等的樣本數）：',file=sys.stderr)
for a in PH_ABIL[4]:
    if a not in ABIL: continue
    xs=[(e,tst,bm,bs) for L,e,tst,bst,ph,bm,bs in samples if ph==4 and e['abilityGameID']==a and 'multiplier' in e]
    k=ABIL[a]['kind']
    ea=lambda pick: sum(abs(predict(k,tst,pick(bm,bs))-e['multiplier']) for e,tst,bm,bs in xs)/max(1,len(xs))
    onb=sum(1 for e,tst,bm,bs in xs if any(MITIGATION.get(s,(0,0,False))[2] for s in bm|bs))
    print('//   %7d %-20s 冰 %.4f 暗 %.4f 不算 %.4f n=%d（有首領減傷 %d）'%(a,aname(a),ea(lambda m,s:m),ea(lambda m,s:s),ea(lambda m,s:frozenset()),len(xs),onb),file=sys.stderr)
# 驗證
ok=0; tot=0; bad=collections.Counter(); per=collections.defaultdict(lambda:[0,0]); PH_OK=collections.defaultdict(lambda:[0,0])
P1_OK=[0,0]  # 只算 P1_WANT 的招式，和延伸前的比例相同
for L,e,tst,bst,ph,bm,bs in samples:
    if 'multiplier' not in e or e['abilityGameID'] not in ABIL: continue
    p=pred_of(e,tst,bst); tot+=1; per[(ph,e['abilityGameID'])][1]+=1; PH_OK[ph][1]+=1
    good=abs(p-e['multiplier'])<=0.03
    if good: ok+=1; per[(ph,e['abilityGameID'])][0]+=1; PH_OK[ph][0]+=1
    else:
        nm=lambda x:L.ab.get(1000000+x,str(x))
        bad[(ph,e['abilityGameID'],round(e['multiplier'],2),round(p,2),tuple(sorted(nm(x) for x in tst if x in MITIGATION)),tuple(sorted(nm(x) for x in bst if x in MITIGATION)))]+=1
PCT=100*ok/tot
print('// VALIDATION %d/%d = %.1f%% within ±0.03（全場）'%(ok,tot,PCT),file=sys.stderr)
for ph in PHASES:
    o,t=PH_OK[ph]
    print('// VALIDATION P%d %d/%d = %.1f%%'%(ph,o,t,100*o/max(1,t)),file=sys.stderr)
    for (p2,a),(o,t) in sorted(per.items()):
        if p2==ph: print('//   %7d %s %d/%d'%(a,aname(a),o,t),file=sys.stderr)
print('// 誤差最大的狀態組合（階段, 招式, 紀錄倍率, 預測倍率, 目標身上表裡的狀態, 首領身上表裡的狀態）：',file=sys.stderr)
for k,v in sorted(bad.items(),key=lambda kv:(-abs(kv[0][2]-kv[0][3])*kv[1]))[:30]:
    print('//   x%d'%v,k,file=sys.stderr)

# 護盾量：每一次施放（apply／refresh 到 remove）被吸收的總量（紀錄的血量）。
# 只有「被打破」（remove 和最後一次 absorbed 同一時間＝用完）的那幾次才是完整大小；9 場合併取這些的中位數〔FF Logs〕。
# 使用者回報（2026-12-15）：原本取全部樣本的第 90 百分位數，會抓到暴擊、加成過的大盾（均衡預後 36,295，一般約 2.2 萬），假隊友太不痛。
# 全場（P1～P5）都算。參考那一場的計畫另外記每一次的實際大小（見各階段 Statuses 的 Shield）；這裡的中位數給練習者自己開的盾、和紀錄裡沒被打破的那幾次用。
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
# 綁定到招式（2026-12-15 使用者回報光焰圓光不痛）：模擬的出招和紀錄差零點幾秒時，緊貼某一招的護盾、減傷、治療會先後顛倒，
# 所以把它們綁在那一招上，執行時看模擬實際打下來的那一次。
# 時間基準：模擬的出招和伺服器結算（calculateddamage）對齊（使用者的日誌和紀錄的結算時間差 0.2 秒內）。
#   狀態：和結算時間比（結算後才上的盾吃不到這一下）。
#   治療：紀錄的治療時間是顯示時間（比結算晚，中位數約 1.16 秒），和傷害的顯示時間比，維持「先扣血還是先補血」的順序。
# 首領的出招（不含該階段的普攻與出血、不分技能）依結算時間分次：和上一下相隔超過該階段的 HitGap 秒算下一次（P1 是 ANCHOR_GAP 1.0）。
# 不分技能的原因：罪壤斷每一波是火還是雷是隨機的，同一技能的次數在模擬和紀錄不一定相同；不分技能時 P1 兩邊都是 16 次、一一對應
# （2026-12-15 用使用者的兩場日誌核對）。執行時 IncomingHit 用同樣的規則計數。P2～P5 用同一個規則（每個階段從 1 數起）。
# 計畫項目離某一次出招在 ANCHOR_WINDOW 秒以內時，記下（第幾次、相對那一次第一下的秒數）：負的＝之前（執行時最晚在那一次結算前放），
# 正的＝之後（執行時從模擬的第一下起算）。死刑那一組（Buster≠0）、持續回復每一跳、自然回復不綁。〔自訂〕
ANCHOR_GAP=1.0; ANCHOR_WINDOW=2.0
def anchor(hits,at,shown=False):
    best=None
    for n,fc,lc,fd,ld in hits:
        first,last=(fd,ld) if shown else (fc,lc)
        if at<=first: d=first-at
        elif at>=last: d=at-last
        else: d=0.0
        off=at-first
        if d<=ANCHOR_WINDOW and (best is None or d<best[0]): best=(d,n,off)
    return best[1:] if best else None
# 各階段的出招間隔 HitGap（2026-12-15 控制者裁定）：P1 的 1.0 秒在 P4 剛好卡在連續招之間（約 1.07 秒一下），所以每個階段各自定。
# 9 場紀錄裡，同出招清單的條件（有傷害資料、不含普攻、非持續傷害、打到隊員）的傷害依結算時間排序，相鄰兩下的間隔落在
# [HITGAP_LO, HITGAP_HI] 秒的都收集起來；在這個範圍裡找最寬、沒有任何觀測到的間隔的區間，取中點〔FF Logs〕〔自訂〕。
# 同一次出招的多下（分攤、扇形等）結算時間幾乎相同，不同次之間通常隔好幾秒，所以中點離兩邊的實際間隔都最遠。P1 固定 1.0（已用使用者的日誌核對過）。
HITGAP_LO=0.3; HITGAP_HI=3.0
def phase_gaps(ph):
    want=(set(PH_ABIL[ph])&set(ABIL))-set(AUTOS[ph]); gaps=[]
    for L in LOGS:
        ts=sorted(L.Tz(e,ph,L.eff(e)) for e in L.ev if e['type']=='damage' and not e.get('tick') and e.get('targetID') in L.js
                  and e.get('sourceID') not in L.js and e.get('abilityGameID') in want and L.phase_of(e)==ph)
        gaps+=[b-a for a,b in zip(ts,ts[1:]) if HITGAP_LO<=b-a<=HITGAP_HI]
    pts=[HITGAP_LO]+sorted(gaps)+[HITGAP_HI]
    lo,hi=max(zip(pts,pts[1:]),key=lambda x:x[1]-x[0])
    return gaps,lo,hi
HIT_GAP={}
for ph in PHASES:
    gaps,lo,hi=phase_gaps(ph); mid=round((lo+hi)/2,2)
    HIT_GAP[ph]=ANCHOR_GAP if ph==1 else mid
    print('// P%d 出招間隔：%d 個間隔在 [%.1f, %.1f] 秒（%s）；最寬的空白 %.2f～%.2f，中點 %.2f%s'%(ph,len(gaps),HITGAP_LO,HITGAP_HI,
        ' '.join('%.2f'%g for g in sorted(gaps)),lo,hi,mid,'；P1 固定 1.0' if ph==1 else ''),file=sys.stderr)
def build_phase(ph):
    """參考那一場一個階段的計畫：狀態、出招清單、治療、演出（時間以該階段零點起算）。P1 另外有死刑組。"""
    span=R.span[ph]; main=R.mains[ph]; second=PHASES[ph]['second']
    # 減傷、護盾狀態的施放
    plan=[]
    pending={}  # (目標, 狀態, 施放者) → plan 的索引（等 remove）
    absorbed={}  # 同上 → [這一次被吸收的總量, 最後一次吸收的時間]；remove 和最後一次吸收同一時間＝被打破，總量就是完整大小
    def add_plan(at,src,tgt,sid,dur,key):
        # [時間, 施放者, 目標, 狀態, 秒數, 死刑組, 鍵, 護盾實際大小, 零點前被吸收的量, 移除的時間]；P2～P5 先保留零點前的負時間，最後再換成 0 秒
        plan.append([max(0.0,at) if ph==1 else at,SL[src],tgt,sid,dur,0,key,0,0,None]); pending[key]=len(plan)-1; absorbed[key]=[0,None,0]
    if ph==1:  # 開場已有的狀態只屬於 P1
        for e in R.ev:
            if e['type']=='combatantinfo':
                for a in e.get('auras',[]):
                    sid=a['ability']-1000000
                    if sid in KNOWN and a['source'] in SL and e['sourceID'] in SL:
                        add_plan(0.0,a['source'],SL[e['sourceID']],sid,None,(e['sourceID'],sid,a['source']))
    for e in R.ordered:  # 依生效時間（見 Log.eff）：吸收算給結算當時身上的那一次
        t=e['type']; tt=R.Tz(e,ph); te=R.Tz(e,ph,R.eff(e))
        if te>=span: break
        # P1 收零點前的事件（時間算 0）。P2～P5 也從頭跑，零點前施放、零點時還在的狀態最後換成 0 秒的項目（見下面）。
        if t=='absorbed':
            v=absorbed.get((e.get('targetID'),e.get('abilityGameID',0)-1000000,e.get('sourceID')))
            if v is not None:
                v[0]+=e.get('amount',0); v[1]=e['timestamp']
                if te<0: v[2]+=e.get('amount',0)
            continue
        if t not in ('applybuff','applydebuff','refreshbuff','refreshdebuff','removebuff','removedebuff'): continue
        sid=e['abilityGameID']-1000000; src=e.get('sourceID'); tgt=e.get('targetID')
        key=(tgt,sid,src)
        if t.startswith('remove'):
            k=pending.pop(key,None)
            if k is not None and plan[k][4] is None: plan[k][4]=tt-plan[k][0]
            v=absorbed.pop(key,None)
            if k is not None and sid in SHIELD and v and v[0]>0 and v[1]==e['timestamp']: plan[k][7]=v[0]; plan[k][8]=v[2]
            if k is not None: plan[k][9]=tt
            continue
        if sid not in KNOWN or src not in SL: continue
        if tgt in SL: ti=SL[tgt]
        elif R.gid.get(tgt)==main: ti=-1
        elif second and R.gid.get(tgt)==second: ti=-2
        else: continue
        k=pending.pop(key,None)
        if k is not None and plan[k][4] is None: plan[k][4]=tt-plan[k][0]
        if k is not None: plan[k][9]=tt  # 被重新施放取代（零點時已經生效的判斷用）
        dur=e.get('duration')
        add_plan(tt,src,ti,sid,(dur/1000.0 if (sid in SHIELD and dur) else None),key)
        if not(sid in SHIELD and dur): plan[-1][4]=None
    for k,i in pending.items():
        if plan[i][4] is None: plan[i][4]=span-plan[i][0]
    if ph>1:
        # 零點時已經生效的狀態（2026-12-15 審查意見）：零點前施放、零點時還沒移除也還沒到期的，放在 0 秒，秒數是剩下的時間（同 P1 開場的 auras）。
        # 護盾的量：那一次被打破時知道完整大小，用「完整大小 − 零點前被吸收的量」；不知道時 0（執行時用 ShieldSize）〔FF Logs〕。
        kept=[]; carried=0
        for p in plan:
            if p[0]>=0: kept.append(p); continue
            # 秒數的規則同其他項目：護盾用事件的 duration（被打破不等於到期），其他用配對的 remove；零點前就移除的不收。
            end=p[0]+p[4]
            if end<=0 or (p[9] is not None and p[9]<=0): continue
            kept.append([0.0,p[1],p[2],p[3],end,0,p[6],max(0,p[7]-p[8]) if p[7]>0 else 0,0,None]); carried+=1
        plan[:]=kept
        print('// P%d 零點時已經生效的狀態：%d 項（其中護盾 %d 項有剩下的量）'%(ph,carried,sum(1 for p in kept if p[0]==0.0 and p[7]>0)),file=sys.stderr)
    if ph==1:
        # 開場已有的護盾沒有 duration：用同一場這個狀態最長的 duration（remove 可能是被吸收完）〔推論：開怪前剛施放、還有完整的持續時間〕。
        maxdur=collections.defaultdict(float)
        for e in R.ev:
            if e['type'] in ('applybuff','refreshbuff') and e.get('duration'): maxdur[e['abilityGameID']-1000000]=max(maxdur[e['abilityGameID']-1000000],e['duration']/1000.0)
        for p in plan:
            if p[0]==0.0 and p[3] in SHIELD and maxdur[p[3]]>0: p[4]=maxdur[p[3]]
    # 同一時間、同一施放者、同一狀態打到首領的多個角色只留一筆
    seen=set(); S=[]
    for p in sorted(plan,key=lambda p:(p[0],p[1],p[2],p[3])):
        k=(round(p[0],2),p[1],p[2],p[3])
        if k in seen: continue
        seen.add(k); S.append(p)
    # 兩次連鎖爆印銘刻（只有 P1）
    bh=[]
    if ph==1:
        for e in R.ev:
            if e['type']=='damage' and e.get('abilityGameID')==BUSTER and e.get('targetID') in SL and 0<=R.T(e)<R.end:
                # 伺服器結算時間（見 Log.eff）：模擬的命中和結算對齊。
                if not bh or R.T(e,R.eff(e))-bh[-1][0]>5: bh.append((R.T(e,R.eff(e)),SL[e['targetID']]))
        assert len(bh)==2, bh
        for p in S:
            for i,(at,tgt) in enumerate(bh):
                if p[2]==tgt and at-12<=p[0]<=at and not any(q is not p and q[1]==p[1] and q[3]==p[3] and q[2]!=p[2] and q[2]>=0 and abs(q[0]-p[0])<=0.5 for q in S):
                    p[5]=i+1
    # 治療（綁定在下面，等 HITS 算好）
    H=[]
    for e in R.ev:
        if e['type']!='heal' or e.get('targetID') not in SL: continue
        tt=R.Tz(e,ph)
        if not 0<=tt<span: continue
        src=e.get('sourceID'); name=R.ab.get(e['abilityGameID'],'')
        if name==COMBINED_HOTS: continue  # 個別持續回復的加總，重複
        si=SL[src] if src in SL else -1
        H.append((tt,si,SL[e['targetID']],e.get('amount',0)+e.get('overheal',0),bool(e.get('tick')),e['abilityGameID']))
    H.sort(key=lambda h:(h[0],h[1],h[2]))
    # 出招：[第幾次, 結算的第一下, 結算的最後一下, 顯示的第一下, 顯示的最後一下]
    # 只算有傷害資料的招式（執行時 IncomingHit 對資料裡沒有的招式不計數）：P2 的閃光護甲（40185）、P3 的暗影之眼（40278）是背對的檢查，
    # 紀錄裡每一下都是 0 傷害，不算出招〔FF Logs〕。
    hits=[]; want=(set(PH_ABIL[ph])&set(ABIL))-set(AUTOS[ph])
    for e in sorted((e for e in R.ev if e['type']=='damage' and not e.get('tick')),key=R.eff):
        if e.get('targetID') not in SL or e.get('sourceID') in SL: continue
        if e.get('abilityGameID') not in want: continue
        tc=R.Tz(e,ph,R.eff(e)); td=R.Tz(e,ph)
        if not 0<=tc<span: continue
        if hits and tc-hits[-1][2]<=HIT_GAP[ph]:
            h=hits[-1]; h[2]=tc; h[3]=min(h[3],td); h[4]=max(h[4],td)
        else: hits.append([len(hits)+1,tc,tc,td,td])
    print('// P%d 綁定用的出招（間隔 %.2f 秒）：%d 次（結算）%s'%(ph,HIT_GAP[ph],len(hits),' '.join('%.2f'%h[1] for h in hits)),file=sys.stderr)
    ns=sum(1 for p in S if p[5]==0 and anchor(hits,p[0])); nh=sum(1 for h in H if not h[4] and h[5]!=REGENERATION and anchor(hits,h[0],True))
    print('// P%d 計畫：狀態 %d（綁定 %d、對首領 %d、對第二個首領 %d）、治療 %d（綁定 %d）'%(ph,len(S),ns,sum(p[2]==-1 for p in S),sum(p[2]==-2 for p in S),len(H),nh),file=sys.stderr)
    # 演出：名稱和計畫裡的狀態、或非持續治療的技能相同的施放
    names={R.ab.get(1000000+p[3]) for p in S}|{R.ab.get(h[5]) for h in H if not h[4] and h[1]>=0}
    names.discard(None)
    C=[]
    for e in R.ev:
        if e['type']!='cast' or e.get('sourceID') not in SL: continue
        tt=R.Tz(e,ph)
        if not 0<=tt<span or R.ab.get(e['abilityGameID']) not in names: continue
        C.append((tt,SL[e['sourceID']],e['abilityGameID'],SL.get(e.get('targetID'),-1)))
    C.sort()
    return dict(S=S,H=H,C=C,hits=hits,bh=bh)
PH_DATA={ph:build_phase(ph) for ph in PHASES}
bh=PH_DATA[1]['bh']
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
O=['// 這個檔案由 tools/fflogs/gen_fru_incoming.py 從 FF Logs 公開通關紀錄產生（繁中服分支，2026-12-15，首領傷害 P1～P5），請不要手動修改數值。',
 '// 來源〔FF Logs〕：招式傷害、護盾量、出血、練習者的治療量取 %d 場絕 光暗未來殲滅戰通關紀錄；假隊友的計畫、血量上限取其中一場（日野打法，1117 秒通關）。'%len(LOGS),
 '// 減傷表的原始值寫在產生器裡〔攻略〕，執行時不讀遊戲資料。資料只有職業與小隊位置，不含玩家名稱。',
 '// 驗證：減傷表算出的倍率和紀錄的 multiplier 差在 ±0.03 以內的比例，全場 %.1f%%（%d／%d）；%s。'%(PCT,ok,tot,
     '、'.join('P%d %.1f%%（%d／%d）'%(ph,100*PH_OK[ph][0]/max(1,PH_OK[ph][1]),PH_OK[ph][0],PH_OK[ph][1]) for ph in PHASES)),
 '// 位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4（那一場：%s）。時間：各階段零點起算的秒數（零點見開發說明 09〈階段表〉）。'%'、'.join(JN[j] for j in SLOT_JOB),
 'using System.Collections.Generic;','using Simulant.Simulation.Incoming;','','namespace Simulant.Content.U7a.Data','{',
 '    /// <summary>絕 光暗未來殲滅戰 P1～P5 的首領傷害資料（繁中服分支新增）。型別見 FruIncomingTypes.cs。</summary>',
 '    internal static class FruIncomingData','    {',
 '        /// <summary>自然回復（Regeneration）在紀錄裡的技能編號；PlannedHeal.Ability 是這個值時，練習者本人的不放（改用外掛自己的自然回復）。</summary>',
 '        internal const uint RegenerationAbility = %d;'%REGENERATION,'',
 '        /// <summary>參考那一場八個位置的血量上限（P1 最常見的值），順序 MT ST H1 H2 D1 D2 D3 D4。</summary>',
 '        internal static readonly double[] MaxHp = { %s };'%', '.join(str(h) for h in MAXHP),'',
 '        /// <summary>',
 '        /// 每一招（全場 P1～P5，含各階段的普攻與非首領來源）：未減傷傷害 ÷ 目標血量上限的中位數（非坦克、坦克），物理或魔法。',
 '        /// 鍵＝遊戲技能編號；出血是紀錄的編號（BleedAbility）。依第一次出現的階段分組。',
 '        /// IgnoresBossMitigation：紀錄裡首領身上的雪仇、牽制、昏亂不會減輕這一招〔FF Logs〕。',
 '        /// </summary>',
 '        internal static readonly Dictionary<uint, IncomingAbility> Abilities = new Dictionary<uint, IncomingAbility>','        {']
_done=set()
for ph in PHASES:
    group=sorted(a for a in ABIL if a not in _done and (a in PH_ABIL[ph] or (ph==1 and a==BLEED)))
    if ph>1 and group: O.append('            // P%d（%s）'%(ph,PHASES[ph]['label']))
    for a in group:
        A=ABIL[a]; _done.add(a)
        note='；'.join(A['note'])
        O.append('            [%d] = new IncomingAbility(%s, %s, DamageKind.%s%s%s), // %s：樣本 非坦克 %d、坦克 %d%s'%(
            a,f4(A['n']),f4(A['t']),A['kind'],', ignoresBossMitigation: true' if A['ignore'] else '',
            (', tankWithParty: %s'%f4(A['tp'])) if A['tp'] is not None else '',aname(a),A['cn'],A['ct'],('；'+note) if note else ''))
assert _done==set(ABIL), set(ABIL)-_done
O+=['        };','',
 '        /// <summary>減傷表：狀態編號 → 物理、魔法減傷（0.10＝10%）。數值照技能說明〔攻略〕，例外寫在各行的註解。</summary>',
 '        internal static readonly Dictionary<ushort, MitigationEntry> Mitigations = new Dictionary<ushort, MitigationEntry>','        {']
for sid,(ph_,mg,src,sp,nm) in MITIGATION.items():
    args=['%.2f'%ph_,'%.2f'%mg]
    if src: args.append('onSource: true')
    if sp!=N: args.append('special: MitigationSpecial.%s'%sp)
    O.append('            [%d] = new MitigationEntry(%s), // %s%s'%(sid,', '.join(args),nm,MIT_NOTE.get(sid,'〔攻略〕')))
O+=['        };','',
 '        /// <summary>',
 '        /// 護盾狀態 → 完整護盾量（紀錄的血量，絕對值）：%d 場紀錄（全場）裡「被打破」（用完）的那幾次被吸收總量的中位數，坦克與非坦克合併〔FF Logs〕。'%len(LOGS),
 '        /// 給練習者自己開的盾、和計畫裡沒有實際大小（Statuses 的 Shield 為 0）的盾用。',
 '        /// 執行時用 ShieldSize[狀態] × HpScale(目標)，HpScale＝目標的血量上限 ÷ MaxHp[目標位置]。',
 '        /// </summary>',
 '        internal static readonly Dictionary<ushort, double> ShieldSize = new Dictionary<ushort, double>','        {']
for sid in sorted(SHIELD):
    O.append('            [%d] = %d, // %s，用完 %d 次／全部 %d 次（最大 %d）'%(sid,SHIELD[sid],zh_status(sid),SHIELD_N[sid],len(SHIELD_ALL[sid]),max(SHIELD_ALL[sid])))
O+=['        };','',
 '        /// <summary>第 number 個階段（1～5）的資料；其他回傳 null。</summary>',
 '        internal static IncomingPhase Phase(int number)','        {','            switch (number)','            {']
for ph in PHASES: O.append('                case %d: return P%d;'%(ph,ph))
O+=['                default: return null;','            }','        }']
BOSS_ZH={-1:'首領',-2:'暗之巫女'}
for ph in PHASES:
    P=PH_DATA[ph]; hits=P['hits']
    if ph==1: zdesc='樂園絕技開始讀條 − 31.11 秒；到絕命戰士倒下'
    elif ph==2: zdesc='四劍斬第一擊開始讀條 − 10.3 秒；到 P3 零點'
    elif ph==3: zdesc='融合（0x9D22）；到 P4 零點'
    elif ph==4: zdesc='冰巫女可以選中；到 P5 零點'
    else: zdesc='潘多拉可以選中；到戰鬥結束'
    tdesc='Target −1＝首領（%d）'%R.mains[ph]+('、−2＝暗之巫女（%d）'%PHASES[ph]['second'] if PHASES[ph]['second'] else '')
    O+=['',
     '        /// <summary>',
     '        /// P%d（%s）：零點＝%s（那一場 %.2f 秒）。'%(ph,PHASES[ph]['label'],zdesc,R.span[ph]),
     '        /// 普攻 %s；出招 %d 次（綁定用，不含普攻；和上一下相隔超過 HitGap 秒算下一次）。計畫：狀態（At, Source, Target, Status, Seconds, Buster）%s、演出（At, Source, Action, Target）、'%(
         '、'.join('%d'%a for a in AUTOS[ph]),len(hits),tdesc),
     '        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如白魔放出的鈴；不含 FF Logs 的 Combined HoTs），都依時間排序。',
     '        /// </summary>',
     '        internal static readonly IncomingPhase P%d = new IncomingPhase(%d, %.2f, // 出招間隔（秒）'%(ph,ph,HIT_GAP[ph]),
     '            new uint[] { %s }, // 普攻：%s'%(', '.join('%d'%a for a in AUTOS[ph]),'、'.join(aname(a) for a in AUTOS[ph])),
     '            new double[] { %s },'%', '.join('%.2f'%h[1] for h in hits),
     '            new PlannedStatus[]','            {']
    for p in P['S']:
        an=anchor(hits,p[0]) if p[5]==0 else None
        sh=(', %d'%p[7]) if p[7]>0 else ''
        if an: sh=', %d, %d, %.2f'%(p[7],an[0],an[1])
        O.append('                new PlannedStatus(%.2f, %d, %d, %d, %.1ff, %d%s), // %s → %s %s'%(p[0],p[1],p[2],p[3],p[4],p[5],sh,SN[p[1]],SN[p[2]] if p[2]>=0 else BOSS_ZH[p[2]],zh_status(p[3])))
    O+=['            },','            new PlannedCast[]','            {']
    for c in P['C']:
        O.append('                new PlannedCast(%.2f, %d, %d, %d), // %s %s'%(c[0],c[1],c[2],c[3],SN[c[1]],zh_action(c[2])))
    O+=['            },','            new PlannedHeal[]','            {']
    for h in P['H']:
        an=anchor(hits,h[0],True) if not h[4] and h[5]!=REGENERATION else None
        O.append('                new PlannedHeal(%.2f, %d, %d, %d, %s, %d%s),'%(h[0],h[1],h[2],h[3],'true' if h[4] else 'false',h[5],
                 (', %d, %.2f'%an) if an else ''))
    O+=['            });']
O+=['',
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
 '        /// <summary>練習者的治療量：[職業][技能編號（持續回復是 1000000＋狀態編號）] → 每次治療量（含溢出）的 %d 場（全場）平均，樣本少於 3 次或平均少於 100 的不收。</summary>'%len(LOGS),
 '        internal static readonly Dictionary<uint, Dictionary<uint, double>> PlayerHeal = new Dictionary<uint, Dictionary<uint, double>>','        {']
for j in sorted(PH):
    a={k:v for k,v in PH[j].items() if len(v)>=3 and sum(v)/len(v)>=100}
    if not a: continue
    O.append('            // %s'%JN[j])
    O.append('            [%d] = new Dictionary<uint, double> { %s },'%(j,', '.join('[%d] = %d'%(k,round(sum(v)/len(v))) for k,v in sorted(a.items()))))
O+=['        };','    }','}']
open(D+'FruIncomingData.cs','w',encoding='utf-8').write('\n'.join(O)+'\n')
print('// wrote fflogs_data/FruIncomingData.cs',file=sys.stderr)
