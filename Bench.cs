using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;
namespace Owlwood;
public class BenchBlock : Block {
    public override bool OnBlockInteractStart(IWorldAccessor world,IPlayer player,BlockSelection sel) {
        if(!world.Claims.TryAccess(player,sel.Position,EnumBlockAccessFlags.Use)) return false;
        if(world.BlockAccessor.GetBlockEntity(sel.Position) is Bench b) b.Open(player);
        return true;
    }
}
public class RackSlot : ItemSlot {
    readonly EnumTool kind;
    public RackSlot(InventoryBase inv,EnumTool kind):base(inv){this.kind=kind; MaxSlotStackSize=1;}
    public override bool CanHold(ItemSlot source)=>source.Itemstack?.Collectible.Tool==kind && base.CanHold(source);
    public override bool CanTakeFrom(ItemSlot source,EnumMergePriority priority=EnumMergePriority.AutoMerge)
        =>source.Itemstack?.Collectible.Tool==kind && base.CanTakeFrom(source,priority);
}
public class Bench : BlockEntityContainer {
    static readonly EnumTool[] tools={EnumTool.Saw,EnumTool.Hammer,EnumTool.Chisel};
    readonly InventoryGeneric inv=new(12,null,null,(i,owner)=>i<9?new ItemSlot(owner):new RackSlot(owner,tools[i-9]));
    public override InventoryBase Inventory=>inv;
    public override string InventoryClassName=>"avianbench";
    BenchDialog dialog;
    public override void Initialize(ICoreAPI api) {
        inv.LateInitialize($"avianbench-{Pos.dimension}-{Pos.X}-{Pos.Y}-{Pos.Z}",api);
        base.Initialize(api);
        inv.SlotModified+=i=>MarkDirty();
    }
    public void Open(IPlayer p) {
        if(Api is ICoreClientAPI c) {
            if(dialog!=null){dialog.TryClose();return;}
            dialog=new BenchDialog(inv,Pos,c);
            dialog.OnClosed+=()=>dialog=null;
            dialog.TryOpen();
        } else p.InventoryManager.OpenInventory(inv);
    }
    public override void OnBlockRemoved(){dialog?.TryClose();base.OnBlockRemoved();}
    public override void OnBlockUnloaded(){dialog?.TryClose();base.OnBlockUnloaded();}
    public override void OnReceivedClientPacket(IServerPlayer p,int id,SerializedData data,ref CachedAccessPerms perms){
        if(!p.InventoryManager.OpenedInventories.Contains(inv) || p.Entity.Pos.XYZ.DistanceTo(Pos.ToVec3d())>9 ||
            !Api.World.Claims.TryAccess(p,Pos,EnumBlockAccessFlags.Use)) return;
        if(id<1000) inv.InvNetworkUtil.HandleClientPacket(p,id,data);
        else if(id==1001) p.InventoryManager.CloseInventory(inv);
        else if(id==2501) Craft(p);
    }
    void Craft(IPlayer p){
        var grid=Enumerable.Range(0,9).Select(i=>inv[i]).ToArray();
        if(grid.All(s=>s.Empty))return;
        foreach(var r in Api.World.GridRecipes){
            if(r.Output?.ResolvedItemStack==null || !r.Enabled || r.Width>3 || r.Height>3 || r.RequiresTrait!=null)continue;
            if(r.Matches(p,Api.World,grid,3)){Make(p,r,grid);return;}
        }
        if(inv[9].Empty && inv[10].Empty && inv[11].Empty)return;
        foreach(var r in Api.World.GridRecipes){
            if(r.Output?.ResolvedItemStack==null || !r.Enabled || r.Width>3 || r.Height>3 || r.RequiresTrait!=null)continue;
            var ingredients=r.ResolvedIngredients;
            if(ingredients==null || !ingredients.Any(i=>i?.IsTool==true))continue;
            for(int y=0;y<=3-r.Height;y++) for(int x=0;x<=3-r.Width;x++){
                var trial=(ItemSlot[])grid.Clone();
                for(int i=0;i<ingredients.Length;i++){
                    var ing=ingredients[i];
                    if(ing?.IsTool!=true)continue;
                    int k=r.Shapeless?Array.FindIndex(trial,s=>s.Empty):(y+i/r.Width)*3+x+i%r.Width;
                    if(k<0 || k>=9 || !trial[k].Empty)continue;
                    for(int j=9;j<12;j++){
                        if(inv[j].Empty || trial.Contains(inv[j]) || !ing.SatisfiesAsIngredient(inv[j].Itemstack,false))continue;
                        trial[k]=inv[j];break;
                    }
                }
                if(r.Matches(p,Api.World,trial,3)){Make(p,r,trial);return;}
                if(r.Shapeless)break;
            }
        }
    }
    void Make(IPlayer p,GridRecipe r,ItemSlot[] slots){
        var output=new DummySlot(r.Output.ResolvedItemStack.Clone());
        r.GenerateOutputStack(slots,output);
        for(int i=0;i<9;i++) if(slots[i]!=inv[i] && Api.World.Rand.Next(5)==0)
            slots[i]=new DummySlot(slots[i].Itemstack.Clone());
        if(!r.ConsumeInput(p,slots,3))return;
        for(int i=0;i<12;i++) inv[i].MarkDirty();
        if(!p.InventoryManager.TryGiveItemstack(output.Itemstack)) Api.World.SpawnItemEntity(output.Itemstack,Pos.ToVec3d().Add(.5,1.4,.5));
    }
}
public class BenchDialog : GuiDialogBlockEntity {
    public BenchDialog(InventoryBase inv,BlockPos pos,ICoreClientAPI api):base("Carpenter's Small Workspace",inv,pos,api){
        var bg=ElementBounds.Fixed(0,0,430,280);
        SingleComposer=api.Gui.CreateCompo("avianbench"+pos,ElementStdBounds.AutosizedMainDialog)
          .AddShadedDialogBG(bg).AddDialogTitleBar("Carpenter's Small Workspace",CloseIconPressed)
          .AddItemSlotGrid(inv,DoSendPacket,3,Enumerable.Range(0,9).ToArray(),ElementBounds.Fixed(18,52,160,160),"grid")
          .AddStaticText("Saw     Hammer   Chisel",CairoFont.WhiteSmallText(),ElementBounds.Fixed(215,54,210,32))
          .AddItemSlotGrid(inv,DoSendPacket,3,new[]{9,10,11},ElementBounds.Fixed(215,90,160,54),"rack")
          .AddSmallButton("Craft",()=>{api.Network.SendBlockEntityPacket(pos,2501);return true;},ElementBounds.Fixed(215,168,150,40)).Compose();
    }
}
