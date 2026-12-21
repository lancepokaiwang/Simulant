import json,sys,glob,os,statistics
# 絕 光暗未來殲滅戰 P1～P5 首領出招時間對照（2026-12-14 由 .local 移入版本庫並擴充到 P3～P5）。
# 讀 fflogs_data 裡 encounterID 1079 的各場，各階段對齊零點後，列出首領每個 begincast／cast 與可選中變化
# 第 n 次出現的各場中位數與範圍。只印技能編號、自訂名稱與時間，不印玩家資料。
#   P1（絕命戰士 17819）：樂園絕技（0x9CDA／0x9CDB）開始讀條對齊到 31.11（本專案 P1Schedule 的時間基準）。
#   P2（冰巫女 17823）：四劍斬第一擊（0x9CFF）第一次開始讀條減 10.3 為零點。
#   P3（暗之巫女 17831）：地獄審判（0x9D49）第一次開始讀條減 14.35 為零點。
#   P4（冰巫女 17833、暗之巫女 17835）：賦形（0x9D36）第一次開始讀條減 5.23 為零點。
#   P5（潘多拉 17839）：光塵之劍（0x9D72）第一次開始讀條減 5.315 為零點。
# 用法（在專案根目錄）：python -I -X utf8 tools/fflogs/align_fru.py fflogs_data [p1|p2|p3|p4|p5] [--fights] [--compare]
#   --compare：和下方 SIM 表（模擬時間與程式位置）並列，標出差超過 0.2 秒的列。
#   --fights：另外逐場列出每列的時間（看哪一場偏掉）。報告代號（前 4 碼）只在這個選項下印出。
#   --rel 0x9D14[,0x...]：改以這些技能（任一個）在本階段第一次開始讀條為零點（逐場），看某一段預設內部的相對時間。
#   --nth N：和 --rel 一起用，改以第 N 次開始讀條為零點（例如 P5 第 2 輪光塵之劍：--rel 0x9D72 --nth 2）。
# 同一種動作的變體（分攤／分散、火／雷）併成一列；同一列各場的時間相差 1.5 秒以上就分成「第 n 次」。

P1_GID,P2_GID=17819,17823
P1_ANCHOR,P1_ANCHOR_AT=(0x9CDA,0x9CDB),31.11
P2_ANCHOR,P2_BACK=0x9CFF,10.3
# 階段 → (首領 gameID 們, 錨點技能, 錨點時間)；P2～P5 的零點＝錨點第一次開始讀條時間減錨點時間，P1 另用兩個編號。
PHASES={
    'p1':((P1_GID,),P1_ANCHOR,P1_ANCHOR_AT),
    'p2':((P2_GID,),(P2_ANCHOR,),P2_BACK),
    'p3':((17831,),(0x9D49,),14.35),      # 暗之巫女；地獄審判
    'p4':((17833,17835),(0x9D36,),5.23),  # 冰巫女＋暗之巫女；賦形
    'p5':((17839,),(0x9D72,),5.315),      # 潘多拉；光塵之劍
}
# P1、P2 的時間窗（秒）；P3～P5 較長，放寬到 400 秒。
WINDOW_END={'p1':220,'p2':220,'p3':400,'p4':400,'p5':400}
# 技能編號 → 列名（同一列名的編號視為同一種動作）。編號依本專案 U7a/Enums.cs 與 FF Logs 紀錄。
NAMES={
    0x9CB4:'普攻',0x9CD0:'暴風破',0x9CD4:'暴風破',0x9CE8:'連鎖爆印銘刻',0x9CED:'跳回場中',
    0x9CDA:'樂園絕技',0x9CDB:'樂園絕技',0x9CEA:'光焰圓光',0x9CC9:'罪壤斷',0x9CCC:'罪壤斷',
    0x9CEB:'浮空拘束',0x9CCA:'衝鋒',0x9CCD:'衝鋒',0x9CC1:'燃燒擊',0x9CC5:'燃燒擊',0x9CC0:'狂暴（光焰圓光）',
    0x9CF0:'普攻',0x9CFF:'四劍斬第一擊',0x9D00:'四劍斬第二擊',0x9CEF:'跳躍',0x9CF4:'鏡中顯影',0x9D05:'鑽石星塵',
    0x9D0F:'天之一擊',0x9D12:'神聖射線',0x9D13:'神聖射線（追加）',0x9CF3:'鏡中奇遇',0x9D0A:'鐮踢（闊斧）',0x9D0B:'鐮踢',
    0x9D1C:'強放逐',0x9D1D:'強放逐',0x9D14:'光之失控',0x9CFD:'光之波動',0x9D20:'絕對零度',
}
# P3～P5 的技能（十進位編號，同 U7a/Enums.cs 與各預設的常數＝FF Logs abilityGameID）。名稱沿用本專案繁中用語；
# 標〔推論〕者是照簡中名稱轉換、尚未和繁中客戶端技能表逐一核對。只套用在 p3～p5，不影響 p1、p2 的輸出。
NAMES_LATE={
    40264:'普攻（P3）',40177:'普攻（P4）',40265:'地獄審判',40226:'融合',40290:'黑色光環',40269:'延遲詠唱・遞進',40300:'記憶終結',40335:'記憶終結（全體）',
    40266:'時間壓縮·絕',40293:'限速',40294:'神速',40295:'減速',40276:'黑暗爆炎',40279:'黑暗冰封',40277:'黑暗神聖',
    40291:'罪熔毀（讀條）',40235:'罪熔毀（初始）',40292:'罪熔毀（旋轉）',40278:'暗影之眼',40271:'黑暗狂水（分攤）',
    40274:'暗炎噴發（結算）',40286:'破盾一擊（讀條）',40287:'破盾一擊（結算）',40270:'黑暗狂水（讀條）',40272:'黑暗狂水（點名）',
    40296:'啟示（讀條）',40288:'碎靈一擊（讀條）',40289:'碎靈一擊（結算）',40117:'跳躍（暗）',40273:'暗炎噴發（讀條）',
    40297:'啟示（地火）',40181:'至黑之舞（讀條）',40182:'至黑之舞（死刑）',40183:'至黑之舞（跳躍）',40282:'脈衝星震波',
    40301:'光與暗的龍詩（暗）',40239:'光與暗的龍詩（光）',40187:'光之波動（雙塔讀條）',40190:'光之波動（引導）',
    40227:'神聖之翼（左）',40228:'神聖之翼（右）',40283:'真夜舞蹈（讀條）',40284:'真夜舞蹈（最遠）',40285:'真夜舞蹈（最近）',
    40298:'時間結晶（暗）',40240:'時間結晶（光）',40174:'忘卻的此岸',40299:'巨漩渦',40241:'聖龍吐息',40280:'黑暗暴風',
    40251:'光之巨浪（讀條）',40252:'光之巨浪（首段）',40244:'龍頭（退場）',40253:'光之巨浪（後續）',40281:'寂滅',
    40229:'神聖之翼（首段）',40332:'神聖之翼（擊退）',40230:'神聖之翼（後續）',40247:'死亡輪迴（光讀條）',
    40302:'死亡輪迴（暗讀條）',40248:'死亡輪迴（光結算）',40303:'死亡輪迴（暗結算）',40249:'無盡頓悟（光讀條）',
    40304:'無盡頓悟（暗讀條）',40250:'無盡頓悟（光結算）',
    40246:'賦形',40237:'天光輪迴（讀條）',40238:'天光輪迴（連續傷害）',40305:'記憶終結（P4）',40245:'絕對零度（P4）',
    40175:'跳躍（光）',  # 冰巫女的跳躍（ActionId.跳跃_光）；p1、p2 仍用 NAMES 的「跳躍」
    # 0x9D27（40231）：P4 打倒後轉場時冰巫女放的技能，本專案沒有名稱，FF Logs 也只顯示 unknown_9d27，所以照舊印十六進位。
    40114:'普攻（P5）',40115:'普攻（P5 結算）',40306:'光塵之劍',40307:'光之波動（首段）',40118:'暗之波動（首段）',
    40308:'光之波動（推進）',40309:'暗之波動（推進）',40310:'死亡輪迴（潘多拉讀條）',40312:'死亡輪迴（分攤2）',40311:'死亡輪迴（分攤1）',
    40319:'復樂園',40233:'光與暗的孤翼（暗讀條）',40313:'光與暗的孤翼（光讀條）',40315:'光與暗的孤翼（暗扇形）',
    40314:'光與暗的孤翼（光扇形）',40320:'爆炸（塔）',40321:'大爆炸',39880:'光與暗的孤翼（近連線）',39879:'光與暗的孤翼（遠連線）',
    40316:'星靈之劍（首輪）',40317:'光之波濤（直線）',40318:'暗之波濤（直線）',40234:'星靈之劍（後續）',40119:'光之波濤（餘波）',
    40120:'暗之波濤（餘波）',40326:'潘多拉魔盒',40328:'失樂園（預兆）',40327:'失樂園（讀條）',
}
GAP=1.5

