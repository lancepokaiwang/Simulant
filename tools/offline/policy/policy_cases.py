"""Only synthetic time and host state. No desktop, game or task scheduler."""
import unittest
from dataclasses import replace
from datetime import datetime, timezone, timedelta
from policy import Approval, Frame, Receipt, assess, review

T=datetime.fromisoformat('2000-01-01T23:59:00+00:00')
A=Approval(confirmed=True, start=T,end=T+timedelta(minutes=5),window='synthetic',
           plan=('P1','P2','P1-return'),route='0'*12,build='c'*64,session='host-a',world=2,limit=2)
F=Frame(at=T,window='synthetic',route=A.route,build=A.build,session=A.session,world=A.world,territory=1238,
        isolated=True,demo=True,ready=True,compatible=True,recording_ready=True,offline_ok=True,
        idle=True,manual=False,replay=False,countdown=False,queue=False,pending_cleanup=False,
        cancelled=False,active_elsewhere=False)
def receipt(i,outcome='ok',**kw):
    return replace(Receipt(window=A.window,session=F.session,world=F.world,route=A.route,build=A.build,
         case=A.plan[i],outcome=outcome,restored=True,cleaned=True,at=T+timedelta(seconds=i*20)),**kw)

class Policy(unittest.TestCase):
    def test_no_approval_no_simulation(self):
        for a in (None,replace(A,confirmed=False),replace(A,confirmed=None),replace(A,confirmed=1)):
            self.assertEqual(assess(a,F),'unconfirmed')
        self.assertEqual(assess(A,None),'unverified')
    def test_synthetic_preview_at_both_edges(self):
        def at(time):return assess(A,replace(F,at=time))
        self.assertEqual(at(T),'hypothetical')
        self.assertEqual(at(A.end-timedelta(microseconds=1)),'hypothetical')
        self.assertEqual(at(A.end),'outside_window')
        self.assertEqual(at(T-timedelta(microseconds=1)),'outside_window')
        self.assertEqual(at(T.astimezone(timezone(timedelta(hours=8)))),'hypothetical')
        self.assertNotEqual(at(T.replace(tzinfo=None)),'hypothetical')
    def test_invalid_or_missing_plan(self):
        for kw in [dict(start=A.end),dict(end=A.start),dict(plan=()),dict(plan=('a','a')),dict(plan=('',)),
                   dict(limit=0),dict(limit=True),dict(limit=None),dict(build=''),dict(world=0),dict(session=''),
                   dict(window=None),dict(start=None),dict(world=True),dict(plan=None)]:
            with self.subTest(kw=kw):
                self.assertNotEqual(assess(replace(A,**kw),F),'hypothetical')
    def test_unknown_never_counts_as_safe(self):
        for key,value in vars(F).items():
            for wrong in [None,0,1,'yes',not value] if type(value)==bool else [None,'']:
                with self.subTest(field=key,value=wrong):
                    self.assertNotEqual(assess(A,replace(F,**{key:wrong})),'hypothetical')
    def test_reject_session_then_restore_only_if_fresh(self):
        for field,other in [('territory',1239),('route','1'*12),('build','f'*64),('session','host-b'),
                            ('world',3),('window','next')]:
            with self.subTest(field=field):
                self.assertNotEqual(assess(A,replace(F,**{field:other})),'hypothetical')
                if field!='territory':
                    self.assertNotEqual(assess(A,F,(receipt(0,**{field:other}),)),'hypothetical')
        for field in ('restored','cleaned'):
            for value in (False,None,1):
                self.assertEqual(assess(A,F,(receipt(0,**{field:value}),)),'recovery_missing')
    def test_invalid_ownership_between_cases(self):
        for key in ('manual','queue','pending_cleanup','active_elsewhere','cancelled','replay','countdown'):
            self.assertNotEqual(assess(A,replace(F,**{key:True}),(receipt(0),)),'hypothetical')
    def test_change_or_cancel(self):
        done=(receipt(0),)
        self.assertEqual(assess(A,F,done),'hypothetical')
        self.assertEqual(assess(replace(A,confirmed=False),F,done),'unconfirmed')
        self.assertEqual(assess(A,replace(F,at=A.end),done),'outside_window')
        self.assertEqual(assess(A,F,(receipt(0,'cancelled'),)),'stopped')
        self.assertEqual(assess(A,F,(receipt(0,'fatal'),)),'stopped')
    def test_reject_sequence_reuse_missing_and_clock_rollback(self):
        later=replace(F,at=T+timedelta(seconds=55))
        for history in [(receipt(1),),(receipt(0),receipt(0)),(receipt(0,'maybe'),),
                    (receipt(0,at=T-timedelta(seconds=3)),),(receipt(0,at=later.at),receipt(1)),
                    (receipt(0,at=A.end),),(receipt(0,at=None),),(None,),None]:
            self.assertNotEqual(assess(A,later,history),'hypothetical')
        self.assertEqual(assess(A,later,tuple(receipt(i) for i in range(3))),'already_complete')
    def test_consecutive_failures_latch_even_if_late_success(self):
        later=replace(F,at=T+timedelta(seconds=55))
        failed=(receipt(0,'issue'),receipt(1,'issue'))
        self.assertEqual(assess(A,later,failed[:1]),'hypothetical')
        self.assertEqual(assess(A,later,failed),'failure_limit')
        self.assertEqual(assess(A,later,failed+(receipt(2),)),'failure_limit')
        self.assertEqual(assess(A,later,(receipt(0,'issue'),receipt(1),receipt(2,'issue'))),'already_complete')
    def test_brief_only_actionable_results(self):
        mixed=(receipt(0),receipt(1,'issue'),receipt(2,cleaned=False))
        self.assertEqual(review(mixed),[('P2','issue'),('P1-return','recovery_missing')])
        self.assertEqual(review((receipt(0),)),[])
    def test_no_execution_facilities(self):
        import ast
        from pathlib import Path
        tree=ast.parse((Path(__file__).parent/'policy.py').read_text('utf8'))
        for part in ast.walk(tree):
            if isinstance(part,ast.ImportFrom):self.assertIn(part.module,{'datetime','dataclasses','re'})
            self.assertNotIsInstance(part,ast.Import)
            if isinstance(part,ast.Call) and isinstance(part.func,ast.Name):
                self.assertNotIn(part.func.id,{'eval','exec','open','__import__','compile','input','getattr'})
