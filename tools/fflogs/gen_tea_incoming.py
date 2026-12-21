# 從 FF Logs 公開通關紀錄產生 Simulant/Content/U5a/Data/TeaIncomingData.cs（繁中服分支，2026-12-19，絕 亞歷山大殲滅戰首領傷害 P1；同日延伸到 P2～P4）。
# 做法照 tools/fflogs/gen_fru_incoming.py（絕 光暗未來殲滅戰），這裡只寫不同的地方；設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md
# 與 docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md。
# 用法（在版本庫根目錄）：python -I -X utf8 tools/fflogs/gen_tea_incoming.py [資料夾 [輸出檔 [配置對照表]]]
#   資料夾預設 fflogs_data/tea（不進版本庫），輸出檔預設 Simulant/Content/U5a/Data/TeaIncomingData.cs。
#   配置 A～E 對應哪一場寫在配置對照表（本機，每行「A<Tab>場次前綴」），預設是資料夾上一層的 tea_lineups.txt（fflogs_data/tea_lineups.txt）。
#   繁中服分支（2026-12-19）：原本固定讀版本庫根目錄的 fflogs_data/tea_lineups.txt，在工作樹裡跑時找不到（資料只在主資料夾）；
#   改成跟著資料夾找，也可以用第三個參數指定。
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
#     開怪前（對齊後小於 0）的項目放在 0 秒（同絕 光暗未來殲滅戰 P1）。
#     紀錄裡活水倒得比模擬慢的場次（模擬 65.56 倒下、68.69 限制器減檔），P1A 在模擬時間 68.69 之後還有項目；照紀錄的時間保留，
#     執行時到限制器減檔就停止 P1A，這些不會放。
#   P1B（限制器減檔 → P2）：零點＝正義飛踢（18516）的 cast − 28.09 秒（模擬 TeaP1Data.LimitCutAt 68.69；正義飛踢 − 第一發阿爾法之劍
#     每一場都是 18.58 ± 0.03 秒〔FF Logs〕）；結束＝正義飛踢。零點前施放、零點時還在的狀態放在 0 秒（同絕 光暗未來殲滅戰 P2～P5）。
#   出招計數（綁定）兩段各自從 1 數起。
#
# 規則（和絕 光暗未來殲滅戰不同的地方）：
# - 招式：P1_ABILITIES（設計文件的呼叫點）。自動挑出的清單（15 場裡至少 2 場、非持續傷害、打到隊員）和它不同時印出差異。
#   不收慢場才有的招式（使用者那場沒有，模擬也沒做）：EXCLUDED。0 傷害（無敵、迴避）沒有 unmitigatedAmount，不算樣本。
# - 物理或魔法：FF Logs 技能表的 type（128＝物理、1024＝魔法）〔FF Logs〕；另外照絕 光暗未來殲滅戰用 multiplier 比較兩種假設，
#   結果不同時印 WARNING，multiplier 明顯偏向另一種（平均誤差小 0.005 以上）時改用 multiplier 的結果。
# - 首領身上的狀態：來源是看得見的敵人（gameID < 1000000）時用它自己身上的；看不見的輔助角色（萬變水波等）用該段的主要首領
#   （P1A 有生命活水 11335、P1B 巡航驅逐者 11342）〔自訂〕。計畫的 Target −1＝P1 的任何一個敵人（活水、手、人偶、巡航驅逐者），
#   同一時間、同一施放者、同一狀態只留一筆（同絕 光暗未來殲滅戰）。
# - 減傷表：絕 光暗未來殲滅戰的表（等級 100）加上等級 80 的狀態〔攻略：等級 80 的技能說明〕，用 multiplier 驗證。
# - 寵物：寵物施放的狀態（例如熾天使的炽天的幕帘、召喚獸的守護之光）算給主人的位置〔自訂；絕 光暗未來殲滅戰的產生器不收寵物的狀態〕。
#   治療照絕 光暗未來殲滅戰：寵物的治療 Source −1（一定放）。
# - 死刑組（Buster）：絕 亞歷山大殲滅戰 P1 的流體擺動一定打活水的仇恨目標（MT）、流體強襲打手的仇恨目標，不用換人，全部 0。
# - 出血：沒有。持續傷害（水毒 Dropsy）是慢場才有的，不收。
# - 招式傷害、護盾量、練習者治療量：15 場合併。招式傷害只用 P1（開怪到正義飛踢）；護盾量與治療量用整場（全部都是等級 80）。
# - 驗證用的紀錄倍率：multiplier 大於 1 時（FF Logs 的值不可信）改用實際扣血 ÷ 未減傷（rec_mult）。
# - 未減傷的比例不收「帶著先前留下的水屬性耐性大幅降低（1025）被魔法招式打到」的樣本（Log.water_vuln）。
# - 出招計數：Autos 另外加上不一定打到人的污染蒸氣與萬變水波本體；出招間隔只看模擬的範圍（P1A 到 68.69 秒），
#   並檢查 15 場在這個範圍裡的出招次數相同（目前 P1A 6 次、P1B 4 次）。
# - 假隊友計畫：每一組配置用它自己那一場。
#
# P2～P4（2026-12-19 延伸；設計文件〈階段與零點〉，零點都用 15 場核對過，見執行時印出的〈對齊〉）：
#   P2：零點＝正義飛踢（18516）的 cast（15 場都只有 cast）；範圍到時間停止（18522）開始讀條。
#   P3：零點＝時間停止開始讀條；範圍到 P4 的零點。
#   P4：零點＝終審判決（18557）開始讀條 − 61.84 秒（TeaP4Data.VerdictCastAt）；範圍到戰鬥結束。
#   P4 分段對齊（審查修正 2026-12-19）〔FF Logs〕〔記錄檔〕：模擬（使用者的記錄檔）在神聖大審判第一次到第二次之間和 FF Logs 不同
#     （15 場彼此差不到 0.8 秒，模擬的神聖大審判第一次早 2.91 秒、第三次加重誅罰早 5.95 秒，第二次神聖大審判又對得上；log0 與配置 E
#     那一場的第二次神聖大審判比其他 13 場早 4.4 秒）。所以用每一場自己的讀條當錨點（P4_ANCHORS：神聖大審判第一次 → 279.41、
#     第三次加重誅罰 → 302.72、神聖大審判第二次 → 327.87），第一個錨點之前照零點，之後各段用前一個錨點的位移（錨點之後的機制和錨點的
#     間隔在兩邊相同）。紀錄的這一段比模擬長（overlap 秒）時，段尾的 2 × overlap 秒線性壓縮到模擬的 overlap 秒（見 piecewise），
#     時間不會倒退、也不丟項目；比模擬短時中間留空。執行時印出各錨點附近的讀條和模擬的差。
#   段尾對齊〔FF Logs〕〔自訂〕：P2、P3 的長度看擊殺快慢（15 場 P2 151.8～196.1 秒、P3 274.3～310.4 秒），階段內的招式都以零點對齊
#     （15 場差不到 0.5 秒），但最後一小段固定以下一階段的零點對齊：
#     P2 最後一隻首領不可選中 → 時間停止 15 場都是 7.47～7.51 秒（模擬 174.35 → 181.85）；
#     P3 至尊亞歷山大不可選中 → P4 零點 15 場都是 19.54～19.60 秒、神聖審判在 P4 零點前 5.94 秒（差 0.11 秒；模擬 283.54、296.99、303.05），
#     神聖審判前的減傷、護盾、坦克三級極限技都在這一段。
#     所以 P2 從最後一隻首領不可選中起、P3 從 max(殘暴正義號不可選中 + 1.5 秒, 至尊亞歷山大不可選中 − 10 秒) 起，改用
#     「模擬的段長 − 距離段尾的秒數」（P2 181.85、P3 303.05，TeaSchedule 的起點相減）。
#     這一場比模擬慢時，分界之前、對到模擬時間已經進入段尾那一小段的項目不收（模擬那時已經在轉場）；比模擬快時，中間沒有項目。
#   首領對象：P2 −1＝殘暴正義號 11340、−2＝巡航驅逐者 11342；P3 至尊亞歷山大 11347、殘暴正義號、巡航驅逐者、真心 11346 都合併到 −1〔自訂〕
#     （執行時 −1 是當時在場的主要首領）；P4 −1＝完美亞歷山大 11349。
#   招式：PHASE_ABILITIES（手寫，和自動挑出的比對並印出差異），只有失誤才會打到、0 傷害（命令判定）與模擬另外處理的（光子砲）不收（PHASE_EXCLUDED）。
#     P1 的招式只用 P1 的樣本（P1 的數值不變）；同一個編號在 P2～P4 幾個階段都有時合併樣本。
#     審查修正（2026-12-19，P2）：合併後某一階段一邊（坦克或非坦克）自己的樣本少於 3 筆、而合併的那一邊夠時，招式表那一邊的值全部來自
#     別的階段（超級跳躍 18506：P2 只有非坦克被跳 5 筆，坦克 16 筆都在 P3 的坦克引導〔FF Logs〕）。這種階段另外輸出自己的比例
#     （SegmentAbilities，執行時 TeaIncomingChoice.TryGetAbility 優先查它）：有樣本的一邊用該階段的中位數，缺的一邊用比例推論〔推論〕。
#     沒有樣本、或樣本少於 3 筆的一邊（坦克或非坦克）用 P2～P4 的非坦克÷坦克比例推論〔推論〕（P1 照舊：有 1 筆就用）。
#   分攤（SHARED）：執行時 IncomingHit(shared: true) 每人扣 1/n，所以資料是一個人單吃的量＝每人的比例 × 同一個分攤的人數〔FF Logs〕。
#     只收紀錄證實「人數越多每人越少」的（衝擊波、連帶神判、株連、淨化射線、坦克的加重誅罰）、設計文件指定的群體斷罪，
#     與兩位坦克一起吃的雙重火箭拳擊（每次 2 位坦克、同一個 packetID）。
#     人數（審查修正 2026-12-19）：同一招 0.3 秒內打到的人裡，同一個 packetID 的算一個分攤。群體斷罪是兩組各 4 人同時結算（同一下兩個
#     packetID），以前把兩組當成 8 人一起分，單吃量多算一倍。
#   正義衝擊狂潮（18551）：殘暴正義號每放一下傷害提高一層，第 n 下＝第一下 × (1 + 每層增幅 × (n − 1))；每層增幅由紀錄的各下中位數算出
#     （CrashingWaveStep），招式表裡是第一下的量。
#   非最終審判的持續傷害：FF Logs 的 Combined DoTs（500000）裡、目標身上有非最終審判（α/β/γ/δ）時的每一跳（含吸收），以最大血量比例的中位數
#     輸出 NisiDot（坦克、非坦克分開）。
#   非最終審判的持續傷害是實際扣的血（已含當時的減傷；坦克與非坦克的絕對值幾乎一樣），執行時不要再套減傷表〔FF Logs〕。
#   團輔（RAID_BUFF_CASTS／RAID_BUFF_STATUS）與持續回復（REGEN）的狀態：只放動作與狀態圖示，不進減傷表、不影響傷害（設計文件）。
#     團輔的演出用技能編號挑施放事件；持續回復的狀態以紀錄裡「隊員給隊員、有持續回復的跳數」為準。施放對象是寵物或召喚物的略過。
#     同一來源、同一對象、同一狀態接連施加（下一筆在上一筆結束後 ICON_MERGE_GAP 秒內）的合併成一筆（審查修正：圖示會佔狀態槽，
#     庇護所範圍 1912 進出一次就是一筆）。零點時已生效的不合併。
#   P2 段尾空窗（審查修正 2026-12-19）〔推論〕：打得快的配置首領倒得比模擬早，「最後一隻首領不可選中」對到的模擬時間到段尾對齊的分界
#     （模擬約 174.35）之間沒有紀錄，模擬這段仍有雙重火箭拳擊、超級跳躍、第三次龍捲風與普攻（第二發光子砲之後要補血）。
#     借用配置 A 那一場（P2_DONOR，15 場裡 P2 最長、這幾招都打過）同一段：狀態與演出只借來源位置職業相同的，職業不同時只借職能技能
#     （坦克的鐵壁、雪仇，近戰的牽制，法系的昏亂）；治療全部借（量 × 這一組 ÷ 配置 A 的血量上限；來源職業不同時，持續回復的跳數改成
#     一般治療，不顯示別的職業的狀態），而且從第二發光子砲（P2_PHOTON2_SIM）起借：打得快的那幾場首領在光子砲之後很快就倒了，
#     那時的治療只夠補到那個程度，沒有為第三次龍捲風補滿；和這一組自己的治療重疊的部分只是溢補（不超過血量上限）。
#     粗略的離線推算（只算減傷表、護盾、治療與假補師補坦克，光子砲後的普攻照 FF Logs 暫停）：借之前 B～E 的非坦克在第三次龍捲風全倒，
#     借之後最低血量都大於 0。P3 段尾對齊的空窗（配置 E 244.79～273.51）模擬沒有傷害，不借。
#   P3 正義衝擊狂潮的空窗（審查修正 2026-12-20）〔推論〕：模擬沒開依輸出扣血時正義衝擊狂潮固定打 8 下（SIM_WAVES，最後一下 240.53），
#     紀錄裡殘暴正義號在第 8 下之前就倒下的配置（A 6 下、D 7 下），倒下之後沒有為後面幾下放的減傷、護盾與治療（那一場沒有這幾下；
#     以前只檢查了配置 E 的段尾空窗）。從這一組殘暴正義號不可選中（以零點起算的模擬時間）起，到借用那一場殘暴正義號不可選中止，
#     借用另一組打滿 8 下以上的配置同一段，規則同 P2 段尾空窗（狀態與演出只借職業相同的位置與職能技能，治療全部借、量依血量上限換算）。
#     借誰：打滿 8 下的配置裡同職業的位置最多的（平手取名稱在前的）〔自訂〕。和這一組自己的治療重疊的部分只是溢補。
#   超級跳躍（審查修正 2026-12-20）〔FF Logs〕：18506 同一個編號有兩種。P2 與次元斷絕打最遠的人（非坦克約 0.24 倍血量、次元斷絕的坦克
#     2 筆約 0.10）；時空潛行由 ST 在最東邊引導的那一下（P3 在次元斷絕段落 P3_WORMHOLE_SIM 之前）坦克約 0.60 倍（14 筆）。
#     以前合在一起，招式表的坦克用到時空潛行的量（次元斷絕被跳的人是坦克時多扣約 6 倍），非坦克÷坦克的比例也被它拉低。
#     招式表的 18506 改成不含時空潛行的樣本，時空潛行另外輸出 InceptionSuperJump（執行時 TeaP3Data.SuperJumpScale 換算）。
#   零點時還在的狀態（carried）放在 0 秒、排在同一時間的最前面，數量輸出在 CarriedCount（執行時只在單獨從頭開始時放；從中途開始時起點之前的都不放，接續上一段時只補上一段沒放到的）。
#   P4 加重誅罰（審查修正 2026-12-20）〔FF Logs〕〔自訂〕：模擬（使用者的記錄檔）三次加重誅罰都是兩位坦克一起分攤三下（TeaP4.PunishmentStack，
#     少一人算人數不足），誅罰打一仇（MT → ST → MT）。15 場的打法不同：配置 A、B、D、E 那一場第 2、3 次，配置 C 那一場第 1、2 次，是一仇開無敵
#     （死鬥、行屍走肉、神聖領域、超火流星）單吃三下和誅罰，另一位坦克不吃（15 場「一個分攤的人數」中位數是 1）。照紀錄放計畫時，模擬裡
#     跟著分攤的另一位坦克身上沒有減傷，三下約 1.64 倍血量，假補師的補血又先給血量 1 的那位，一定陣亡（離線推算五組都會）。所以：
#     (1) 另一位坦克借用同一場「他自己分攤的那一次」（同一個人、同一個職業）的計畫，平移到這一次：他身上的減傷與護盾（不含無敵與首領方的減傷）、
#         這些狀態的技能演出、第一下前 0.5 秒到第三下後 PUN_HEAL_AFTER 秒他收到的治療。這一次已經有同一來源、同一狀態的不重複放。
#     (2) 一仇的無敵要蓋住模擬的三下與誅罰，誅罰結算後至少再留 PUN_MARGIN 秒（配置 A 的死鬥、配置 D 的神聖領域只多 0.2、0.1 秒，排程稍慢就失效；
#         配置 A 那一場的 ST 就是死鬥比誅罰早 0.3 秒結束而陣亡）：不夠時往後移（演出一起移），死而不僵改成延長秒數（最長 10 秒）。
#     配置 C 那一場第 3 次和模擬一樣是兩位坦克一起分攤（不用借），MT（戰士）吃誅罰時只開了復仇，紀錄裡當場陣亡〔FF Logs〕；
#     模擬多了假補師補坦克（每 1.25 秒最多 20%），離線推算（審查用，不在這個檔案）三下後約剩 40%、誅罰前補滿、誅罰後約剩 18%，
#     所以不另外加減傷〔推論〕。練習者是補師（非示範）時只剩一位假補師，要自己補。
#   陣亡的空窗（審查修正 2026-12-20；整合時改成 P2～P4 都做，原本只做 P4）〔FF Logs〕〔推論〕：紀錄裡陣亡到復活（衰弱或瀕死附加）之間，那個人沒有收到任何治療與狀態，
#     模擬裡他沒死，接下來的機制照樣打他。這段時間裡同一來源、同一技能在 DEAD_HEAL_GAP 秒內補了至少 DEAD_MIN_OTHERS 位其他隊員的全體治療，
#     照那幾位的中位數比例（× 他的血量上限）補給他；同一來源、同一狀態在 DEAD_STATUS_GAP 秒內給了至少 DEAD_MIN_OTHERS 位的，也給他一份
#     （秒數取中位數，護盾量取有紀錄的中位數，沒有時 0＝用 ShieldSize）。單體治療不補（不知道當時會補誰）。
#     繁中服分支（2026-12-20，整合）：離線存活推算（TeaIncomingSurvival）找到 P3 也有：配置 B 那一場 MT 133.17～140.23、配置 C 那一場 D1 174.89～181.43
#     （淨化射線前沒人補他，模擬裡他沒死、照樣吃淨化射線）；P2（配置 D 的 H1）也一樣處理。P1 不做：P1 的資料維持延伸之前的版本
#     （TeaIncomingDataTests.P1PlansUnchangedApartFromIcons；配置 A 那一場 D3 在 P1A 45.81～54.32 陣亡，沒有這一步離線推算也活得下來）。
#   出招前的血量（HpCheckpoints，繁中服分支 2026-12-20，整合）〔FF Logs〕〔自訂〕：P2～P4 每一場每一招（不含普攻）結算前被打到的人的血量比例，
#     坦克、非坦克各取中位數（HP_CHECKPOINT_GAP 秒內同一招算同一下；血量＝傷害事件的 hitPoints ＋ 這一下扣的 − 溢出，事件時間用 calculateddamage）。
#     執行時同一招打到人之前，假補師把被打到的人補到這個比例（TeaPreset.ApplyHpCheckpoints）。原因：模擬的分配（號碼、判決、分工）是隨機的，
#     紀錄的治療補的是那一場被打的人；離線推算裡配置 B、C、D 的 P3 在部分號碼下，次元斷絕被打的人到淨化射線（非坦克未減傷約 0.9 倍血量、
#     15 場結算前幾乎都滿血）還沒補滿就陣亡。只補不扣，只在紀錄那一下的血量比模擬高時補。P1 不做（P1 綁定出招次數、和紀錄的秒數不一定對得上）。
#   出招計數與綁定：P2～P4 先不產生（HitStarts 空），一律照紀錄的時間放。
import json, glob, collections, os, sys, statistics, bisect, math

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
D = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'fflogs_data', 'tea')
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(ROOT, 'Simulant', 'Content', 'U5a', 'Data', 'TeaIncomingData.cs')
LINEUP_FILE = sys.argv[3] if len(sys.argv) > 3 else os.path.join(os.path.dirname(os.path.abspath(D)), 'tea_lineups.txt')
# 資料夾所在的版本庫（主資料夾）：檢查資料檔裡沒有本機路徑用。
DATA_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(D)))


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
BRUTE, PRIME, TRUE_HEART, PERFECT = 11340, 11347, 11346, 11349   # 殘暴正義號、至尊亞歷山大、真心、完美亞歷山大
P1_ENEMIES = {LIQUID, HAND, DOLL, RAGE, CHASER}
# 計畫的首領對象：段 → {敵人 gameID: Target}（−1＝該段的主要首領，−2＝第二個首領，只有 P2 的巡航驅逐者）。
SEG_ENEMY = {
    'A': {g: -1 for g in P1_ENEMIES},
    'B': {g: -1 for g in P1_ENEMIES},
    'P2': {BRUTE: -1, CHASER: -2},
    'P3': {PRIME: -1, BRUTE: -1, CHASER: -1, TRUE_HEART: -1},
    'P4': {PERFECT: -1},
}
# 看不見的輔助角色打的傷害，驗證時首領方的狀態用這幾隻身上的聯集（P1 照舊只用一隻）。
# 審查修正（2026-12-19，P2）：P2 只用殘暴正義號（執行時 TeaPreset.IncomingHit 不給 source 時也只讀主要首領，也就是殘暴正義號）。
# P2 輔助角色的招式（衝擊波、衝擊雷、寒冰飛彈、地雷爆炸，都是殘暴正義號的機制）15 場 281 筆的倍率在 ±0.03 以內的比例：只看殘暴正義號
# 270／281（96.1%）、殘暴正義號＋巡航驅逐者的聯集 245／281（87.2%）、不看首領 226／281（80.4%）、只看巡航驅逐者 201／281（71.5%）〔FF Logs〕。
# 以前用兩隻的聯集（巡航驅逐者身上的雪仇等會被誤算進來）。
SEG_MAIN = {'A': {LIQUID}, 'B': {CHASER}, 'P2': {BRUTE}, 'P3': {PRIME, BRUTE, CHASER, TRUE_HEART}, 'P4': {PERFECT}}
FLUID_SWING = 18864
JUSTICE_KICK = 18516          # 0x4854
TIME_STOP = 18522             # 0x485A 時間停止（P3 零點：開始讀條）
FINAL_WORD = 18557            # 0x487D 終審判決（P4：開始讀條在 P4 時間 61.84）
VERDICT_CAST_SIM = 61.84      # TeaP4Data.VerdictCastAt
SIM_P2_LEN = 181.85           # TeaSchedule.P3 − TeaSchedule.P2：模擬的 P2 長度
SIM_P3_LEN = 303.05           # TeaSchedule.P4 − TeaSchedule.P3（TeaP3.EndsAt）：模擬的 P3 長度
P3_TAIL_AFTER_BRUTE = 1.5     # P3 段尾對齊的分界：殘暴正義號不可選中之後（最後一下正義衝擊狂潮之後的治療仍以零點對齊）〔自訂〕
P3_TAIL_BEFORE_PRIME = 10.0   # 或至尊亞歷山大不可選中之前 10 秒，取晚的（神聖審判前的減傷從不可選中前後開始放）〔自訂〕
FLUID_SWING_SIM = 11.25       # TeaP1Data.FluidSwingAt[0]
SUPER_JUMP = 18506            # 0x484A 超級跳躍
P3_WORMHOLE_SIM = 133.43      # TeaP3 的「次元斷絕」段落起點：P3 在這之前的超級跳躍是時空潛行由 ST 引導的那一下（見檔頭）
SIM_WAVES = 8                 # 模擬沒開依輸出扣血時正義衝擊狂潮固定打 8 下（TeaP3Data.CrashingWaveCount）
SIM_LAST_WAVE = 219.25 + 3.04 * (SIM_WAVES - 1)   # TeaP3Data.CrashingWaveAt(8)
LC_BEFORE_JK = 28.09          # 正義飛踢 − 限制器減檔（模擬 96.78 − 68.69）
COMBINED_DOTS = 500000
COMBINED_HOTS = 'Combined HoTs'
REGENERATION = 1302
AUTO_ATTACK = 18808
NISI = {2222: 'α', 2223: 'β', 2137: 'γ', 2138: 'δ'}   # 非最終審判（Final Decree Nisi）α／β／γ／δ 的狀態
CRASHING_WAVE = 18551         # 0x4877 正義衝擊狂潮（每放一下，殘暴正義號傷害提高一層）
GRAND_JUDGMENT = 18574        # 0x488E 神聖大審判（讀條）
PUNISHMENT_CAST = 18578       # 0x4892 加重誅罰（讀條）
# P4 分段對齊的錨點：(技能, P4 裡第幾次開始讀條, 模擬的 P4 時間, 模擬的來源)〔記錄檔〕
P4_ANCHORS = [(GRAND_JUDGMENT, 1, 279.41, 'TeaP4Data.GrandJudgmentAt[0]'),
              (PUNISHMENT_CAST, 3, 302.72, 'TeaP4Data.PunishmentAt[2]'),
              (GRAND_JUDGMENT, 2, 327.87, 'TeaP4Data.GrandJudgmentAt[1]')]
