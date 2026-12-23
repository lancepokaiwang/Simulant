"""Compile selected managed P2 methods against in-memory party and clock doubles.

Requires Windows x64, .NET Framework 4.8 and a dotnet SDK on PATH.
Update render() ranges when preset methods move. Hit timing is supplied
by the phase table. No simulated damage, shield expiry or client I/O.
Exit 0 for pass, 1 for failed checks, 2 for an incomplete run.
"""
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parents[2] / "Simulant"
U='Content/U7a/'
PRE=U+'Presets/'
INC='Simulation/Incoming/'
FULL=[INC+x+'.cs' for x in ('IncomingMath','IncomingPlan','IncomingHitCounter','IncomingTargetSwap','ShieldLedger')]+[U+'Data/'+x+'.cs' for x in ('FruIncomingData','FruIncomingTypes','P2Schedule')]
SHORT=[PRE+x+'.cs' for x in ('U7aPreset','U7aPreset.Incoming','P23光之失控','P2Full')]+['Simulation/Runtime/PlayerActions/PlayerActionRules.cs']


def need(x,msg):
    if not x:raise ValueError(msg)


def cut(raw,numbers):
    lines=raw.decode('utf-8-sig').splitlines()
    def take(item):
        n=list(map(int,item.split('-')))
        need(1 <= n[0] <= n[-1] <= len(lines), 'invalid source range')
        return '\n'.join(lines[n[0]-1:n[-1]])
    return '\n'.join(map(take,numbers.split()))+'\n'


def render(data):
    inc,base,p,full,hp=[data[SHORT[i]] for i in (1,0,2,3,4)]
    def I(s):return cut(inc,s)
    def block(marker, spans, source=inc):
        # Anchor each group independently so edits to earlier methods cannot shift the fixture.
        rows = source.decode('utf-8-sig').splitlines()
        matches = [i+1 for i,line in enumerate(rows) if line.strip().startswith(marker)]
        need(len(matches)==1, 'missing or ambiguous source anchor: '+marker)
        numbers = ' '.join('-'.join(str(matches[0]+int(n)) for n in item.split('-'))
                           for item in spans.split())
        return cut(source,numbers)
    def P(s):return cut(p,s)
    harness=(HERE/'Harness.cs').read_text('utf8')
    pieces=dict(
       Restore=cut(hp,'483-489'),Base=block('internal void EmbedStop()', '0-7', base)+
            block('protected internal bool IsAlive(int slot)', '0-1', base),
       State=block('private sealed class IncomingState', '0-3 7-11 27-40 45-46')+'internal List<int> Expected=new List<int>();}\n'+block('private sealed class AnchoredItem', '0-10'),
       Incoming=I('39-42 54-65 189-221 224-231')+'}\n'+I('251-255')+block('private static readonly string[] SlotLabels =', '0')+
                block('private static double HpScale(', '0-2 6-10 16-63 105-153 159 244 265-394 400-401 425-426 434-479 486-490'),
       P23=P('130-142 171 447 450 578-622 747-759'),Selection=P('239-254'),
       Nodes=P('505 538 569-575'),P2=block('protected override void OnStop()', '0-23', full))
    pieces['P23']+=P('455') if 'LinksEnd' in P('455') else P('454')
    for k,v in pieces.items():
        need(harness.count('/*'+k+'*/')==1,k)
        harness=harness.replace('/*'+k+'*/',v)
    # Observe actual ledger writes and permit a separate no-swap negative control.
    site = 'SwapIncomingTargets("光之暴走光錘", ReferenceHammerTargets, Baits);'
    add = 'state.Ledger.Add(target.Id,'
    need(harness.count(site)==1 and harness.count(add)==1, 'unexpected method layout')
    return harness.replace(site, 'if (!SkipSwap) '+site).replace(add, 'ObserveAdd(state,target.Id,')


