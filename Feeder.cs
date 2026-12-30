using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
namespace Owlwood;

public class FeederBlock : Mount {
    public override bool OnBlockInteractStart(IWorldAccessor world,IPlayer player,BlockSelection sel) {
        var slot=player.InventoryManager.ActiveHotbarSlot;
        var food=slot.Itemstack?.Collectible.Code;
        if(LastCodePart()!="empty" || food==null || !(food.Domain=="game" && (food.Path.StartsWith("grain-") || food.Path.StartsWith("seeds-") || food.Path is "creature-earthworm" or "creature-earthworm-dead" or "insect-termite" or "insect-grub") || food.Domain=="owlwood" && food.Path is "chickenfeed" or "cricket")) return false;
        if(!world.Claims.TryAccess(player,sel.Position,EnumBlockAccessFlags.Use)) return false;
        if(world.Side==EnumAppSide.Server && world.BlockAccessor.GetBlock(sel.Position).Id==Id) {
            world.BlockAccessor.SetBlock(world.GetBlock(CodeWithParts("full")).Id,sel.Position);
            if(player.WorldData.CurrentGameMode!=EnumGameMode.Creative) {
                slot.TakeOut(1);
                slot.MarkDirty();
            }
        }
        return true;
    }
}
public class Feeder : BlockEntity, IAnimalFoodSource {
    POIRegistry registry;
    public Vec3d Position => Pos.ToVec3d().Add(.5,.25,.5);
    public string Type => "food";
    public override void Initialize(ICoreAPI api) {
        base.Initialize(api);
        if(api.Side==EnumAppSide.Server) RegisterGameTickListener(Visit,8000);
        if(api.Side==EnumAppSide.Server && Block.LastCodePart()=="full") {
            registry=api.ModLoader.GetModSystem<POIRegistry>();
            registry.AddPOI(this);
        }
    }
    void Visit(float dt){
        if(!Block.Code.Path.Contains("tall") && Api.World.Rand.Next(8)==0)
            Api.World.PlaySoundAt(new AssetLocation("owlwood:sounds/chirp"+Api.World.Rand.Next(1,4)),Pos.X+.5,Pos.Y+.5,Pos.Z+.5,null,true,18,.5f);
        if(registry==null || !Attracts)return;
        var bird=Api.World.GetNearestEntity(Position,28,18,e=>e is Animal a && a.Small && a.Alive && a.Food==null) as Animal;
        if(bird!=null)bird.Food=this;
    }
    bool Attracts=>!Block.Code.Path.Contains("cabin");
    /// <summary>Where a bird sits to eat: on the roof, or beside a feeder that hangs from a ceiling.</summary>
    public Vec3d Perch(Vec3d from){
        var acc=Api.World.BlockAccessor;
        bool Free(BlockPos p)=>!(acc.GetBlock(p).GetCollisionBoxes(acc,p)?.Length>0);
        if(Free(Pos.UpCopy()))return Pos.ToVec3d().Add(.5,1.01,.5);
        return BlockFacing.HORIZONTALS.Where(f=>Free(Pos.AddCopy(f))).Select(f=>Pos.ToVec3d().Add(.5+f.Normali.X*.75,.15,.5+f.Normali.Z*.75))
            .OrderBy(v=>v.SquareDistanceTo(from)).FirstOrDefault();
    }
    public override void OnBlockRemoved() { registry?.RemovePOI(this); base.OnBlockRemoved(); }
    public override void OnBlockUnloaded() { registry?.RemovePOI(this); base.OnBlockUnloaded(); }
    public bool IsSuitableFor(Entity e,CreatureDiet diet) =>
        (e.Code.Domain=="game" && e.Code.Path.StartsWith("chicken-") || e is Animal a && a.Small && Attracts) && Api.World.BlockAccessor.GetBlockEntity(Pos)==this && Block.LastCodePart()=="full";
    public float ConsumeOnePortion(Entity e) {
        if(!IsSuitableFor(e,null)) return 0;
        Api.World.BlockAccessor.SetBlock(Api.World.GetBlock(Block.CodeWithParts("empty")).Id,Pos);
        return 1;
    }
}