# 印對齊殘差用：P4 首領讀條（技能, 第幾次）→ 模擬的時間（TeaP4Data：加重誅罰 PunishmentAt、誅罰 +7.19、神聖大審判 GrandJudgmentAt、株連 +14.21）
SIM_P4_CASTS = collections.OrderedDict([
    ((PUNISHMENT_CAST, 1), 163.15), ((18577, 1), 163.15 + 7.19), ((PUNISHMENT_CAST, 2), 263.11), ((18577, 2), 263.11 + 7.19),
    ((GRAND_JUDGMENT, 1), 279.41), ((18580, 1), 279.41 + 14.21), ((PUNISHMENT_CAST, 3), 302.72), ((18577, 3), 302.72 + 7.19),
    ((GRAND_JUDGMENT, 2), 327.87), ((18580, 2), 327.87 + 14.21)])
SIM_P4_NAMES = {PUNISHMENT_CAST: '加重誅罰', 18577: '誅罰', GRAND_JUDGMENT: '神聖大審判', 18580: '株連'}
# P4 加重誅罰的坦克配合（審查修正 2026-12-20，見檔頭〈P4 加重誅罰〉）：模擬的時間（TeaP4Data）與三次的一仇（誅罰的目標）。
PUN_SIM = [163.15, 263.11, 302.72]    # TeaP4Data.PunishmentAt
PUN_STACKS = [6.16, 7.23, 8.30]       # TeaP4Data.PunishmentStackDelays（三下分攤）
PUN_BUSTER = 12.15                    # TeaP4Data.PunishmentBusterDelay（誅罰結算）
PUN_TOP = [0, 1, 0]                   # 一仇：MT → 第一次誅罰後 ST 挑釁 → 第二次後 MT 挑釁（TeaP4.AddPunishment）
PUN_MARGIN = 1.0                      # 一仇的無敵在誅罰結算後至少再留這麼多秒〔自訂〕
PUN_HEAL_AFTER = 3.5                  # 借用治療：第一下前 0.5 秒到第三下後這麼多秒（誅罰結算前）〔自訂〕
FLOOR_STATUS = {82: '神聖領域', 1836: '超火流星', 409: '死鬥', 810: '行屍走肉', 811: '死而不僵', 3255: '出死入生'}
WALKING_DEAD = 811                    # 死而不僵：被補滿就提早結束，紀錄的秒數不固定，最長 10 秒〔攻略〕
WALKING_DEAD_MAX = 10.0
# P4 紀錄裡陣亡到復活之間（見檔頭〈陣亡的空窗〉）：同一來源、同一技能（狀態）在這麼多秒內給了至少 DEAD_MIN_OTHERS 位其他隊員的算全體
DEAD_HEAL_GAP, DEAD_STATUS_GAP, DEAD_MIN_OTHERS = 0.3, 0.5, 3
WEAKNESS = {43, 44}                   # 衰弱、瀕死：復活的時間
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
# P2～P4：該階段首領的普攻（不算出招；P2～P4 目前不綁定，只照絕 光暗未來殲滅戰的寫法標出來）。
AUTOS = {'A': [18808, 18809, 19278, 18462, 18869], 'B': [], 'P2': [18810, 18811], 'P3': [18812], 'P4': [19083]}
SIM_LIMIT_CUT = 68.69         # TeaP1Data.LimitCutAt：P1A 在模擬裡的長度（出招間隔只看這個範圍）
SEGS = ['A', 'B', 'P2', 'P3', 'P4']
SEG_LABEL = {'A': 'P1A（開怪 → 限制器減檔）', 'B': 'P1B（限制器減檔 → 正義飛踢）', 'P2': 'P2（正義飛踢 → 時間停止）',
             'P3': 'P3（時間停止 → P4 零點）', 'P4': 'P4（P4 零點 → 戰鬥結束）'}
# 輸出的欄位名稱（P1A_A…）與段落編號（IncomingPhase.Number：P1A 1、P1B 2、P2 3、P3 4、P4 5）
SEG_FIELD = {'A': 'P1A', 'B': 'P1B', 'P2': 'P2', 'P3': 'P3', 'P4': 'P4'}
SEG_NUMBER = {'A': 1, 'B': 2, 'P2': 3, 'P3': 4, 'P4': 5}
# 有綁定（出招計數）的段落：只有 P1（設計文件：P2～P4 先不產生綁定）
ANCHOR_SEGS = {'A', 'B'}
PHASES = ['P1', 'P2', 'P3', 'P4']
PHASE_OF = {'A': 'P1', 'B': 'P1', 'P2': 'P2', 'P3': 'P3', 'P4': 'P4'}
# P2～P4 每一招（處理成功時會打到人的；名稱照繁中客戶端的技能表〔記錄檔〕，見 Simulant/Content/U5a/Enums.cs）
P2_NAMES = {18516: '正義飛踢', 18810: '普攻（巡航驅逐者）', 18811: '普攻（殘暴正義號）', 18882: '龍捲風', 18496: '衝擊波', 18497: '衝擊雷',
            18511: '寒冰飛彈', 18514: '地雷爆炸', 18502: '大火炎放射（P2）', 18492: '終審閉庭', 18503: '雙重火箭拳擊', 18506: '超級跳躍'}
P3_NAMES = {18529: '重罰神判', 18531: '誓約神判', 18539: '阿爾法之劍（P3）', 18540: '大火炎放射（P3）', 19072: '神罰射線',
            18812: '普攻（至尊亞歷山大）', 19074: '神聖火焰', 18524: '審判結晶', 18546: '乙太炸彈', 19080: '結晶破碎', 18530: '連帶神判',
            18506: '超級跳躍', 18484: '阿爾法之劍', 18883: '超級摧毀者衝擊（P3）', 18535: '罪惡感（4867）', 18536: '罪惡感（4868）',
            18537: '罪惡感（4869）', 19025: '淨化射線', 19075: '百萬神聖', 18550: '正義風暴', 18551: '正義衝擊狂潮', 18554: '神聖審判'}
P4_NAMES = {19083: '普攻（完美亞歷山大）', 18572: '個體斷罪', 18573: '群體斷罪', 18528: '污名神判', 18530: '連帶神判', 18529: '重罰神判',
            18579: '加重誅罰（分攤）', 18577: '誅罰', 18565: '正義之躍', 18580: '株連'}
PHASE_ABILITIES = {'P1': P1_ABILITIES, 'P2': sorted(P2_NAMES), 'P3': sorted(P3_NAMES), 'P4': sorted(P4_NAMES)}
# 不收的招式（各段）：只有失誤才會打到、0 傷害、或模擬另外處理的〔FF Logs〕〔記錄檔〕
EXCLUDED_P2 = {
    18487: '光子砲：把血量打到 1，模擬自己處理（TeaP2 的 SetHpToOne），不算比例',
    18498: '懲戒波：壓縮的持有者陣亡時的全場（失誤）', 18499: '懲戒雷：同上（失誤）',
    18507: '末世宣言（失誤）', 18508: '末世宣言（失誤）', 18517: '雷射戰輪（失誤）', 18515: '地雷大爆炸（失誤）',
    18518: '死刑判決（狂暴）',
}
EXCLUDED_P3 = {
    18508: '末世宣言（失誤，15 場只有 1 場）', 18519: '十字聖禮（失誤，15 場只有 1 場）',
}
EXCLUDED_P4 = {
    19039: '行動命令：處理成功時 0 傷害（命令的判定）', 19040: '靜止命令：同上',
    18560: '行動命令失敗（失誤）', 18561: '靜止命令失敗（失誤）', 18563: '命令失敗的處罰（失誤）',
    18569: '十字聖禮（失誤）', 18566: '拜火聖禮（失誤，15 場只有 1 場）', 18576: '神聖大審判的結算（失誤）',
    18531: '誓約神判：P4 這一招幾乎 0 傷害（中位數 < 0.001），P3 才有傷害；P4 不要對它呼叫首領傷害',
}
PHASE_EXCLUDED = {'P1': {a: '慢場才有的招式' for a in EXCLUDED}, 'P2': EXCLUDED_P2, 'P3': EXCLUDED_P3, 'P4': EXCLUDED_P4}
NAMES = dict(P1_NAMES)
for _names in (P2_NAMES, P3_NAMES, P4_NAMES):
    for _a, _n in _names.items():
        NAMES.setdefault(_a, _n)