def load(d):
    for path in sorted(glob.glob(os.path.join(d,'*_info.json'))):
        info=json.load(open(path,encoding='utf-8-sig'))
        if info.get('fight',{}).get('encounterID')!=1079: continue
        base=path[:-len('_info.json')]
        evs=json.load(open(base+'_events.json',encoding='utf-8-sig')); evs=evs if isinstance(evs,list) else evs['events']
        yield os.path.basename(base),info,evs

def rows_for(info,evs,gid,phase,rel_ab=None,rel_n=1):
    st=info['fight']['startTime']
    ids={a['id'] for a in info['masterData']['actors'] if a['gameID'] in gid}
    rel=lambda e:(e['timestamp']-st)/1000
    _,anchors,anchor_at=PHASES[phase]
    a=next((rel(e) for e in evs if e.get('type')=='begincast' and e.get('sourceID') in ids and e.get('abilityGameID') in anchors),None)
    if a is None: return None
    z=a-anchor_at
    names=NAMES if phase in('p1','p2') else {**NAMES,**NAMES_LATE}
    out=[]
    for e in evs:
        t=rel(e)-z
        if not(-10<=t<=WINDOW_END[phase]): continue
        ty=e.get('type')
        if ty in('begincast','cast') and e.get('sourceID') in ids:
            ab=e.get('abilityGameID')
            out.append(((ty,names.get(ab,'%#x'%ab)),ab,t,e.get('duration')))
        elif ty=='targetabilityupdate' and e.get('targetID') in ids:
            out.append((('可選中','可選中' if e.get('targetable') else '不可選中'),0,t,None))
    # 同一場同一動作 0.05 秒內的重複只留一筆
    out.sort(key=lambda r:r[2]); ded=[]
    for r in out:
        if ded and any(x[0]==r[0] and abs(x[2]-r[2])<0.05 for x in ded[-6:]): continue
        ded.append(r)
    if rel_ab is not None:
        starts=[r[2] for r in ded if r[0][0]=='begincast' and r[1] in rel_ab]
        if len(starts)<rel_n: return None
        r0=starts[rel_n-1]
        ded=[(k,ab,t-r0,dur) for k,ab,t,dur in ded]
    return ded

