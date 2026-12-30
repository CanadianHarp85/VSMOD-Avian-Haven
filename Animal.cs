using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Owlwood;
public class Wildlife : ModSystem {
    public override void Start(ICoreAPI api) {
        api.RegisterBlockClass("AvianFeeder", typeof(FeederBlock));
        api.RegisterBlockEntityClass("AvianFood", typeof(Feeder));
        api.RegisterBlockClass("AvianBench", typeof(BenchBlock));
        api.RegisterBlockEntityClass("AvianPlans", typeof(Bench));
        api.RegisterBlockBehaviorClass("AvianUnderStone",typeof(UnderStone));
        api.RegisterItemClass("AvianBook", typeof(Book));
        api.RegisterBlockClass("AvianMount", typeof(Mount));
        api.RegisterBlockEntityClass("AvianHouse", typeof(House));
        api.RegisterEntity("OwlwoodAnimal", typeof(Animal));
        api.RegisterBlockEntityClass("OwlwoodGardenOwl", typeof(GardenOwl));
    }
}

public class Animal : EntityAgent {
    Vec3d goal, previous, anchor;
    Entity prey;
    float timer, scan, flight, hop, duration;
    bool carrying;
    Vec3d Here => Pos.XYZ;
    Block At(Vec3d v) => World.BlockAccessor.GetBlock(new BlockPos((int)Math.Floor(v.X),(int)Math.Floor(v.Y),(int)Math.Floor(v.Z),Pos.Dimension));
    bool Fence(Vec3d v) {
        var code = At(v).Code.Path;
        return code.Contains("fence") && !code.Contains("gate");
    }
    bool Solid(Vec3d v) => At(v).GetCollisionBoxes(World.BlockAccessor,new BlockPos((int)Math.Floor(v.X),(int)Math.Floor(v.Y),(int)Math.Floor(v.Z),Pos.Dimension))?.Length > 0;
    bool Clear(Vec3d a, Vec3d b, double height) {
        int n = (int)(a.DistanceTo(b)*6)+1;
        for(int i=1;i<=n;i++){
            var p=a+(b-a)*((double)i/n);
            if(Solid(p.AddCopy(0,.04,0)) || Solid(p.AddCopy(0,height,0))) return false;
        }
        return true;
    }
    void Move(Vec3d p) {
        var d=p-Here;
        if(d.X*d.X+d.Z*d.Z>.000001) Pos.Yaw=(float)Math.Atan2(d.X,d.Z);
        Pos.SetPos(p);
    }
    public override void OnGameTick(float dt) {
        base.OnGameTick(dt);
        if(World.Side!=EnumAppSide.Server) return;
        dt=Math.Min(.1f,dt);
        if(!Alive) {
            var down=Here.AddCopy(0,-4*dt,0);
            if(!Solid(down)) Move(down);
            return;
        }
        timer-=dt; scan-=dt;
        if(Code.Path=="squirrel") Forage(dt); else if(Code.Path is "owl" or "snowyowl") Hunt(dt); else Fly(dt);
    }
    public bool Small=>Code.Path is "bluebird" or "redbird" or "finch" or "sparrow" or "chickadee" or "dove";
    public Feeder Food;
    void Fly(float dt) {
        var p=Here;
        anchor??=new Vec3d(p.X, World.BlockAccessor.GetTerrainMapheightAt(Pos.AsBlockPos)+1,p.Z);
        if(Food!=null && !Food.IsSuitableFor(this,null))Food=null;
        if(Food!=null){
            if(p.DistanceTo(Food.Position)<1.3){
                Food.ConsumeOnePortion(this);Food=null;goal=null;return;
            }
            goal=Food.Position.AddCopy(0,.85,0);
        } else if(goal==null || p.DistanceTo(goal)<.2 || timer<0){
            timer=5;
            goal=anchor.AddCopy(World.Rand.Next(-9,10),Code.Path=="duck"?0:World.Rand.Next(2,Code.Path=="hawk"?14:7),World.Rand.Next(-9,10));
            if(Code.Path=="duck"){
                var bp=new BlockPos((int)goal.X,(int)goal.Y,(int)goal.Z,Pos.Dimension);
                goal.Y=World.BlockAccessor.GetRainMapHeightAt(bp)+1;
            }
        }
        var next=p+(goal-p)*Math.Min(1,dt*(Code.Path=="duck"?1.45:4)/Math.Max(.001,p.DistanceTo(goal)));
        if(Clear(p,next,.38)) Move(next);
        else {goal=null;Food=null;}
    }

