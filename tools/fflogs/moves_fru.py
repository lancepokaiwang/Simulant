# 絕 光暗未來殲滅戰首領移動時段偵測（2026-12-15 由 .local 移入版本庫，讓 docs/開發說明/03-撰寫預設.md 的「新增空檔」可以重現）。
# 讀資料夾裡 encounterID 1079 的各場（fetch.ps1 抓回來的 *_info.json、*_events.json），列出指定首領每一段移動，時間相對階段零點。
# 用法（在專案根目錄）：python -I -X utf8 tools/fflogs/moves_fru.py <資料夾> <首領 gameID> <錨點技能編號> <往前秒數> <範圍秒數>
#   例：P3 暗之巫女（gameID 17831）、錨點 0x9D49（地獄審判）往前 14.35 秒為零點、看零點後 190 秒：
#       python -I -X utf8 tools/fflogs/moves_fru.py fflogs_data 17831 0x9D49 14.35 190
#   零點＝錨點技能第一次開始讀條的時間減「往前秒數」（各階段的錨點與秒數同 align_fru.py 檔頭）。
# 判定：相鄰兩筆座標變動超過 0.3 公尺算移動，間隔不到 1.5 秒的併成一段；一段的開始是移動前最後一筆座標的時間。
# 只印時間與座標，不印玩家資料；報告代號只印前 4 碼。
import json,sys,glob,os,math
# 各場首領移動的時段（相對階段零點），位移 >0.3 米且間隔 <1.5 秒的樣本併成一段。
d=sys.argv[1]; gid=int(sys.argv[2]); anchor=int(sys.argv[3],0); back=float(sys.argv[4]); span=float(sys.argv[5])
for path in sorted(glob.glob(os.path.join(d,'*_info.json'))):
    base=path[:-len('_info.json')]
    info=json.load(open(path,encoding='utf-8-sig'))
    if info.get('fight',{}).get('encounterID')!=1079: continue
    evs=json.load(open(base+'_events.json',encoding='utf-8-sig')); evs=evs if isinstance(evs,list) else evs['events']
    st=info['fight']['startTime']
    ids=[a['id'] for a in info['masterData']['actors'] if a['gameID']==gid]
    z=next(((e['timestamp']-st)/1000-back for e in evs if e.get('type')=='begincast' and e.get('abilityGameID')==anchor),None)
    if z is None: print('==',os.path.basename(base)[:4],'no anchor'); continue
    segs=[];last=None;cur=None
    for e in evs:
        t=(e['timestamp']-st)/1000-z
        if not(-5<=t<=span): continue
        for key,idk in (('sourceResources','sourceID'),('targetResources','targetID')):
            r=e.get(key)
            if r and e.get(idk) in ids and 'x' in r:
                p=(r['x']/100-100,r['y']/100-100)
                if last is not None and math.dist(p,last[1])>0.3:
                    if cur and t-cur[1]<1.5: cur[1]=t; cur[3]=p
                    else:
                        cur=[last[0] if t-last[0]<1.5 else t,t,last[1],p]; segs.append(cur)
                last=(t,p)
    print('== %s 零點=%.1f'%(os.path.basename(base)[:4],z+0))
    for s in segs: print('   %+7.2f ~ %+7.2f  (%5.1f,%5.1f)->(%5.1f,%5.1f)'%(s[0],s[1],*s[2],*s[3]))
