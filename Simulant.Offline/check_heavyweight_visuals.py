"""檢查指定種子的離線事件順序。執行方法見開發說明第 12 篇。"""
from pathlib import Path
import re


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def read(name, seed):
    text = Path("offline-logs", f"{name}-{seed}.log").read_text(encoding="utf-8-sig")
    require("隱藏中出招" not in text, f"{name} 有隱藏中的施法者")
    require("隱藏中連線" not in text, f"{name} 有連線的端點是隱藏的，線會閃爍")
    require("隱藏卻留在場內" not in text, f"{name} 有隱藏的模型留在場內，遊戲裡會閃爍")
    active = set()
    for op, slot in re.findall(r"場地物件(生成|移除) 槽位 (\d+)", text):
        if op == "生成":
            require(slot not in active, f"{name} 覆蓋使用中的槽位 {slot}")
            active.add(slot)
        else:
            active.discard(slot)
    return text


def check_casts(name, text):
    pending = {}
    count = 0
    for line in text.splitlines():
        if name == "M9S" and "打倒棺材機" in line:
            pending = {i: a for i, a in pending.items() if a != "45930"}
        event = re.search(r"輔助(讀條|施放) (\d+) 實體 (\d+)", line)
        if not event:
            continue
        op, action, actor = event.groups()
        if op == "讀條":
            require(actor not in pending, f"{name} 讀條被蓋掉 {line}")
            pending[actor] = action
            count += 1
        elif actor in pending:
            require(pending.pop(actor) == action, f"{name} 讀條與施放不同 {line}")
    require(count and not pending, f"{name} 缺少讀條或未結算 {pending}")
    print(f"{name} 已核對 {count} 次輔助讀條")


def main():
    seeds = {"M9S": 969603, "M10S": 993699062, "M11S": 2010077613,
             "Door": 110085540, "Lord": 2142735126}
    runs = {name: read(name + "FullRun", seed) for name, seed in seeds.items()}
    for name, text in runs.items():
        check_casts(name, text)
    require("打倒棺材機" in runs["M9S"], "未覆蓋棺材機退場")
    # 起點 (100, -200) 是 Emerge 在場外載入模型，玩家看不到；只抓起點在場內的。
    require(not re.search(r"瞬移 1928[78]：(?!\(100\.0, -200\.0\))", runs["M10S"]), "雙首領仍在顯示時瞬移")
    require(runs["M10S"].count("深藍回場") >= 3, "未覆蓋三次大浪回場")
    require(len(re.findall(r"顯示 1918[456]（", runs["M11S"])) == 12, "武器數量不符")
    # 場地物件 0 的 0x4 是方形地板，0x8 沒有動畫。
    floor = re.findall(r"地圖效果 \d+, 00-00-00-00-(..-..)-(..-..)-00-", runs["M11S"])
    require(floor and floor[-1] == ("04-00", "04-00"), f"第三層平台沒有恢復方形 {floor[-1:]}")
    require(runs["Door"].count("命中 46261 ") == 5, "門神連線演出次數不符")
    lord = runs["Lord"]
    require(lord.count("輔助讀條 46354 ") == 4, "缺少存刀預兆")
    switch = re.search(r"([\d.]+) \[節點\].*塔看不見了", lord)
    removed = re.findall(r"([\d.]+) \[畫面\] 場地物件移除", lord)
    require(switch and removed[:8] == [switch[1]] * 8, "換世界時未同時收走八座塔")
    towers = read("LordTowers", 9612)
    split = "40-00-00-02-21-00-00-00"
    require(towers.count(split) == 2 and towers.count("場地物件生成") == 8
            and towers.index(split) < towers.index("場地物件生成"), "四運後半分裂或塔的順序錯誤")
    print("場地與演出事件檢查通過")


if __name__ == "__main__":
    main()