def main():
    d=sys.argv[1]; phases=[p for p in sys.argv[2:] if p in PHASES] or ['p1','p2']; per='--fights' in sys.argv
    rel_ab=tuple(int(x,0) for x in sys.argv[sys.argv.index('--rel')+1].split(',')) if '--rel' in sys.argv else None
    rel_n=int(sys.argv[sys.argv.index('--nth')+1]) if '--nth' in sys.argv else 1
    for phase in phases:
        gid=PHASES[phase][0]
        data={}; fights=[]
        for base,info,evs in load(d):
            rows=rows_for(info,evs,gid,phase,rel_ab,rel_n)
            if rows is None: continue
            fights.append(base)
            for key,ab,t,dur in rows:
                data.setdefault(key,[]).append((t,base,ab,dur))
        title={'p1':'P1 絕命戰士，樂園絕技開始讀條＝31.11','p2':'P2 冰巫女，四劍斬開始讀條−10.3＝0',
               'p3':'P3 暗之巫女，地獄審判開始讀條−14.35＝0','p4':'P4 冰巫女＋暗之巫女，賦形開始讀條−5.23＝0',
               'p5':'P5 潘多拉，光塵之劍開始讀條−5.315＝0'}[phase]
        if rel_ab is not None: title='%s，改以 %s 第 %d 次開始讀條＝0'%(title.split('，')[0],'/'.join('%#x'%x for x in rel_ab),rel_n)
        print('== %s（%d 場）'%(title,len(fights)))
        table=[]
        for key,lst in data.items():
            lst.sort(); clusters=[]
            for item in lst:
                if clusters and item[0]-clusters[-1][-1][0]<GAP: clusters[-1].append(item)
                else: clusters.append([item])
            for n,c in enumerate(clusters,1):
                seen={};
                for item in c: seen.setdefault(item[1],item)
                ts=[x[0] for x in seen.values()]
                ids=sorted({x[2] for x in seen.values() if x[2]})
                durs=sorted({x[3] for x in seen.values() if x[3]})
                table.append((statistics.median(ts),key,n,min(ts),max(ts),len(ts),ids,durs,seen))
        table.sort(key=lambda r:r[0])
        if '--compare' in sys.argv and rel_ab is None:
            compare(phase,table); continue
        print('%-9s %-22s %3s %8s %17s %4s  %s'%('類型','動作','次','中位數','範圍','場數','編號／讀條'))
        for med,(ty,name),n,lo,hi,cnt,ids,durs,seen in table:
            extra='/'.join('%#x'%i for i in ids)+(' 讀條 %s'%('/'.join('%.1f'%(x/1000) for x in durs)) if durs else '')
            print('%-9s %-22s %3d %8.2f  (%7.2f ~ %7.2f) %4d  %s'%(ty,name,n,med,lo,hi,cnt,extra))
            if per:
                print('          '+'  '.join('%s=%.2f'%(b.split('_')[0][:4],seen[b][0]) for b in fights if b in seen))
        print()

