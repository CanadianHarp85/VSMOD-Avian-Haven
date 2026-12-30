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
    /// <summary>
    /// Tries one spot for a flock. Exposed branchy leaves are rare next to ordinary ones, so some attempts
    /// look for them across the chunk first. Otherwise large birds would hardly ever appear.
    /// </summary>
    static bool TrySpawn(IWorldAccessor w,BlockPos p){
        var a=w.BlockAccessor;
        int size=Vintagestory.API.Config.GlobalConstants.ChunkSize;
        int cx=(int)Math.Floor(p.X/(double)size),cz=(int)Math.Floor(p.Z/(double)size);
        var chunk=a.GetMapChunk(cx,cz);
        if(chunk==null || chunk.GetModdata(marker)!=null)return false;
        string bird=null;
        int count=0;
        if(w.Rand.Next(5)<2)for(int i=0;i<40 && bird==null;i++){
            var q=new BlockPos(cx*size+w.Rand.Next(size),0,cz*size+w.Rand.Next(size),p.dimension);
            bird=Perch(w,q,true,out count);
            if(bird!=null)p.Set(q);
        }
        bird??=Perch(w,p,false,out count);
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
    /// <summary>Species and flock size for a column, or null. Leaves p at the block the flock stands on.</summary>
    static string Perch(IWorldAccessor w,BlockPos p,bool onlyLarge,out int count){
        var a=w.BlockAccessor;
        count=0;
        p.Y=a.GetRainMapHeightAt(p);
        if(p.Y<1 || a.GetChunkAtBlockPos(p)==null)return null;
        for(int i=0;i<14 && p.Y>1;i++,p.Y--){
            var b=a.GetBlock(p);
            if(a.GetBlock(p,BlockLayersAccess.Fluid).LiquidCode=="water"){
                if(onlyLarge || a.GetBlock(p,BlockLayersAccess.Solid).Id!=0 || a.GetBlock(p.UpCopy()).Id!=0 ||
                    !BlockFacing.HORIZONTALS.Any(f=>a.GetBlock(p.AddCopy(f)).SideSolid[BlockFacing.UP.Index]))return null;
                count=w.Rand.Next(1,4);
                return "duck";
            }
            if(!Leaf(b))continue;
            bool big=b.Code.Path.StartsWith("leavesbranchy");
            if(onlyLarge && !big)continue;
            if(big && BlockFacing.ALLFACES.Count(f=>Leaf(a.GetBlock(p.AddCopy(f))))<3)continue;
            int d=1;
            while(d<=p.Y && a.GetBlock(p.DownCopy(d)).BlockMaterial!=EnumBlockMaterial.Soil)d++;
            if(d>p.Y || (big?d<7:d>10))continue;
            if(a.GetBlock(p.UpCopy()).Id!=0)continue;
            count=w.Rand.Next(1,big?3:5);
            if(!big)return small[w.Rand.Next(small.Length)];
            var temp=a.GetClimateAt(p).Temperature;
            var pool=large.Where(n=>(n!="snowyowl" || temp<=3) && (n!="parrot" || temp>=18)).ToArray();
            return pool[w.Rand.Next(pool.Length)];
        }
        return null;
    }
}
