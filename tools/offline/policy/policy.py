"""Offline truth table. Input is a hypothetical snapshot. No clock, jobs, commands or I/O."""
from dataclasses import dataclass
from datetime import datetime, timezone
from re import fullmatch

@dataclass(frozen=True)
class Approval:
    confirmed: bool
    start: datetime
    end: datetime
    window: str
    plan: tuple[str,...]
    route: str
    build: str
    session: str
    world: int
    limit: int

@dataclass(frozen=True)
class Identity:
    at: datetime
    window: str
    route: str
    build: str
    session: str
    world: int

@dataclass(frozen=True)
class Frame(Identity):
    territory: int
    isolated: bool
    demo: bool
    ready: bool
    compatible: bool
    recording_ready: bool
    offline_ok: bool
    idle: bool
    manual: bool
    replay: bool
    countdown: bool
    queue: bool
    pending_cleanup: bool
    cancelled: bool
    active_elsewhere: bool

@dataclass(frozen=True)
class Receipt(Identity):
    case: str
    outcome: str
    restored: bool
    cleaned: bool

def _utc(time):
    if type(time) is datetime and time.tzinfo is not None and time.utcoffset() is not None:
        try:
            return time.astimezone(timezone.utc)
        except (ValueError,OverflowError):
            pass
    return None

def _named(value):
    return type(value) is str and bool(value.strip()) and value==value.strip()

def _matches(approval,record):
    return (type(record.world) is int and record.world==approval.world and
            (record.session,record.window,record.route,record.build)==
            (approval.session,approval.window,approval.route,approval.build))

def _outcome(receipt):
    if not isinstance(receipt,Receipt):return 'unknown'
    if receipt.cleaned is not True or receipt.restored is not True:return 'recovery_missing'
    if receipt.outcome not in ('ok','issue','fatal','cancelled'):return 'unknown'
    return receipt.outcome

def assess(approval,frame,history=()):
    """Classify one synthetic observation and the ordered receipts for this window."""
    if not isinstance(approval,Approval) or approval.confirmed is not True:return 'unconfirmed'
    if not isinstance(frame,Frame) or type(history) is not tuple:return 'unverified'
    a=approval
    if (type(a.limit) is not int or a.limit<1 or type(a.world) is not int or a.world<1 or
        not all(_named(v) for v in (a.window,a.route,a.build,a.session)) or
        not fullmatch('[a-f0-9]{12}',a.route) or not fullmatch('[a-f0-9]{64}',a.build) or
        type(a.plan) is not tuple or not a.plan or not all(_named(c) for c in a.plan) or
        len(set(a.plan))!=len(a.plan)):
        return 'invalid_plan'
    start,end,now=_utc(a.start),_utc(a.end),_utc(frame.at)
    if None in (start,end,now) or not start<end:return 'unverified'
    if not start<=now<end:return 'outside_window'
    if not _matches(a,frame) or type(frame.territory) is not int or frame.territory!=1238:return 'different_context'
    if frame.cancelled is not False:return 'stopped'
    if any(x is not True for x in (frame.isolated,frame.demo,frame.ready,frame.compatible,
                                   frame.recording_ready,frame.offline_ok,frame.idle)):
        return 'not_ready'
    if any(x is not False for x in (frame.manual,frame.replay,frame.countdown,frame.queue,
                                    frame.pending_cleanup,frame.active_elsewhere)):
        return 'occupied'
    previous=start
    failures=0
    for index,receipt in enumerate(history):
        if (not isinstance(receipt,Receipt) or not _matches(a,receipt) or
                index>=len(a.plan) or receipt.case!=a.plan[index]):
            return 'unverified'
        instant=_utc(receipt.at)
        if instant is None or not previous<=instant<=now:return 'unverified'
        previous=instant
        result=_outcome(receipt)
        if result in ('fatal','cancelled'):return 'stopped'
        if result not in ('ok','issue'):return result
        failures=failures+1 if result=='issue' else 0
        if failures>=a.limit:return 'failure_limit'
    return 'already_complete' if len(history)==len(a.plan) else 'hypothetical'

def review(history):
    """Return exceptions only. Output stays in memory."""
    issues=[]
    for receipt in history:
        state=_outcome(receipt)
        if state!='ok':
            case=receipt.case if isinstance(receipt,Receipt) and _named(receipt.case) else '?'
            issues.append((case,state))
    return issues
