using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Owlwood;
public class GardenOwl : BlockEntity {
    public override void Initialize(ICoreAPI api) {
        base.Initialize(api);
        if(api.Side==EnumAppSide.Server) RegisterGameTickListener(Scare,700);
    }

    void Scare(float dt) {
        var center=Pos.ToVec3d().Add(.5,.5,.5);
        foreach(var e in Api.World.GetEntitiesAround(center,8,4,e=>e.Alive && e.Code.Domain=="game" &&
            (e.Code.Path.StartsWith("raccoon-") || e.Code.Path.StartsWith("hare-")))) {
            var ai=e.GetBehavior<EntityBehaviorTaskAI>();
            if(ai==null || e.Pos.Dimension!=Pos.dimension) continue;
            var away=e.Pos.XYZ-center;
            away.Y=0;
            if(away.Length()<.01) away.X=1;
            var target=e.Pos.XYZ+away.Normalize()*5;
            ai.TaskManager.StopTasks();
            ai.PathTraverser.WalkTowards(target,.035f,.6f,()=>{},()=>{});
        }
    }
}
