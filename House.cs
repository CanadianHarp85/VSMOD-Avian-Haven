using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using System.Text;

namespace Owlwood;
public class Mount : Block {
    public override bool TryPlaceBlock(IWorldAccessor w,IPlayer p,ItemStack stack,BlockSelection s,ref string fail) {
        var path=Code.Path;
        var face=s.Face;
        bool wall=path.StartsWith("birdhouse-") && !path.Contains("aframe") && !path.Contains("nest");
        bool valid=wall?face.IsHorizontal:path.Contains("tall")?face==BlockFacing.DOWN:
            path.Contains("gazebo")?!face.IsHorizontal:face==BlockFacing.UP;
        var support=s.Position.AddCopy(face.Opposite);
        if(!valid || !Holds(w.BlockAccessor,support)){fail="requiresattachable";return false;}
        if(wall){
            var oriented=w.GetBlock(CodeWithParts(face.Code));
            if(!oriented.CanPlaceBlock(w,p,s,ref fail))return false;
            return oriented.DoPlaceBlock(w,p,s,stack);
        }
        return base.TryPlaceBlock(w,p,stack,s,ref fail);
    }
    /// <summary>Anything sturdy works, fence posts included. Air, water and grass do not.</summary>
    static bool Holds(IBlockAccessor a,BlockPos p){
        var b=a.GetBlock(p);
        return b.Id!=0 && b.Replaceable<6000 && b.GetCollisionBoxes(a,p)?.Length>0;
    }
    bool Supported(IBlockAccessor a,BlockPos p){
        var path=Code.Path;
        if(path.StartsWith("birdhouse-") && !path.Contains("aframe") && !path.Contains("nest"))
            return Holds(a,p.AddCopy(BlockFacing.FromCode(LastCodePart()).Opposite));
        return !path.Contains("tall") && Holds(a,p.DownCopy()) || (path.Contains("tall") || path.Contains("gazebo")) && Holds(a,p.UpCopy());
    }
    public override void OnNeighbourBlockChange(IWorldAccessor w,BlockPos pos,BlockPos neighbour){
        base.OnNeighbourBlockChange(w,pos,neighbour);
        if(w.Side==EnumAppSide.Server && !Supported(w.BlockAccessor,pos))w.BlockAccessor.BreakBlock(pos,null);
    }
}
public class House : BlockEntity {
    public override void Initialize(ICoreAPI api){
        base.Initialize(api);
        if(api.Side==EnumAppSide.Server)RegisterGameTickListener(Produce,60000);
    }
    void Produce(float dt){
        double now=Api.World.Calendar.TotalDays;
        if(now<next)return;
        next=now+1; MarkDirty();
        if(Api.World.Rand.Next(4)!=0)return;
        var parts=Block.Code.Path.Split('-');
        string code=parts[1] switch {
            "inn"=>"game:nugget-native"+new[]{"copper","silver","gold"}[Api.World.Rand.Next(3)],
            "crude"=>"game:egg-chicken-raw",
            _=>"owlwood:feather-"+parts[2]
        };
        var item=Api.World.GetItem(new AssetLocation(code));
        if(item!=null)Api.World.SpawnItemEntity(new ItemStack(item),DropSpot());
    }
    /// <summary>In front of the entrance when that is free, so rewards do not get stuck in a ceiling.</summary>
    Vec3d DropSpot(){
        var front=BlockFacing.FromCode(Block.LastCodePart()) ?? BlockFacing.NORTH;
        var acc=Api.World.BlockAccessor;var p=Pos.AddCopy(front);
        bool free=!(acc.GetBlock(p).GetCollisionBoxes(acc,p)?.Length>0);
        return Pos.ToVec3d().Add(.5+(free?front.Normali.X*.75:0),free?.3:1.1,.5+(free?front.Normali.Z*.75:0));
    }
    double next=double.MaxValue;
    public override void OnBlockPlaced(ItemStack stack){base.OnBlockPlaced(stack);next=Api.World.Calendar.TotalDays+1;MarkDirty();}
    public override void ToTreeAttributes(ITreeAttribute tree){base.ToTreeAttributes(tree);tree.SetDouble("next",next);}
    public override void FromTreeAttributes(ITreeAttribute tree,IWorldAccessor w){base.FromTreeAttributes(tree,w);next=tree.GetDouble("next",w.Calendar.TotalDays+1);}
}
public class Book : Item {
    public override void OnHeldInteractStart(ItemSlot slot,EntityAgent by,BlockSelection b,EntitySelection target,bool first,ref EnumHandHandling handling){
        handling=EnumHandHandling.PreventDefault;
        if(!first || by.World.Side!=EnumAppSide.Server)return;
        var eye=by.Pos.XYZ.Add(by.LocalEyePos);
        var look=by.Pos.GetViewVector();
        double best=.992;
        Animal seen=null;
        foreach(var e in by.World.GetEntitiesAround(eye,36,36,e=>e is Animal && e.Alive && e.Code.Path!="squirrel")){
            var diff=e.Pos.XYZ.Add(0,.25,0)-eye;
            double distance=diff.Length();
            if(distance<.01)continue;
            diff.Normalize();
            double dot=diff.X*look.X+diff.Y*look.Y+diff.Z*look.Z;
            if(dot<=best && target?.Entity!=e)continue;
            bool clear=true;
            for(double t=.25;t<distance;t+=.25){
                var v=eye+diff*t;
                if(by.World.BlockAccessor.GetBlock(new BlockPos((int)v.X,(int)v.Y,(int)v.Z,by.Pos.Dimension)).SideOpaque[0]){clear=false;break;}
            }
            if(clear){best=dot;seen=(Animal)e;if(target?.Entity==e)break;}
        }
        if(seen!=null){
            var key="seen-"+seen.Code.Path;
            var name=Lang.Get("owlwood:entity-"+seen.Code.Path);
            bool known=slot.Itemstack.Attributes.HasAttribute(key);
            slot.Itemstack.Attributes.SetString(key,name);
            slot.MarkDirty();
            int n=slot.Itemstack.Attributes.Count(k=>k.Key.StartsWith("seen-"));
            Tell(by,Lang.Get(known?"owlwood:book-known":"owlwood:book-new",name,n));
        } else Tell(by,Lang.Get("owlwood:book-none"));
    }
    static void Tell(EntityAgent by,string text){
        if((by as EntityPlayer)?.Player is IServerPlayer p && p.ConnectionState==EnumClientState.Playing)
            p.SendMessage(GlobalConstants.InfoLogChatGroup,text,EnumChatType.Notification);
    }
    public override void GetHeldItemInfo(ItemSlot slot,StringBuilder text,IWorldAccessor w,bool debug){
        base.GetHeldItemInfo(slot,text,w,debug);
        var names=slot.Itemstack.Attributes.Where(k=>k.Key.StartsWith("seen-")).Select(k=>k.Value.ToString()).ToArray();
        text.AppendLine($"Birds spotted: {names.Length}/12");
        text.AppendLine(string.Join(", ",names));
        text.AppendLine("Aim at a bird and right-click to record it.");
    }
}
