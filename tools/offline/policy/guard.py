"""Pure, synthetic history verification. No dispatch or ambient state."""
from dataclasses import dataclass
from datetime import datetime, timezone
from policy import Approval, Frame, Receipt, assess

@dataclass(frozen=True)
class Evidence:
    approval: Approval
    observed_at: datetime
    started: int
    ended: int
    completed: tuple[str, ...]
    receipts: tuple[Receipt, ...]
    uninterrupted: bool

def _fixed(at):
    return type(at) is datetime and type(at.tzinfo) is timezone

def _valid_record(r):
    return (type(r) is Receipt and _fixed(r.at) and type(r.world) is int
            and all(type(x) is str for x in (r.case,r.window,r.route,r.build,r.session,r.outcome))
            and type(r.restored) is bool and type(r.cleaned) is bool)

def _valid_plan(a):
    return (type(a) is Approval and type(a.confirmed) is bool and type(a.world) is int
            and type(a.limit) is int and _fixed(a.start) and _fixed(a.end)
            and type(a.plan) is tuple and all(type(x) is str for x in a.plan)
            and all(type(x) is str for x in (a.window,a.route,a.build,a.session)))

def evaluate(approval, frame, history, evidence):
    """An independent witness must cover the same frame and entire ordered prefix."""
    e=evidence
    if not (_valid_plan(approval) and type(frame) is Frame and _fixed(frame.at)
            and type(history) is tuple and type(e) is Evidence and _valid_plan(e.approval)
            and type(e.completed) is tuple and type(e.receipts) is tuple
            and type(e.started) is int and type(e.ended) is int and _fixed(e.observed_at)):
        return 'unverified'
    if e.approval!=approval or frame.at!=e.observed_at:
        return 'witness_mismatch'
    if e.uninterrupted is not True:
        return 'interrupted'
    if not 0<=e.ended<=e.started<=len(approval.plan):
        return 'unverified'
    if e.started!=e.ended:
        return 'unfinished'
    if not (len(history)==e.ended==len(e.completed)==len(e.receipts)):
        return 'incomplete'
    if not history:
        return 'empty'
    if (not all(type(x) is str for x in e.completed)
            or e.completed!=approval.plan[:e.ended]
            or not all(_valid_record(r) for r in history+e.receipts)
            or tuple(r.case for r in history)!=e.completed or e.receipts!=history):
        return 'content_mismatch'
    return assess(approval,frame,history)
