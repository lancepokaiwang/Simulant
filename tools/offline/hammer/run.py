"""Compile selected managed P2 methods against in-memory party and clock doubles.

Requires Windows x64, .NET Framework 4.8 and a dotnet SDK on PATH.
render() picks declarations by name. Update it when one is renamed, or when a
picked method starts using something Harness.cs lacks. Hit timing is supplied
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
SHORT=[PRE+x+'.cs' for x in ('U7aPreset','U7aPreset.Incoming','P23光之失控','P2Full')]+['Simulation/Runtime/'+x+'.cs' for x in ('PlayerActions/PlayerActionRules','WingGather')]


def need(x,msg):
    if not x:raise ValueError(msg)


class Source:
    """Pick whole declarations by name, so edits elsewhere in a file cannot shift the fixture.

    Relies on the repo's formatting: a body opens and closes at the indent of its declaration.
    """
    def __init__(self, raw):
        self.lines = raw.decode('utf-8-sig').splitlines() if isinstance(raw, bytes) else raw

    def find(self, marker):
        found = [i for i, line in enumerate(self.lines) if line.strip().startswith(marker)]
        need(len(found) == 1, 'missing or ambiguous source anchor: ' + marker)
        return found[0]

    def bounds(self, marker):
        first = self.find(marker)
        head = self.lines[first]
        indent = head[:len(head) - len(head.lstrip())]
        for i in range(first, len(self.lines)):
            line = self.lines[i].rstrip()
            if line == indent + '{':
                for end in range(i + 1, len(self.lines)):
                    if self.lines[end].startswith(indent + '}'):
                        return first, end + 1
                break
            if line.endswith(';') or i == first and line.endswith('}'):
                return first, i + 1
        raise ValueError('unterminated source block: ' + marker)

    def take(self, *markers):
        return ''.join('\n'.join(self.lines[slice(*self.bounds(m))]) + '\n' for m in markers)

    def inside(self, marker):
        return Source(self.lines[slice(*self.bounds(marker))])

    def without(self, *markers):
        rest = self
        for marker in markers:
            first, end = rest.bounds(marker)
            rest = Source(rest.lines[:first] + rest.lines[end:])
        return '\n'.join(rest.lines) + '\n'

    def between(self, start, stop):
        first, last = self.find(start), self.find(stop)
        need(first <= last, 'reversed source range: ' + start)
        return '\n'.join(self.lines[first:last + 1]) + '\n'

    def fields(self, *names):
        rows = []
        for name in names:
            found = [line for line in self.lines
                     if line.strip().startswith('internal ') and line.split(' = ')[0].rstrip(';').endswith(' ' + name)]
            need(len(found) == 1 and found[0].endswith(';'), 'missing or ambiguous field: ' + name)
            rows.append(found[0])
        return '\n'.join(rows) + '\n'


def render(data):
    base, inc, p23, full, rules, wings = [Source(data[name]) for name in SHORT]
    harness=(HERE/'Harness.cs').read_text('utf8')
    state = inc.inside('private sealed class IncomingState').fields(
        'Active', 'Ledger', 'PracticeSlot', 'Demo', 'Replay', 'StandInJobMatches', 'Token', 'Phase', 'PhaseData',
        'PhasePreset', 'Anchors', 'AnchoredCount', 'AnchorGate', 'Hits', 'SecondBossWarnedToken', 'TargetMap', 'TargetMapToken')
    # P5 support and cast animations are outside this fixture.
    plan = inc.inside('private PlanCounts ScheduleIncomingPlan(').without(
        'if (phase.Number == 5)', 'foreach (var cast in phase.Casts)')
    pieces=dict(
        Restore=rules.take('internal static void RestoreHp('),
        Wings=wings.take('internal const ushort AllyStatus ='),
        Base=base.take('internal void EmbedStop()', 'protected internal bool IsAlive(int slot)'),
        State=state,
        Incoming=inc.take(
            'private sealed class AnchoredItem', 'public bool IncomingMode', 'protected bool IncomingActive',
            'private IncomingState _incoming;', 'private IncomingState Incoming', 'private void BeginIncomingPhase(',
            'protected void StopIncoming()', 'protected void StopIncomingOnEnd()', 'private static readonly string[] SlotLabels =',
            'private static double HpScale(', 'private struct PlanCounts', 'protected virtual bool SkipPlannedStatus(',
            'private const double IncomingAnchorTolerance', 'private void AddAnchored(', 'private void RunAnchoredBefore(',
            'private void ScheduleAnchoredAfter(', 'private void RunAnchored(', 'private void PlayIncomingStatus(',
            'private static ushort IncomingStatusParam(', 'private static int[] ActiveTargetMap(',
            'protected void SwapIncomingTargets(', 'protected void ClearIncomingTargetSwap()', 'private void PlayIncomingHeal(',
            'private static bool IsReplayPracticeRegeneration(', 'private static PlanItem ToPlanItem(') + plan,
        P23=p23.take(
            'protected override void OnStop()', 'private static readonly int[] JpHammerPrio =', 'private const double AssignLightAt =',
            'private static readonly int[] ReferenceHammerTargets =', 'private const double LinksEnd =',
            'private void AssignLight()', 'internal void CancelChains()'),
        Selection=p23.between('var available = order.Where(', 'Chain = order.Where('),
        Nodes=p23.take('timeline.At(AssignLightAt, AssignLight,', 'timeline.At(LinksEnd, CancelChains,') +
              p23.inside('private void AddFinalWaves(').take('timeline.At(44.5,'),
        P2=full.take('protected override void OnStop()'))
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
        detail = getattr(error, 'stdout', None) or getattr(error, 'stderr', None) or str(error)
        print(detail.decode('utf8', 'replace') if isinstance(detail, bytes) else detail, file=sys.stderr)
        print(json.dumps({'cases': [], 'error': type(error).__name__}))
        return 2
    print(json.dumps(report, allow_nan=False))
    return int(report['failed'] != 0)


if __name__ == '__main__':
    sys.exit(main())
