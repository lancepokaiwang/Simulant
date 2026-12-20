"""A self-contained local report. All measured text is escaped before display."""
from html import escape
from pathlib import Path


def render(data):
    code = data['code']
    title = ('全部通過', '發現未通過的測試', '本輪未完成')[code]
    rows = [case for suite in data['suites'] for case in suite['cases']]
    passed = sum(x['status'] == 'passed' for x in rows)
    failed = len(rows) - passed
    panels = []
    for suite in data['suites']:
        cases = suite['cases']
        failures = sum(x['status'] == 'failed' for x in cases)
        items = []
        for case in sorted(cases, key=lambda c: c['status']):
            bad = case['status'] != 'passed'
            message = escape(str(case.get('message', '')))
            items.append(f'<li class="{"bad" if bad else "good"}">'
                         f'<b>{"失敗" if bad else "通過"}</b><div>{escape(case["name"])}'
                         f'{"<pre>"+message+"</pre>" if message else ""}</div></li>')
        panels.append(f'<details {"open" if failures else ""}><summary>{escape(suite["title"])}'
                      f'<span>{len(cases)-failures:,} / {len(cases):,} 通過　·　{suite["seconds"]:.1f} 秒</span>'
                      f'</summary><ul>{"".join(items)}</ul></details>')
    issues = ''.join('<p class="notice">'+escape(text)+'</p>' for text in data['issues'])
    if code == 1:
        issues += '<p class="notice">已展開有異常的組別，失敗案例列在最前面。</p>'
    css = Path(__file__).with_name('report.css').read_text(encoding='utf-8')
    return f"""<!doctype html>
<html lang="zh-Hant"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'">
<title>{title} · Simulant 離線驗收</title><style>{css}</style></head>
<body class="status{code}"><main>
<header><strong>SIMULANT</strong>離線驗收 <time>{escape(data['started'])}</time></header>
<section><h1>{title}</h1><div class="numbers">
<div><small>通過</small><b>{passed:,}</b></div><div><small>失敗</small><b>{failed:,}</b></div>
<div><small>完成組別</small><b>{len(data['suites'])} / 3</b></div><div><small>耗時</small><b>{data['elapsed']:.1f} 秒</b></div>
</div></section>{issues}
<div class="controls"><h2>測試明細</h2><input type="search" placeholder="搜尋案例或組別" aria-label="搜尋案例或組別"></div>
{''.join(panels)}<p id="empty" hidden>沒有符合的案例。</p>
<footer>本次只執行離線測試。時段限制採合成資料，沒有啟動遊戲排程或驗證原生倒數。<br>
執行代號 {escape(data['run'])}　·　來源摘要 {escape(data['source'][:12])}</footer></main>
<script>
document.querySelector('input').oninput = function() {{
  const q = this.value.trim().toLowerCase();
  let match = false;
  for (const group of document.querySelectorAll('details')) {{
    const all = group.querySelector('summary').textContent.toLowerCase().includes(q);
    for (const row of group.querySelectorAll('li')) row.hidden = !(all || row.textContent.toLowerCase().includes(q));
    group.hidden = !group.querySelector('li:not([hidden])');
    group.open = q ? !group.hidden : !!group.querySelector('.bad');
    if (!group.hidden) match = true;
  }}
  document.getElementById('empty').hidden = match;
}};
</script></body></html>
"""