# 分攤（資料是一個人單吃的量；執行時 IncomingHit 要帶 shared: true）
SHARED = {18496: '衝擊波', 18503: '雙重火箭拳擊（兩位坦克）', 18530: '連帶神判', 18573: '群體斷罪', 18579: '加重誅罰（分攤）', 18580: '株連',
          19025: '淨化射線'}
# P2～P4 推論另一邊時，一邊至少要有幾筆樣本（P1 照舊 1 筆）
MIN_SIDE = 3
# 團輔：施放的技能（演出）與狀態（只放圖示）〔FF Logs：15 場都有出現〕；名稱照設計文件。
# 四色技巧舞步結束另有 33218（同一人 0.5～0.7 秒後的第二個事件），不收，免得演出兩次。
RAID_BUFF_CASTS = {16552: '占卜', 16196: '四色技巧舞步結束', 16011: '進攻之探戈', 16192: '雙色標準舞步結束', 24405: '神秘環', 7520: '鼓勵',
                   3557: '戰鬥連禱', 7396: '義結金蘭', 118: '戰鬥之聲', 25801: '灼熱之光', 34675: '星空構想', 37023: '太陽神之衡',
                   37026: '戰爭神之槍', 7436: '連環計', 2258: '背刺', 36957: '毒盛'}
RAID_BUFF_STATUS = {1878: '占卜', 1822: '技巧舞步結束', 1825: '進攻之探戈', 1821: '標準舞步結束', 2105: '標準舞步結束（舞伴）', 2599: '神秘環',
                    1297: '鼓勵', 1239: '鼓勵（赤魔自己）', 786: '戰鬥連禱', 1185: '義結金蘭', 141: '戰鬥之聲', 2703: '灼熱之光', 3685: '星空構想',
                    3887: '太陽神之衡', 3889: '戰爭神之槍', 1221: '連環計（首領身上）', 3254: '背刺（首領身上）', 3849: '毒盛（首領身上）'}
# 持續回復的狀態圖示：紀錄裡隊員給隊員、持續回復至少 100 跳、平均每次施加至少 3 跳的（REGEN_MIN_TICKS／REGEN_MIN_RATIO），
# 加上庇護所範圍內隊員身上的 1912（持續回復的跳數記在 1911 上）〔FF Logs〕。
# 不收心關 2604（賢者攻擊時的治療，FF Logs 記成持續回復，但不是持續回復）。
REGEN_MIN_TICKS, REGEN_MIN_RATIO = 100, 3.0
# 只放圖示的狀態：同一來源、同一對象、同一狀態的下一筆在上一筆結束後這麼多秒內開始時合併成一筆〔自訂〕
ICON_MERGE_GAP = 1.0
# P2 段尾空窗借用的配置（見檔頭）與職能技能：狀態 → 可以放的職能（T 坦克、M 近戰、C 法系）；技能 → 狀態
P2_DONOR = 'A'
P2_PHOTON2_SIM = 141.67   # TeaP2Data.PhotonHit[1]
ROLE_ACTION_STATUS = {1191: ('T',), 1193: ('T',), 1195: ('M',), 1203: ('C',)}
ROLE_ACTION_CAST = {7531: 1191, 7535: 1193, 7549: 1195, 7560: 1203}
REGEN_EXTRA = {1912: '庇護所（範圍內隊員）'}
REGEN_EXCLUDED = {2604: '心關'}
# 持續回復狀態的中文名稱（資料檔的註解用；沒把握的照英文名稱並註明來源技能）
REGEN_ZH = {150: '醫濟', 158: '再生', 315: '仙光的低語', 835: '吉星相位', 836: '陽星相位', 956: '命運之輪（持續回復）', 1835: '極光',
            1868: 'Everlasting Flight（召喚士不死鳥的持續回復）', 1874: '天使的低語', 1879: '天星沖日', 1911: '庇護所',
            1912: '庇護所（範圍內隊員）', 1944: '野戰治療陣（持續回復）', 2108: '擺脫（持續回復）', 2620: '自生 II', 2695: '即興表演',
            2705: 'Undying Flame（再生之炎的持續回復）', 2938: 'Kerakeia（堅角清汁的持續回復）', 3891: 'The Ewer（占星卡的持續回復）'}
# FF Logs 技能表的 type → 物理或魔法
KIND_OF_TYPE = {'128': 'Physical', '1024': 'Magical'}