def execute(tmp):
    data = {p: (SOURCE / p).read_bytes() for p in FULL + SHORT}
    for p in FULL:
        (tmp / Path(p).name).write_bytes(data[p])
    (tmp / 'Harness.cs').write_text(render(data), encoding='utf8')
    fx = Path(os.environ['WINDIR']) / 'Microsoft.NET/Framework64/v4.0.30319'
    dotnet = shutil.which('dotnet')
    need(dotnet, 'missing dotnet')
    sdk = Path(dotnet).resolve().parent / 'sdk'
    csc = max(sdk.glob('*/Roslyn/bincore/csc.dll'), key=lambda f:f.stat().st_mtime_ns)
    refs = ['/r:'+str(fx/(n+'.dll')) for n in ('mscorlib','System','System.Core','System.Web.Extensions')]
    env = dict(os.environ, TEMP=str(tmp), TMP=str(tmp), TMPDIR=str(tmp),
               DOTNET_CLI_HOME=str(tmp), DOTNET_CLI_TELEMETRY_OPTOUT='1',
               DOTNET_NOLOGO='1', DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1')
    exe = tmp / 'Harness.exe'
    def invoke(cmd):
        return subprocess.run(cmd, cwd=tmp, capture_output=True, timeout=45, env=env, check=True).stdout
    invoke([dotnet, csc, '/nologo', '/parallel-', '/noconfig', '/nostdlib+', '/langversion:latest',
            '/codepage:65001', '/utf8output', '/target:exe', '/out:'+str(exe), *refs, *sorted(tmp.glob('*.cs'))])
    negative = json.loads(invoke([exe, 'negative']))
    return dict(negative=negative, **json.loads(invoke([exe])))


def evaluate(d):
    rows=[]
    def check(name,ok):
        rows.append(dict(name=name,status='passed' if ok else 'failed'))
    def amount(r,at,source,target):
        return sum(t['amount'] for t in r['ticks'] if t['at']==at and t['source']==source and t['slot']==target)
    p=d['principal'];s=d['practiceST'];m=d['demo'];t=d['st'];u=d['unchanged'];x=d['extra']
    neg=d['negative']['principal'];n=d['negative']['practiceST']
    check('negative missing P23 call',not neg['active'] and neg['Targets']==[7,0] and neg['hp'][7]==13996 and
          n['Self']==1 and n['hp'][7]==23987 and n['d4']==22500 and n['targets']==[0,1,2,3,4,5,7])
    check('D4 H1 heals scaled from H2',p['Targets']==[7,0] and p['Self']==7 and p['hp'][7]==111326 and
          amount(p,157.15,2,7)==round(14050*146693/143683) and amount(p,157.29,2,3)==round(13995*143683/146693))
    check('ST practice 5594 fixture',s['Self']==1 and s['initial']==5594 and s['Targets']==[7,0] and s['hp'][7]==121317 and s['veil']==0)
    check('self regen and demo',amount(p,151.53,7,7)==0 and amount(m,151.53,7,7)==1466 and m['hp'][7]==115724
          and amount(m,152.56,3,3)==1436 and amount(m,152.56,3,7)==0)
    check('HP writes match number calls',all(r['hp'][7]==r['initial']+sum(h['amount'] for h in r['ticks'] if h['slot']==7) for r in [p,s,m,t,u,x,n,neg]))
    check('two DPS',x['Targets']==[7,5] and x['d4']==20977 and x['veil']==23315 and
          amount(x,157.95,2,7)==22538 and amount(x,157.15,2,5)>0)
    check('reference unchanged',u['Targets']==[0,3] and u['d4']==22500 and u['h2']==33022 and amount(u,157.15,2,3)==14050)
    check('ST D4 pair',t['Targets']==[7,1] and t['hp'][7]==111326)
    check('1362 scaled veil',all(abs(r['veil']-23315*146693/143683)<1e-6 for r in [p,t,m]))
    for k in ['principal','practiceST','demo','st']:
        r=d[k]
        check(k+' 2609 D4 coverage',r['booked']==r['targets'] and
              sorted(r['targets'])==[0,1,2,3,4,5,7])
    check('normal end both paths',all(not r['early'] and r['active'] and r['beforeClear'] and r['cleared'] and
          r['after']==3 and r['afterShield']==7 for r in [p,s,m,t,u,x]))
    check('incoming off',d['off']==dict(Detached=True,Mapped=False,heals=0,shields=0))
    c=d['control']
    check('P23 interrupt',c['preStop']==7 and c['postStop']==3 and c['stopped'] and c['postStopShield']==7)
    check('P2 shutdown',c['Detached'] and c['lateHeals']==c['lateShields']==0)
    check('phase token',c['prePhase']==7 and c['postPhase']==3 and c['postPhaseShield']==7 and not c['phaseMapped'] and c['lateP2']==0)
    check('new draw',c['preRound']==7 and c['postRound']==6 and c['identity']==3)
    failed=sum(r['status']=='failed' for r in rows)
    return dict(status='failed' if failed else 'passed',passed=len(rows)-failed,failed=failed,cases=rows)


def main():
    try:
        with tempfile.TemporaryDirectory(prefix='hammer-') as tmp:
            report = evaluate(execute(Path(tmp)))
        need(len(report['cases']) == 19, 'case count')
    except (OSError, LookupError, ValueError, StopIteration, subprocess.SubprocessError) as error:
        print(json.dumps({'cases': [], 'error': type(error).__name__}))
        return 2
    print(json.dumps(report, allow_nan=False))
    return int(report['failed'] != 0)


if __name__ == '__main__':
    sys.exit(main())
