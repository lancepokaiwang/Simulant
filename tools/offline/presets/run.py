"""對每個預設執行按下「開始」時的選項載入與時間軸排定，不需要遊戲。

先建置 Simulant（Release），再執行 python tools/offline/presets/run.py [工作目錄]。
Exit 0 for pass, 1 for failed checks, 2 for an incomplete run.
"""
import os
from pathlib import Path
import subprocess
import sys
import tempfile

HERE = Path(__file__).resolve().parent


def main():
    root = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else HERE.parents[2]
    if not (root / 'Simulant/bin/Release/Simulant.dll').is_file():
        print('INCOMPLETE: 找不到 Release 的 Simulant.dll，請先建置。')
        return 2
    project = '''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>
<TargetFramework>net48</TargetFramework><LangVersion>7.3</LangVersion><PlatformTarget>x64</PlatformTarget>
</PropertyGroup></Project>'''
    with tempfile.TemporaryDirectory() as folder:
        tmp = Path(folder)
        (tmp / 'Check.csproj').write_text(project, 'utf8')
        (tmp / 'Check.cs').write_bytes((HERE / 'Check.cs').read_bytes())
        build = subprocess.run(['dotnet', 'build', str(tmp / 'Check.csproj'), '-c', 'Release', '-o', str(tmp / 'out'), '-v', 'q', '--nologo'],
                               capture_output=True, encoding='utf8', errors='replace', env={**os.environ, 'DOTNET_CLI_UI_LANGUAGE': 'en'})
        if build.returncode:
            print('INCOMPLETE: 檢查程式編譯失敗\n' + build.stdout[-3000:])
            return 2
        return subprocess.run([str(tmp / 'out/Check.exe'), str(root)]).returncode


if __name__ == '__main__':
    raise SystemExit(main())
