using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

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
    float timer, scan, look, flight, hop, duration;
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
            Flap(false);
            var down=Here.AddCopy(0,-4*dt,0);
            if(!Solid(down)) Move(down);
            return;
        }
        timer-=dt; scan-=dt; look-=dt;
        if(Code.Path=="squirrel") Forage(dt); else if(Code.Path is "owl" or "snowyowl") Hunt(dt); else Fly(dt);
    }
    public bool Small=>Code.Path is "bluebird" or "redbird" or "finch" or "sparrow" or "chickadee" or "dove";
    public Feeder Food;
    /// <summary>Seconds left on the current perch. A bird only rests on top of something solid.</summary>
    float rest;
    bool landing;
    bool Perched=>rest>0;
    /// <summary>Clients fold the wings unless the server says the bird is flying.</summary>
    void Flap(bool on) {
        if(on==AnimManager.IsAnimationActive("fly")) return;
        if(on) AnimManager.StartAnimation("fly"); else AnimManager.StopAnimation("fly");
    }
    bool Startled() {
        if(scan>0) return false;
        scan=.5f;
        var by=World.NearestPlayer(Pos.X,Pos.Y,Pos.Z)?.Entity;
        return by!=null && by.Pos.Dimension==Pos.Dimension && !by.Controls.Sneak && by.Pos.DistanceTo(Pos.XYZ)<3;
    }
    /// <summary>Sit still until the rest is over, a player comes close or the perch is gone.</summary>
    bool Rest(float dt) {
        if(rest<=0) return false;
        rest-=dt;
        if(rest>0 && Solid(Here.AddCopy(0,-.12,0)) && !Startled()) {Flap(false);return true;}
        rest=0; goal=null; landing=false; timer=0;
        return false;
    }
    /// <summary>The top of whatever stands at a random nearby column, or null when there is no reachable perch.</summary>
    Vec3d PickPerch() {
        var bp=new BlockPos((int)Math.Floor(anchor.X)+World.Rand.Next(-9,10),0,(int)Math.Floor(anchor.Z)+World.Rand.Next(-9,10),Pos.Dimension);
        if(World.BlockAccessor.GetMapChunkAtBlockPos(bp)==null) return null;
        bp.Y=World.BlockAccessor.GetRainMapHeightAt(bp);
        if(bp.Y<1 || Math.Abs(bp.Y-anchor.Y)>24 || World.BlockAccessor.GetBlock(bp,BlockLayersAccess.Fluid).Id!=0) return null;
        var boxes=World.BlockAccessor.GetBlock(bp).GetCollisionBoxes(World.BlockAccessor,bp);
        if(boxes==null || boxes.Length==0) return null;
        var top=new Vec3d(bp.X+.5,bp.Y+Math.Min(1.5,boxes.Max(b=>b.Y2))+.01,bp.Z+.5);
        return Solid(top) || Solid(top.AddCopy(0,.4,0))?null:top;
    }
    void Wander(int low,int high) {
        timer=6; landing=false;
        goal=World.Rand.Next(5)<2?PickPerch():null;
        if(goal!=null) {landing=true;timer=12;return;}
        goal=anchor.AddCopy(World.Rand.Next(-9,10),World.Rand.Next(low,high),World.Rand.Next(-9,10));
    }
    void Anchor(Vec3d p) => anchor??=new Vec3d(p.X, World.BlockAccessor.GetTerrainMapheightAt(Pos.AsBlockPos)+1,p.Z);

    bool Water(int x,int y,int z) {
        var bp=new BlockPos(x,y,z,Pos.Dimension);
        return World.BlockAccessor.GetBlock(bp,BlockLayersAccess.Fluid).LiquidCode is "water" or "saltwater" && World.BlockAccessor.GetBlock(bp.Up()).Id==0;
    }
    /// <summary>Ducks only head for open water at their own level. Without any they waddle about on land.</summary>
    void Swim(float dt) {
        var p=Here;
        Anchor(p);
        if(!Solid(p.AddCopy(0,-.08,0)) && World.BlockAccessor.GetBlock(p.AddCopy(0,-.08,0).AsBlockPos,BlockLayersAccess.Fluid).Id==0) {
            var down=p.AddCopy(0,-Math.Min(.2,dt*5),0);
            if(!Solid(down)) Move(down); else Move(new Vec3d(p.X,Math.Floor(p.Y),p.Z));
            return;
        }
        if(rest>0) {rest-=dt;return;}
        if(goal==null || p.DistanceTo(goal)<.2 || timer<0) {
            if(goal!=null && World.Rand.Next(3)==0) {goal=null;timer=0;rest=2+4*(float)World.Rand.NextDouble();return;}
            timer=9; goal=null;
            int y=(int)Math.Floor(p.Y+.3)-1;
            for(int i=0;i<24 && goal==null;i++) {
                int x=(int)Math.Floor(p.X)+World.Rand.Next(-7,8), z=(int)Math.Floor(p.Z)+World.Rand.Next(-7,8);
                for(int dy=1;dy>=-3;dy--) if(Water(x,y+dy,z)) {
                    if(dy==0 || !Water((int)Math.Floor(p.X),y,(int)Math.Floor(p.Z))) goal=new Vec3d(x+.5,y+dy+.9,z+.5);
                    break;
                }
            }
            if(goal==null) {
                var perch=Water((int)Math.Floor(p.X),y,(int)Math.Floor(p.Z))?null:PickPerch();
                if(perch==null || Math.Abs(perch.Y-p.Y)>1.3) {rest=2;return;}
                goal=perch;
            }
        }
        var next=p+(goal-p)*Math.Min(1,dt*1.45/Math.Max(.001,p.DistanceTo(goal)));
        if(Clear(p,next,.38)) {Move(next);return;}
        var up=next.AddCopy(0,1.05,0);
        if(goal.Y>=p.Y-.2 && Clear(p,p.AddCopy(0,1.05,0),.38) && Clear(p.AddCopy(0,1.05,0),up,.38)) Move(up); else goal=null;
    }

    void Fly(float dt) {
        if(Code.Path=="duck") {Swim(dt);return;}
        var p=Here;
        Anchor(p);
        if(Food!=null && !Food.IsSuitableFor(this,null))Food=null;
        if(Food!=null) {
            var spot=Food.Perch(p);
            if(spot==null) Food=null;
            else {
                rest=0; goal=spot; landing=true; timer=12;
                if(p.DistanceTo(spot)<.15) {
                    Food.ConsumeOnePortion(this);Food=null;goal=null;
                    rest=Solid(p.AddCopy(0,-.12,0))?4:0;
                    return;
                }
            }
        }
        if(Rest(dt)) return;
        if(goal==null || p.DistanceTo(goal)<.12 || timer<0) {
            if(goal!=null && landing && p.DistanceTo(goal)<.12 && Solid(p.AddCopy(0,-.12,0))) {
                rest=6+World.Rand.Next(14); goal=null; Flap(false); return;
            }
            Wander(2,Code.Path=="hawk"?14:7);
        }
        Flap(true);
        var next=Step(p,4*dt);
        if(Clear(p,next,.38)) Move(next);
        else {goal=null;Food=null;}
    }
    /// <summary>Approach a perch from above so the straight line does not run through its side.</summary>
    Vec3d Step(Vec3d p,double dist) {
        var to=goal;
        if(landing && p.HorizontalSquareDistanceTo(goal)>1) to=goal.AddCopy(0,1.2,0);
        return p+(to-p)*Math.Min(1,dist/Math.Max(.001,p.DistanceTo(to)));
    }

    bool Edible(Entity e) => e.Alive && e.Pos.Dimension==Pos.Dimension &&
        ((e.Code.Domain=="owlwood" && e.Code.Path=="squirrel") ||
         (e.Code.Domain=="game" && (e.Code.Path.StartsWith("chicken-") ||
          e.Code.Path.StartsWith("hare-") || e.Code.Path.StartsWith("raccoon-"))));
    void Hunt(float dt) {
        var p=Here;
        Anchor(p);
        if(prey!=null && (prey.ShouldDespawn || prey.Alive==carrying || (flight-=dt)<=0 || (!carrying && p.DistanceTo(prey.Pos.XYZ)>22))) {
            // Die() does nothing for an animal that is already dead, so the eaten prey is despawned directly.
            if(carrying && !prey.Alive && !prey.ShouldDespawn && flight<=0) (World as IServerWorldAccessor)?.DespawnEntity(prey,new EntityDespawnData{Reason=EnumDespawnReason.Removed});
            prey=null; carrying=false; goal=null;
        }
        if(p.Y>anchor.Y+2 && prey==null && look<=0 && World.Calendar.TotalHours>=WatchedAttributes.GetDouble("fedUntil")) {
            look=2;
            prey=World.GetNearestEntity(p,16,12,e=>Edible(e) && Clear(p,e.Pos.XYZ.AddCopy(0,.32,0),.5));
            flight=5;
            if(prey!=null) {rest=0;landing=false;}
        }
        if(prey==null && Rest(dt)) return;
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
            if(goal!=null && landing && p.DistanceTo(goal)<.1 && Solid(p.AddCopy(0,-.12,0))) {
                rest=8+World.Rand.Next(16); goal=null; Flap(false); return;
            }
            Wander(4,8);
        }
        Flap(true);
        var next=Step(p,dt*(prey==null?3:7));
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

