#!/usr/bin/env python3
"""合併上游用：先把上游的新舊版本都轉成繁體，再逐檔做三方合併。

    python tools/s2t/merge_upstream.py <BASE> <OURS> <THEIRS>

BASE   上次合併到的上游提交（例如 3453ff9）
OURS   我們的分支（例如 dev）
THEIRS 上游的新提交（例如 upstream/main）

在倉庫根目錄、已切到整合用分支時執行。上游改過的每個檔案會被寫進工作目錄：
  theirs      我們沒動過，直接用上游的版本
  translated  我們只做了翻譯，改用上游新版重新翻譯的結果
  merged      我們有改邏輯，三方合併沒有衝突（仍要人工看過）
  CONFLICT    三方合併有衝突，檔案裡留有 <<<<<<< ours / ||||||| base / >>>>>>> theirs 標記
沒有衝突的檔案會直接 git add。上游新增、刪除或改名的檔案不處理，會列出來。
"""
import os
import subprocess
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import s2t  # noqa: E402

BOM = b'\xef\xbb\xbf'


def show(rev, path):
    r = subprocess.run(['git', 'show', f'{rev}:{path}'], capture_output=True)
    return r.stdout if r.returncode == 0 else None


def translate(data):
    """回傳（轉換後的內容, 程式骨架是否一致）；骨架不一致時保留原文。"""
    text = data.decode('utf-8-sig')
    converted, _ = s2t.convert_source(text)
    if s2t.skeleton(text) != s2t.skeleton(converted):
        return data, False
    return (BOM if data.startswith(BOM) else b'') + converted.encode('utf-8'), True


def main():
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    base, ours, theirs = sys.argv[1:4]
    status = subprocess.run(['git', 'diff', '--name-status', '--no-renames', base, theirs],
                            capture_output=True, text=True, check=True).stdout
    result = {'theirs': [], 'translated': [], 'merged': [], 'conflict': []}
    skipped, skeleton = [], []
    for line in status.splitlines():
        kind, path = line.split('\t', 1)
        b, o, t = show(base, path), show(ours, path), show(theirs, path)
        if kind != 'M' or o is None:
            skipped.append(f'{kind} {path}')
            continue
        if o == b:
            out, how = t, 'theirs'
        else:
            # 非 .cs 檔（例如 Simulant.csproj）不翻譯，但同樣要三方合併；直接用上游的版本會無聲蓋掉我們的修改。
            is_source = path.endswith('.cs')
            cb, ok1 = translate(b) if is_source else (b, True)
            ct, ok2 = translate(t) if is_source else (t, True)
            if not (ok1 and ok2):
                skeleton.append(path)
            if o == cb:
                out, how = ct, 'translated'
            else:
                with tempfile.TemporaryDirectory() as d:
                    names = [os.path.join(d, n) for n in ('ours', 'base', 'theirs')]
                    for name, data in zip(names, (o, cb, ct)):
                        with open(name, 'wb') as f:
                            f.write(data)
                    r = subprocess.run(['git', 'merge-file', '-p', '--diff3', '-L', 'ours', '-L', 'base',
                                        '-L', 'theirs', *names], capture_output=True)
                out, how = r.stdout, ('conflict' if r.returncode != 0 else 'merged')
        with open(path, 'wb') as f:
            f.write(out)
        result[how].append(path)
        if how != 'conflict':
            subprocess.run(['git', 'add', '--', path], check=True)

    for how, paths in result.items():
        print(f'{how}: {len(paths)}')
    for path in result['merged']:
        print(f'  merged    {path}')
    for path in result['conflict']:
        with open(path, 'rb') as f:
            print(f"  CONFLICT  {f.read().count(b'<<<<<<< ')} 處  {path}")
    if skeleton:
        print('轉換後骨架不一致（未翻譯，需人工處理）：', *skeleton, sep='\n  ')
    if skipped:
        print('上游新增／刪除的檔案（未處理）：', *skipped, sep='\n  ')


if __name__ == '__main__':
    main()