# 減傷表：狀態 → (物理, 魔法, 加在首領身上, 特殊, 名稱)。絕 光暗未來殲滅戰（等級 100）的部分照 gen_fru_incoming.py；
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
# 驗證或說明（其餘：絕 光暗未來殲滅戰的照 gen_fru_incoming.py 的 MIT_NOTE，等級 80 的照技能說明〔攻略〕）
MIT_NOTE = {
    746: '〔FF Logs〕物理 10%（絕 光暗未來殲滅戰的紀錄驗證）',
    1894: '〔FF Logs〕物理 5%（絕 光暗未來殲滅戰的紀錄驗證）',
    1839: '〔FF Logs〕物理 5%（絕 光暗未來殲滅戰的紀錄驗證）',
    1219: '〔FF Logs〕等級 80 沒有減傷：紀錄裡帶著告解的樣本都不符 10%（絕 光暗未來殲滅戰等級 100 是 10%）；留在表裡（0），表示查過',
    1826: '〔FF Logs〕等級 80 是 10%（15% 的樣本大多差一個 0.95；等級 88 的特性才變 15%〔推論〕）',
    1934: '〔FF Logs〕等級 80 是 10%（同防守之桑巴）',
    1951: '〔推論〕同防守之桑巴、行吟，等級 80 是 10%（15 場沒有機工，沒有樣本）',
    2711: '〔FF Logs〕紀錄裡有 10% 減傷的是 2711（Desperate Measures），2712（Expedience）是加速',
    1179: '〔FF Logs〕武僧的金剛極意，絕 光暗未來殲滅戰的紀錄驗證 20%',
    1875: '〔FF Logs〕熾天使的幻光，絕 光暗未來殲滅戰的紀錄驗證魔法 5%',
    317: '〔FF Logs〕絕 光暗未來殲滅戰的紀錄驗證魔法 5%',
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


def piecewise(anchors, t):
    """分段對齊：anchors＝[(紀錄時間, 模擬時間)]（第一個是零點）。t 用它之前最後一個錨點的位移；紀錄的這一段比模擬長 over 秒時，
    下一個錨點前 2 × over 秒（紀錄）線性壓縮到 over 秒（模擬），接到下一個錨點（時間不倒退、不丟項目）。比模擬短時照位移（中間留空）。"""
    k = max(0, bisect.bisect_right([a[0] for a in anchors], t) - 1)
    lo_log, lo_sim = anchors[k]
    T = t - lo_log + lo_sim
    if k + 1 < len(anchors):
        hi_log, hi_sim = anchors[k + 1]
        over = (hi_log - lo_log) - (hi_sim - lo_sim)
        if over > 0:
            z = max(lo_log, hi_log - 2 * over)
            if t > z:
                tz = z - lo_log + lo_sim
                T = tz + (t - z) * (hi_sim - tz) / (hi_log - z)
    return T


def cast_times(L, aid, lo):
    """這一場 lo 秒之後這個技能每一次開始讀條的時間（開怪起算；同一次的重複事件 1 秒內算一次）。"""
    out = []
    for t in sorted(L.F(e) for e in L.ev if e['type'] == 'begincast' and e.get('abilityGameID') == aid and L.F(e) >= lo):
        if not out or t - out[-1] > 1.0:
            out.append(t)
    return out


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
        # P2～P4 的零點與段尾（15 場都是通關，每一場都要有時間停止與終審判決的讀條）
        tsl = [F(e) for e in self.ev if e['type'] == 'begincast' and e.get('abilityGameID') == TIME_STOP]
        fwl = [F(e) for e in self.ev if e['type'] == 'begincast' and e.get('abilityGameID') == FINAL_WORD]
        assert tsl and fwl, '%s 沒有打到 P3 或 P4（沒有時間停止或終審判決的讀條）' % label
        self.ts = min(tsl)
        self.p4z = min(fwl) - VERDICT_CAST_SIM
        self.end = (info['fight']['endTime'] - self.t0) / 1000
        self.kill = bool(info['fight'].get('kill'))

        def gone(gids, lo, hi):
            xs = [F(e) for e in self.ev if e['type'] == 'targetabilityupdate' and e.get('targetable') == 0
                  and self.gid.get(e.get('sourceID')) in gids and lo <= F(e) < hi]
            assert xs, '%s 找不到 %s 不可選中的時間' % (label, sorted(gids))
            return max(xs)

        self.p2_gone = gone({BRUTE, CHASER}, self.jk, self.ts)
        self.brute_gone = gone({BRUTE}, self.ts, self.p4z)
        self.prime_gone = gone({PRIME}, self.ts, self.p4z)
        self.p3_split = max(self.brute_gone + P3_TAIL_AFTER_BRUTE, self.prime_gone - P3_TAIL_BEFORE_PRIME)
        # 各段：紀錄的範圍（開怪起算的秒數）與零點
        self.rng = {'A': (0.0, self.lc), 'B': (self.lc, self.jk), 'P2': (self.jk, self.ts), 'P3': (self.ts, self.p4z),
                    'P4': (self.p4z, self.end + 0.001)}
        self.zero = {'A': self.fs - FLUID_SWING_SIM, 'B': self.lc, 'P2': self.jk, 'P3': self.ts, 'P4': self.p4z}
        # P4 分段對齊的錨點（見檔頭與 piecewise）；這一場沒有打到的錨點不用
        p4a = [(self.p4z, 0.0)]
        for aid, nth, sim, _ in P4_ANCHORS:
            xs = cast_times(self, aid, self.p4z)
            if len(xs) >= nth:
                p4a.append((xs[nth - 1], sim))
        assert all(a[0] < b[0] and a[1] < b[1] for a, b in zip(p4a, p4a[1:])), '%s 的 P4 錨點順序不對' % label
        self.anchors = {'P4': p4a}
        # 段尾對齊：段 → (分界, 段尾, 模擬的段長)。分界之後的時間＝模擬的段長 − (段尾 − 紀錄時間)。
        self.tail = {'P2': (self.p2_gone, self.ts, SIM_P2_LEN), 'P3': (self.p3_split, self.p4z, SIM_P3_LEN)}
        # 段長（對到模擬的秒數）：段尾對齊的段落是模擬的段長，其他是紀錄的長度。
        self.span = {s: (self.tail[s][2] if s in self.tail else self.rng[s][1] - self.zero[s]) for s in SEGS}
        self.span['P4'] = self.Tm(self.end, 'P4')
        # 紀錄裡這一段實際的長度（印出來比對用）
        self.length = {s: self.rng[s][1] - self.rng[s][0] for s in SEGS}
        self.length['P4'] = self.end - self.p4z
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
        # 各段的敵人（計畫的首領對象；驗證時「全部敵人狀態的聯集」也用它）
        self.enemy_ids = {s: {i for i, a in self.actors.items() if a['gameID'] in SEG_ENEMY[s]} for s in SEGS}
        # 正義衝擊狂潮每一下的開始時間（第幾下：和上一下相隔超過 1.5 秒算下一下）
        self.waves = []
        for e in self.ev:
            if e['type'] == 'damage' and not e.get('tick') and e.get('abilityGameID') == CRASHING_WAVE and e.get('targetID') in self.js:
                t = F(e)
                if not self.waves or t - self._last_wave > 1.5:
                    self.waves.append(t)
                self._last_wave = t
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
        return self.Tm(self.F(e, ts), seg)

    def Tm(self, t, seg):
        """紀錄時間（開怪起算的秒數）→ 這一段的時間（模擬的秒數）：有錨點的段落（P4）分段對齊（piecewise），
        段尾對齊的段落在分界之後從段尾倒算，其他以零點起算。"""
        anchors = self.anchors.get(seg)
        if anchors:
            return piecewise(anchors, t)
        tail = self.tail.get(seg)
        if tail and t >= tail[0]:
            return tail[2] - (tail[1] - t)
        return t - self.zero[seg]

    def dropped(self, t, seg):
        """段尾對齊的段落裡，分界之前、但以零點起算已經進入模擬的段尾那一小段的時間（這一場比模擬慢、多出來的那一段）：不收。"""
        tail = self.tail.get(seg)
        if not tail or t >= tail[0]:
            return False
        return t - self.zero[seg] >= tail[2] - (tail[1] - tail[0])

    def wave_of(self, e):
        """這一下正義衝擊狂潮是第幾下（1 起）。"""
        return max(1, bisect.bisect_right(self.waves, self.F(e) + 0.001))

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
        """各段（開怪到戰鬥結束）的首領傷害，附上結算時目標與來源身上的狀態。回傳 (事件, 目標狀態, 首領狀態, 段, 該段全部敵人狀態的聯集)。"""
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
        mains = {s: {a for a, g in self.gid.items() if g in SEG_MAIN[s]} for s in SEGS}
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
            ball = frozenset(x[0] for b in self.enemy_ids[seg] for x in act[b])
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
    err('//         %s P2 %.2f 秒（首領全倒在段尾前 %.2f）、P3 %.2f 秒（殘暴正義號倒在 %.2f、至尊亞歷山大不可選中在段尾前 %.2f，分界在段尾前 %.2f）、'
        'P4 %.2f 秒' % ('通關' if L.kill else '沒有通關', L.length['P2'], L.ts - L.p2_gone, L.length['P3'], L.brute_gone - L.ts,
                        L.p4z - L.prime_gone, L.p4z - L.p3_split, L.length['P4']))
for name, L in LINEUP_LOG.items():
    err('//   配置 %s（%s）：P2 %.2f 秒（模擬 %.2f）、P3 %.2f 秒（模擬 %.2f）、P4 %.2f 秒；三個階段都有資料' % (
        name, L.label, L.length['P2'], SIM_P2_LEN, L.length['P3'], SIM_P3_LEN, L.length['P4']))


# ── 對齊的核對（P2～P4）：敵人開始讀條與第一下傷害的時間，15 場都有的才比（第 n 次），印各場的差 ──
def _align_report():
    for seg in ('P2', 'P3', 'P4'):
        occ = collections.defaultdict(list)
        for L in LOGS:
            lo, hi = L.rng[seg]
            cnt = collections.Counter()
            last = {}
            for e in L.ev:
                if L.player_src(e.get('sourceID')) is not None or not (e['type'] == 'begincast' or (
                        e['type'] == 'damage' and not e.get('tick') and e.get('targetID') in L.js)):
                    continue
                t = L.F(e)
                if not lo <= t < hi:
                    continue
                key = (e['type'][0], e['abilityGameID'])
                if e['type'] == 'damage':
                    prev = last.get(key)
                    last[key] = t
                    if prev is not None and t - prev < 1.5:
                        continue
                cnt[key] += 1
                tail = L.tail.get(seg)
                occ[(key, cnt[key])].append((L.Tm(t, seg), (t - tail[1]) if tail else None, tail is not None and t >= tail[0], t - L.zero[seg]))
        if seg in ('P4',):
            # 分段對齊後和模擬（TeaP4Data）的差：各錨點附近的首領讀條，15 場的中位數與各場的差（括號內是只用零點對齊時）
            rows = []
            for (aid, n), sim in SIM_P4_CASTS.items():
                v = occ.get((('b', aid), n))
                if not v or len(v) != len(LOGS):
                    rows.append('%s#%d 不是 15 場都有' % (SIM_P4_NAMES[aid], n))
                    continue
                a = [x[0] for x in v]
                z = [x[3] for x in v]
                rows.append('%s#%d 模擬 %.2f 紀錄 %.2f（差 %+.2f，各場差 %.2f；零點 %.2f，差 %+.2f，各場差 %.2f）' % (
                    SIM_P4_NAMES[aid], n, sim, statistics.median(a), statistics.median(a) - sim, max(a) - min(a),
                    statistics.median(z), statistics.median(z) - sim, max(z) - min(z)))
            err('// 對齊 %s 和模擬的差（分段對齊後）：%s' % (SEG_LABEL[seg], '；'.join(rows)))
            for name, L in LINEUP_LOG.items():
                err('//   配置 %s（%s）的錨點（P4 時間：紀錄 → 模擬）：%s' % (
                    name, L.label, '、'.join('%.2f → %.2f' % (a[0] - L.p4z, a[1]) for a in L.anchors['P4'][1:])))
        start = []
        end = []
        for (key, n), v in occ.items():
            if len(v) != len(LOGS):
                continue
            a = [x[0] for x in v]
            if all(not x[2] for x in v):
                start.append((max(a) - min(a), statistics.median(a), key, n))
            elif all(x[2] for x in v):
                b = [x[1] for x in v]
                end.append((max(b) - min(b), statistics.median(b), key, n))
        start.sort(key=lambda r: r[1])
        # 首領讀條（b）與打到隊員的傷害（d，第 n 下；普攻不列）分開印。次數或順序不固定的招式（例如 P4 的行動／靜止命令、普攻）第 n 下對不上是正常的。
        for kind, what in (('b', '首領讀條'), ('d', '傷害（第 n 下，不含普攻）')):
            rows = [r for r in start if r[2][0] == kind and r[2][1] not in AUTOS[seg]]
            big = [r for r in rows if r[0] > 1.0]
            err('// 對齊 %s %s：以零點對齊、15 場都有的 %d 項，各場的差 %.2f 秒以內的 %d 項（最大 %.2f）%s' % (
                SEG_LABEL[seg], what, len(rows), 1.0, len(rows) - len(big), max((r[0] for r in rows if r[0] <= 1.0), default=0),
                ('；超過 1 秒的 %d 項：%s' % (len(big), '、'.join('%d#%d（%.2f 秒，差 %.2f）' % (k[1], n, md, sp) for sp, md, k, n in big)))
                if big else ''))
        if end:
            err('// 對齊 %s：段尾對齊的 %d 項，各場的差最大 %.2f 秒（%s）' % (
                SEG_LABEL[seg], len(end), max(r[0] for r in end), '、'.join('%s%d#%d 段尾前 %.2f' % (k[0], k[1], n, -md) for sp, md, k, n in sorted(end, key=lambda r: r[1]))))


_align_report()


def aname(a):
    if a in NAMES:
        return NAMES[a]
    for X in LOGS:
        if X.ab.get(a):
            return X.ab[a]
    return str(a)


# ── 招式 ──
# 各階段自動挑出（15 場裡至少 2 場、非持續傷害、打到隊員）的清單，和手寫的 PHASE_ABILITIES 比對。
P1_SET = set(P1_ABILITIES)
for ph in PHASES:
    SEEN = collections.defaultdict(set)
    CNT = collections.Counter()
    for k, L in enumerate(LOGS):
        for e in L.ev:
            if e['type'] != 'damage' or e.get('targetID') not in L.js or L.player_src(e.get('sourceID')) is not None or e.get('tick'):
                continue
            s = L.seg_of(e)
            if s is None or PHASE_OF[s] != ph:
                continue
            SEEN[e['abilityGameID']].add(k)
            CNT[e['abilityGameID']] += 1
    hand = set(PHASE_ABILITIES[ph])
    excl = PHASE_EXCLUDED[ph]
    auto_list = sorted(a for a, ks in SEEN.items() if len(ks) >= 2 and a not in excl)
    err('// %s 自動挑出的招式（至少 2 場，不含不收的）：%s' % (ph, ' '.join(map(str, auto_list))))
    if set(auto_list) != hand:
        err('//   和手寫清單不同（仍用手寫清單）：只在手寫清單 %s；只在自動清單 %s' % (sorted(hand - set(auto_list)), sorted(set(auto_list) - hand)))
    else:
        err('//   和手寫清單相同')
    for a in sorted(SEEN):
        err('//   %6d %-22s %2d 場 %4d 下%s' % (a, aname(a), len(SEEN[a]), CNT[a],
                                           ('（不收：%s）' % excl[a]) if a in excl else '' if a in hand else '（不收）'))


def wanted(a, seg):
    """這一段的這一招要不要收：在該階段的清單裡；P1 的招式只用 P1 的樣本（P1 的數值不變）。"""
    ph = PHASE_OF[seg]
    return a in PHASE_ABILITIES[ph] and (ph == 'P1' or a not in P1_SET)


WANT = set().union(*map(set, PHASE_ABILITIES.values()))
samples = []  # (log, e, 目標狀態, 首領狀態, 段, 全部敵人狀態)
ALLHITS = []  # 招式的全部命中（含被護盾整個吸收、沒有 unmitigatedAmount 的），分辨單吃或和隊員一起吃、算分攤人數用
for L in LOGS:
    for e, tst, bst, seg, ball in L.hits():
        if not wanted(e['abilityGameID'], seg):
            continue
        if not e.get('tick'):
            ALLHITS.append((L, e))
        if e.get('unmitigatedAmount', 0) > 0:
            samples.append((L, e, tst, bst, seg, ball))

# 同一下被打到的人數（同一招、相隔不到 0.3 秒算同一下；含被護盾整個吸收、無敵的）：分攤的單吃量用。
# 審查修正（2026-12-19）：同一下裡同一個 packetID 的算一個分攤，人數＝那一個 packetID 打到的人數（群體斷罪是兩組同時結算）。
# 沒有 packetID 的事件用整下的人數。HIT_CLUSTERS（坦克單獨吃或和隊員一起吃）照舊用整下：看的是同一刻有沒有隊員一起被這一招打到
# （改成照 packetID 分也試過，產生的資料逐位元組相同）。
_byhit = collections.defaultdict(list)
for L, e in ALLHITS:
    _byhit[(id(L), e['abilityGameID'])].append((L, e))
HIT_CLUSTERS = []  # [(L, [事件…])]
PEOPLE = {}        # id(事件) → 同一個分攤（同一下、同一個 packetID）被打到的人數
_packets = collections.defaultdict(lambda: [0, 0, [], []])  # 招式 → [幾下, 有兩個以上 packetID 的下數, 整下的人數, 一個分攤的人數]
for (_, a), xs in _byhit.items():
    xs.sort(key=lambda x: x[1]['timestamp'])
    cl = []
    for x in xs:
        if cl and x[1]['timestamp'] - cl[-1][-1][1]['timestamp'] < 300:
            cl[-1].append(x)
        else:
            cl.append([x])
    for c in cl:
        whole = len({e['targetID'] for L, e in c})
        byp = collections.defaultdict(list)
        for L, e in c:
            byp[e.get('packetID')].append(e)
        for pk, es in byp.items():
            n = len({e['targetID'] for e in es}) if pk is not None else whole
            for e in es:
                PEOPLE[id(e)] = n
        HIT_CLUSTERS.append((c[0][0], [e for L, e in c]))
        st = _packets[a]
        st[0] += 1
        st[1] += len([pk for pk in byp if pk is not None]) > 1
        st[2].append(whole)
        st[3] += [PEOPLE[id(e)] for L, e in c]
for a in sorted(SHARED):
    st = _packets.get(a)
    if st:
        err('// 分攤 %d %s：%d 下，同一下有兩個以上 packetID 的 %d 下；整下的人數中位數 %.1f、一個分攤的人數中位數 %.1f' % (
            a, SHARED[a], st[0], st[1], statistics.median(st[2]), statistics.median(st[3])))

# 未減傷的比例不收「目標身上帶著先前另一下留下的水屬性耐性大幅降低（1025）」的樣本〔FF Logs〕：
# 這個狀態放大的是魔法（水屬性）招式的 unmitigatedAmount 本身（multiplier 不變），例如看不見的萬變水波打 MT（剛吃完流體強襲）時約 2.2 倍血量，
# 沒有這個狀態的坦克約 0.25 倍。模擬自己處理這個狀態（TeaP1.cs：模擬的 401，有無敵時觸發死而不僵，沒有時陣亡），這裡只收一般的傷害。
WATER_SKIP = collections.Counter()


def raw_ratio(L, e):
    return e['unmitigatedAmount'] / e['targetResources']['maxHitPoints']


def inception_jump(L, e):
    """時空潛行由 ST 引導的超級跳躍（P3 在次元斷絕段落之前的 18506，見檔頭）：招式表的 18506 不收，另外算 InceptionSuperJump。"""
    return e.get('abilityGameID') == SUPER_JUMP and L.seg_of(e) == 'P3' and L.Tz(e, 'P3') < P3_WORMHOLE_SIM


# 正義衝擊狂潮：每一下的中位數 ÷ 第一下，(倍數 − 1) ÷ (n − 1) 的中位數＝每層增幅（坦克與非坦克一起，各下至少 5 筆才算）。
_wave = collections.defaultdict(lambda: {'T': [], 'N': []})
for L, e, tst, bst, seg, ball in samples:
    if e['abilityGameID'] == CRASHING_WAVE and not L.water_vuln(e):
        _wave[L.wave_of(e)]['T' if L.tank(e['targetID']) else 'N'].append(raw_ratio(L, e))
_steps = []
for role in ('T', 'N'):
    base = _wave[1][role]
    if len(base) < 5:
        continue
    b = statistics.median(base)
    for n in sorted(_wave):
        if n >= 2 and len(_wave[n][role]) >= 5:
            _steps.append((statistics.median(_wave[n][role]) / b - 1) / (n - 1))
CRASHING_STEP = round(statistics.median(_steps), 2) if _steps else 0.0
err('// 正義衝擊狂潮：每一下的未減傷中位數（第 n 下：坦克、非坦克）%s' % '、'.join(
    '%d：%s／%s' % (n, '%.3f' % statistics.median(_wave[n]['T']) if _wave[n]['T'] else '—', '%.3f' % statistics.median(_wave[n]['N']) if _wave[n]['N'] else '—')
    for n in sorted(_wave)))
err('//   每層增幅 %.2f（%d 個估計的中位數 %.4f）' % (CRASHING_STEP, len(_steps), statistics.median(_steps) if _steps else 0))

ratio = collections.defaultdict(lambda: {'T': [], 'N': []})
INCEPTION_RATIO = {'T': [], 'N': []}   # 時空潛行的超級跳躍（不進招式表的 18506）
for L, e, tst, bst, seg, ball in samples:
    a = e['abilityGameID']
    if L.water_vuln(e):
        WATER_SKIP[a] += 1
        continue
    v = raw_ratio(L, e)
    if inception_jump(L, e):
        INCEPTION_RATIO['T' if L.tank(e['targetID']) else 'N'].append(v)
        continue
    if a in SHARED:
        v *= PEOPLE.get(id(e), 1)
    if a == CRASHING_WAVE:
        v /= 1 + CRASHING_STEP * (L.wave_of(e) - 1)
    ratio[a]['T' if L.tank(e['targetID']) else 'N'].append(v)
err('// 帶著水屬性耐性大幅降低、不算比例的樣本：%s' % ('、'.join('%d×%d' % kv for kv in sorted(WATER_SKIP.items())) or '—'))
both = [statistics.median(r['N']) / statistics.median(r['T']) for a, r in ratio.items() if r['N'] and r['T'] and a in P1_SET]
NT_RATIO = sum(both) / len(both)
err('// 非坦克÷坦克的比例（P1）：%.3f（%d 招的平均）' % (NT_RATIO, len(both)))
both_late = [statistics.median(r['N']) / statistics.median(r['T']) for a, r in ratio.items()
             if a not in P1_SET and len(r['N']) >= MIN_SIDE and len(r['T']) >= MIN_SIDE]
NT_RATIO_LATE = sum(both_late) / len(both_late)
err('// 非坦克÷坦克的比例（P2～P4，兩邊各至少 %d 筆）：%.3f（%d 招的平均）' % (MIN_SIDE, NT_RATIO_LATE, len(both_late)))
ABIL = {}
for a in sorted(WANT):
    r = ratio.get(a)
    if not r:
        err('// WARNING 招式 %d 沒有樣本' % a)
        continue
    late = a not in P1_SET
    least = MIN_SIDE if late else 1
    nt = NT_RATIO_LATE if late else NT_RATIO
    n = statistics.median(r['N']) if len(r['N']) >= least else None
    t = statistics.median(r['T']) if len(r['T']) >= least else None
    if n is None and t is None:
        err('// WARNING 招式 %d 兩邊的樣本都少於 %d 筆' % (a, least))
        continue
    note = []
    if a in SHARED:
        note.append('分攤：一個人單吃的量（每人的比例 × 同一下被打到的人數，執行時 shared 每人扣 1/n）')
    if a == CRASHING_WAVE:
        note.append('第一下的量（第 n 下 × (1 + CrashingWaveStep × (n − 1))，各下的樣本先換算回第一下）')
    if n is None:
        n = t * nt
        note.append('非坦克〔推論〕＝坦克 × %.3f%s' % (nt, '（非坦克樣本只有 %d 筆）' % len(r['N']) if r['N'] else ''))
    if t is None:
        t = n / nt
        note.append('坦克〔推論〕＝非坦克 ÷ %.3f%s' % (nt, '（坦克樣本只有 %d 筆）' % len(r['T']) if r['T'] else ''))
    if WATER_SKIP[a]:
        note.append('不算帶著水屬性耐性大幅降低的 %d 筆' % WATER_SKIP[a])
    if a == SUPER_JUMP:
        note.append('不含時空潛行由 ST 引導的 %d 筆（另見 InceptionSuperJump）' % (len(INCEPTION_RATIO['T']) + len(INCEPTION_RATIO['N'])))
    ABIL[a] = dict(n=n, t=t, kind=None, ignore=False, note=note, base=list(note), cn=len(r['N']), ct=len(r['T']), tp=None)
# 時空潛行的超級跳躍：一邊的樣本少於 MIN_SIDE 筆時用另一邊 × 非坦克÷坦克的比例（P2～P4）〔推論〕。
_ij_t = statistics.median(INCEPTION_RATIO['T']) if len(INCEPTION_RATIO['T']) >= MIN_SIDE else None
_ij_n = statistics.median(INCEPTION_RATIO['N']) if len(INCEPTION_RATIO['N']) >= MIN_SIDE else None
assert _ij_t is not None or _ij_n is not None, '時空潛行的超級跳躍沒有樣本'
INCEPTION_JUMP = dict(t=_ij_t if _ij_t is not None else _ij_n / NT_RATIO_LATE, n=_ij_n if _ij_n is not None else _ij_t * NT_RATIO_LATE,
                      ct=len(INCEPTION_RATIO['T']), cn=len(INCEPTION_RATIO['N']), nt_inferred=_ij_n is None, t_inferred=_ij_t is None)
err('// 時空潛行的超級跳躍：坦克 %.4f（%d 筆%s）、非坦克 %.4f（%d 筆%s）；招式表的 18506 不含這幾筆：坦克 %.4f（%d 筆）、非坦克 %.4f（%d 筆）' % (
    INCEPTION_JUMP['t'], INCEPTION_JUMP['ct'], '，推論' if INCEPTION_JUMP['t_inferred'] else '', INCEPTION_JUMP['n'], INCEPTION_JUMP['cn'],
    '，推論' if INCEPTION_JUMP['nt_inferred'] else '', ABIL[SUPER_JUMP]['t'], ABIL[SUPER_JUMP]['ct'], ABIL[SUPER_JUMP]['n'], ABIL[SUPER_JUMP]['cn']))
# 同一個編號在幾個階段都有時，各階段的中位數（看數值是否一致；P1 的招式只用 P1 的樣本，其他合併）。
# 這裡另外收各階段的樣本（含 P1 招式在其他階段的），只印出來比對。
for a in sorted(ABIL):
    phs = [ph for ph in PHASES if a in PHASE_ABILITIES[ph]]
    if len(phs) > 1:
        parts = []
        for ph in phs:
            rr = collections.defaultdict(list)
            for L in LOGS:
                for e in L.ev:
                    if e['type'] != 'damage' or e.get('tick') or e.get('abilityGameID') != a or e.get('targetID') not in L.js:
                        continue
                    if not e.get('unmitigatedAmount') or L.player_src(e.get('sourceID')) is not None:
                        continue
                    s = L.seg_of(e)
                    if s is None or PHASE_OF[s] != ph or L.water_vuln(e):
                        continue
                    v = raw_ratio(L, e) * (PEOPLE.get(id(e), 1) if a in SHARED else 1)
                    rr['T' if L.tank(e['targetID']) else 'N'].append(v)
            parts.append('%s 坦克 %s 非坦克 %s' % (ph, '%.4f(%d)' % (statistics.median(rr['T']), len(rr['T'])) if rr['T'] else '—',
                                               '%.4f(%d)' % (statistics.median(rr['N']), len(rr['N'])) if rr['N'] else '—'))
        err('// 招式 %d %s 出現在 %s：%s；用 %s' % (a, aname(a), '、'.join(phs), '；'.join(parts),
                                            'P1 的樣本' if a in P1_SET else '合併的樣本'))
# 坦克單獨吃與和隊員一起吃（同絕 光暗未來殲滅戰；兩邊各至少 5 筆、中位數差 1.5 倍以上才分開）。分攤與正義衝擊狂潮另外處理，不分開。
# 和絕 光暗未來殲滅戰不同：同一次有沒有隊員一起被打到，用全部的命中判斷（含被護盾整個吸收的）。只用有樣本的命中時，
# 全體技能（苦痛之手、離別之手）裡非坦克整個被盾吸收的那幾次會被誤判成坦克單吃〔FF Logs〕。
_alone = collections.defaultdict(list)
_withp = collections.defaultdict(list)
for L, c in HIT_CLUSTERS:
    a = c[0]['abilityGameID']
    if a in SHARED or a == CRASHING_WAVE or inception_jump(L, c[0]):
        continue
    tanks = [e for e in c if L.tank(e['targetID'])]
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
            err('// 招式 %d %s：坦克單獨吃 %.4f（%d 筆）、和隊員一起吃 %.4f（%d 筆），分開算' % (a, aname(a), ma, len(_alone[a]), mw, len(_withp[a])))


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


# 易傷：同絕 光暗未來殲滅戰，但類型不看名稱，物理、魔法兩類分別算（倍率 ÷ 不算易傷的預測，中位數；和 1 差不到 0.03 的當作 0）。
# 繁中服分支（2026-12-19，P2～P4）：只用 P1 的樣本算（減傷表全場共用，P1 的數值與減傷表不變）；P2～P4 的易傷是機制的一部分，模擬自己處理。
def _pred_wo(e, tst, bst, kind):
    A = ABIL[e['abilityGameID']]
    return predict(kind, tst - set(VULN_CAND), frozenset() if A['ignore'] else bst)


VULN = {}
for sid, name in sorted(VULN_CAND.items()):
    hit = [(e, tst, bst) for L, e, tst, bst, seg, ball in samples
           if PHASE_OF[seg] == 'P1' and sid in tst and 'multiplier' in e and e['abilityGameID'] in ABIL]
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


# ── 階段專用的比例（審查修正 2026-12-19，P2；見檔頭〈招式〉）──
# 同一個編號在 P2～P4 幾個階段都有時，招式表合併各階段的樣本。某一階段一邊（坦克或非坦克）自己的樣本少於 MIN_SIDE 筆、而合併的那一邊夠時，
# 招式表那一邊的值全部（或幾乎全部）來自別的階段，那一階段的情形可能不同（超級跳躍：P2 由非坦克引導、P3 由坦克引導〔FF Logs〕）。
# 這種階段改用自己的樣本：有樣本的一邊用該階段的中位數，缺的一邊用 P2～P4 的非坦克÷坦克比例推論〔推論〕。
# 兩邊都夠（各階段各自有樣本，例如重罰神判、連帶神判）或兩邊都不夠的階段照用招式表。分開算坦克單吃與和隊員一起吃的招式（tp）不處理（印 WARNING）。
SEG_ABIL = collections.OrderedDict()  # 階段 → {招式: dict(n, t, note)}
for a in sorted(ABIL):
    phs = [ph for ph in PHASES if ph != 'P1' and a in PHASE_ABILITIES[ph]]
    if a in P1_SET or len(phs) < 2:
        continue
    A = ABIL[a]
    for ph in phs:
        r = {'T': [], 'N': []}
        for L, e, tst, bst, seg, ball in samples:
            if e['abilityGameID'] != a or PHASE_OF[seg] != ph or L.water_vuln(e):
                continue
            v = raw_ratio(L, e)
            if a in SHARED:
                v *= PEOPLE.get(id(e), 1)
            if a == CRASHING_WAVE:
                v /= 1 + CRASHING_STEP * (L.wave_of(e) - 1)
            r['T' if L.tank(e['targetID']) else 'N'].append(v)
        merged_count = {'T': A['ct'], 'N': A['cn']}
        borrowed = [k for k in 'TN' if len(r[k]) < MIN_SIDE <= merged_count[k]]
        if not borrowed:
            continue
        if len(r['T']) < MIN_SIDE and len(r['N']) < MIN_SIDE:
            err('// WARNING 招式 %d %s 在 %s 兩邊的樣本都少於 %d 筆，照用招式表（合併的樣本）' % (a, aname(a), ph, MIN_SIDE))
            continue
        if A['tp'] is not None:
            err('// WARNING 招式 %d %s 分開算坦克單吃與和隊員一起吃，%s 不另外輸出階段專用的比例' % (a, aname(a), ph))
            continue
        side = lambda k: '坦克' if k == 'T' else '非坦克'
        others = '、'.join('%s %d 筆' % (o, len([1 for L, e, tst, bst, seg, ball in samples
                                                 if e['abilityGameID'] == a and PHASE_OF[seg] == o and not L.water_vuln(e)
                                                 and L.tank(e['targetID']) == (borrowed[0] == 'T')]))
                          for o in phs if o != ph)
        note = ['%s 的樣本 非坦克 %d、坦克 %d' % (ph, len(r['N']), len(r['T']))]
        n = statistics.median(r['N']) if len(r['N']) >= MIN_SIDE else None
        t = statistics.median(r['T']) if len(r['T']) >= MIN_SIDE else None
        if n is None:
            n = t * NT_RATIO_LATE
            note.append('非坦克〔推論〕＝坦克 × %.3f' % NT_RATIO_LATE)
        if t is None:
            t = n / NT_RATIO_LATE
            note.append('坦克〔推論〕＝非坦克 ÷ %.3f' % NT_RATIO_LATE)
        note.append('招式表的%s值（%.4f）來自其他階段（%s）' % (side(borrowed[0]), A['t'] if borrowed[0] == 'T' else A['n'], others))
        SEG_ABIL.setdefault(ph, collections.OrderedDict())[a] = dict(n=n, t=t, note=note)
        A['note'].append('%s 另見 SegmentAbilities（這一階段%s沒有自己的樣本）' % (ph, side(borrowed[0])))
        err('// 階段專用的比例：%d %s 在 %s 非坦克 %.4f、坦克 %.4f（%s）' % (a, aname(a), ph, n, t, '；'.join(note)))
if not SEG_ABIL:
    err('// 階段專用的比例：沒有')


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
# 繁中服分支（2026-12-19，P2～P4）：樣本含 P2～P4；資料檔開頭的「P1」比例只算 P1 兩段（和以前相同），另外列全部與各段。
ALL_OK, ALL_TOT = ok, tot
ok = SEG_OK['A'][0] + SEG_OK['B'][0]
tot = SEG_OK['A'][1] + SEG_OK['B'][1]
PCT = 100 * ok / tot
err('// VALIDATION %d/%d = %.1f%% within ±0.03（P1）；全部 %d/%d = %.1f%%' % (ok, tot, PCT, ALL_OK, ALL_TOT, 100 * ALL_OK / ALL_TOT))
for s in SEGS:
    o, t = SEG_OK[s]
    err('// VALIDATION %s %d/%d = %.1f%%' % (SEG_LABEL[s], o, t, 100 * o / max(1, t)))
err('// 參考：首領身上的狀態改用「該段全部敵人的聯集」時 %d/%d = %.1f%%' % (alt_ok, ALL_TOT, 100 * alt_ok / ALL_TOT))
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
        err('// 注意：減傷表的 %d %s 在樣本裡沒有出現，沒有驗證' % (s, MITIGATION[s][4]))

# ── 護盾量（同絕 光暗未來殲滅戰；15 場整場） ──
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

# ── 持續回復的狀態圖示（15 場整場；只放圖示，回復量照紀錄的治療） ──
_regen_apply = collections.Counter()
_regen_ticks = collections.Counter()
_regen_name = {}
for L in LOGS:
    for e in L.ev:
        if e['type'] == 'applybuff' and e.get('targetID') in L.js and L.player_src(e.get('sourceID')) is not None:
            sid = e['abilityGameID'] - 1000000
            _regen_apply[sid] += 1
            _regen_name[sid] = L.ab.get(e['abilityGameID'], str(sid))
        elif e['type'] == 'heal' and e.get('tick') and e.get('targetID') in L.js:
            _regen_ticks[e['abilityGameID'] - 1000000] += 1
REGEN = {}
for sid, n in sorted(_regen_apply.items()):
    if sid in MITIGATION or sid in SHIELD or sid in RAID_BUFF_STATUS or sid in REGEN_EXCLUDED:
        continue
    if _regen_ticks[sid] >= REGEN_MIN_TICKS and _regen_ticks[sid] / n >= REGEN_MIN_RATIO:
        REGEN[sid] = _regen_name[sid]
for sid, nm in REGEN_EXTRA.items():
    REGEN.setdefault(sid, nm)
err('// 持續回復的狀態圖示：%s' % '、'.join('%d %s（施加 %d 次、%d 跳）' % (s, REGEN[s], _regen_apply[s], _regen_ticks[s]) for s in sorted(REGEN)))
for sid in sorted(RAID_BUFF_STATUS):
    err('// 團輔狀態 %5d %-16s 隊員施加 %d 次' % (sid, RAID_BUFF_STATUS[sid], sum(
        1 for L in LOGS for e in L.ev if e['type'] in ('applybuff', 'applydebuff') and e['abilityGameID'] == 1000000 + sid
        and L.player_src(e.get('sourceID')) is not None)))
for aid in sorted(RAID_BUFF_CASTS):
    err('// 團輔施放 %6d %-16s %d 次' % (aid, RAID_BUFF_CASTS[aid], sum(
        1 for L in LOGS for e in L.ev if e['type'] == 'cast' and e.get('abilityGameID') == aid and e.get('sourceID') in L.js)))
ICON = set(RAID_BUFF_STATUS) | set(REGEN)
assert not (ICON & (set(MITIGATION) | set(SHIELD))), '只放圖示的狀態出現在減傷表或護盾表'
KNOWN = set(MITIGATION) | set(SHIELD) | ICON

# ── 非最終審判的持續傷害（P2）：Combined DoTs 裡、目標身上有非最終審判時的每一跳 ──
NISI_DOT = {'T': [], 'N': []}
NISI_ABS = {'T': [], 'N': []}  # 每一跳實際扣的血（絕對值）：坦克與非坦克幾乎一樣 → 是已經減傷後的固定量
_nisi_out = 0
for L in LOGS:
    win = collections.defaultdict(list)
    open_ = {}
    for e in L.ev:
        sid = e.get('abilityGameID', 0) - 1000000
        if sid not in NISI:
            continue
        k = (e.get('targetID'), sid)
        if e['type'] in ('applydebuff', 'refreshdebuff'):
            open_.setdefault(k, L.F(e))
        elif e['type'] == 'removedebuff' and k in open_:
            win[k[0]].append((open_.pop(k), L.F(e)))
    for k, a in open_.items():
        win[k[0]].append((a, 1e18))
    lo, hi = L.rng['P2']
    for e in L.ev:
        if e['type'] != 'damage' or not e.get('tick') or e.get('abilityGameID') != COMBINED_DOTS or e.get('targetID') not in L.js:
            continue
        t = L.F(e)
        if not lo <= t < hi or 'targetResources' not in e:
            continue
        if any(a <= t <= r + 0.05 for a, r in win.get(e['targetID'], ())):
            amt = e.get('amount', 0) + e.get('absorbed', 0) + e.get('overkill', 0)
            NISI_DOT['T' if L.tank(e['targetID']) else 'N'].append(amt / e['targetResources']['maxHitPoints'])
            NISI_ABS['T' if L.tank(e['targetID']) else 'N'].append(amt)
        else:
            _nisi_out += 1
NISI_T = statistics.median(NISI_DOT['T'])
NISI_N = statistics.median(NISI_DOT['N'])
NISI_ABS_T = int(round(statistics.median(NISI_ABS['T'])))
NISI_ABS_N = int(round(statistics.median(NISI_ABS['N'])))
err('// 非最終審判的持續傷害（每一跳，最大血量比例的中位數）：坦克 %.4f（%d 跳）、非坦克 %.4f（%d 跳）；P2 身上沒有非最終審判的 Combined DoTs %d 跳（不算）' % (
    NISI_T, len(NISI_DOT['T']), NISI_N, len(NISI_DOT['N']), _nisi_out))
err('//   實際扣的血（絕對值）中位數：坦克 %d、非坦克 %d（幾乎一樣：是已經減傷後的量，執行時不要再套減傷表）' % (NISI_ABS_T, NISI_ABS_N))

# ── 出招間隔（同絕 光暗未來殲滅戰 P2～P5 的找法，各段各自；P2～P4 目前不綁定，只印出來） ──
ANCHOR_WINDOW = 2.0
HITGAP_LO = 0.3
HITGAP_HI = 3.0
HIT_COUNTS = {}


def seg_hit_times(L, seg):
    want = {a for a in ABIL if a in PHASE_ABILITIES[PHASE_OF[seg]]} - set(AUTOS[seg])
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
    if seg not in ANCHOR_SEGS:
        # P2～P4 不綁定（HitStarts 空）：出招間隔只給執行時的出招計數用，不檢查各場次數是否相同
        continue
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


def merge_icons(S):
    """只放圖示的狀態：同一來源、同一對象、同一狀態的下一筆在上一筆結束後 ICON_MERGE_GAP 秒內開始時，併進上一筆（延長秒數）。
    S 已依時間排序；零點時已生效的（p[11]）不合併，也不當合併的對象（接續上一段時那幾筆不重放）。回傳合併後的清單與併掉的筆數。"""
    out = []
    last = {}
    n = 0
    for p in S:
        if p[3] in ICON and not p[11]:
            k = (p[1], p[2], p[3])
            q = last.get(k)
            if q is not None and p[0] <= q[0] + q[4] + ICON_MERGE_GAP:
                q[4] = max(q[4], p[0] + p[4] - q[0])
                n += 1
                continue
            last[k] = p
        out.append(p)
    return out, n


def build_seg(R, SL, seg):
    """一組配置那一場一段的計畫（時間以該段零點起算；段尾對齊的段落在分界之後從段尾倒算，見 Log.Tm）。
    計畫項目：[At, 來源, 對象, 狀態, 秒數, Buster, key, 護盾量, 零點前已吸收, 移除時間, 紀錄的附加時間, 零點時已生效]。
    秒數用紀錄的時間差（段尾對齊時，分界前後的對應時間不連續，不能用對應後的時間相減）。"""
    span = R.span[seg]
    lo, hi = R.rng[seg]
    first_seg = seg == 'A'
    enemy = SEG_ENEMY[seg]
    nd = [0]  # 段尾對齊時不收的項目數（狀態、治療、演出）
    plan = []
    pending = {}
    absorbed = {}

    def add_plan(at, src, tgt, sid, dur, key, raw):
        plan.append([max(0.0, at) if first_seg else at, SL[src], tgt, sid, dur, 0, key, 0, 0, None, raw, False])
        pending[key] = len(plan) - 1
        absorbed[key] = [0, None, 0]

    def close(k, f):
        """項目 k 在紀錄時間 f 結束：秒數＝紀錄的時間差，扣掉 P1A 開怪前被截掉的部分（和原本以對應時間相減的結果相同）。"""
        p = plan[k]
        if p[4] is None:
            p[4] = (f - p[10]) - (p[0] - R.Tm(p[10], seg))

    if first_seg:
        for e in R.ev:
            if e['type'] == 'combatantinfo':
                for a in e.get('auras', []):
                    sid = a['ability'] - 1000000
                    src = R.player_src(a['source'])
                    if sid in KNOWN and src in SL and e['sourceID'] in SL:
                        add_plan(0.0, src, SL[e['sourceID']], sid, None, (e['sourceID'], sid, a['source']), R.zero[seg])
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
            if k is not None:
                close(k, R.F(e))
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
        elif R.gid.get(tgt) in enemy:
            ti = enemy[R.gid[tgt]]
        else:
            continue
        k = pending.pop(key, None)
        if k is not None:
            close(k, R.F(e))
            plan[k][9] = tt
        if R.dropped(R.F(e), seg):
            nd[0] += 1
            continue
        dur = e.get('duration')
        add_plan(tt, src, ti, sid, (dur / 1000.0 if (sid in SHIELD and dur) else None), key, R.F(e))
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
            kept.append([0.0, p[1], p[2], p[3], end, 0, p[6], max(0, p[7] - p[8]) if p[7] > 0 else 0, 0, None, p[10], True])
        plan[:] = kept
    else:
        maxdur = collections.defaultdict(float)
        for e in R.ev:
            if e['type'] in ('applybuff', 'refreshbuff') and e.get('duration'):
                s = e['abilityGameID'] - 1000000
                maxdur[s] = max(maxdur[s], e['duration'] / 1000.0)
        # 開場已有的護盾沒有 duration：用同一場這個狀態最長的 duration〔推論〕（同絕 光暗未來殲滅戰）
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
    # 零點時已生效的狀態排在最前面（At 都是 0）：執行時接續上一段時跳過前 CarriedCount 項（上一段已經放過）
    for p in sorted(plan, key=lambda p: (p[0], not p[11], p[1], p[2], p[3])):
        k = (round(p[0], 2), p[1], p[2], p[3])
        if k in seen:
            continue
        seen.add(k)
        S.append(p)
    S, icon_merged = merge_icons(S)
    carried = sum(1 for p in S if p[11])
    assert all(p[11] for p in S[:carried]), '零點時已生效的狀態沒有排在最前面'
    # 治療
    H = []
    for e in R.ev:
        if e['type'] != 'heal' or e.get('targetID') not in SL:
            continue
        f = R.F(e)
        if not lo <= f < hi:
            continue
        if R.dropped(f, seg):
            nd[0] += 1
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
    want = set(ABIL) - set(AUTOS[seg]) if seg in ANCHOR_SEGS else set()  # P2～P4 不綁定〔自訂〕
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
        if not lo <= f < hi:
            continue
        if R.ab.get(e['abilityGameID']) not in names and e['abilityGameID'] not in RAID_BUFF_CASTS:
            continue
        if R.dropped(f, seg):
            nd[0] += 1
            continue
        tg = R.actors.get(e.get('targetID'))
        if e['abilityGameID'] in RAID_BUFF_CASTS and tg is not None and tg['type'] == 'Pet':
            continue  # 團輔的施放對象是寵物或召喚物：略過
        tt = R.Tz(e, seg)
        if first_seg:
            tt = max(0.0, tt)
        C.append((tt, SL[e['sourceID']], e['abilityGameID'], SL.get(e.get('targetID'), -1)))
    C.sort()
    return dict(S=S, H=H, C=C, hits=hits, carried=carried, dropped=nd[0], merged=icon_merged, gap=None)


# ── 配置 ──
SN0 = ['MT', 'ST', 'H1', 'H2', 'D1', 'D2', 'D3', 'D4']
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
        err('//   %s：長度 %.2f 秒；出招 %d 次；狀態 %d（綁定 %d、對首領 %d%s；圖示合併掉 %d）、演出 %d、治療 %d（綁定 %d）' % (
            SEG_LABEL[seg], R.span[seg], len(P['hits']), len(P['S']), ns, sum(p[2] == -1 for p in P['S']),
            ('、零點時已生效 %d' % P['carried']) if seg != 'A' else '', P['merged'], len(P['C']), len(P['H']), nh))
        if seg in R.tail:
            err('//     段尾對齊：紀錄的段長 %.2f、模擬 %.2f；分界在紀錄的 %.2f 秒（模擬 %.2f）；分界前對到模擬段尾的項目不收 %d 項' % (
                R.length[seg], R.span[seg], R.tail[seg][0] - R.zero[seg], R.Tm(R.tail[seg][0], seg), P['dropped']))
        if seg in ANCHOR_SEGS:
            err('//     出招（結算）%s' % ' '.join('%.2f' % h[1] for h in P['hits']))

def borrow(LU, DON, seg, lo, hi, heal_lo):
    """配置 LU 的 seg 段借用配置 DON 同一段模擬時間 [lo, hi) 的狀態與演出（只借來源位置職業相同的，職業不同時只借職能技能：
    坦克的鐵壁、雪仇，近戰的牽制，法系的昏亂；零點時已生效的不借），與 [heal_lo, hi) 的治療（全部借，量 × 這一組 ÷ DON 的血量上限；
    來源職業不同時，持續回復的跳數改成一般治療，不顯示別的職業的狀態）。併進 LU 的計畫（依時間排序、圖示合併），
    回傳 (狀態數, 演出數, 治療數, 職業相同的位置)。P2 段尾空窗與 P3 正義衝擊狂潮的空窗共用（審查修正 2026-12-20：從 P2 的程式抽出來，P2 的結果不變）。"""
    P = LU['segs'][seg]
    dP = DON['segs'][seg]
    same = [s for s in range(8) if LU['jobs'][s] == DON['jobs'][s]]

    def role_ok(src, sid):
        return sid in ROLE_ACTION_STATUS and ROLE[LU['jobs'][src]] in ROLE_ACTION_STATUS[sid]

    add_S = []
    for p in dP['S']:
        if not (lo <= p[0] < hi) or p[11] or not (p[1] in same or role_ok(p[1], p[3])):
            continue
        q = list(p)
        if q[2] >= 0 and q[7] > 0:
            q[7] = int(round(q[7] * LU['maxhp'][q[2]] / DON['maxhp'][q[2]]))
        add_S.append(q)
    add_C = [c for c in dP['C'] if lo <= c[0] < hi and (c[1] in same or (c[2] in ROLE_ACTION_CAST and role_ok(c[1], ROLE_ACTION_CAST[c[2]])))]
    add_H = []
    for at, si, ti, amt, tick, ab in dP['H']:
        if not (heal_lo <= at < hi):
            continue
        if si >= 0 and si not in same and tick and ab >= 1000000:
            tick, ab = False, 0   # 別的職業的持續回復：改成一般治療，不顯示那個職業的狀態
        add_H.append((at, si, ti, int(round(amt * LU['maxhp'][ti] / DON['maxhp'][ti])), tick, ab))
    S = sorted(P['S'] + add_S, key=lambda p: (p[0], not p[11], p[1], p[2], p[3]))
    S, more = merge_icons(S)
    P['S'] = S
    P['merged'] += more
    P['C'] = sorted(P['C'] + add_C)
    P['H'] = sorted(P['H'] + add_H, key=lambda h: (h[0], h[1], h[2]))
    assert sum(1 for p in P['S'] if p[11]) == P['carried'] and all(p[11] for p in P['S'][:P['carried']])
    return len(add_S), len(add_C), len(add_H), same


# ── P2 段尾空窗：借用配置 A 那一場同一段（見檔頭）〔推論〕 ──
DON = LINEUPS[P2_DONOR]
_don_R = DON['R']
_don_end = _don_R.Tm(_don_R.tail['P2'][0], 'P2')   # 配置 A 零點對齊的最後一刻（段尾對齊的分界，模擬時間）
for name, LU in LINEUPS.items():
    R = LU['R']
    P = LU['segs']['P2']
    g0 = R.tail['P2'][0] - R.zero['P2']           # 這一組零點對齊的最後一刻（最後一隻首領不可選中，模擬時間）
    g1 = R.Tm(R.tail['P2'][0], 'P2')              # 段尾對齊的分界（模擬時間）
    if name == P2_DONOR or g1 - g0 <= 1.0:
        err('// P2 段尾空窗：配置 %s 沒有（零點對齊到 %.2f、段尾對齊從 %.2f 起）' % (name, g0, g1))
        continue
    hi = min(g1, _don_end)
    ns_, nc_, nh_, same = borrow(LU, DON, 'P2', g0, hi, min(g0, P2_PHOTON2_SIM))
    P['gap'] = (g0, hi, ns_, nc_, nh_, same)
    err('// P2 段尾空窗：配置 %s 模擬 %.2f～%.2f（%.1f 秒）沒有紀錄，借用配置 %s 同一段：狀態 %d、演出 %d、治療 %d（治療從 %.2f 起）；職業相同的位置 %s' % (
        name, g0, hi, hi - g0, P2_DONOR, ns_, nc_, nh_, min(g0, P2_PHOTON2_SIM), '、'.join(SN0[s] for s in same) or '沒有'))


# ── P3 正義衝擊狂潮的空窗：借用另一組打滿 8 下的配置同一段（見檔頭）〔推論〕 ──
def p3_waves(R):
    return [w for w in R.waves if R.ts <= w < R.p4z]


_P3_FULL = [n for n, LU in LINEUPS.items() if len(p3_waves(LU['R'])) >= SIM_WAVES]
assert _P3_FULL, '沒有打滿 %d 下正義衝擊狂潮的配置可以借' % SIM_WAVES
for name, LU in LINEUPS.items():
    R = LU['R']
    P = LU['segs']['P3']
    P['wave_gap'] = None
    waves = p3_waves(R)
    lo = R.brute_gone - R.zero['P3']              # 這一組殘暴正義號不可選中（以零點起算，在段尾對齊的分界之前）
    if len(waves) >= SIM_WAVES:
        err('// P3 正義衝擊狂潮的空窗：配置 %s 沒有（紀錄打了 %d 下，殘暴正義號在 %.2f 倒下）' % (name, len(waves), lo))
        continue
    donor = max((n for n in _P3_FULL if n != name),
                key=lambda n: (sum(LU['jobs'][s] == LINEUPS[n]['jobs'][s] for s in range(8)), -ord(n[0])))
    DONL = LINEUPS[donor]
    hi = min(DONL['R'].brute_gone - DONL['R'].zero['P3'], R.Tm(R.tail['P3'][0], 'P3'))
    assert lo < SIM_LAST_WAVE < hi, '配置 %s 借用 %s 的範圍 %.2f～%.2f 沒有包含模擬的第 %d 下（%.2f）' % (name, donor, lo, hi, SIM_WAVES, SIM_LAST_WAVE)
    ns_, nc_, nh_, same = borrow(LU, DONL, 'P3', lo, hi, lo)
    P['wave_gap'] = (lo, hi, ns_, nc_, nh_, same, donor, len(waves))
    err('// P3 正義衝擊狂潮的空窗：配置 %s 紀錄只打了 %d 下（殘暴正義號在 %.2f 倒下），模擬 %.2f～%.2f 借用配置 %s（%d 下）同一段：狀態 %d、演出 %d、治療 %d；職業相同的位置 %s' % (
        name, len(waves), lo, lo, hi, donor, len(p3_waves(DONL['R'])), ns_, nc_, nh_, '、'.join(SN0[s] for s in same) or '沒有'))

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


O = ['// 這個檔案由 tools/fflogs/gen_tea_incoming.py 從 FF Logs 公開通關紀錄產生（繁中服分支，2026-12-19，絕 亞歷山大殲滅戰首領傷害 P1～P4），請不要手動修改數值。',
     '// 來源〔FF Logs〕：招式傷害、護盾量、練習者的治療量取 %d 場 7.3 絕 亞歷山大殲滅戰通關紀錄；五組假隊友配置（A～E）的職業、血量上限與計畫各取其中一場。' % len(LOGS),
     '// 減傷表的原始值寫在產生器裡〔攻略〕（等級 80 的技能說明），執行時不讀遊戲資料。資料只有職業與小隊位置，不含玩家名稱。',
     '// 驗證：減傷表算出的倍率和紀錄的 multiplier 差在 ±0.03 以內的比例，P1 %.1f%%（%d／%d）；%s；全部 %.1f%%（%d／%d）。' % (
         PCT, ok, tot, '、'.join('%s %.1f%%（%d／%d）' % (SEG_FIELD[s], 100 * SEG_OK[s][0] / max(1, SEG_OK[s][1]), SEG_OK[s][0], SEG_OK[s][1]) for s in SEGS),
         100 * ALL_OK / ALL_TOT, ALL_OK, ALL_TOT),
     '// 位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。',
     '// 時間：P1A 以開怪起算（各場用第一次流體擺動對齊模擬的 %.2f 秒〔推論〕），P1B 以限制器減檔起算（紀錄＝正義飛踢 − %.2f 秒）。' % (FLUID_SWING_SIM, LC_BEFORE_JK),
     '// 紀錄裡活水倒得比模擬慢的場次，P1A 在模擬的限制器減檔（68.69 秒）之後還有項目；照紀錄的時間保留，執行時到限制器減檔就停止 P1A，不會放。',
     '// P2 以正義飛踢的 cast 起算，P3 以時間停止開始讀條起算，P4 以終審判決開始讀條 − %.2f 秒起算（模擬的 P4 零點）。' % VERDICT_CAST_SIM,
     '// P4 分段對齊〔FF Logs〕〔記錄檔〕：模擬在神聖大審判第一次到第二次之間和 FF Logs 不同，每一場用自己的%s讀條對到模擬的 %s 秒，' % (
         '、'.join('%s第 %d 次' % (SIM_P4_NAMES[a], n) for a, n, s, _ in P4_ANCHORS), '、'.join('%.2f' % s for a, n, s, _ in P4_ANCHORS)),
     '// 各段用前一個錨點的位移；紀錄的一段比模擬長時，下一個錨點前那一小段線性壓縮（不丟項目）。',
     '// P2 段尾空窗〔推論〕：打得快的配置首領倒得早，模擬在段尾仍有雙重火箭拳擊、超級跳躍、第三次龍捲風；那一段借用配置 %s 那一場的' % P2_DONOR,
     '// 狀態與演出（只借職業相同的位置，職業不同時只借職能技能：鐵壁、雪仇、牽制、昏亂），治療從第二發光子砲（%.2f 秒）起全部借（量依血量上限換算）。' % P2_PHOTON2_SIM,
     '// P3 正義衝擊狂潮的空窗〔推論〕：模擬沒開依輸出扣血時固定打 %d 下，紀錄裡殘暴正義號在第 %d 下之前倒下的配置（%s），' % (
         SIM_WAVES, SIM_WAVES, '、'.join('%s %d 下' % (n, LU['segs']['P3']['wave_gap'][7]) for n, LU in LINEUPS.items() if LU['segs']['P3']['wave_gap']) or '沒有'),
     '// 從殘暴正義號倒下起借用另一組打滿 %d 下、同職業位置最多的配置同一段（規則同 P2 段尾空窗）。' % SIM_WAVES,
     '// 只放圖示的狀態（團輔、持續回復）同一來源、同一對象接連施加的合併成一筆（間隔 %.1f 秒內）。' % ICON_MERGE_GAP,
     '// P2、P3 段尾對齊〔推論〕：各場段長不同（P2 %.2f～%.2f、P3 %.2f～%.2f 秒，模擬 %.2f、%.2f），段尾那一小段（P2：兩隻首領都不可選中之後；' % (
         min(L.length['P2'] for L in LOGS), max(L.length['P2'] for L in LOGS), min(L.length['P3'] for L in LOGS), max(L.length['P3'] for L in LOGS),
         SIM_P2_LEN, SIM_P3_LEN),
     '// P3：殘暴正義號不可選中 + %.1f 秒與至尊亞歷山大不可選中 − %.1f 秒較晚的那一個之後）從段尾倒算；之前以零點起算，對到模擬段尾那一小段的項目不收。' % (
         P3_TAIL_AFTER_BRUTE, P3_TAIL_BEFORE_PRIME),
     'using System;', 'using System.Collections.Generic;', 'using Simulant.Content.U7a.Data;', 'using Simulant.Simulation.Incoming;', '',
     'namespace Simulant.Content.U5a.Data', '{',
     '    /// <summary>絕 亞歷山大殲滅戰 P1～P4 的首領傷害資料（繁中服分支新增）。型別見 TeaIncomingTypes.cs 與 U7a 的 FruIncomingTypes.cs。</summary>',
     '    internal static class TeaIncomingData', '    {',
     '        /// <summary>自然回復（Regeneration）在紀錄裡的技能編號；PlannedHeal.Ability 是這個值時，練習者本人的不放（改用外掛自己的自然回復）。</summary>',
     '        internal const uint RegenerationAbility = %d;' % REGENERATION, '',
     '        /// <summary>',
     '        /// P1～P4 每一招：未減傷傷害 ÷ 目標血量上限的中位數（非坦克、坦克，%d 場），物理或魔法（FF Logs 技能類型，用 multiplier 核對）。' % len(LOGS),
     '        /// 不收慢場才有的招式（萬變水波第二輪 18469、濺開 18866、排水 18471、還原複雜度 18464）、只有失誤才會打到的招式與 0 傷害（無敵、迴避）。',
     '        /// P1 的招式只用 P1 的樣本（數值和以前相同）；P2～P4 的招式一邊的樣本少於 %d 筆時，用另一邊 × 非坦克÷坦克的比例（%.3f）〔推論〕。' % (MIN_SIDE, NT_RATIO_LATE),
     '        /// 同一個編號在 P2～P4 幾個階段都有時合併樣本；某一階段一邊沒有自己的樣本時，那一階段改用 SegmentAbilities（執行時用 TeaIncomingChoice.TryGetAbility 查）。',
     '        /// 分攤類（SharedAbilities）是一個人單吃的量；正義衝擊狂潮是第一下的量（第 n 下 × (1 + CrashingWaveStep × (n − 1))）。',
     '        /// IgnoresBossMitigation：紀錄裡首領身上的雪仇、牽制、昏亂不會減輕這一招〔FF Logs〕。',
     '        /// </summary>',
     '        internal static readonly Dictionary<uint, IncomingAbility> Abilities = new Dictionary<uint, IncomingAbility>', '        {']
for a in sorted(ABIL):
    A = ABIL[a]
    note = '；'.join(A['note'])
    O.append('            [%d] = new IncomingAbility(%s, %s, DamageKind.%s%s%s), // %s：樣本 非坦克 %d、坦克 %d%s' % (
        a, f4(A['n']), f4(A['t']), A['kind'], ', ignoresBossMitigation: true' if A['ignore'] else '',
        (', tankWithParty: %s' % f4(A['tp'])) if A['tp'] is not None else '', aname(a), A['cn'], A['ct'], ('；' + note) if note else ''))
assert set(ABIL) <= set(NAMES), '有招式沒有中文名稱：%s' % sorted(set(ABIL) - set(NAMES))
# 審查修正（2026-12-19，P2）：階段專用的比例（見 SEG_ABIL）。
O += ['        };', '',
      '        /// <summary>',
      '        /// 階段專用的比例（優先於 Abilities；執行時用 TeaIncomingChoice.TryGetAbility 查）。同一個編號在 P2～P4 幾個階段都有時 Abilities 合併各階段的樣本；',
      '        /// 某一階段一邊（坦克或非坦克）自己的樣本少於 %d 筆、而合併的那一邊夠時，Abilities 那一邊的值來自別的階段（情形可能不同），' % MIN_SIDE,
      '        /// 那一階段改用自己的樣本，缺的一邊用非坦克÷坦克的比例（%.3f）推論〔推論〕。類型（物理或魔法）與 IgnoresBossMitigation 同 Abilities。' % NT_RATIO_LATE,
      '        /// </summary>',
      '        internal static readonly Dictionary<TeaIncomingSegment, Dictionary<uint, IncomingAbility>> SegmentAbilities =',
      '            new Dictionary<TeaIncomingSegment, Dictionary<uint, IncomingAbility>>', '        {']
for ph, abil in SEG_ABIL.items():
    O += ['            [TeaIncomingSegment.%s] = new Dictionary<uint, IncomingAbility>' % SEG_FIELD[ph], '            {']
    for a, S in abil.items():
        A = ABIL[a]
        O.append('                [%d] = new IncomingAbility(%s, %s, DamageKind.%s%s), // %s：%s' % (
            a, f4(S['n']), f4(S['t']), A['kind'], ', ignoresBossMitigation: true' if A['ignore'] else '', aname(a), '；'.join(S['note'])))
    O.append('            },')
O += ['        };', '',
      '        /// <summary>每一招的中文名稱（繁中客戶端的技能表〔記錄檔〕，見 Enums.cs；同一招在不同場合的用括號區分），執行時的傷害紀錄用。</summary>',
      '        internal static readonly IReadOnlyDictionary<uint, string> Names = new Dictionary<uint, string>', '        {']
for a in sorted(NAMES):
    O.append('            [%d] = "%s",' % (a, NAMES[a]))
O += ['        };', '',
      '        /// <summary>',
      '        /// 分攤類的招式：Abilities 的比例是一個人單吃的量（每人的比例 × 同一個分攤被打到的人數的中位數），執行時 IncomingHit 的 shared 每人扣 1/n。',
      '        /// 判斷：15 場裡每人的比例 × 人數大致固定〔FF Logs〕。人數照同一下、同一個 packetID 算：群體斷罪 18573 是兩組各 4 人同時結算',
      '        /// （同一下兩個 packetID），一組是一個分攤，執行時每組各呼叫一次。雙重火箭拳擊 18503 是兩位坦克一起吃（同一個 packetID）。',
      '        /// </summary>',
      '        internal static readonly HashSet<uint> SharedAbilities = new HashSet<uint> { %s };' % ', '.join('%d' % a for a in sorted(SHARED) if a in ABIL),
      '',
      '        /// <summary>正義衝擊狂潮（18551）每多一下增加的倍數：第 n 下＝第一下 × (1 + CrashingWaveStep × (n − 1))。%d 場各下中位數 ÷ 第一下的估計中位數〔FF Logs〕。</summary>' % len(LOGS),
      '        internal const double CrashingWaveStep = %.2f;' % CRASHING_STEP,
      '',
      '        /// <summary>',
      '        /// 時空潛行的超級跳躍（18506，P3 次元斷絕之前那一下；ST 在最東邊引導、單吃）：坦克 %d 筆的中位數〔FF Logs〕%s。' % (
          INCEPTION_JUMP['ct'], '，非坦克沒有樣本〔推論〕＝坦克 × %.3f' % NT_RATIO_LATE if INCEPTION_JUMP['nt_inferred'] else '、非坦克 %d 筆的中位數' % INCEPTION_JUMP['cn']),
      '        /// 和招式表的 18506（P2 與次元斷絕打最遠的人）是同一個編號，但量差很多（坦克約 %.2f 對 %.2f），所以分開；招式表不含這幾筆。' % (
          INCEPTION_JUMP['t'], ABIL[SUPER_JUMP]['t']),
      '        /// 執行時用招式表的 18506 乘上 TeaP3Data.SuperJumpScale 換成這裡的量（審查修正 2026-12-20）。',
      '        /// </summary>',
      '        internal static readonly IncomingAbility InceptionSuperJump = new IncomingAbility(%s, %s, DamageKind.%s);' % (
          f4(INCEPTION_JUMP['n']), f4(INCEPTION_JUMP['t']), ABIL[SUPER_JUMP]['kind']),
      '',
      '        /// <summary>',
      '        /// 非最終審判（P2）的持續傷害：每一跳實際扣的血 ÷ 目標血量上限的中位數（FF Logs 的 Combined DoTs，目標身上有 α／β／γ／δ 非最終審判時，含被吸收與溢出）。',
      '        /// 這是已經減傷後的量：實際扣的血中位數坦克 %d、非坦克 %d，絕對值幾乎一樣，比例不同只是血量上限不同〔FF Logs〕。' % (NISI_ABS_T, NISI_ABS_N),
      '        /// 執行時直接扣（只讓護盾吸收），不要再套減傷表，否則會減兩次。坦克 %d 跳、非坦克 %d 跳〔FF Logs〕；物理或魔法看不出來，標魔法〔推論〕。每 3 秒一跳。' % (
          len(NISI_DOT['T']), len(NISI_DOT['N'])),
      '        /// </summary>',
      '        internal static readonly IncomingAbility NisiDot = new IncomingAbility(%s, %s, DamageKind.Magical);' % (f4(NISI_N), f4(NISI_T)),
      '',
      '        /// <summary>非最終審判每一跳的比例（非坦克，＝NisiDot.NonTank）。</summary>',
      '        internal const double NisiDotFraction = %s;' % f4(NISI_N),
      '',
      '        /// <summary>團輔的技能編號（計畫的演出照紀錄放；施放對象是寵物或召喚物的不收）。</summary>',
      '        internal static readonly HashSet<uint> RaidBuffCasts = new HashSet<uint>', '        {']
for a in sorted(RAID_BUFF_CASTS):
    O.append('            %d, // %s' % (a, RAID_BUFF_CASTS[a]))
O += ['        };', '',
      '        /// <summary>團輔的狀態：計畫裡只放圖示，不影響首領傷害（不在減傷表、護盾表裡）。</summary>',
      '        internal static readonly HashSet<ushort> RaidBuffStatuses = new HashSet<ushort>', '        {']
for s in sorted(RAID_BUFF_STATUS):
    O.append('            %d, // %s' % (s, RAID_BUFF_STATUS[s]))
O += ['        };', '',
      '        /// <summary>',
      '        /// 持續回復的狀態：計畫裡只放圖示（回復量照計畫的治療）。%d 場裡隊員施加、持續回復的跳數至少 %d、每次施加平均至少 %.0f 跳的狀態，加上 %s〔FF Logs〕。' % (
          len(LOGS), REGEN_MIN_TICKS, REGEN_MIN_RATIO, '、'.join('%d %s' % kv for kv in sorted(REGEN_EXTRA.items()))),
      '        /// </summary>',
      '        internal static readonly HashSet<ushort> RegenStatuses = new HashSet<ushort>', '        {']
for s in sorted(REGEN):
    O.append('            %d, // %s' % (s, REGEN_ZH.get(s, REGEN[s])))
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


# ── P4 加重誅罰的坦克配合（見檔頭〈P4 加重誅罰〉）〔FF Logs〕〔自訂〕 ──
def _resort(P):
    """計畫改過之後重新排序（零點時已生效的照舊排在最前面）並檢查。"""
    P['S'].sort(key=lambda p: (p[0], not p[11], p[1], p[2], p[3]))
    P['C'].sort()
    P['H'].sort(key=lambda h: (h[0], h[1], h[2]))
    assert sum(1 for p in P['S'] if p[11]) == P['carried'] and all(p[11] for p in P['S'][:P['carried']])


def _status_name(R, sid):
    return R.ab.get(1000000 + sid)


def _active(p, t):
    return p[0] <= t < p[0] + p[4]


def punishment_sharers(R):
    """紀錄那一場 P4 三次加重誅罰（對到模擬的時間）各有哪幾位坦克被打到（含被無敵、護盾整個擋掉的）。"""
    SL = {a: i for i, a in enumerate(R.slots())}
    out = [set(), set(), set()]
    for e in R.ev:
        if e['type'] != 'damage' or e.get('tick') or e.get('abilityGameID') != 18579 or SL.get(e.get('targetID')) not in (0, 1):
            continue
        f = R.F(e, R.eff(e))
        if f < R.p4z:
            continue
        t = R.Tm(f, 'P4')
        for k, s in enumerate(PUN_SIM):
            if s + PUN_STACKS[0] - 2.0 <= t <= s + PUN_STACKS[-1] + 2.0:
                out[k].add(SL[e['targetID']])
    return out


def borrow_partner(name, LU, k, j, partner):
    """第 k 次一仇單吃（紀錄）時，另一位坦克借用第 j 次他自己分攤時的減傷、護盾、演出與治療，平移到第 k 次（見檔頭 (1)）。"""
    R = LU['R']
    P = LU['segs']['P4']
    shift = PUN_SIM[k] - PUN_SIM[j]
    src_hits = [PUN_SIM[j] + d for d in PUN_STACKS]
    dst_first = PUN_SIM[k] + PUN_STACKS[0]
    note = '借用他自己分攤的第 %d 次加重誅罰〔自訂〕' % (j + 1)
    took = []
    for p in list(P['S']):
        if p[2] != partner or p[11] or p[3] in FLOOR_STATUS:
            continue
        mit = MITIGATION.get(p[3])
        if not ((mit and not mit[2]) or p[3] in SHIELD):
            continue
        if not any(_active(p, t) for t in src_hits):
            continue
        if any(q[2] == partner and q[1] == p[1] and q[3] == p[3] and _active(q, dst_first) for q in P['S']):
            continue
        q = list(p)
        q[0] = round(p[0] + shift, 2)
        q[9] = None if p[9] is None else p[9] + shift
        q[10] = None if p[10] is None else p[10] + shift
        q = q[:12] + [note]
        took.append((p, q))
    for _, q in took:
        P['S'].append(q)
    casts = []
    for p, q in took:
        nm = _status_name(R, p[3])
        for c in P['C']:
            if c[1] == p[1] and abs(c[0] - p[0]) <= 1.5 and nm is not None and R.ab.get(c[2]) == nm:
                d = (round(c[0] + shift, 2), c[1], c[2], c[3])
                if d not in casts and d not in P['C']:
                    casts.append(d)
    P['C'] += casts
    lo, hi = src_hits[0] - 0.5, src_hits[-1] + PUN_HEAL_AFTER
    heals = [(round(h[0] + shift, 2),) + tuple(h[1:]) for h in P['H'] if h[2] == partner and lo <= h[0] <= hi]
    P['H'] += heals
    _resort(P)
    P['pun'].append('第 %d 次加重誅罰：紀錄是 %s 單吃，%s 借用第 %d 次自己分攤時的狀態 %d、演出 %d、治療 %d' % (
        k + 1, SN0[PUN_TOP[k]], SN0[partner], j + 1, len(took), len(casts), len(heals)))
    err('// P4 加重誅罰：配置 %s 第 %d 次紀錄是 %s 單吃，%s 借用第 %d 次自己分攤時的狀態 %d（%s）、演出 %d、治療 %d' % (
        name, k + 1, SN0[PUN_TOP[k]], SN0[partner], j + 1, len(took), '、'.join(zh_status(q[3]) for _, q in took), len(casts), len(heals)))


def _emitted(value, digits):
    """輸出到 C# 的值（emit_phase 用 %.2f、%.1f）。"""
    return float('%.*f' % (digits, value))


def cover_buster(name, LU, k, top):
    """第 k 次一仇的無敵要蓋住模擬的三下與誅罰，誅罰後至少再留 PUN_MARGIN 秒（見檔頭 (2)）。回傳有沒有改。"""
    R = LU['R']
    P = LU['segs']['P4']
    first = PUN_SIM[k] + PUN_STACKS[0]
    buster = PUN_SIM[k] + PUN_BUSTER
    need = buster + PUN_MARGIN
    floors = sorted((p for p in P['S'] if p[2] == top and p[3] in FLOOR_STATUS and p[0] < need and p[0] + p[4] > first - 2.0),
                    key=lambda p: p[0])
    if not floors:
        return False
    # 審查修正（2026-12-20）：照輸出的位數算（時間 2 位、秒數 1 位，見 emit_phase），四捨五入後也要蓋到 need。
    end = None
    for p in floors:   # 從涵蓋誅罰的那一段往回接（相連的算一段）
        if end is None or _emitted(p[0], 2) <= end + 0.05:
            end = max(end or 0, _emitted(p[0], 2) + _emitted(p[4], 1))
    if end >= need - 1e-6:
        return False
    last = max(floors, key=lambda p: p[0] + p[4])
    old = (last[0], last[4])
    if last[3] == WALKING_DEAD:
        last[4] = min(WALKING_DEAD_MAX, math.ceil((need - _emitted(last[0], 2)) * 10 - 1e-6) / 10)
        how = '死而不僵延長到 %.1f 秒' % last[4]
    else:
        seconds = _emitted(last[4], 1)
        start = math.ceil((need - seconds) * 100 - 1e-6) / 100
        delta = start - last[0]
        last[4] = seconds
        covered_before = any(q is not last and q[0] <= first - 0.3 and q[0] + q[4] >= start - 0.05 for q in floors)
        if start > first - 0.3 and not covered_before:
            err('// WARNING P4 加重誅罰：配置 %s 第 %d 次 %s 的%s蓋不住三下與誅罰（%.2f～%.2f），沒有改' % (
                name, k + 1, SN0[top], FLOOR_STATUS[last[3]], last[0], last[0] + last[4]))
            return False
        nm = _status_name(R, last[3])
        for i, c in enumerate(P['C']):
            if c[1] == last[1] and abs(c[0] - last[0]) <= 1.5 and nm is not None and R.ab.get(c[2]) == nm:
                P['C'][i] = (round(c[0] + delta, 2),) + tuple(c[1:])
        last[0] = start
        how = '%s往後移 %.2f 秒' % (FLOOR_STATUS[last[3]], delta)
    if len(last) < 13:
        last.append('')
    last[12] = ('原本 %.2f 起 %.1f 秒；' % old) + '蓋住第 %d 次誅罰後 %.0f 秒〔自訂〕' % (k + 1, PUN_MARGIN)
    _resort(P)
    P['pun'].append('第 %d 次加重誅罰：%s 的%s' % (k + 1, SN0[top], how))
    err('// P4 加重誅罰：配置 %s 第 %d 次 %s 的%s（原本 %.2f～%.2f，誅罰 %.2f）' % (name, k + 1, SN0[top], how, old[0], old[0] + old[1], buster))
    return True


for name, LU in LINEUPS.items():
    P = LU['segs']['P4']
    P.setdefault('pun', [])
    sharers = punishment_sharers(LU['R'])
    err('// P4 加重誅罰：配置 %s 紀錄裡分攤的坦克 %s' % (name, '；'.join('第 %d 次 %s' % (k + 1, '、'.join(SN0[s] for s in sorted(x)) or '沒有')
                                                                   for k, x in enumerate(sharers))))
    for k in range(len(PUN_SIM)):
        top, partner = PUN_TOP[k], 1 - PUN_TOP[k]
        if sharers[k] == {top}:
            # 借兩位坦克一起分攤的那一次（他是分攤的一員，不是單吃開無敵的那一次）；同一場有兩次時取近的。
            src = [j for j in range(len(PUN_SIM)) if j != k and sharers[j] == {0, 1}]
            if not src:
                err('// WARNING P4 加重誅罰：配置 %s 第 %d 次紀錄是 %s 單吃，%s 在其他次都沒有分攤，沒有東西可以借' % (name, k + 1, SN0[top], SN0[partner]))
            else:
                borrow_partner(name, LU, k, min(src, key=lambda j: abs(j - k)), partner)
        elif sharers[k] != {0, 1}:
            err('// WARNING P4 加重誅罰：配置 %s 第 %d 次紀錄的分攤是 %s，和模擬（兩位坦克）對不上，沒有處理' % (
                name, k + 1, '、'.join(SN0[s] for s in sorted(sharers[k])) or '沒有人'))
        cover_buster(name, LU, k, top)


# ── P4 陣亡的空窗（見檔頭〈陣亡的空窗〉）〔FF Logs〕〔推論〕 ──
def _clusters(items, key, gap):
    """依 key 分組，同一組裡時間相隔不到 gap 秒的接成一串（items 已依時間排序）。"""
    out = []
    last = {}
    for it in items:
        k = key(it)
        cur = last.get(k)
        if cur is not None and it[0] - cur[-1][0] <= gap:
            cur.append(it)
        else:
            cur = [it]
            out.append(cur)
            last[k] = cur
    return out


def fill_dead(name, LU, seg):
    R = LU['R']
    P = LU['segs'][seg]
    SL = {a: i for i, a in enumerate(R.slots())}
    lo, hi = R.rng[seg]
    P.setdefault('dead', [])
    for e in R.ev:
        if e['type'] != 'death' or e.get('targetID') not in SL or not lo <= R.F(e) < hi:
            continue
        a = e['targetID']
        d = SL[a]
        back = [R.F(x) for x in R.ev if x['timestamp'] > e['timestamp'] and x.get('targetID') == a and x['type'] == 'applydebuff'
                and x.get('abilityGameID', 0) - 1000000 in WEAKNESS]
        t0 = R.Tm(R.F(e), seg)
        t1 = R.Tm(min(back), seg) if back else R.span[seg]
        note = '%s 在紀錄裡 %.2f～%.2f 陣亡，照其他人的全體狀態補〔推論〕' % (SN0[d], t0, t1)
        S_in = sorted((p for p in P['S'] if 0 <= p[2] < 8 and p[2] != d and not p[11] and t0 <= p[0] < t1), key=lambda p: p[0])
        add_S = []
        for grp in _clusters(S_in, lambda p: (p[1], p[3]), DEAD_STATUS_GAP):
            if len({p[2] for p in grp}) < DEAD_MIN_OTHERS:
                continue
            at = grp[0][0]
            if any(q[2] == d and q[1] == grp[0][1] and q[3] == grp[0][3] and abs(q[0] - at) <= DEAD_STATUS_GAP for q in P['S']):
                continue
            shields = [p[7] for p in grp if p[7] > 0]
            add_S.append([at, grp[0][1], d, grp[0][3], statistics.median(p[4] for p in grp), 0, None,
                          int(round(statistics.median(shields))) if shields else 0, 0, None, None, False, note])
        H_in = sorted((h for h in P['H'] if h[2] != d and t0 <= h[0] < t1), key=lambda h: h[0])
        add_H = []
        for grp in _clusters(H_in, lambda h: (h[1], h[5], h[4]), DEAD_HEAL_GAP):
            if len({h[2] for h in grp}) < DEAD_MIN_OTHERS:
                continue
            ratio = statistics.median(h[3] / LU['maxhp'][h[2]] for h in grp)
            add_H.append((grp[0][0], grp[0][1], d, int(round(ratio * LU['maxhp'][d])), grp[0][4], grp[0][5]))
        P['S'] += add_S
        P['H'] += add_H
        _resort(P)
        P['dead'].append('%s 陣亡 %.2f～%.2f：全體狀態 %d、全體治療 %d' % (SN0[d], t0, t1, len(add_S), len(add_H)))
        err('// %s 陣亡的空窗：配置 %s 的 %s 在紀錄裡 %.2f 陣亡、%.2f 復活（模擬時間），補全體狀態 %d、全體治療 %d（合計 %.2f 倍血量）' % (
            seg, name, SN0[d], t0, t1, len(add_S), len(add_H), sum(h[3] for h in add_H) / LU['maxhp'][d]))


DEAD_FILL_SEGS = ['P2', 'P3', 'P4']   # 見檔頭〈陣亡的空窗〉

for name, LU in LINEUPS.items():
    for seg in DEAD_FILL_SEGS:
        fill_dead(name, LU, seg)

# ── 出招前的血量（見檔頭〈出招前的血量〉）〔FF Logs〕〔自訂〕 ──
HP_CHECKPOINT_SEGS = ['P2', 'P3', 'P4']
HP_CHECKPOINT_GAP = 1.0   # 同一招在這麼多秒內打到的算同一下〔自訂〕


def hp_checkpoints(LU, seg):
    """一組配置那一場 seg 這一段每一招（不含普攻）每一下結算前的血量比例：[(技能, 段落時間, 坦克中位數或 None, 非坦克中位數或 None)]，依時間排序。"""
    R = LU['R']
    SL = {a: i for i, a in enumerate(R.slots())}
    want = set(PHASE_ABILITIES[PHASE_OF[seg]]) - set(AUTOS[seg]) - set(PHASE_EXCLUDED[PHASE_OF[seg]])
    rows = []
    for e in R.ev:
        if e['type'] != 'damage' or e.get('tick') or e.get('targetID') not in SL or R.player_src(e.get('sourceID')) is not None:
            continue
        if e.get('abilityGameID') not in want:
            continue
        ef = R.eff(e)
        if R.seg_of(e, ef) != seg:
            continue
        f = R.F(e, ef)
        if R.dropped(f, seg):
            continue
        t = R.Tm(f, seg)
        if not 0 <= t <= R.span[seg]:
            continue
        tr = e.get('targetResources', {})
        mx = tr.get('maxHitPoints')
        if not mx:
            continue
        pre = (tr.get('hitPoints', 0) + e.get('amount', 0) - e.get('overkill', 0)) / mx
        rows.append((e['abilityGameID'], t, SL[e['targetID']], max(0.0, min(1.0, pre))))
    rows.sort(key=lambda r: (r[0], r[1]))
    inst = []
    for r in rows:
        if inst and inst[-1]['a'] == r[0] and r[1] - inst[-1]['last'] <= HP_CHECKPOINT_GAP:
            inst[-1]['rows'].append(r)
            inst[-1]['last'] = r[1]
        else:
            inst.append({'a': r[0], 'at': r[1], 'last': r[1], 'rows': [r]})
    out = []
    for x in inst:
        tk = [r[3] for r in x['rows'] if r[2] < 2]
        nt = [r[3] for r in x['rows'] if r[2] >= 2]
        out.append((x['a'], x['at'], statistics.median(tk) if tk else None, statistics.median(nt) if nt else None))
    out.sort(key=lambda c: (c[1], c[0]))
    return out


for name, LU in LINEUPS.items():
    LU['hp'] = {seg: hp_checkpoints(LU, seg) for seg in HP_CHECKPOINT_SEGS}
    err('// 出招前的血量：配置 %s %s' % (name, '、'.join('%s %d 下' % (seg, len(LU['hp'][seg])) for seg in HP_CHECKPOINT_SEGS)))

SEG_TARGET = {
    'A': 'Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）',
    'B': 'Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）',
    'P2': 'Target −1＝殘暴正義號、−2＝巡航驅逐者',
    'P3': 'Target −1＝至尊亞歷山大（殘暴正義號、巡航驅逐者、真心身上的狀態也算在這裡〔自訂〕）',
    'P4': 'Target −1＝完美亞歷山大',
}


def emit_phase(name, seg, LU):
    R = LU['R']
    P = LU['segs'][seg]
    hits = P['hits']
    if seg in ANCHOR_SEGS:
        head = '        /// 配置 %s 的 %s：那一場 %.2f 秒。出招 %d 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。' % (
            name, SEG_LABEL[seg], R.span[seg], len(hits))
    else:
        head = '        /// 配置 %s 的 %s：那一場 %.2f 秒%s%s。不綁定（HitStarts 空），一律照紀錄的時間放；HitGap 只給執行時的出招計數用。' % (
            name, SEG_LABEL[seg], R.length[seg],
            '（段尾對齊到模擬的 %.2f 秒；分界在紀錄的 %.2f 秒，之前對到模擬段尾的 %d 項不收）' % (
                R.span[seg], R.tail[seg][0] - R.zero[seg], P['dropped']) if seg in R.tail else '',
            '（分段對齊：錨點 %s）' % '、'.join('%.2f → %.2f' % (a[0] - R.zero[seg], a[1]) for a in R.anchors[seg][1:]) if seg in R.anchors else '')
        if P['gap']:
            g0, g1, ns_, nc_, nh_, same = P['gap']
            head += '\n        /// 段尾空窗 %.2f～%.2f 秒沒有紀錄（首領倒得比模擬早），借用配置 %s 同一段的狀態 %d、演出 %d，與第二發光子砲（%.2f）起的治療 %d〔推論〕（職業相同的位置：%s）。' % (
                g0, g1, P2_DONOR, ns_, nc_, P2_PHOTON2_SIM, nh_, '、'.join(SN0[s] for s in same) or '沒有')
        if P.get('wave_gap'):
            g0, g1, ns_, nc_, nh_, same, donor, nw = P['wave_gap']
            head += '\n        /// 正義衝擊狂潮的空窗：那一場只打了 %d 下（模擬 %d 下），%.2f～%.2f 秒借用配置 %s 同一段的狀態 %d、演出 %d、治療 %d〔推論〕（職業相同的位置：%s）。' % (
                nw, SIM_WAVES, g0, g1, donor, ns_, nc_, nh_, '、'.join(SN0[s] for s in same) or '沒有')
        for line in P.get('pun', []):
            head += '\n        /// 加重誅罰的坦克配合〔自訂〕：%s。' % line
        for line in P.get('dead', []):
            head += '\n        /// 陣亡的空窗〔推論〕：%s。' % line
    out = ['',
           '        /// <summary>',
           head,
           '        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）%s、演出（At, Source, Action, Target）、' % SEG_TARGET[seg],
           '        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。',
           ('        /// 狀態的前 %d 項（At 0）是零點時已生效的（上一段留下來的），見 CarriedCount。' % P['carried']) if seg != 'A' else
           '        /// 開怪時已有的狀態（At 0）照紀錄。',
           '        /// </summary>',
           # 繁中服分支：每段分開建構，避免 25 段陣列全部編入同一個靜態初始化方法，ACT 載入時堆疊溢位。
           '        internal static readonly IncomingPhase {0}_{1} = Create{0}_{1}();'.format(SEG_FIELD[seg], name),
           '        private static IncomingPhase Create%s_%s() => new IncomingPhase(%d, %.2f, // 出招間隔（秒）' % (
               SEG_FIELD[seg], name, SEG_NUMBER[seg], HIT_GAP[seg]),
           ('            new uint[] { %s }, // 不算出招：%s' % (', '.join('%d' % a for a in AUTOS[seg]), '、'.join(aname(a) for a in AUTOS[seg])))
           if AUTOS[seg] else '            new uint[0], // 不算出招：沒有',
           ('            new double[] { %s },' % ', '.join('%.2f' % h[1] for h in hits)) if hits else '            new double[0],',
           '            new PlannedStatus[]', '            {']
    for p in P['S']:
        an = anchor(hits, p[0]) if p[5] == 0 else None
        sh = (', %d' % p[7]) if p[7] > 0 else ''
        if an:
            sh = ', %d, %d, %.2f' % (p[7], an[0], an[1])
        out.append('                new PlannedStatus(%.2f, %d, %d, %d, %.1ff, %d%s), // %s → %s %s%s' % (
            p[0], p[1], p[2], p[3], p[4], p[5], sh, SN[p[1]], SN[p[2]] if p[2] >= 0 else ('首領' if p[2] == -1 else '第二個首領'), zh_status(p[3]),
            ('（%s）' % p[12]) if len(p) > 12 and p[12] else ''))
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
      '        /// 各段計畫裡零點時已生效的狀態數（上一段留下來、零點時還在的）：Statuses 的前 N 項（At 都是 0）。',
      '        /// 接續上一段時（例如全程從 P1 打進 P2）不重放這幾項（上一段已經放過）；單獨練習這一段時要放。P1A 沒有（開怪時已有的狀態照紀錄放）。',
      '        /// 放在各段資料的後面：靜態欄位照文字順序初始化。',
      '        /// </summary>',
      '        private static readonly Dictionary<IncomingPhase, int> carriedCount = new Dictionary<IncomingPhase, int>', '        {']
