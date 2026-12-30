using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
namespace Owlwood;
public class UnderStone : BlockBehavior {
    public UnderStone(Block block):base(block){}
    public override bool OnBlockInteractStart(IWorldAccessor w,IPlayer p,BlockSelection sel,ref EnumHandling handling){
        if(w.Side==EnumAppSide.Server && w.Rand.Next(16)==0 && block.LastCodePart()=="free"){
            var pos=sel.Position.Copy();
            w.RegisterCallback(dt=>{
                if(w.BlockAccessor.GetBlock(pos).Id==0 && w.BlockAccessor.GetBlock(pos.DownCopy()).Id!=0 &&
                   w.Claims.TryAccess(p,pos,EnumBlockAccessFlags.BuildOrBreak))
                    w.BlockAccessor.SetBlock(w.GetBlock(new AssetLocation("owlwood:giantcricket")).Id,pos);
            },100);
        }
        return false;
    }
}
