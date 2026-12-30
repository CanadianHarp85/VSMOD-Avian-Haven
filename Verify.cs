#if VERIFY
using Vintagestory.API.Common;
using Vintagestory.API.Server;
namespace Owlwood;
public class Verify : ModSystem {
    public override void StartServerSide(ICoreServerAPI api) {
        api.Event.ServerRunPhase(EnumServerRunPhase.GameReady,()=>{
            var w=api.World;
            var bench=new Bench();
            api.Logger.Notification("Avian test inventory {0}",bench.Inventory.Count);
            var saw=new ItemStack(w.GetItem(new AssetLocation("game:saw-iron")));
            var log=new ItemStack(w.GetBlock(new AssetLocation("game:log-placed-oak-ud")));
            foreach(var r in w.GridRecipes.Where(r=>r.Output.Code?.Path=="plank-oak")){
                var tool=r.ResolvedIngredients?.FirstOrDefault(i=>i?.IsTool==true);
                if(tool==null || !tool.SatisfiesAsIngredient(saw,false))continue;
                if(!r.ResolvedIngredients.Any(i=>i?.SatisfiesAsIngredient(log,false)==true))continue;
                api.Logger.Notification("Avian saw and log ingredients matched {0}",r.Output.ResolvedItemStack.StackSize);
                break;
            }
            foreach(var r in w.GridRecipes.Where(r=>r.Output.Code?.Domain=="owlwood"))
                api.Logger.Notification("Avian recipe {0}",r.Output.Code);
        });
    }
}
#endif