# ── 模擬時間（改程式時要跟著改）──
# 鍵：(類型, 動作, 第 n 次)；值：(模擬時間, 程式位置)。模擬時間以各段在 P1完整／P2完整／P3完整 的起點換算：
#   P1：P10 起點 7.43、P11 31.11、P13 93.05、P15 125.48。P2：P20 10.3、P21 25.94、P22 90.1、P23 127.82（P2Schedule.LightRampantAt）、P24 179.35。
#   P3：P31（時間壓縮·絕）起點 22.60、P32（啟示）起點 109.63（P3Schedule.ApocalypseAt）。
#   P4：P41（光與暗的龍詩）起點 28.84（P4Full DarklitAt）、P42（時間結晶）起點 85.37（P4Full CrystallizeAt）。
#   P5：P5完整 的時間＝潘多拉可選中為 0；各輪起點＝PullLeadIn 5.315＋BuildExercise 裡的秒數（見下方 P5_* 常數），
#       三輪光塵之劍、兩輪復樂園、兩輪星靈之劍各自共用段內時間（P51／P52／P53 的 Round.Build），由 _p5_sim() 展開成各列。
# 比較方式：begincast ↔ 模擬開始讀條的節點；cast ↔ 模擬執行技能效果（結算）的節點；可選中 ↔ SetTargetable。
# 不指定讀條秒數的 Cast 在「開始＋技能表讀條秒數」結算（SimActor.Cast：讀條條畫技能表秒數−0.3，再過 0.3 秒結算）。
P10,P11,P13,P15=7.43,31.11,93.05,125.48
P20,P21,P22,P23,P24=10.3,25.94,90.1,127.82,179.35
P31,P32=22.60,109.63
P3_AUTOS=(83.81,91.88,99.94,102.97,108.02,160.37)  # P3Schedule.AutoAttacks
P32_AUTOS=(6.47,13.52,42.69)                       # P3Schedule.ApocalypseAutoAttacks（P32 時間）
P41,P42=28.84,85.37
P4_AUTOS=(22.39,25.42,28.45,63.27)  # P4Schedule.ShivaAutoAttacks
P42_AM,P42_MA=62.90,71.05          # P4Schedule.CrystalAkhMornCastAt、CrystalMornAfahCastAt（P42 時間）
P5_LEAD=5.315                                          # P5完整 PullLeadIn
P51_AT=tuple(P5_LEAD+x for x in (0,113.150,203.974))   # P5完整 FulgentBlade(…, 1～3)
P52_AT=tuple(P5_LEAD+x for x in (37.149,154.464))      # P5完整 ParadiseRegained(…, 1～2)
P53_AT=tuple(P5_LEAD+x for x in (66.071,178.302))      # P5完整 PolarizingStrikes(…, 1～2)
P5_BOX,P5_LOST=P5_LEAD+94.969,P5_LEAD+245.343           # P5完整 PandorasBox、ParadiseLost
P51_AUTOS=(9.152,12.274,15.413,18.604,21.711,35.992)    # P51 Round.AddDialogueAndAutos（每輪）
P51_AUTO_LATE=39.182                                    # 同上，第 2、3 輪才有
SIM={'p1':{
    ('cast','普攻',1):(0.29,'P1Schedule.AutoAttacks[0]'),('cast','普攻',2):(3.32,'P1Schedule.AutoAttacks[1]'),
    ('cast','普攻',3):(6.36,'P1Schedule.AutoAttacks[2]'),
    ('begincast','暴風破',1):(P10,'P1Schedule.OpeningCastAt（P10 零點）'),
    ('cast','暴風破',1):(P10+6.2+0.3,'P10 CastDuration+0.3'),
    ('begincast','連鎖爆印銘刻',1):(P10+7.08+2.05*2+0.89,'P10 CyclonicBreakData.BossTankbusterCastAt'),
    ('cast','連鎖爆印銘刻',1):(P10+7.08+2.05*2+0.89+5.0,'P10 TankbusterCastAt+5.0'),
    ('cast','普攻',4):(26.85,'P1Schedule.AutoAttacks[3]'),
    ('cast','跳回場中',1):(28.45,'P1Schedule.ReturnToCenterAt[0]'),
    ('cast','普攻',5):(29.87,'P1Schedule.AutoAttacks[4]'),
    ('begincast','樂園絕技',1):(P11,'P1Schedule.UtopianSkyAt（對齊基準）'),
    ('cast','樂園絕技',1):(P11+3.97,'UtopianSkyData.ResolveAt'),
    ('可選中','不可選中',1):(P11+3.97,'P11「絕命戰士消失」；P1完整 BossLeavesAt'),
    ('可選中','可選中',1):(80.27,'P1Schedule.BossReturnsAt'),
    ('cast','普攻',6):(81.42,'P1Schedule.AutoAttacks[5]'),
    ('begincast','光焰圓光',1):(81.52,'P1Schedule.FirstGloryAt'),
    ('cast','光焰圓光',1):(81.52+5,'P1完整 Glory（+GloryCast）'),
    ('cast','普攻',7):(P13-3.615,'P13 BeforeMainTimeline −3.615'),
    ('cast','普攻',8):(P13-0.573,'P13 BeforeMainTimeline −0.573'),
    ('begincast','罪壤斷',1):(P13,'P1Schedule.FallOfFaithAt（P13 零點）'),
    ('cast','罪壤斷',1):(P13+9.0,'P13 castEffectAt 9.0'),
    ('cast','浮空拘束',1):(P13+9.58,'P13 lockAt 9.58'),
    ('cast','衝鋒',1):(P13+9.58+2.055,'P13 chargeAt 11.635'),
    ('cast','普攻',9):(P13+22.67,'P13 22.670'),
    ('begincast','光焰圓光',2):(116.96,'P1Schedule.SecondGloryAt'),
    ('cast','光焰圓光',2):(116.96+5,'P1完整 Glory（+GloryCast）'),
    ('cast','普攻',10):(123.92,'P1Schedule.AutoAttacks[6]'),
    ('begincast','連鎖爆印銘刻',2):(P15,'P1Schedule.LastTankbusterAt（P15 零點）'),
    ('cast','連鎖爆印銘刻',2):(P15+5,'P15 TankbusterCast'),
    ('cast','普攻',11):(132.87,'P1Schedule.AutoAttacks[7]'),
    ('cast','跳回場中',2):(132.95,'P1Schedule.ReturnToCenterAt[1]'),
    ('begincast','燃燒擊',1):(P15+10.02,'P15 ExplosionData.TowersAppearAt'),
    ('cast','燃燒擊',1):(P15+10.02+6.5,'P15 ExplosionData.LineAt'),
    ('cast','普攻',12):(146.02,'P1Schedule.AutoAttacks[8]'),
    ('cast','普攻',13):(149.04,'P1Schedule.AutoAttacks[9]'),
    ('begincast','狂暴（光焰圓光）',1):(151.12,'P1Schedule.EnrageAt'),
  },'p2':{
    ('可選中','可選中',1):(4.1,'P2完整 TargetableAt'),
    ('begincast','四劍斬第一擊',1):(P20,'P2完整 SlapAt（對齊基準）'),
    ('cast','四劍斬第一擊',1):(P20+5,'P20 FirstCast'),
    ('begincast','四劍斬第二擊',1):(P20+6.7,'P20 SecondCastAt'),
    ('cast','四劍斬第二擊',1):(P20+6.7+2.5,'P20 SecondCastAt+SecondCast'),
    ('cast','普攻',1):(P20+12.2,'P2完整 FirstAutoAfterSlap（本次新增）'),
    ('cast','跳躍',1):(P21-1.367,'P21 SouthernJumpAt −1.367'),
    ('cast','普攻',2):(P21-0.455,'P21 −0.455'),
    ('begincast','鏡中顯影',1):(P21,'P2完整 DiamondDustAt（P21 零點）'),
    ('cast','鏡中顯影',1):(P21+2.923,'P21 2.923'),
    ('begincast','鑽石星塵',1):(P21+5.091,'P21 5.091'),
    ('cast','鑽石星塵',1):(P21+10.079,'P21 10.079'),
    ('可選中','不可選中',1):(P21+13.165,'P21 13.165'),
    ('cast','天之一擊',1):(P21+25.582,'P21 25.582'),
    ('可選中','可選中',2):(P21+50.139,'P21 50.139'),
    ('cast','普攻',3):(P21+52.290,'P21 52.290'),
    ('begincast','神聖射線',1):(P21+52.409,'P21 52.409'),
    ('cast','神聖射線',1):(P21+57.368,'P21 57.368'),
    ('cast','神聖射線（追加）',1):(P21+58.068,'P21 58.068'),
    ('cast','普攻',4):(P21+60.400,'P21 60.400'),
    ('cast','普攻',5):(P21+63.388,'P21 63.388（另有 P22 −0.789＝89.311，重複）'),
    ('begincast','鏡中奇遇',1):(P22,'P2完整 MirrorAt（P22 零點）'),
    ('cast','鏡中奇遇',1):(P22+2.991,'P22 2.991'),
    ('cast','普攻',6):(P22+5.234,'P22 5.234'),('cast','普攻',7):(P22+8.264,'P22 8.264'),
    ('begincast','鐮踢',1):(P22+11.139,'P22 FirstCast 11.139'),
    ('cast','鐮踢',1):(P22+17.107,'P22 17.107'),
    ('cast','普攻',8):(P22+17.306,'P22 17.306'),('cast','普攻',9):(P22+20.303,'P22 20.303'),
    ('cast','普攻',10):(P22+23.311,'P22 23.311'),('cast','普攻',11):(P22+26.348,'P22 26.348'),
    ('begincast','強放逐',1):(P22+28.259,'P22 強放逐 castAt 28.259'),
    ('cast','強放逐',1):(P22+33.265,'P22 強放逐 effectAt 33.265'),
    ('cast','普攻',12):(P22+34.386,'P22 34.386'),
    ('cast','跳躍',2):(P23-1.182,'P23 −1.182'),
    ('cast','普攻',13):(P23-0.238,'P23 −0.238'),
    ('begincast','光之失控',1):(P23,'P2完整 LightRampantAt（P23 零點）'),
    ('cast','光之失控',1):(P23+4.971,'P23 4.971'),
    ('cast','普攻',15):(P23+7.769,'P23 7.769'),
    ('可選中','不可選中',2):(P23+8.045,'P23 OpenOuterTowers 8.045'),
    ('begincast','強放逐',2):(P23+29.116,'P23 強放逐 castAt 29.116'),
    ('cast','強放逐',2):(P23+34.093,'P23 強放逐 effectAt 34.093'),
    ('可選中','可選中',3):(P23+37.13,'P23 37.13'),
    ('cast','普攻',16):(P23+37.136,'P23 37.136'),
    ('begincast','光之波動',1):(P23+37.223,'P23 37.223'),
    ('cast','光之波動',1):(P23+42.208,'P23 42.208'),
    ('cast','普攻',17):(P24-6.33,'P2完整 AutosBeforeAbsoluteZero（本次新增）'),
    ('cast','普攻',18):(P24-3.30,'P2完整 AutosBeforeAbsoluteZero（本次新增）'),
    ('cast','跳躍',3):(P24-2.94,'P2完整 JumpBeforeAbsoluteZero（本次新增）'),
    ('begincast','絕對零度',1):(P24,'P2完整 AbsoluteZeroAt（P24 零點）'),
    ('可選中','不可選中',3):(P24+10.9-0.9,'P24 RaidwideAt−0.9'),
    ('cast','絕對零度',1):(P24+10.0,'P24 讀條結束（CastSeconds 10）'),
  },'p3':{
    ('可選中','可選中',1):(14.26,'P3Full TargetableAt'),
    ('begincast','地獄審判',1):(14.35,'P3Full HellsJudgmentCastAt（對齊基準）'),
    ('cast','地獄審判',1):(14.35+4,'P3Full HellsJudgmentCastAt+HellsJudgmentCast'),
    ('cast','跳躍（暗）',1):(21.49,'P3Full TeleportAt（瞬移到場中）'),
    ('begincast','時間壓縮·絕',1):(P31,'P3Full RelativityAt（P31 零點）'),
    ('cast','時間壓縮·絕',1):(P31+9.7+0.3,'P31 讀條 9.7＋0.3'),
    ('begincast','限速',1):(P31+14.06,'P31 14.06'),
    ('cast','限速',1):(P31+14.06+5.5,'P31 14.06＋技能表讀條'),
    ('begincast','破盾一擊（讀條）',1):(P31+54.74,'P31 54.74'),
    ('cast','破盾一擊（讀條）',1):(P31+57.78,'P31 57.78'),
    ('cast','破盾一擊（結算）',1):(P31+58.15,'P31 58.15'),
    ('cast','普攻（P3）',1):(P3_AUTOS[0],'P3Schedule.AutoAttacks[0]'),
    ('begincast','脈衝星震波',1):(83.90,'P3Full FirstPulsarCastAt'),
    ('cast','脈衝星震波',1):(83.90+5,'P3Full FirstPulsarCastAt＋技能表讀條'),
    ('cast','普攻（P3）',2):(P3_AUTOS[1],'P3Schedule.AutoAttacks[1]'),
    ('begincast','黑色光環',1):(91.95,'P3Full BlackHaloCastAt'),
    ('cast','黑色光環',1):(97.13,'P3Full BlackHaloHitAt'),
    ('cast','普攻（P3）',3):(P3_AUTOS[2],'P3Schedule.AutoAttacks[2]'),
    ('cast','普攻（P3）',4):(P3_AUTOS[3],'P3Schedule.AutoAttacks[3]'),
    ('begincast','延遲詠唱・遞進',1):(104.32,'P3Full RefrainCastAt'),
    ('cast','普攻（P3）',5):(P3_AUTOS[4],'P3Schedule.AutoAttacks[4]'),
    ('begincast','黑暗狂水（讀條）',1):(P32,'P3Full ApocalypseAt（P32 零點）'),
    ('cast','黑暗狂水（讀條）',1):(P32+4.88,'P32 4.88'),
    ('cast','普攻（P3）',6):(P32+P32_AUTOS[0],'P32 ApocalypseAutoAttacks[0]'),
    ('begincast','啟示（讀條）',1):(P32+8.05,'P32 8.05'),
    ('cast','啟示（讀條）',1):(P32+8.05+4,'P32 8.05＋技能表讀條'),
    ('cast','普攻（P3）',7):(P32+P32_AUTOS[1],'P32 ApocalypseAutoAttacks[1]'),
    ('begincast','碎靈一擊（讀條）',1):(P32+14.17,'P32 14.17'),
    ('cast','碎靈一擊（讀條）',1):(P32+17.24,'P32 17.24'),
    ('cast','碎靈一擊（結算）',1):(P32+17.52,'P32 17.52 ResolveSpiritTaker'),
    ('cast','跳躍（暗）',2):(P32+20.34,'P32 20.34 回場'),
    ('begincast','暗炎噴發（讀條）',1):(P32+23.7,'P32 23.7'),
    ('cast','暗炎噴發（讀條）',1):(P32+27.64,'P32 27.64'),
    ('begincast','至黑之舞（讀條）',1):(P32+31.41,'P32 31.41'),
    ('cast','至黑之舞（讀條）',1):(P32+36.35,'P32 36.35'),
    ('cast','至黑之舞（死刑）',1):(P32+36.81,'P32 BeginDance 36.81'),
    ('cast','至黑之舞（跳躍）',1):(P32+39.599,'P32 Knockback 39.599'),
    ('cast','普攻（P3）',8):(P32+P32_AUTOS[2],'P32 ApocalypseAutoAttacks[2]'),
    ('begincast','脈衝星震波',2):(P32+43.96,'P32 43.96'),
    ('cast','脈衝星震波',2):(P32+43.96+5,'P32 43.96＋技能表讀條'),
    ('cast','普攻（P3）',9):(P3_AUTOS[5],'P3Schedule.AutoAttacks[5]'),
    ('begincast','記憶終結',1):(162.11,'P3Full EnrageCastAt'),
    ('cast','記憶終結',1):(162.11+10,'P3Full EnrageCastAt+EnrageCast（輔助施法者放 40335）'),
    ('可選中','不可選中',1):(175.64,'P3Full BossLeavesAt'),
  },'p4':{
    ('可選中','可選中',1):(0,'P4Full 0 秒 希瓦可選中'),
    ('begincast','賦形',1):(5.23,'P4Full MaterializationCastAt（對齊基準）'),
    ('可選中','可選中',2):(25.41,'P4Full OracleAppearsAt'),
    ('cast','普攻（P4）',1):(P4_AUTOS[0],'P4Schedule.ShivaAutoAttacks[0]'),
    ('cast','普攻（P4）',2):(P4_AUTOS[1],'P4Schedule.ShivaAutoAttacks[1]'),
    ('cast','跳躍（暗）',1):(27.65,'P4Full BossesRepositionAt'),
    ('cast','跳躍（光）',1):(27.65,'P4Full BossesRepositionAt JumpShiva'),
    ('cast','普攻（P4）',3):(P4_AUTOS[2],'P4Schedule.ShivaAutoAttacks[2]'),
    ('begincast','光與暗的龍詩（暗）',1):(P41,'P4Full DarklitAt（P41 零點）'),
    ('begincast','光與暗的龍詩（光）',1):(P41,'P4Full DarklitAt（P41 零點）'),
    ('cast','光與暗的龍詩（暗）',1):(P41+4.7+0.3,'P41 讀條 4.7＋0.3'),
    ('cast','光與暗的龍詩（光）',1):(P41+4.7+0.3,'P41 讀條 4.7＋0.3'),
    ('begincast','光之波動（雙塔讀條）',1):(P41+8.13,'P41 8.13'),
    ('cast','光之波動（雙塔讀條）',1):(P41+8.13+7.7+0.3,'P41 8.13＋讀條 7.7＋0.3'),
    ('begincast','碎靈一擊（讀條）',1):(P41+16.2,'P41 16.2'),
    ('cast','碎靈一擊（讀條）',1):(P41+19.2,'P41 19.2 讀條結束演出'),
    ('begincast','神聖之翼（左）',1):(P41+19.3,'P41 19.3'),
    ('begincast','神聖之翼（右）',1):(P41+19.3,'P41 19.3'),
    ('cast','碎靈一擊（結算）',1):(P41+19.47,'P41 19.47 ResolveSpiritTaker'),
    ('begincast','真夜舞蹈（讀條）',1):(P41+22.35,'P41 22.35'),
    ('cast','神聖之翼（左）',1):(P41+24.2,'P41 24.2 半場刀判定'),
    ('cast','神聖之翼（右）',1):(P41+24.2,'P41 24.2 半場刀判定'),
    ('cast','真夜舞蹈（讀條）',1):(P41+27.27,'P41 27.27 讀條結束演出'),
    ('cast','真夜舞蹈（最遠）',1):(P41+27.78,'P41 27.78'),
    ('cast','真夜舞蹈（最近）',1):(P41+31.02,'P41 31.02'),
    ('cast','普攻（P4）',4):(P4_AUTOS[3],'P4Schedule.ShivaAutoAttacks[3]'),
    ('cast','跳躍（暗）',2):(64.39,'P4Full OracleCenterAt'),
    ('cast','跳躍（光）',2):(64.39,'P4Full OracleCenterAt JumpShiva'),
    ('begincast','死亡輪迴（暗讀條）',1):(65.64,'P4Full AkhMornCastAt'),
    ('begincast','死亡輪迴（光讀條）',1):(65.64,'P4Full AkhMornCastAt'),
    ('cast','死亡輪迴（暗讀條）',1):(65.64+4,'P4Full AkhMornCastAt＋技能表讀條'),
    ('cast','死亡輪迴（光讀條）',1):(65.64+4,'P4Full AkhMornCastAt＋技能表讀條'),
    ('begincast','無盡頓悟（暗讀條）',1):(73.81,'P4Full MornAfahCastAt'),
    ('begincast','無盡頓悟（光讀條）',1):(73.81,'P4Full MornAfahCastAt'),
    ('cast','無盡頓悟（暗讀條）',1):(73.81+6,'P4Full MornAfahCastAt＋技能表讀條'),
    ('cast','無盡頓悟（光讀條）',1):(73.81+6,'P4Full MornAfahCastAt＋技能表讀條'),
    ('cast','跳躍（暗）',3):(84.12,'P4Full RepositionAt'),
    ('cast','跳躍（光）',3):(84.12,'P4Full RepositionAt JumpShiva'),
    ('begincast','時間結晶（暗）',1):(P42,'P4Full CrystallizeAt（P42 零點）'),
    ('begincast','時間結晶（光）',1):(P42,'P4Full CrystallizeAt（P42 零點）'),
    ('cast','時間結晶（暗）',1):(P42+10,'P42 0＋技能表讀條'),
    ('cast','時間結晶（光）',1):(P42+10,'P42 0＋技能表讀條'),
    ('可選中','不可選中',1):(P42+13.1,'P42 13.1 希瓦離場（暗之巫女 14.169，併在同一列）'),
    ('begincast','限速',1):(P42+14.252,'P42 14.252'),
    ('cast','限速',1):(P42+14.252+5.5,'P42 14.252＋技能表讀條'),
    ('cast','跳躍（光）',4):(P42+26.986,'P42 AddJump 26.986'),
    ('begincast','光之巨浪（讀條）',1):(P42+28.355,'P42 WaveCasts[0][0]'),
    ('cast','光之巨浪（讀條）',1):(P42+31.324,'P42 WaveHits[0][0]'),
    ('cast','跳躍（光）',5):(P42+33.456,'P42 AddJump 33.456'),
    ('begincast','光之巨浪（讀條）',2):(P42+34.706,'P42 WaveCasts[1][0]'),
    ('cast','光之巨浪（讀條）',2):(P42+37.723,'P42 WaveHits[1][0]'),
    ('begincast','碎靈一擊（讀條）',2):(P42+44.16,'P42 44.16'),
    ('cast','跳躍（光）',6):(P42+45.309,'P42 AddJump 45.309'),
    ('begincast','神聖之翼（首段）',1):(P42+46.609,'P42 46.609'),
    ('cast','碎靈一擊（讀條）',2):(P42+44.16+2.7+0.282,'P42 44.16＋讀條 2.7＋0.282'),
    ('cast','碎靈一擊（結算）',2):(P42+47.375,'P42 47.375 ResolveSpiritTaker'),
    ('cast','神聖之翼（首段）',1):(P42+46.609+4.4+0.283,'P42 46.609＋讀條 4.4＋0.283'),
    ('begincast','神聖之翼（擊退）',1):(P42+52.758,'P42 52.758 WingCast(0)'),
    ('cast','神聖之翼（擊退）',1):(P42+53.241,'P42 53.241 BeginWing(0)'),
    ('begincast','神聖之翼（後續）',1):(P42+55.343,'P42 55.343'),
    ('cast','神聖之翼（後續）',1):(P42+55.343+0.2+0.25,'P42 55.343＋讀條 0.2＋0.25'),
    ('begincast','神聖之翼（擊退）',2):(P42+57.264,'P42 57.264 WingCast(1)'),
    ('cast','神聖之翼（擊退）',2):(P42+57.697,'P42 57.697 BeginWing(1)'),
    ('cast','跳躍（暗）',4):(P42+61.715,'P42 AddJump 61.715'),
    ('cast','跳躍（光）',7):(P42+61.715,'P42 AddJump 61.715'),
    ('可選中','可選中',3):(P42+P42_AM-0.1,'P42 CrystalAkhMornCastAt−0.1'),
    ('begincast','死亡輪迴（暗讀條）',2):(P42+P42_AM,'P42 CrystalAkhMornCastAt'),
    ('begincast','死亡輪迴（光讀條）',2):(P42+P42_AM,'P42 CrystalAkhMornCastAt'),
    ('cast','死亡輪迴（暗讀條）',2):(P42+P42_AM+4,'P42 CrystalAkhMornCastAt＋技能表讀條'),
    ('cast','死亡輪迴（光讀條）',2):(P42+P42_AM+4,'P42 CrystalAkhMornCastAt＋技能表讀條'),
    ('begincast','無盡頓悟（暗讀條）',2):(P42+P42_MA,'P42 CrystalMornAfahCastAt'),
    ('begincast','無盡頓悟（光讀條）',2):(P42+P42_MA,'P42 CrystalMornAfahCastAt'),
    ('cast','無盡頓悟（暗讀條）',2):(P42+P42_MA+6,'P42 CrystalMornAfahCastAt＋技能表讀條'),
    ('cast','無盡頓悟（光讀條）',2):(P42+P42_MA+6,'P42 CrystalMornAfahCastAt＋技能表讀條'),
    ('begincast','記憶終結（P4）',1):(165.48,'P4Schedule.EnrageCastAt（依輸出扣血且沒打倒時才讀）'),
    ('begincast','絕對零度（P4）',1):(165.48,'P4Schedule.EnrageCastAt（依輸出扣血且沒打倒時才讀）'),
    ('可選中','不可選中',2):(165.66,'P4Full DefeatedAt'),
  },'p5':{}}