    bool Edible(Entity e) => e.Alive && e.Pos.Dimension==Pos.Dimension &&
        ((e.Code.Domain=="owlwood" && e.Code.Path=="squirrel") ||
         (e.Code.Domain=="game" && (e.Code.Path.StartsWith("chicken-") ||
          e.Code.Path.StartsWith("hare-") || e.Code.Path.StartsWith("raccoon-"))));
    void Hunt(float dt) {
        var p=Here;
        anchor??=new Vec3d(p.X, World.BlockAccessor.GetTerrainMapheightAt(Pos.AsBlockPos)+1,p.Z);
        if(prey!=null && (prey.ShouldDespawn || prey.Alive==carrying || (flight-=dt)<=0 || (!carrying && p.DistanceTo(prey.Pos.XYZ)>22))) {
            if(carrying && !prey.Alive && !prey.ShouldDespawn && flight<=0) prey.Die(EnumDespawnReason.Removed);
            prey=null; carrying=false; goal=null;
        }
        if(p.Y>anchor.Y+2 && prey==null && scan<=0 && World.Calendar.TotalHours>=WatchedAttributes.GetDouble("fedUntil")) {
            scan=2;
            prey=World.GetNearestEntity(p,16,12,e=>Edible(e) && Clear(p,e.Pos.XYZ.AddCopy(0,.32,0),.5));
            flight=5;
        }
        if(prey!=null && !carrying) {
            goal=prey.Pos.XYZ.AddCopy(0,.32,0);
            if(p.DistanceTo(goal)<.48 && Clear(p,goal,.5)) {
                prey.Die(EnumDespawnReason.Death,new DamageSource{ Source=EnumDamageSource.Entity,SourceEntity=this,Type=EnumDamageType.PiercingAttack });
                carrying=!prey.Alive;
                if(!carrying) { prey=null; return; }
                WatchedAttributes.SetDouble("fedUntil",World.Calendar.TotalHours+24);
                flight=4; goal=p.AddCopy(0,5,0);
            }
        }
        if(goal==null || p.DistanceTo(goal)<.1 || (prey==null && timer<=0)) {
            timer=4;
            goal=anchor.AddCopy(World.Rand.Next(-9,10),World.Rand.Next(4,8),World.Rand.Next(-9,10));
        }
        var next=p+(goal-p)*Math.Min(1,dt*(prey==null?3:7)/Math.Max(.001,p.DistanceTo(goal)));
        if(Clear(p,next,.55) && (!carrying || Clear(p.AddCopy(0,-.32,0),next.AddCopy(0,-.32,0),.3))) Move(next);
        else { goal=null; if(!carrying) prey=null; }
        if(carrying) {
            prey.Pos.SetPos(Here.AddCopy(0,-.32,0));
            prey.Pos.Motion.Set(0,0,0);
        }
    }
    bool Seed(Entity e) => e is EntityItem item && !item.ShouldDespawn && item.Itemstack?.Collectible.Code.Path.StartsWith("treeseed-")==true;
    void Forage(float dt) {
        var p=Here;
        if(goal!=null) {
            hop=Math.Min(duration,hop+dt);
            double t=hop/duration;
            var next=previous+(goal-previous)*t;
            next.Y+=Math.Sin(Math.PI*t)*(.32+Math.Abs(goal.Y-previous.Y)*.8);
            if(!Solid(next) && !Solid(next.AddCopy(0,.32,0))) Move(next);
            else hop=duration;
            if(hop>=duration) goal=null;
            return;
        }
        bool perched=Fence(p.AddCopy(0,-.1,0));
        if(!perched && !Solid(p.AddCopy(0,-.08,0))) {
            var down=p.AddCopy(0,-Math.Min(.2,dt*5),0);
            if(!Solid(down)) Move(down); else Move(new Vec3d(p.X,Math.Floor(p.Y),p.Z));
            return;
        }
        if(timer>0) return;
        timer=.55f;
        var seed=World.GetNearestEntity(p,7,3,Seed) as EntityItem;
        if(seed!=null && p.DistanceTo(seed.Pos.XYZ)<.75 && Clear(p,seed.Pos.XYZ,.15)) {
            if(--seed.Itemstack.StackSize<=0) seed.Die(EnumDespawnReason.Removed);
            else seed.WatchedAttributes.MarkPathDirty("itemstack");
            WatchedAttributes.SetInt("collected",WatchedAttributes.GetInt("collected")+1);
            timer=4; return;
        }
        double best=double.MinValue;
        bool leave=World.Rand.NextDouble()<.12;
        for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++) {
            if(x==0 && z==0) continue;
            var q=new Vec3d(Math.Floor(p.X)+x+.5,Math.Floor(p.Y),Math.Floor(p.Z)+z+.5);
            if(Solid(q)) q.Y++;
            else if(!Solid(q.AddCopy(0,-1,0))) q.Y--;
            var below=q.AddCopy(0,-1,0);
            if(!Solid(below) || Solid(q) || Solid(q.AddCopy(0,1,0)) || Math.Abs(q.Y-p.Y)>1.1) continue;
            bool rail=Fence(below);
            if(perched && rail && x*z!=0) continue;
            double score=World.Rand.NextDouble()+(rail && !leave?4:0)-(previous?.DistanceTo(q)<.2?2:0);
            if(seed!=null) score-=8*q.DistanceTo(seed.Pos.XYZ);
            if(score>best) {best=score; goal=q;}
        }
        previous=p; hop=0; duration=.39f;
    }
}

