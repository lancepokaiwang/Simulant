"""Validate the finished work of each stage, including individual TRX rows."""
import hashlib
import json
import os
from pathlib import Path
import time
from xml.etree import ElementTree as ET

from report import render

SUITES = ('xUnit', '光錘換位與回收', '時段與續跑規則')
COUNTS = (None, 19, 58)


def require(ok, message):
    if not ok:
        raise ValueError(message)


def source_files(root):
    for folder in ('Simulant', 'Simulant.Tests', 'tools/offline'):
        base = root / folder
        for directory, children, files in os.walk(base):
            children[:] = sorted(set(children) - {'bin', 'obj', '__pycache__', 'TestResults'})
            for name in sorted(files):
                path = Path(directory) / name
                if path.suffix.lower() in {'.cs', '.csproj', '.py', '.props', '.targets', '.css', '.tsv'}:
                    yield path
    for folder in ('AutoTest.cmd', 'docs/更新紀錄.md'):
        if (root / folder).is_file():
            yield root / folder


def fingerprint(root):
    h = hashlib.sha256()
    for path in source_files(root):
        h.update(path.relative_to(root).as_posix().encode('utf-8') + b'\0')
        h.update(hashlib.sha256(path.read_bytes()).digest())
    return h.hexdigest()


def parse_trx(raw, code):
    try:
        root = ET.fromstring(raw)
    except ET.ParseError as exc:
        raise ValueError('xUnit 報告未完整寫入。') from exc
    summary = root.find('./{*}ResultSummary')
    counts = root.find('./{*}ResultSummary/{*}Counters')
    tests = root.findall('./{*}TestDefinitions/{*}UnitTest')
    rows = root.findall('./{*}Results/{*}UnitTestResult')
    index = {t.get('id'): t for t in tests}
    require(rows, 'xUnit 沒有載入測試，請查閱本輪 build.log 的測試配接器訊息。')
    require(summary is not None and counts is not None and len(rows) == len(tests) == len(index) > 0,
            'xUnit 測試清單與執行明細不一致。')
    seen = set()
    cases = []
    for row in rows:
        test = index.pop(row.get('testId'), None)
        label, state, key = row.get('testName'), row.get('outcome'), row.get('executionId')
        require(test is not None and row.get('testId') and label and test.get('name') == label
                and key and key not in seen and test.find('{*}Execution') is not None
                and test.find('{*}Execution').get('id') == key and state in ('Passed','Failed'),
                'xUnit 有漏測、跳過、重複或無法配對的結果。')
        seen.add(key)
        case = dict(name=label, status=state.lower())
        if state == 'Failed':
            case['message'] = row.findtext('./{*}Output/{*}ErrorInfo/{*}Message', '')[:1700]
        cases.append(case)
    failed = sum(c['status'] == 'failed' for c in cases)
    expected = dict(total=len(rows), executed=len(rows), passed=len(rows)-failed, failed=failed)
    require(all(counts.get(k) == str(v) for k,v in expected.items())
            and all(counts.get(k,'0') == '0' for k in ('aborted','error','notExecuted','notRunnable',
                                                      'timeout','inProgress','inconclusive','pending'))
            and summary.get('outcome') == ('Failed' if failed else 'Completed')
            and code == int(bool(failed)), 'xUnit 回傳碼、統計或完成狀態不一致。')
    return sorted(cases, key=lambda c: c['name'])


def parse_suite(raw, code, expected):
    data = json.loads(raw)
    cases = data.get('cases') if isinstance(data, dict) else None
    require(isinstance(cases, list) and len(cases) == expected and
            all(isinstance(x, dict) and isinstance(x.get('name'),str) and x['name'].strip()
                and x.get('status') in ('passed','failed') for x in cases) and
            len({x['name'] for x in cases}) == expected, '案例缺失、未執行或名稱重複。')
    require(code == int(any(x['status'] == 'failed' for x in cases)), '案例結果與回傳碼不一致。')
    if expected == COUNTS[2]:
        require(data.get('combinations') == 16384, '時段與續跑條件缺少組合。')
    return cases


def verdict(suites, issues):
    if issues or not suites or any(not s['cases'] for s in suites):
        return 2
    return int(any(c['status'] != 'passed' for s in suites for c in s['cases']))


def write_text(path, value):
    temp = path.with_suffix(path.suffix + '.tmp')
    temp.write_text(value, encoding='utf-8')
    for delay in (.03,.1,.25,.5,None):
        try:
            temp.replace(path)
            return
        except PermissionError:
            if delay is None:
                raise
            time.sleep(delay)


def read_cases(dest, index, code):
    if index == 0:
        cases = parse_trx((dest/'tests.trx').read_bytes(), code)
        for group in ('FruIncomingShieldTests', 'FruShieldFlowTests', 'OpeningTimelineTests'):
            require(any('.'+group+'.' in c['name'] for c in cases), '缺少必要的測試組別 '+group)
        return cases
    raw = (dest/f'step-{index+1}.json').read_text(encoding='utf-8')
    return parse_suite(raw, code, COUNTS[index])


def verify_saved(dest, source):
    data = json.loads((dest/'result.json').read_bytes())
    require(data['source'] == source and data['run'] == dest.name, '執行代號或原始碼已變更。')
    require(not data['issues'] and data['code'] in (0,1) and tuple(s['title'] for s in data['suites']) == SUITES,
            '這一輪尚未完成。')
    for index, suite in enumerate(data['suites']):
        require(read_cases(dest, index, suite['exit']) == suite['cases'], '原始測試明細與報告不符。')
    require(verdict(data['suites'], []) == data['code'] and
            (dest/'index.html').read_text(encoding='utf-8') == render(data), '報告與執行結果不符。')
    return data