def _p5_sim():
    # P5 的各輪共用段內時間，依時間順序展開；同一列名的「第 n 次」照紀錄的編法跨輪連號（普攻 1～26、星靈之劍（後續）1～6 等）。
    s={('可選中','可選中',1):(0,'P5完整 0 秒 潘多拉可選中')}
    count={}
    def add(ty,name,t,where):
        n=count.get((ty,name),0)+1; count[(ty,name)]=n
        s[(ty,name,n)]=(t,where)
    def aa(t,where): add('cast','普攻（P5）',t,where)
    def blade(r):  # P51 Round.Build，r＝第幾輪（1～3）
        o=P51_AT[r-1]; w='P51 第 %d 輪 '%r
        add('begincast','光塵之劍',o,'P5完整 FulgentBlade（P5-1 零點%s）'%('，對齊基準' if r==1 else ''))
        add('cast','光塵之劍',o+5.98,w+'5.98')
        for t in P51_AUTOS[:5]: aa(o+t,w+'普攻 %.3f'%t)
        add('begincast','死亡輪迴（潘多拉讀條）',o+24.90,w+'24.90')
        add('cast','死亡輪迴（潘多拉讀條）',o+32.88,w+'32.88')
        aa(o+P51_AUTOS[5],w+'普攻 %.3f'%P51_AUTOS[5])
        if r>1: aa(o+P51_AUTO_LATE,w+'普攻 %.3f（第 2、3 輪）'%P51_AUTO_LATE)
    def paradise(r):  # P52 Round.Build
        o=P52_AT[r-1]; w='P52 第 %d 輪 '%r
        add('begincast','復樂園',o,'P5完整 ParadiseRegained（P5-2 零點）')
        add('cast','復樂園',o+4.008,w+'4.008')
        for side in ('光','暗'):
            add('begincast','光與暗的孤翼（%s讀條）'%side,o+7.117,w+'7.117')
            add('cast','光與暗的孤翼（%s讀條）'%side,o+14.001,w+'14.001')
        first=14.317 if r==1 else 14.453
        for side in ('光','暗'):
            add('cast','光與暗的孤翼（%s扇形）'%side,o+first,w+'firstCleave %.3f'%first)
            add('cast','光與暗的孤翼（%s扇形）'%side,o+18.081,w+'SecondCleave 18.081')
        if r==1:
            aa(o+23.628,w+'普攻 23.628（第 1 輪）'); aa(o+26.794,w+'普攻 26.794（第 1 輪）')
    def strikes(r):  # P53 Round.Build
        o=P53_AT[r-1]; w='P53 第 %d 輪 '%r
        add('begincast','星靈之劍（首輪）',o,'P5完整 PolarizingStrikes（P5-3 零點）')
        add('cast','星靈之劍（首輪）',o+6.514,w+'BossHitAt(0)')
        for k in range(1,4):
            add('begincast','星靈之劍（後續）',o+8.675+4.645*(k-1),w+'BossCastAt(%d)'%k)
            add('cast','星靈之劍（後續）',o+6.514+4.645*k,w+'BossHitAt(%d)'%k)
        aa(o+22.599,w+'普攻 22.599')
        if r==1: aa(o+25.784,w+'普攻 25.784（第 1 輪）')
    aa(3.159,'P5完整 開場普攻 3.159')
    blade(1); paradise(1); strikes(1)
    add('begincast','潘多拉魔盒',P5_BOX,'P5完整 PandorasBox 0')
    add('cast','潘多拉魔盒',P5_BOX+12.017,'P5完整 PandorasBox 12.017')
    blade(2); paradise(2); strikes(2); blade(3)
    add('begincast','失樂園（讀條）',P5_LOST,'P5完整 ParadiseLost 0（狂暴讀條）')
    add('cast','失樂園（讀條）',P5_LOST+12.035,'P5完整 ParadiseLost 12.035（本體演出）')
    return s
SIM['p5']=_p5_sim()

def compare(phase,table):
    sim=SIM.get(phase,{}); used=set()
    print('%-9s %-14s %3s %8s %17s %4s %9s %7s  %s'%('類型','動作','次','中位數','範圍','場數','模擬','差','程式位置'))
    for med,(ty,name),n,lo,hi,cnt,ids,durs,seen in table:
        k=(ty,name,n); s=sim.get(k)
        if s: used.add(k)
        flag='' if not s else ('  ＊差超過 0.2' if abs(s[0]-med)>0.2 else '')
        print('%-9s %-14s %3d %8.2f  (%7.2f ~ %7.2f) %4d %9s %7s  %s%s'%(ty,name,n,med,lo,hi,cnt,
            '%.3f'%s[0] if s else '—','%+.2f'%(s[0]-med) if s else '—',s[1] if s else '（模擬沒有）',flag))
    for k in sim:
        if k not in used: print('（紀錄沒有）%s %s 第 %d 次：模擬 %.3f  %s'%(k[0],k[1],k[2],sim[k][0],sim[k][1]))
    print()

if __name__=='__main__':
    main()
