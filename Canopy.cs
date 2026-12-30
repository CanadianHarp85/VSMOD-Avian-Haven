using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
namespace Owlwood;
public class Canopy : ModSystem {
    static readonly string[] large={"owl","snowyowl","hawk","crow","parrot"};
    static readonly string[] small={"bluebird","redbird","finch","sparrow","chickadee","dove"};
    const string marker="owlwood-flock";
    public override void StartServerSide(ICoreServerAPI api){
        api.Event.RegisterGameTickListener(dt=>{
            foreach(var player in api.World.AllOnlinePlayers){
                if(player.Entity==null)continue;
                var center=player.Entity.Pos.AsBlockPos;
                if(center.dimension!=0)continue;
                for(int n=0;n<16;n++){
                    var p=center.AddCopy(api.World.Rand.Next(-90,91),0,api.World.Rand.Next(-90,91));
                    if(p.HorDistanceSqTo(center.X,center.Z)<400)continue;
                    if(TrySpawn(api.World,p)) break;
                }
            }
        },12000);
    }
    static bool Leaf(Block b)=>b.Code.Path.StartsWith("leaves") || b.Code.Path.StartsWith("bambooleaves-");
    static bool TrySpawn(IWorldAccessor w,BlockPos p){
        var a=w.BlockAccessor;
        int size=Vintagestory.API.Config.GlobalConstants.ChunkSize;
        var chunk=a.GetMapChunk(p.X/size,p.Z/size);
        if(chunk==null || chunk.GetModdata(marker)!=null)return false;
        p.Y=a.GetRainMapHeightAt(p);
        if(p.Y<1 || a.GetChunkAtBlockPos(p)==null)return false;
        string bird=null;
        int count=0;
        for(int i=0;i<14 && p.Y>1;i++,p.Y--){
            var b=a.GetBlock(p);
            if(a.GetBlock(p,BlockLayersAccess.Fluid).LiquidCode=="water"){
                if(a.GetBlock(p.UpCopy()).Id!=0 || !BlockFacing.HORIZONTALS.Any(f=>a.GetBlock(p.AddCopy(f)).SideSolid[BlockFacing.UP.Index]))return false;
                bird="duck";count=w.Rand.Next(1,4);break;
            }
            if(!Leaf(b))continue;
            bool big=b.Code.Path.StartsWith("leavesbranchy");
            if(big && BlockFacing.ALLFACES.Count(f=>Leaf(a.GetBlock(p.AddCopy(f))))<3)continue;
            int d=1;
            while(d<=p.Y && a.GetBlock(p.DownCopy(d)).BlockMaterial!=EnumBlockMaterial.Soil)d++;
            if(d>p.Y || (big?d<7:d>10))continue;
            if(a.GetBlock(p.UpCopy()).Id!=0)continue;
            var pool=big?large:small;
            bird=pool[w.Rand.Next(pool.Length)];
            if(big){
                var temp=a.GetClimateAt(p).Temperature;
                if(bird=="snowyowl" && temp>3 || bird=="parrot" && temp<18)bird="owl";
            }
            count=w.Rand.Next(1,big?3:5);break;
        }
        if(bird==null)return false;
        var type=w.GetEntityType(new AssetLocation("owlwood",bird));
        if(type==null)return false;
        chunk.SetModdata(marker,new byte[]{1});
        chunk.MarkDirty();
        for(int j=0;j<count;j++){
            var e=w.ClassRegistry.CreateEntity(type);
            e.Pos.SetPos(p.X+.25+.5*(j%2),p.Y+1.02,p.Z+.25+.5*(j/2));
            w.SpawnEntity(e);
        }
        return true;
    }
}
