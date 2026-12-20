"""One local pass over the current source. Never build a loadable ACT plugin."""
import argparse
from contextlib import contextmanager
from datetime import datetime
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import time
import uuid

from acceptance import SUITES, fingerprint, read_cases, require, source_files, verdict, verify_saved, write_text
from report import render

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / '.local' / 'autotest'


@contextmanager
def exclusive():
    import msvcrt
    OUTPUT.mkdir(parents=True, exist_ok=True)
    with (OUTPUT/'test.lock').open('a+b') as lock:
        lock.seek(0)
        try:
            msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
        except OSError as exc:
            raise ValueError('已有另一輪驗收執行中，請先等該輪結束。') from exc
        try:
            yield
        finally:
            lock.seek(0)
            msvcrt.locking(lock.fileno(), msvcrt.LK_UNLCK, 1)


def run_unit(work, dest):
    config = work/'NuGet.Config'
    config.write_text('<configuration><packageSources><clear/></packageSources></configuration>', encoding='utf-8')
    env = dict(os.environ, DOTNET_CLI_HOME=str(work), DOTNET_CLI_TELEMETRY_OPTOUT='1',
               DOTNET_NOLOGO='1', DOTNET_GENERATE_ASPNET_CERTIFICATE='false',
               DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1', DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0',
               DOTNET_PROCESSOR_COUNT='2')
    env.setdefault('NUGET_PACKAGES', str(Path.home()/'.nuget/packages'))
    scratch = work/'temp'
    scratch.mkdir()
    env.update(TEMP=str(scratch), TMP=str(scratch), TMPDIR=str(scratch))
    cmd = ['dotnet', 'test', 'Simulant.Tests/Simulant.Tests.csproj', '-c', 'Release',
           '--results-directory', str(dest), '--logger', 'trx;LogFileName=tests.trx',
           f'-p:RestoreConfigFile={config}', '-p:RestoreSources=', '-p:NuGetAudit=false',
           '-p:UseSharedCompilation=false', '--disable-build-servers',
           '--', 'RunConfiguration.TestSessionTimeout=1200000']
    with (dest/'build.log').open('wb') as log:
        code = subprocess.run(cmd, cwd=work, env=env, stdout=log, stderr=subprocess.STDOUT, timeout=1260).returncode
    require((dest/'tests.trx').is_file(), '無法產生測試明細，請查閱本輪 build.log。首次使用請先執行 dotnet restore Simulant.Tests/Simulant.Tests.csproj。')
    return code


def run_extra(work, dest, index):
    kind = {1:'hammer', 2:'policy'}[index]
    cmd = [sys.executable,'-B','-X','utf8',str(work/'tools/offline'/kind/'run.py')]
    with (dest/f'step-{index+1}.json').open('wb') as raw, (dest/f'step-{index+1}.log').open('wb') as log:
        return subprocess.run(cmd, cwd=work, stdout=raw, stderr=log, timeout=120).returncode


def stage(work, dest, index):
    title = SUITES[index]
    print(f'[{index+1}/{len(SUITES)}] {title}', flush=True)
    start = time.monotonic()
    code = run_unit(work, dest) if index == 0 else run_extra(work, dest, index)
    cases = read_cases(dest, index, code)
    print('  通過',sum(c['status']=='passed' for c in cases),'/',len(cases),flush=True)
    return dict(title=title, seconds=round(time.monotonic()-start,2), exit=code, cases=cases)


def execute(dest):
    start = time.monotonic()
    data = dict(run=dest.name, started=datetime.now().astimezone().isoformat(timespec='seconds'),
                source='', suites=[], issues=[])
    try:
        data['source'] = fingerprint(ROOT)
        # The .NET Framework test adapter cannot resolve a '#' in some system temp paths.
        with tempfile.TemporaryDirectory(prefix='work-', dir=OUTPUT) as tmp:
            work = Path(tmp)
            for path in source_files(ROOT):
                target = work / path.relative_to(ROOT)
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(path, target)
            require(fingerprint(work) == data['source'], '複製期間原始碼改變，請重跑。')
            for index, title in enumerate(SUITES):
                try:
                    data['suites'].append(stage(work, dest, index))
                except (ValueError,OSError,subprocess.SubprocessError) as exc:
                    data['issues'].append(f'{title}　{exc}')
        require(fingerprint(ROOT) == data['source'], '驗收期間原始碼變更，本輪不可當作新版結果。')
    except KeyboardInterrupt:
        data['issues'].append('本輪已由使用者中止。')
    except (ValueError,OSError,subprocess.SubprocessError) as exc:
        data['issues'].append(str(exc))
    data['elapsed'] = round(time.monotonic()-start,2)
    data['code'] = verdict(data['suites'], data['issues'])
    write_text(dest/'result.json',json.dumps(data,ensure_ascii=False,indent=1))
    write_text(dest/'index.html',render(data))
    if data['code'] != 2:
        verify_saved(dest, data['source'])
    return data


def main():
    parser = argparse.ArgumentParser(description='執行目前原始碼的離線驗收')
    parser.add_argument('--quiet', action='store_true', help='完成後不開啟網頁')
    parser.add_argument('--verify', action='store_true', help='只核對最近一輪的報告、原始明細與來源')
    args = parser.parse_args()
    require(sys.platform == 'win32' and sys.version_info >= (3,10), '需要 Windows 及 Python 3.10 以上。')
    with exclusive():
        latest = OUTPUT/'latest.json'
        if args.verify:
            state = json.loads(latest.read_bytes())
            require(state['status']=='completed' and Path(state['run']).name == state['run']
                    and state['run'] not in ('.','..',''), '最近一輪沒有完整結果。')
            dest = OUTPUT/state['run']
            data = verify_saved(dest, fingerprint(ROOT))
            require(data['code'] == state['code'], '本輪結果不一致。')
        else:
            dest = OUTPUT/(datetime.now().strftime('%Y%m%d-%H%M%S-') + uuid.uuid4().hex[:12])
            dest.mkdir()
            write_text(latest, json.dumps(dict(run=dest.name,status='running')))
            data = execute(dest)
            status = 'incomplete' if data['code'] == 2 else 'completed'
            write_text(latest,json.dumps(dict(run=dest.name,status=status,code=data['code'])))
        page = dest/'index.html'
        print(('全部通過','有測試失敗','本輪未完成')[data['code']],page,flush=True)
        for issue in data['issues']:
            print(issue,file=sys.stderr)
        if not args.quiet and not args.verify:
            try:
                os.startfile(str(page))
            except OSError:
                print('無法自動開啟瀏覽器，請開啟上方的本機報告。',file=sys.stderr)
        return data['code']


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (KeyError,ValueError,TypeError,OSError,subprocess.SubprocessError,KeyboardInterrupt) as exc:
        print('無法完成驗收。',exc,file=sys.stderr)
        sys.exit(2)
