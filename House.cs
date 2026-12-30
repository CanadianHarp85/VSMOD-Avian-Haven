using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Datastructures;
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
        if(!valid || w.BlockAccessor.GetBlock(support).Id==0){fail="requiresattachable";return false;}
        if(wall){
            var oriented=w.GetBlock(CodeWithParts(face.Code));
            if(!oriented.CanPlaceBlock(w,p,s,ref fail))return false;
            return oriented.DoPlaceBlock(w,p,s,stack);
        }
        return base.TryPlaceBlock(w,p,stack,s,ref fail);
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
        if(item!=null)Api.World.SpawnItemEntity(new ItemStack(item),Pos.ToVec3d().Add(.5,1.1,.5));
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
            slot.Itemstack.Attributes.SetString("seen-"+seen.Code.Path,Vintagestory.API.Config.Lang.Get("owlwood:entity-"+seen.Code.Path));
            slot.MarkDirty();
        }
    }
    public override void GetHeldItemInfo(ItemSlot slot,StringBuilder text,IWorldAccessor w,bool debug){
        base.GetHeldItemInfo(slot,text,w,debug);
        var names=slot.Itemstack.Attributes.Where(k=>k.Key.StartsWith("seen-")).Select(k=>k.Value.ToString()).ToArray();
        text.AppendLine($"Birds spotted: {names.Length}/12");
        text.AppendLine(string.Join(", ",names));
        text.AppendLine("Aim at a bird and right-click to record it.");
    }
}
