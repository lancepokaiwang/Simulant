"""檢查遊戲日誌裡每一場模擬的資源管理。用法：python -X utf8 check_run_log.py [日誌檔或 SimulantLogs 資料夾] [最近幾場，預設 4]
任何一場不合格就以 1 結束。門檻是自訂的：正常的 M10S、M11S 中位 0.013～0.015 秒、95% 0.037～0.040 秒（2026-12-29）。"""
import collections
import pathlib
import re
import sys

MEDIAN_LIMIT, TAIL_LIMIT = 0.03, 0.08

path = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "Simulant/bin/Release/SimulantLogs")
count = int(sys.argv[2]) if len(sys.argv) > 2 else 4
if path.is_dir():
    path = max(path.glob("*.log"), key=lambda file: file.stat().st_mtime)

runs = []
for line in path.read_text(encoding="utf-8-sig", errors="replace").splitlines():
    if "正在開始模擬" in line:
        runs.append((line[11:19], line.split("：", 1)[-1][:24], []))
    if runs:
        runs[-1][2].append(line)

failed = False
for start, name, lines in runs[-count:]:
    problems, delays, shown, total = [], [], collections.Counter(), 0
    for line in lines:
        if match := re.search(r"\[節點\] t=[\d.]+（排定 [\d.]+，延遲 \+([\d.]+)）", line):
            delays.append(float(match[1]))
        if match := re.search(r"場內模型 (\d+) 自行顯示.*累計 (\d+) 次", line):
            shown[match[1]] += 1
            total = int(match[2])
        if "[ERROR]" in line or "[WARN ]" in line or "模擬已終止" in line:
            problems.append(line[11:140])
    if total:
        problems.insert(0, f"隱藏的模型在場內重新顯示至少 {total} 次（會閃爍、拖慢遊戲）：BNpc {', '.join(sorted(shown))}")
    text = "沒有節點紀錄"
    if delays:
        third = len(delays) // 3
        early, late = (sorted(part)[len(part) // 2] if part else 0 for part in (delays[:third], delays[-third:] if third else []))
        if third >= 50 and late > MEDIAN_LIMIT and late > early * 2:
            problems.append(f"越跑越卡：前三分之一中位 {early:.3f}、後三分之一 {late:.3f} 秒（有東西一直累積）")
        delays.sort()
        median, tail = delays[len(delays) // 2], delays[int(len(delays) * 0.95)]
        text = f"延遲中位 {median:.3f}、95% {tail:.3f} 秒"
        if median > MEDIAN_LIMIT or tail > TAIL_LIMIT:
            problems.append(f"模擬卡頓：{text}")
    print(f"{'不合格' if problems else '合格'} {start} {name}（{text}）")
    for problem in problems[:12]:
        print("   -", problem)
    failed |= bool(problems)
if not runs:
    print("日誌裡沒有模擬")
sys.exit(1 if failed or not runs else 0)
