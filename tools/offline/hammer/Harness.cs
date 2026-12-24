using System;
using System.Threading;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;

class Character {
    internal uint Hp,MaxHp;
    internal void SetNetworkVitals(uint n){Hp=n;}
}
static class PlayerActionRules {
    /*Restore*/
}
static class WingGather {
    /*Wings*/
}
class WingPlayback {public void Stop(){}}
class SimActor {
    public uint Id;
    public bool IsActive=true;
    public Character Entity=new Character();
    public void TetherTo(SimActor a,int n){}
    public void CancelTether(){}
    public void SetStatus(ushort n,float t,ushort p,SimActor src){}
}
class Clock {
    internal double ElapsedSeconds;
    SortedDictionary<double,Queue<Action>> jobs=new SortedDictionary<double,Queue<Action>>();
    internal void Schedule(double t,Action a,string name){
        if(!jobs.ContainsKey(t))jobs[t]=new Queue<Action>();
        jobs[t].Enqueue(a);
    }
    internal void Until(double t){
        while(jobs.Count>0 && jobs.First().Key<=t+1e-8){
            var pair=jobs.First();
            ElapsedSeconds=pair.Key;
            var a=pair.Value.Dequeue();
            if(pair.Value.Count==0)jobs.Remove(pair.Key);
            a();
        }
        ElapsedSeconds=t;
    }
    internal void At(double t,Action a,string name)=>Schedule(P2Schedule.LightRampantAt+t,a,name);
}
class Lab {
    public int WorldGeneration=1;
    public Clock clock=new Clock();
    public List<SimActor> Party=FruIncomingData.MaxHp.Select((h,i)=>new SimActor{Id=(uint)i+1,Entity=new Character{Hp=1,MaxHp=(uint)h}}).ToList();
    public Lab EntityManager=>this;
    public List<(double at,int slot,int source,ushort id)> shields=new List<(double,int,int,ushort)>();
    public List<(double at,int slot,int source,uint amount)> heals=new List<(double,int,int,uint)>();
    public void SetShieldStatus(SimActor a,ushort id,float time,ushort p,SimActor src)=>shields.Add((clock.ElapsedSeconds,(int)a.Id-1,(int)src.Id-1,id));
    public void LogSim(string msg){}
    public void LogWarning(string msg)=>throw new Exception(msg);
}
class U7aPreset {
    public Lab Scene;
    public Lab _host=>Scene;
    public U7aPreset _root;
    public bool Embedded=>_root!=null;
    protected Clock Scheduler=>Scene.clock;
    protected double Origin;
    protected double SeekCut=>0;
    bool _embedCancelled;
    protected virtual void OnStop(){}
    void RestoreStandInMark(){}
    /*Base*/
    class IncomingState {
        /*State*/
        internal List<int> Expected=new List<int>();
        internal Lab Owner;
        internal WingPlayback Wings=null;
    }
    /*Incoming*/
    void ScheduleAtOrNow(double t,Action a,string name)=>Scheduler.Schedule(t,a,name);
    // Wing gathering has its own unit tests. Here every ally counts as inside.
    void BeginWings(IncomingState s,IncomingPhase data){}
    bool MissedWings(IncomingState s,PlannedStatus planned,int slot)=>false;
    void ClearIncomingHooks(Lab owner){}
    void ClearShieldBars(IncomingState s){}
    void AddExpected(IncomingState s,params object[] ignored){}
    string StatusName(ushort n)=>n.ToString();
    string Summarize(List<string> l)=>string.Join(",",l);
    SimActor PhaseBoss(IncomingState s)=>null;
    SimActor PhaseSecondBoss(IncomingState s)=>null;
    void RefreshShieldBar(IncomingState s,SimActor target,object arg){}
    object ReadIncomingStatuses(IncomingState s,SimActor target)=>null;
    void ApplyIncomingOverwrites(IncomingState s){}
    void ShowIncomingNumber(IncomingState s,SimActor t,ushort status,bool green,uint n,uint source)=>Scene.heals.Add((Scheduler.ElapsedSeconds,(int)t.Id-1,(int)source-1,n));
    public void Begin(int practice,bool demo){
        if(!IncomingActive)return;
        var state=_incoming=new IncomingState{Demo=demo,PracticeSlot=practice,StandInJobMatches=true};
        BeginIncomingPhase(state,FruIncomingData.P2);
        foreach(var time in FruIncomingData.P2.HitStarts){
            double at=time;
            Scheduler.Schedule(at,()=>{
                if(!state.Active||state.Phase!=2)return;
                int h=state.Hits.Register(at,false);
                RunAnchoredBefore(state,h);
                ScheduleAnchoredAfter(state,h,at);
            },"recorded hit");
        }
    }
    public void ChangePhase(){Origin=Scheduler.ElapsedSeconds;BeginIncomingPhase(_incoming,FruIncomingData.P3);}
    public bool Mapped=>Incoming!=null && ActiveTargetMap(Incoming)!=null;
    public bool Detached=>_incoming==null;
    public void SingleHeal()=>PlayIncomingHeal(_incoming,FruIncomingData.P2.Heals.Single(h=>h.At==157.15 && h.Target==3 && h.Source==2));
    public int ShieldProbe(){
        int n=Scene.shields.Count;
        PlayIncomingStatus(_incoming,FruIncomingData.P2.Statuses.Single(s=>s.At==139.26 && s.Source==3 && s.Target==7));
        if(Scene.shields.Count!=n+1)return -1;
        return Scene.shields.Last().slot;
    }
    // Forward the original arguments unchanged. Remaining() prunes other statuses.
    public readonly List<(double at,int slot,int source,ushort id,double amount)> grants
        = new List<(double,int,int,ushort,double)>();
    void ObserveAdd(IncomingState state,uint target,ushort status,uint source,double amount){
        state.Ledger.Add(target,status,source,amount);
        grants.Add((Scheduler.ElapsedSeconds,(int)target-1,(int)source-1,status,amount));
    }
    public double Grant(double at,int slot,int source,ushort id){
        return grants.Where(g=>g.at==at && g.slot==slot && g.source==source && g.id==id)
                     .Sum(g=>g.amount);
    }
}
class P2:U7aPreset {
    public U7aPreset[] Parts;
    class Health {public void Stop(bool report){}}
    Health _shivaHealth=null;
    /*P2*/
    public void Stop()=>OnStop();
}
class P23:U7aPreset {
    public static bool SkipSwap;
    internal int Self,Seed;
    int[] Baits,Chain;
    int[] InitialStacks=new int[8],_stacks=new int[8],Weights=new int[0];
    bool _chainsVisible;
    int _chainWorld;
    int Center=0,_openingRadius=0;
    Random Random=>new Random(Seed);
    enum LightRampantAssignment{Hammer,Chain}
    LightRampantAssignment Assignment;
    enum StatusId{无尽光之锁,过量光,强光之兆,无尽光之束缚}
    string[] Roles=new string[8];
    class PartySnapshot{
        public static PartySnapshot Capture(object party)=>new PartySnapshot();
        public PartySnapshot Get(int i)=>this;
        public int Position=>0;
    }
    (int,int,int,int)? AssignOpening(PartySnapshot snapshot,int center,Random random,int self,LightRampantAssignment assignment){
        var order=Enumerable.Range(0,8);
        bool _jp=true;
        int[] _hammerPriority=JpHammerPrio;
        /*Selection*/
        return null;
    }
    class SimMechanicFailedException:Exception {public SimMechanicFailedException(string a,string b,bool alreadyReported){}}
    void Status(int i,StatusId n,int time,ushort param=0){}
    void Icon(int i,int id){}
    void ClearStatus(int i,StatusId id){}
    (double,double)? CheckSelfOpening(params object[] args)=>null;
    void SendOpeningMessage(string s){}
    void MarkOffender(int i){}
    void Move(int i,int area,double t,double hold,bool urgent){}
    int HammerArea(int s,int w)=>0;
    double HammerAt(int n)=>0;
    void Poll(double n,Action a,string s){}
    void WatchChains(){}
    /*P23*/
    public void Schedule(Clock timeline){
        /*Nodes*/
    }
    public void AssignPair(int a,int b,int practice=-1){
        Self=practice<0?a:practice;
        Assignment=Self==a||Self==b?LightRampantAssignment.Hammer:LightRampantAssignment.Chain;
        for(Seed=1;Seed<1000;Seed++){
            AssignOpening(null,0,Random,Self,Assignment);
            if(Baits.Contains(a)&&Baits.Contains(b))return;
        }
        throw new Exception("pair");
    }
    public int[] Targets=>Baits;
    public void Again(int a,int b){AssignPair(a,b);AssignLight();}
}
class Trial {
    public Lab lab=new Lab();
    public P2 root;
    public P23 child;
    public Trial(int self=7,int peer=0,bool demo=false,bool enabled=true,int practice=-1){
        root=new P2{Scene=lab,IncomingMode=enabled};
        child=new P23{_root=root,Scene=lab};
        root.Parts=new[]{child};
        child.AssignPair(self,peer,practice);
        root.Begin(child.Self,demo);
        child.Schedule(lab.clock);
    }
    public void Until(double t)=>lab.clock.Until(t);
    public int Probe(){
        int n=lab.heals.Count;
        root.SingleHeal();
        if(lab.heals.Count!=n+1)return -1;
        return lab.heals.Last().slot;
    }
    public object Measure(uint initial=1){
        Until(133.644);
        bool early=root.Mapped;
        Until(133.645);
        bool active=root.Mapped;
        Until(137.66);
        double veil=root.Grant(137.66,7,1,1362);
        Until(139.26);
        double d4=root.Grant(139.26,7,3,2609),h2=root.Grant(139.26,3,3,2609);
        var targets=lab.shields.Where(s=>s.at==139.26 && s.id==2609 && s.source==3).Select(s=>s.slot).ToArray();
        var booked=root.grants.Where(g=>g.at==139.26 && g.id==2609 && g.source==3 && g.amount>0)
                              .Select(g=>g.slot).ToArray();
        Until(150.72);
        foreach(var p in lab.Party)p.Entity.Hp=1;
        lab.Party[7].Entity.Hp=initial;
        lab.heals.Clear();
        Until(158.726);
        var hp=lab.Party.Select(a=>a.Entity.Hp).ToArray();
        var ticks=lab.heals.Select(h=>new {h.at,h.source,h.slot,h.amount}).ToArray();
        Until(172.319);
        bool beforeClear=root.Mapped;
        Until(172.32);
        bool cleared=!root.Mapped;
        int after=Probe();
        return new {child.Targets,child.Self,child.Seed,early,active,veil,d4,h2,targets,booked,hp,ticks,beforeClear,cleared,after,afterShield=root.ShieldProbe(),initial};
    }
}
class Program {
    static void Main(string[] args){
        try{
            var ser=new JavaScriptSerializer();
            P23.SkipSwap=args.Length>0;
            var principal=new Trial().Measure();
            var practiceST=new Trial(practice:1).Measure(5594);
            if(args.Length>0){Console.WriteLine(ser.Serialize(new {principal,practiceST}));return;}
            var demo=new Trial(demo:true).Measure();
            var unchanged=new Trial(3,0,true).Measure();
            var extra=new Trial(7,5).Measure();
            var st=new Trial(7,1).Measure();
            var disabled=new Trial(enabled:false);disabled.Until(173);
            var interrupted=new Trial();interrupted.Until(138);int preStop=interrupted.Probe();
            interrupted.child.EmbedStop();
            int postStop=interrupted.Probe();bool stopped=!interrupted.root.Mapped;
            var shutdown=new Trial();shutdown.Until(138);shutdown.root.Stop();
            int n=shutdown.lab.heals.Count,m=shutdown.lab.shields.Count;
            shutdown.Until(174);
            var phase=new Trial();phase.Until(138);
            int prePhase=phase.Probe();phase.root.ChangePhase();int postPhase=phase.Probe();
            phase.Until(139.27);
            var repeat=new Trial();repeat.Until(138);int preRound=repeat.Probe();
            repeat.child.Again(6,0);int postRound=repeat.Probe();
            repeat.child.Again(3,0);int identity=repeat.Probe();
            var off=new {disabled.root.Detached,disabled.root.Mapped,heals=disabled.lab.heals.Count,shields=disabled.lab.shields.Count};
            var control=new {preStop,postStop,stopped,postStopShield=interrupted.root.ShieldProbe(),postPhaseShield=phase.root.ShieldProbe(),shutdown.root.Detached,lateHeals=shutdown.lab.heals.Count-n,lateShields=shutdown.lab.shields.Count-m,
                prePhase,postPhase,phaseMapped=phase.root.Mapped,lateP2=phase.lab.shields.Count(e=>e.at==139.26 && e.id==2609),preRound,postRound,identity};
            Console.WriteLine(ser.Serialize(new {principal,practiceST,demo,unchanged,extra,st,off,control}));
        }catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
    }
}