for name, LU in LINEUPS.items():
    O.append('            %s,' % ', '.join('[%s_%s] = %d' % (SEG_FIELD[seg], name, LU['segs'][seg]['carried']) for seg in SEGS if seg != 'A'))
O += ['        };', '',
      '        /// <summary>這一段計畫的狀態裡，前幾項是零點時已生效的（見 carriedCount）；不是這個檔案的段落時 0。</summary>',
      '        internal static int CarriedCount(IncomingPhase phase) => phase != null && carriedCount.TryGetValue(phase, out var n) ? n : 0;',
      '']


def _frac(x):
    return 'double.NaN' if x is None else '%.3f' % x


for name, LU in LINEUPS.items():
    for seg in HP_CHECKPOINT_SEGS:
        O += ['        /// <summary>配置 %s 的 %s：那一場每一招（不含普攻）結算前被打到的人的血量比例（坦克、非坦克的中位數；NaN＝那一下沒有打到）。見 HpCheckpoints。</summary>' % (
                  name, SEG_LABEL[seg]),
              '        private static readonly TeaHpCheckpoint[] %s_%s_Hp =' % (SEG_FIELD[seg], name), '        {']
        for a, at, tk, nt in LU['hp'][seg]:
            O.append('            new TeaHpCheckpoint(%d, %.2f, %s, %s), // %s' % (a, at, _frac(tk), _frac(nt), aname(a)))
        O += ['        };', '']
