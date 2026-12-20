"""Synthetic cases only. No clock or test runner timer."""
from dataclasses import replace
from datetime import datetime,timezone,timedelta
from policy import Approval,Frame,Receipt
from guard import Evidence

def scenarios():
    start=datetime(2000,1,1,tzinfo=timezone.utc)
    ctx=dict(window='test',session='one',world=2,route='a'*12,build='b'*64)
    a=Approval(True,start,start+timedelta(hours=1),plan=('A','B','C','D'),limit=2,**ctx)
    f=Frame(start+timedelta(minutes=5),**ctx,territory=1238,isolated=True,demo=True,ready=True,
            compatible=True,recording_ready=True,offline_ok=True,idle=True,manual=False,replay=False,
            countdown=False,queue=False,pending_cleanup=False,cancelled=False,active_elsewhere=False)
    def receipt(i,state='ok'):
        return Receipt(start+timedelta(minutes=i+1),**ctx,case=a.plan[i],outcome=state,cleaned=True,restored=True)
    full=tuple(receipt(i) for i in range(4))
    h=full[:2]
    def witness(states=('ok','ok')):
        # Constructed separately from the history under test.
        n=len(states)
        return Evidence(replace(a),f.at,n,n,a.plan[:n],tuple(receipt(i,v) for i,v in enumerate(states)),True)
    e=witness()
    rows=[]
    def check(name,want,data=h,proof=e,plan=a,frame=f):
        rows.append((name, want, (plan, frame, data, proof)))
    check('empty without proof','unverified',(),None)
    check('zero history is not a start decision','empty',(),witness(()))
    check('missing proof','unverified',proof=None)
    check('missing receipts','unverified',proof=replace(e,receipts=None))
    check('no names','incomplete',proof=replace(e,completed=()))
    check('missing count','unverified',proof=replace(e,started=None))
    check('boolean count','unverified',proof=replace(e,ended=True))
    check('reversed count','unverified',proof=replace(e,started=1))
    check('interrupted last case','unfinished',proof=replace(e,started=3))
    check('restart','interrupted',proof=replace(e,uninterrupted=False))
    check('unknown continuity','interrupted',proof=replace(e,uninterrupted=None))
    check('new session','different_context',frame=replace(f,session='two'))
    check('new window','different_context',frame=replace(f,window='other'))
    check('new evidence window','witness_mismatch',proof=replace(e,approval=replace(a,window='other')))
    check('old frame','witness_mismatch',proof=replace(e,observed_at=start))
    check('new plan suffix','witness_mismatch',plan=replace(a,plan=('A','B','D','C')))
    check('changed limit','witness_mismatch',plan=replace(a,limit=3))
    check('duplicate','content_mismatch',(h[0],h[0]))
    check('reordered','content_mismatch',h[::-1])
    check('changed names','content_mismatch',proof=replace(e,completed=('A','C')))
    for key,value in [('outcome','issue'),('at',f.at),('case','C'),('window','old'),
                      ('world',3),('session','old'),('cleaned',False),('restored',False)]:
        check('same count changed '+key,'content_mismatch',(h[0],replace(h[1],**{key:value})))
    check('concealed last failure','content_mismatch',(receipt(0,'issue'),receipt(1)),witness(('issue','issue')))
    for n in range(4):
        check('lost tail '+str(4-n),'incomplete',full[:n],witness(('ok',)*4))
    check('lost last issue','incomplete',(receipt(0,'issue'),),witness(('issue','issue')))
    for field in ('restored','cleaned'):
        def incomplete(r):return (r[0],replace(r[1],**{field:False}))
        check(field+' missing','recovery_missing',incomplete(h),replace(e,receipts=incomplete(e.receipts)))
    check('cleanup active','occupied',frame=replace(f,pending_cleanup=True))
    check('unconfirmed','unconfirmed',plan=replace(a,confirmed=False),proof=replace(e,approval=replace(a,confirmed=False)))
    for seq,expected in [(('issue','issue'),'failure_limit'),(('issue','issue','ok'),'failure_limit'),
                         (('fatal',),'stopped'),(('cancelled',),'stopped'),(('unknown',),'unknown'),
                         (('issue','ok','issue'),'hypothetical'),(('ok','ok'),'hypothetical'),
                         (('ok',)*4,'already_complete')]:
        check('/'.join(seq),expected,tuple(receipt(i,v) for i,v in enumerate(seq)),witness(seq))
    return rows