O += ['        /// <summary>',
      '        /// P2～P4 首領每一招結算前，參考那一場被打到的人的血量比例〔FF Logs〕：執行時同一招打到人之前，假補師把被打到的人補到這個比例',
      '        /// （TeaPreset.ApplyHpCheckpoints；只補不扣）。模擬的分配（號碼、判決、分工）是隨機的，紀錄的治療補的是那一場被打的人，',
      '        /// 換了人時被打的人補不滿（例如 P3 次元斷絕之後的淨化射線）。P1 沒有（綁定出招次數，秒數和紀錄不一定對得上）。',
      '        /// 放在各段資料的後面：靜態欄位照文字順序初始化。',
      '        /// </summary>',
      '        private static readonly Dictionary<IncomingPhase, TeaHpCheckpoint[]> hpCheckpoints = new Dictionary<IncomingPhase, TeaHpCheckpoint[]>', '        {']
for name, LU in LINEUPS.items():
    O.append('            %s,' % ', '.join('[%s_%s] = %s_%s_Hp' % (SEG_FIELD[seg], name, SEG_FIELD[seg], name) for seg in HP_CHECKPOINT_SEGS))
O += ['        };', '',
      '        /// <summary>這一段每一招結算前的血量（見 hpCheckpoints），依時間排序；沒有時（P1、不是這個檔案的段落）是空陣列。</summary>',
      '        internal static TeaHpCheckpoint[] HpCheckpoints(IncomingPhase phase)',
      '            => phase != null && hpCheckpoints.TryGetValue(phase, out var list) ? list : Array.Empty<TeaHpCheckpoint>();',
      '',
      '        /// <summary>',
      '        /// 五組假隊友配置（A～E，設計文件〈五組配置〉）：職業與血量上限（那一場 P1 最常見的值），順序 MT ST H1 H2 D1 D2 D3 D4。',
      '        /// 放在各段資料的後面：靜態欄位照文字順序初始化，Lineups 要用到上面的 P1A_*～P4_*。',
      '        /// </summary>',
      '        internal static readonly TeaLineup[] Lineups =', '        {']
for name, LU in LINEUPS.items():
    O.append('            // 配置 %s：%s' % (name, '、'.join(JN[j] for j in LU['jobs'])))
    O.append('            new TeaLineup("%s", new uint[] { %s }, new double[] { %s }, %s),' % (
        name, ', '.join(str(j) for j in LU['jobs']), ', '.join(str(h) for h in LU['maxhp']),
        ', '.join('%s_%s' % (SEG_FIELD[seg], name) for seg in SEGS)))
O += ['        };', '    }', '}']
text = '\n'.join(O) + '\n'
for p in prefixes:
    assert p not in text and p.split('_')[0] not in text, '資料檔裡出現了報告代碼'
for r in (ROOT, DATA_ROOT, os.path.expanduser('~')):
    assert r not in text and r.replace('\\', '/') not in text, '資料檔裡出現了本機路徑'
with open(OUT, 'w', encoding='utf-8', newline='\r\n') as f:
    f.write(text)
_rel = os.path.relpath(OUT, ROOT)
err('// 寫入 %s（%d 行）' % (os.path.basename(OUT) if _rel.startswith('..') else _rel, len(O)))
