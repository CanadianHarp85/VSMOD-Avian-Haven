using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;
using Vintagestory.Server;
using Owlwood;
namespace AvProbe;
public class P : ModSystem {
  const BindingFlags BF=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
  ICoreServerAPI api; IWorldAccessor w; IBlockAccessor ba; ServerPlayer pl; int g; BlockPos c;
  void L(string s)=>api.Logger.Notification("PROBE "+s);
  void T(string n,bool ok,string d="")=>L((ok?"PASS ":"FAIL ")+n+" "+d);
  void Try(string n,Action a){try{a();}catch(Exception e){T(n,false,"threw "+e);}}
  object Priv(object o,string m,params object[] a){for(var t=o as Type??o.GetType();t!=null;t=t.BaseType){var f=t.GetMethod(m,BF|BindingFlags.DeclaredOnly);if(f!=null)return f.Invoke(o is Type?null:o,a);}throw new Exception("no "+m);}
  FieldInfo F(object o,string n){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,BF|BindingFlags.DeclaredOnly);if(f!=null)return f;}throw new Exception("no field "+n);}
  Block B(string s)=>w.GetBlock(new AssetLocation(s))??throw new Exception("no block "+s);
  Item I(string s)=>w.GetItem(new AssetLocation(s))??throw new Exception("no item "+s);
  ItemStack St(string s,int n=1){var a=new AssetLocation(s);var i=w.GetItem(a);return i!=null?new ItemStack(i,n):new ItemStack(B(s),n);}
  Entity Sp(string code,double x,double y,double z){var t=w.GetEntityType(new AssetLocation(code))??throw new Exception("no entity "+code);var e=w.ClassRegistry.CreateEntity(t);e.Pos.SetPos(x,y,z);w.SpawnEntity(e);e.AlwaysActive=true;e.State=EnumEntityState.Active;return e;}
  BlockPos keep=>new BlockPos(c.X,ba.GetTerrainMapheightAt(c)+30,c.Z,0);
  ItemSlot Hot=>pl.InventoryManager.ActiveHotbarSlot;
  public override double ExecuteOrder()=>2;
  public override bool ShouldLoad(EnumAppSide s)=>s==EnumAppSide.Server;
  public override void StartServerSide(ICoreServerAPI a){api=a;w=a.World;ba=w.BlockAccessor;
    a.Event.ServerRunPhase(EnumServerRunPhase.RunGame,()=>{
      try{MakePlayer();}catch(Exception e){T("player",false,e.ToString());}
      c=w.DefaultSpawnPosition.AsBlockPos; int cx=c.X/32,cz=c.Z/32,r=Environment.GetEnvironmentVariable("PROBE")!="flat"?7:4;
      api.WorldManager.LoadChunkColumnPriority(cx-r,cz-r,cx+r,cz+r,new ChunkLoadOptions{KeepLoaded=true,OnLoaded=()=>w.RegisterCallback(d=>Go(cx,cz,r),500)});
    });}
  void MakePlayer(){
    var server=(ServerMain)w; const string uid="probeuid";
    var data=ServerWorldPlayerData.CreateNew("probe",uid);data.Init(server);data.EntityPlayer.Code=GlobalConstants.EntityPlayerTypeCode;
    var reg=typeof(ServerMain).GetField("ClassRegistry",BF).GetValue(server);
    var inv=(System.Collections.IDictionary)null;
    var invs=(Vintagestory.API.Datastructures.OrderedDictionary<string,InventoryBase>)F(data,"inventories").GetValue(data);
    foreach(var n in new[]{"hotbar","backpack","mouse","ground","craftinggrid"}) invs[n+"-"+uid]=(InventoryBase)Priv(reg,"CreateInventory",n,n+"-"+uid,api);
    pl=new ServerPlayer(server,data);server.PlayersByUid[uid]=pl;
    data.EntityPlayer.WatchedAttributes.SetString("playerUID",uid);
    data.EntityPlayer.Pos.SetPos(w.DefaultSpawnPosition.XYZ.Add(0,3,0));
    w.SpawnEntity(data.EntityPlayer);
    F(data,"connected").SetValue(data,true);AiRuntimeConfig.RunAiTasks=true;L("player ok hotbar="+(Hot!=null)+" mode="+pl.WorldData.CurrentGameMode);
  }
  void Go(int cx,int cz,int r){AiRuntimeConfig.RunAiTasks=true;
    if(Environment.GetEnvironmentVariable("PROBE")=="reload"){Try("reload",()=>{int marked=0,again=0;var m=typeof(Canopy).GetMethod("TrySpawn",BF);
        for(int x=cx-r;x<=cx+r;x++)for(int z=cz-r;z<=cz+r;z++){if(ba.GetMapChunk(x,z).GetModdata("owlwood-flock")==null)continue;marked++;for(int k=0;k<60;k++)if((bool)m.Invoke(null,new object[]{w,new BlockPos(x*32+w.Rand.Next(32),0,z*32+w.Rand.Next(32),0)}))again++;}
        var alive=api.World.LoadedEntities.Values.Where(e=>e is Animal&&e.Code.Path!="squirrel").ToArray();T("reload keeps markers and birds",marked>0&&again==0&&alive.Length>marked,"marked "+marked+" second flocks "+again+" birds back "+alive.Length+" feeder "+ba.GetBlock(keep)?.Code+" house next "+F(ba.GetBlockEntity(keep.AddCopy(2,0,0)),"next").GetValue(ba.GetBlockEntity(keep.AddCopy(2,0,0)))+" bench "+((Bench)ba.GetBlockEntity(keep.AddCopy(4,0,0))).Inventory[9].Itemstack);});Done(2);return;}
    if(Environment.GetEnvironmentVariable("PROBE")=="spawn"){ba.SetBlock(B("owlwood:birdfeeder-tall-full").Id,keep);ba.SetBlock(B("owlwood:birdhouse-aframe-red").Id,keep.AddCopy(2,0,0));L("house next saved "+F(ba.GetBlockEntity(keep.AddCopy(2,0,0)),"next").GetValue(ba.GetBlockEntity(keep.AddCopy(2,0,0))));ba.SetBlock(B("owlwood:carpenterssmallworkspace").Id,keep.AddCopy(4,0,0));((Bench)ba.GetBlockEntity(keep.AddCopy(4,0,0))).Inventory[9].Itemstack=St("game:saw-iron");Try("spawn",()=>Spawn(cx,cz,r));Done(3);return;}
    g=ba.GetTerrainMapheightAt(c)+1; L("ground "+g+" at "+c+" block "+ba.GetBlock(c.X,g-1,c.Z,1)?.Code);
    Try("assets",Assets);Try("mount",MountT);Try("feedfill",FeedFill);Try("house",HouseT);Try("book",BookT);Try("bench",BenchT);Try("cricket",CricketT);Try("persist",Persist);
    Try("live",Live);
  }
  void Done(int s)=>w.RegisterCallback(d=>{L("DONE");api.Server.ShutDown();},s*1000);
  void Assets(){
    foreach(var n in "bluebird redbird finch dove sparrow chickadee owl snowyowl hawk crow parrot duck squirrel".Split(' ')){
      T("entity "+n,w.GetEntityType(new AssetLocation("owlwood",n))!=null);
      T("creative egg "+n,w.GetItem(new AssetLocation("owlwood","creature-"+n))!=null);}
    int nrec=w.GridRecipes.Count(r=>r.Output.Code?.Domain=="owlwood");L("own recipes loaded "+nrec);
    foreach(var o in w.Collectibles.Where(o=>o.Code?.Domain=="owlwood")){
      if(o.CreativeInventoryTabs?.Length>0) L("tab "+o.Code.Path+" "+string.Join(",",o.CreativeInventoryTabs));
      var nm=Lang.Get("owlwood:"+(o is Item?"item-":"block-")+o.Code.Path); if(nm.Contains("item-")||nm.Contains("block-"))T("lang "+o.Code,false,nm);
    }
    foreach(var s in "nugget-nativecopper nugget-nativesilver nugget-nativegold egg-chicken-raw creature-earthworm-dead insect-grub".Split(' '))T("vanilla "+s,w.GetItem(new AssetLocation("game",s))!=null);
  }
  bool Place(string code,BlockPos support,BlockFacing f,out Block got){
    var pos=support.AddCopy(f);ba.SetBlock(0,pos);string fail="";
    var bl=B(code);bool ok=bl.TryPlaceBlock(w,pl,new ItemStack(bl),new BlockSelection{Position=pos,Face=f,HitPosition=new Vec3d(.5,.5,.5)},ref fail);
    got=ba.GetBlock(pos);ba.SetBlock(0,pos);return ok;}
  void MountT(){
    var s=new BlockPos(c.X+2,g+8,c.Z+2,0);ba.SetBlock(B("game:planks-oak-ud").Id,s);
    foreach(var (code,want) in new[]{("birdhouse-crude-north","NESW"),("birdhouse-inn-wood-north","NESW"),("birdhouse-inn-white-north","NESW"),("birdhouse-leanto-purple-north","NESW"),("birdhouse-aframe-red","U"),("birdhouse-nest","U"),("birdfeeder-cabin-empty","U"),("birdfeeder-tall-empty","D"),("birdfeeder-gazebo-empty","UD")}){
      string got="",codes="";foreach(var f in BlockFacing.ALLFACES)if(Place("owlwood:"+code,s,f,out var b)){got+=char.ToUpper(f.Code[0]);codes+=b.Code.Path+" ";}
      T("mount "+code,new string(got.OrderBy(x=>x).ToArray())==new string(want.OrderBy(x=>x).ToArray()),got+" "+codes);}
    Place("owlwood:birdhouse-crude-north",s,BlockFacing.EAST,out var o);T("drop oriented",o.GetDrops(w,s,null)[0].Collectible.Code.Path=="birdhouse-crude-north");
    foreach(var (code,face) in new[]{("birdhouse-crude-north",BlockFacing.WEST),("birdhouse-aframe-red",BlockFacing.UP),("birdfeeder-tall-empty",BlockFacing.DOWN),("birdfeeder-gazebo-empty",BlockFacing.DOWN),("birdfeeder-gazebo-empty",BlockFacing.UP)}){
      ba.SetBlock(B("game:planks-oak-ud").Id,s);var pos=s.AddCopy(face);string fail="";var bl=B("owlwood:"+code);bool ok=bl.TryPlaceBlock(w,pl,new ItemStack(bl),new BlockSelection{Position=pos,Face=face,HitPosition=new Vec3d(.5,.5,.5)},ref fail);
      ba.GetBlock(pos).OnNeighbourBlockChange(w,pos,s);bool stays=ba.GetBlock(pos).Id!=0;ba.SetBlock(0,s);ba.GetBlock(pos).OnNeighbourBlockChange(w,pos,s);T("support "+code+" "+face,ok&&stays&&ba.GetBlock(pos).Id==0,"placed "+ok+" stays "+stays);ba.SetBlock(0,pos);}
    ba.SetBlock(B("game:water-still-7").Id,s,2);T("no mount on water",!Place("owlwood:birdhouse-nest",s,BlockFacing.UP,out _));ba.SetBlock(0,s,2);
    ba.SetBlock(0,s);}
  void FeedFill(){
    var p=new BlockPos(c.X+4,g,c.Z+2,0);var sel=new BlockSelection{Position=p,Face=BlockFacing.UP};
    foreach(var food in "game:grain-rye game:seeds-carrot game:creature-earthworm game:creature-earthworm-dead game:insect-termite game:insect-grub owlwood:cricket owlwood:chickenfeed game:stick game:treeseed-oak".Split(' ')){
      ba.SetBlock(B("owlwood:birdfeeder-tall-empty").Id,p);Hot.Itemstack=St(food,3);
      ba.GetBlock(p).OnBlockInteractStart(w,pl,sel);bool full=ba.GetBlock(p).Code.Path.EndsWith("full");
      bool should=food!="game:stick"&&food!="game:treeseed-oak";T("fill "+food,full==should&&Hot.StackSize==(should?2:3),"full="+full+" left="+Hot.StackSize);}
    Hot.Itemstack=null;ba.SetBlock(B("owlwood:birdfeeder-tall-full").Id,p);T("full drops empty",ba.GetBlock(p).GetDrops(w,p,null)[0].Collectible.Code.Path=="birdfeeder-tall-empty");ba.SetBlock(0,p);}
  void HouseT(){
    foreach(var h in "birdhouse-inn-wood-north birdhouse-inn-white-east birdhouse-crude-west birdhouse-leanto-purple-south birdhouse-leanto-orange-north birdhouse-leanto-green-north birdhouse-aframe-blue birdhouse-aframe-red birdhouse-aframe-yellow".Split(' ')){
      var p=new BlockPos(c.X+6,g,c.Z+2,0);ba.SetBlock(0,p);ba.SetBlock(B("owlwood:"+h).Id,p);var be=ba.GetBlockEntity(p);var nf=F(be,"next");
      double n0=(double)nf.GetValue(be);var tally=new Dictionary<string,int>();
      EntityDespawnDelegate dummy=null;
      EntityDelegate on=e=>{if(e is EntityItem i){tally[i.Itemstack.Collectible.Code.Path]=tally.GetValueOrDefault(i.Itemstack.Collectible.Code.Path)+1;}};
      Priv(be,"Produce",60f);int early=tally.Count;api.Event.OnEntitySpawn+=on;
      var drops=new List<Entity>();EntityDelegate col=e=>drops.Add(e);api.Event.OnEntitySpawn+=col;
      for(int i=0;i<1000;i++){nf.SetValue(be,0d);Priv(be,"Produce",60f);}
      api.Event.OnEntitySpawn-=on;api.Event.OnEntitySpawn-=col;foreach(var e in drops)api.World.DespawnEntity(e,new EntityDespawnData{Reason=EnumDespawnReason.Removed});
      int sum=tally.Values.Sum();T("house "+h,early==0&&sum>200&&sum<300&&n0<w.Calendar.TotalDays+1.01,"rate="+sum/1000.0+" "+string.Join(",",tally.Select(k=>k.Key+":"+k.Value)));
      var tree=new TreeAttribute();nf.SetValue(be,12.5);be.ToTreeAttributes(tree);var h2=new House();h2.Pos=p;h2.Block=ba.GetBlock(p);h2.FromTreeAttributes(tree,w);T("house save",(double)F(h2,"next").GetValue(h2)==12.5);ba.SetBlock(0,p);}
  }
  void BookT(){
    var pe=pl.Entity;pe.Pos.SetPos(c.X+.5,g,c.Z-10+.5);pe.Pos.Yaw=0;pe.Pos.Pitch=GameMath.PI;
    Hot.Itemstack=St("owlwood:birdbook");var v=pe.Pos.GetViewVector();var eye=pe.Pos.XYZ.Add(pe.LocalEyePos);L("eye "+pe.LocalEyePos+" view "+v);
    void Use(){var h=EnumHandHandling.NotHandled;Hot.Itemstack.Item.OnHeldInteractStart(Hot,pe,null,null,true,ref h);}
    int N()=>Hot.Itemstack.Attributes.Count(k=>k.Key.StartsWith("seen-"));
    foreach(var n in "bluebird redbird finch dove sparrow chickadee owl snowyowl hawk crow parrot duck squirrel".Split(' ')){
      int b=N();var q=eye+new Vec3d(v.X,v.Y,v.Z)*20;var e=Sp("owlwood:"+n,q.X,q.Y-.25,q.Z);Use();T("book "+n,N()==b+(n=="squirrel"?0:1));
      if(n=="crow"){Hot.Itemstack.Attributes.RemoveAttribute("seen-crow");var wall=new BlockPos((int)(eye.X+v.X*10),(int)(eye.Y+v.Y*10),(int)(eye.Z+v.Z*10),0);ba.SetBlock(B("game:planks-oak-ud").Id,wall);int k=N();Use();T("book blocked by wall",N()==k);ba.SetBlock(0,wall);pe.Pos.Yaw=.5f;Use();T("book aim off",N()==k);pe.Pos.Yaw=0;Use();T("book crow again",N()==k+1);Use();T("book no dup",N()==k+1);}
      api.World.DespawnEntity(e,new EntityDespawnData{Reason=EnumDespawnReason.Removed});e.Alive=false;}
    var sb=new System.Text.StringBuilder();Hot.Itemstack.Item.GetHeldItemInfo(Hot,sb,w,false);L("book text: "+sb.ToString().Replace("\n"," | "));
    var bytes=Hot.Itemstack.ToBytes();var st=new ItemStack();{var br=new BinarySpanReader(bytes);st.FromBytes(ref br);}T("book save",st.Attributes.Count(k=>k.Key.StartsWith("seen-"))==12);Hot.Itemstack=null;}
  void BenchT(){
    var p=new BlockPos(c.X+8,g,c.Z+2,0);ba.SetBlock(B("owlwood:carpenterssmallworkspace").Id,p);var be=(Bench)ba.GetBlockEntity(p);var inv=be.Inventory;
    void Clear(){for(int i=0;i<9;i++)inv[i].Itemstack=null;foreach(var x in pl.InventoryManager.Inventories.Values)foreach(var s in x)s.Itemstack=null;}
    ItemStack Find(string code){foreach(var x in pl.InventoryManager.Inventories.Values)foreach(var s in x)if(s.Itemstack?.Collectible.Code.ToString()==code)return s.Itemstack;return null;}
    pl.Entity.Pos.SetPos(p.X+.5,p.Y,p.Z+1.5);be.Open(pl);T("bench opened",pl.InventoryManager.OpenedInventories.Contains(inv));
    int okc=0,tot=0;var done=new HashSet<string>();
    foreach(var r in w.GridRecipes.Where(r=>r.Output.Code?.Domain=="owlwood")){
      Clear();bool ex=true;
      for(int i=0;i<r.ResolvedIngredients.Length;i++){var ing=r.ResolvedIngredients[i];if(ing==null)continue;
        ItemStack st=ing.ResolvedItemStack?.Clone();
        if(st==null){var m=w.Collectibles.FirstOrDefault(x=>x.Code!=null&&ing.SatisfiesAsIngredient(new ItemStack(x,64),false));if(m==null){L("no stack for "+ing.Code);ex=false;break;}st=new ItemStack(m);}
        st.StackSize=ing.Quantity;if(st.StackSize>st.Collectible.MaxStackSize)T("stack size "+r.Name,false,st.Collectible.Code+" needs "+st.StackSize+" max "+st.Collectible.MaxStackSize);
        inv[i/r.Width*3+i%r.Width].Itemstack=st;}
      if(!ex)continue;tot++;
      {BlockEntity.CachedAccessPerms cap=default;be.OnReceivedClientPacket(pl,2501,default(SerializedData),ref cap);}var o=Find(r.Output.ResolvedItemStack.Collectible.Code.ToString());
      bool empty=Enumerable.Range(0,9).All(i=>inv[i].Empty);
      if(o!=null&&o.StackSize==r.Output.ResolvedItemStack.StackSize&&empty)okc++;else T("craft "+r.Output.Code,false,"out="+o?.StackSize+" emptied="+empty);
      done.Add(r.Output.Code.Path);}
    T("bench crafts own recipes",okc==tot&&tot>0,okc+"/"+tot+" "+string.Join(",",done));
    foreach(var (tool,slot) in new[]{("saw-iron",9),("hammer-iron",10),("chisel-iron",11),("saw-copper",9)}){
      Clear();for(int i=9;i<12;i++)inv[i].Itemstack=null;var ts=St("game:"+tool);inv[slot].Itemstack=ts;
      GridRecipe use=null;foreach(var r in w.GridRecipes){if(r.Output?.Code?.Path.StartsWith("crate")==true)continue;/* 1.23: planks alone also make a bookshelf */if(!r.Enabled||r.RequiresTrait!=null||r.Width>3||r.Height>3||r.ResolvedIngredients==null||r.Output?.ResolvedItemStack==null)continue;var tl=r.ResolvedIngredients.Where(i=>i?.IsTool==true).ToArray();if(tl.Length==1&&tl[0].SatisfiesAsIngredient(ts,false)&&r.ResolvedIngredients.All(i=>i==null||i.IsTool||i.ResolvedItemStack!=null||i.MatchingType!=EnumRecipeMatchType.Exact&&w.Collectibles.Any(x=>x.Code!=null&&i.SatisfiesAsIngredient(new ItemStack(x,64),false)))){use=r;break;}}
      if(use==null){L("no recipe for "+tool);continue;}
      int max=ts.Collectible.GetMaxDurability(ts),n=0,used=0;string res="";
      for(n=0;n<1000;n++){Clear();inv[slot].Itemstack=St("game:"+tool);
        for(int i=0;i<use.ResolvedIngredients.Length;i++){var ing=use.ResolvedIngredients[i];if(ing==null||ing.IsTool)continue;var st=ing.ResolvedItemStack?.Clone()??new ItemStack(w.Collectibles.First(x=>x.Code!=null&&ing.SatisfiesAsIngredient(new ItemStack(x,64),false)));st.StackSize=ing.Quantity;inv[i/use.Width*3+i%use.Width].Itemstack=st;}
        {BlockEntity.CachedAccessPerms cap=default;be.OnReceivedClientPacket(pl,2501,default(SerializedData),ref cap);}
        if(Enumerable.Range(0,9).Any(i=>!inv[i].Empty)){res="not crafted at "+n;break;}
        if(inv[slot].Empty){res="tool vanished";break;}
        used+=max-inv[slot].Itemstack.Collectible.GetRemainingDurability(inv[slot].Itemstack);}
      double per=use.ResolvedIngredients.First(i=>i?.IsTool==true).DurabilityChange;
      T("mounted "+tool,res==""&&used>0,res+" recipe="+use.Output.Code+" crafts="+n+" wear="+used+" per="+per);
    }
    var sl=(ItemSlot)inv[9];sl.Itemstack=null;T("rack accepts saw",sl.CanHold(new DummySlot(St("game:saw-iron"))));T("rack rejects axe",!sl.CanHold(new DummySlot(St("game:axe-felling-iron")))&&!sl.CanHold(new DummySlot(St("game:hammer-iron"))));
    // last durability point
    Clear();var worn=St("game:saw-iron");worn.Collectible.SetDurability(worn,1);inv[9].Itemstack=worn;inv[0].Itemstack=St("game:stick",5);
    var tree=new TreeAttribute();be.ToTreeAttributes(tree);var b2=new Bench();b2.Pos=p;b2.Block=ba.GetBlock(p);b2.FromTreeAttributes(tree,w);T("bench save",b2.Inventory[0].StackSize==5&&b2.Inventory[9].Itemstack!=null);
    int before=api.World.LoadedEntities.Count;var got=new List<string>();EntityDelegate col=e=>{if(e is EntityItem i)got.Add(i.Itemstack.StackSize+"x"+i.Itemstack.Collectible.Code.Path);};api.Event.OnEntitySpawn+=col;ba.BreakBlock(p,pl);api.Event.OnEntitySpawn-=col;T("bench break drops",got.Any(x=>x.Contains("stick"))&&got.Any(x=>x.Contains("saw")),string.Join(",",got));}
  void CricketT(){
    var p=new BlockPos(c.X+10,g,c.Z+2,0);var sel=new BlockSelection{Position=p,Face=BlockFacing.UP};var ls=B("game:loosestones-granite-free");L("stone behaviors "+string.Join(",",ls.BlockBehaviors.Select(b=>b.GetType().Name)));
    int queued=0;var pos=new List<BlockPos>();
    for(int x=0;x<32;x++)for(int z=0;z<32;z++){var q=new BlockPos(c.X+20+x,g,c.Z+20+z,0);ba.SetBlock(ls.Id,q);Hot.Itemstack=null;ls.OnBlockInteractStart(w,pl,new BlockSelection{Position=q,Face=BlockFacing.UP});pos.Add(q);}
    foreach(var x in pl.InventoryManager.Inventories.Values)foreach(var s in x)s.Itemstack=null;
    w.RegisterCallback(d=>Try("cricket2",()=>{int cr=pos.Count(q=>ba.GetBlock(q).Code.Path=="giantcricket"),left=pos.Count(q=>ba.GetBlock(q).Code.Path.StartsWith("loosestones"));T("cricket odds",cr>35&&cr<95,cr+" of 1024, stones not picked "+left);
      var f=pos.FirstOrDefault(q=>ba.GetBlock(q).Code.Path=="giantcricket");if(f!=null){foreach(var x in pl.InventoryManager.Inventories.Values)foreach(var s in x)s.Itemstack=null;ba.GetBlock(f).OnBlockInteractStart(w,pl,new BlockSelection{Position=f,Face=BlockFacing.UP});bool h=pl.InventoryManager.Inventories.Values.Any(x=>x.Any(s=>s.Itemstack?.Collectible.Code.Path=="cricket"));T("cricket catch",h&&ba.GetBlock(f).Id==0);}
      foreach(var q in pos)ba.SetBlock(0,q);}),1500);}
  void Persist(){
    var e=(EntityAgent)w.ClassRegistry.CreateEntity(w.GetEntityType(new AssetLocation("owlwood:owl")));e.WatchedAttributes.SetDouble("fedUntil",77);using var ms=new MemoryStream();e.ToBytes(new BinaryWriter(ms),false);ms.Position=0;var e2=(EntityAgent)w.ClassRegistry.CreateEntity(w.GetEntityType(new AssetLocation("owlwood:owl")));{var br2=new BinarySpanReader(ms.ToArray());e2.FromBytes(ref br2,false);}T("owl save",e2.WatchedAttributes.GetDouble("fedUntil")==77);}
  class Tr{public string n;public Entity e;public Vec3d s,l;public double max,minY=999,maxY=-999,path;public int still,maxStill,inSolid,t;}
  void Live(){
    var trs=new List<Tr>();Tr Track(string n,Entity e){var t=new Tr{n=n,e=e,s=e.Pos.XYZ,l=e.Pos.XYZ};trs.Add(t);return t;}
    int i=0;
    // hunting: owl/snowyowl x 4 prey, spread out
    var hunts=new List<(string n,Entity o,Entity p)>();
    foreach(var o in new[]{"owl","snowyowl"})foreach(var q in new[]{"game:chicken-hen","game:hare-european-adult-male","game:raccoon-common-adult-male","owlwood:squirrel"}){double x=c.X-120+i%4*48,z=c.Z-100+i/4*48;i++;hunts.Add((o+">"+q,Sp("owlwood:"+o,x,g+6,z),SpAny(q,x+4,g,z)));}
    // deterrent
    var det=new List<(string n,Entity e,Vec3d c,double d0)>();i=0;
    foreach(var q in new[]{"game:hare-european-adult-male","game:raccoon-common-adult-male"})foreach(var on in new[]{true,false}){double x=c.X-110+i*30,z=c.Z+40;i++;if(on)ba.SetBlock(B("owlwood:stuffedowl").Id,new BlockPos((int)x,g,(int)z,0));var e=SpAny(q,x+3,g,z);det.Add((q+(on?" near stuffed owl":" control"),e,new Vec3d((int)x+.5,g,(int)z+.5),0));}
    // squirrels with seeds and a fence
    var sq=new List<(Entity e,EntityItem it)>();
    for(i=0;i<3;i++){double x=c.X-100+i*24+.5,z=c.Z+80.5;for(int k=-6;k<=6;k++)ba.SetBlock(B("game:woodenfence-oak-ew-free").Id,new BlockPos((int)x+k,g,(int)z+2,0));var it=(EntityItem)w.SpawnItemEntity(St("game:treeseed-oak",2),new Vec3d(x+4,g+.2,z));it.AlwaysActive=true;var e=Sp("owlwood:squirrel",x,g,z);sq.Add((e,it));Track("squirrel"+i,e);}
    var sqFence=new int[3];
    // feeders
    var fd=new List<(string n,BlockPos p,Entity b)>();i=0;
    foreach(var (f,b) in new[]{("tall","bluebird"),("gazebo","chickadee"),("tall","dove"),("gazebo","sparrow"),("tall","finch"),("gazebo","redbird"),("cabin","finch"),("gazebo","crow")}){int x=c.X-110+i%4*50,z=c.Z+110+i/4*-0+(i/4)*-60+0;if(i/4==1)z=c.Z+10;x+=i/4*10;i++;
      var p=new BlockPos(x,g+(f=="tall"?2:1),z,0);if(f=="tall"){ba.SetBlock(B("game:planks-oak-ud").Id,p.UpCopy());}else ba.SetBlock(B("game:planks-oak-ud").Id,p.DownCopy());ba.SetBlock(B("owlwood:birdfeeder-"+f+"-full").Id,p);fd.Add((f+"<"+b,p,Sp("owlwood:"+b,x+8.5,g+4,z+.5)));}
    var cp=new BlockPos(c.X+60,g,c.Z-60,0);ba.SetBlock(B("owlwood:birdfeeder-gazebo-full").Id,cp);var hen=SpAny("game:chicken-hen",cp.X+5,g,cp.Z);bool henAte=false;w.RegisterCallback(d=>Try("hentask",()=>{var tk=hen.GetBehavior<EntityBehaviorTaskAI>().TaskManager.AllTasks.OfType<AiTaskSeekFoodAndEat>().First();F(tk,"cooldownUntilTotalHours").SetValue(tk,0d);F(tk,"cooldownUntilMs").SetValue(tk,0L);hen.GetBehavior<EntityBehaviorMultiplyBase>().TotalDaysCooldownUntil=0;L("hen food task ready, multiply="+(hen.GetBehavior<EntityBehaviorMultiply>()!=null)+" suitable="+((IAnimalFoodSource)ba.GetBlockEntity(cp)).IsSuitableFor(hen,null));}),2000);
    int px=c.X+100,pz=c.Z-100;for(int x=-6;x<=6;x++)for(int z=-6;z<=6;z++){var q=new BlockPos(px+x,g-1,pz+z,0);ba.SetBlock(0,q);ba.SetBlock(B("game:water-still-7").Id,q,2);}
    var pond=Track("pond duck",Sp("owlwood:duck",px+.5,g,pz+.5));int onWater=0;var perched=new Dictionary<Tr,int>();var mism=0;
    i=0;foreach(var n in "bluebird redbird finch dove sparrow chickadee hawk crow parrot duck owl snowyowl".Split(' ')){Track("fly "+n,Sp("owlwood:"+n,c.X+92+i%4*9+.5,g+1.2,c.Z+30+i/4*30+.5));i++;}
    double tm=0;var killed=new Dictionary<string,string>();var ate=new Dictionary<string,double>();double[] dsum=new double[4];int[] near=new int[4];int dn=0;
    long lid=0;lid=api.Event.RegisterGameTickListener(dt=>{tm+=dt;foreach(var ve in api.World.LoadedEntities.Values.ToArray())if(ve.Code.Domain=="game"&&ve is EntityAgent&&ve is not EntityPlayer&&ve.GetBehavior<EntityBehaviorControlledPhysics>() is {} ph)for(int q=0;q<2;q++)ph.OnPhysicsTick(1/40f);
      foreach(var t in trs){var p=t.e.Pos.XYZ;double d=p.DistanceTo(t.l);t.path+=d;t.t++;t.max=Math.Max(t.max,p.HorizontalSquareDistanceTo(t.s));t.minY=Math.Min(t.minY,p.Y-g);t.maxY=Math.Max(t.maxY,p.Y-g);if(d<.001){t.still++;t.maxStill=Math.Max(t.still,t.maxStill);}else t.still=0;t.l=p;if(ba.GetBlock(p.AsBlockPos).SideSolid.All)t.inSolid++;}
      {var dp=pond.e.Pos;if(ba.GetBlock(new BlockPos((int)dp.X,g-1,(int)dp.Z,0),2).Id!=0)onWater++;}
      foreach(var t in trs)if(t.n.StartsWith("fly")&&!t.n.Contains("duck")){bool fly=t.e.AnimManager.IsAnimationActive("fly");if(!fly){perched[t]=perched.GetValueOrDefault(t)+1;if(t.still==0)mism++;}else if(t.still>3)mism++;}
      foreach(var h in hunts)if(!h.p.Alive&&!killed.ContainsKey(h.n))killed[h.n]=tm.ToString("0.0")+"s";
      for(int k=0;k<4;k++){double dd=det[k].e.Pos.XYZ.DistanceTo(det[k].c);dsum[k]+=dd;if(dd<8)near[k]++;}dn++;
      for(int k=0;k<3;k++)if(ba.GetBlock(sq[k].e.Pos.XYZ.AddCopy(0,-.1,0).AsBlockPos).Code.Path.Contains("fence"))sqFence[k]++;
      foreach(var f in fd)if(ba.GetBlock(f.p).Code.Path.EndsWith("empty")&&!ate.ContainsKey(f.n))ate[f.n]=tm;
      if(ba.GetBlock(cp).Code.Path.EndsWith("empty"))henAte=true;
      if(tm<60)return;api.Event.UnregisterGameTickListener(lid);
      Try("report",()=>{
        foreach(var h in hunts)T("hunt "+h.n,killed.ContainsKey(h.n),killed.GetValueOrDefault(h.n)+" corpseGone="+(h.p.ShouldDespawn||!api.World.LoadedEntities.ContainsKey(h.p.EntityId))+" corpseY="+(h.p.Pos.Y-g).ToString("0.0"));
        for(int k=0;k<4;k++)L("deter "+det[k].n+" avg dist "+(dsum[k]/dn).ToString("0.0")+" end "+det[k].e.Pos.XYZ.DistanceTo(det[k].c).ToString("0.0")+" time within 8 blocks "+(100*near[k]/dn)+"%");
        for(int k=0;k<3;k++)T("squirrel seeds "+k,sq[k].e.WatchedAttributes.GetInt("collected")==2,"collected "+sq[k].e.WatchedAttributes.GetInt("collected")+" ticks on fence "+sqFence[k]+"/"+dn);
        foreach(var f in fd)T("feeder "+f.n,ate.ContainsKey(f.n)==!(f.n.StartsWith("cabin")||f.n.EndsWith("crow")),ate.TryGetValue(f.n,out var a)?a.ToString("0.0")+"s":"never, bird at "+f.b.Pos.XYZ.DistanceTo(f.p.ToVec3d()).ToString("0.0"));
        T("hen uses feeder",henAte);T("duck stays on water",onWater>dn*.98,onWater+"/"+dn);T("wings match movement",mism<30,"mismatched ticks "+mism+"; perched share "+string.Join(" ",perched.Select(p=>p.Key.n[4..]+":"+(100*p.Value/dn)+"%")));
        foreach(var t in trs)L("track "+t.n+" roam "+Math.Sqrt(t.max).ToString("0.0")+" path "+t.path.ToString("0")+" y "+t.minY.ToString("0.0")+".."+t.maxY.ToString("0.0")+" longest still "+t.maxStill+"/"+t.t+" inSolid "+t.inSolid);
      });Done(1);},50);
  }
  Entity SpAny(string pre,double x,double y,double z){var t=w.EntityTypes.FirstOrDefault(e=>e.Code.ToString()==pre)??w.EntityTypes.FirstOrDefault(e=>e.Code.ToString().StartsWith(pre))??throw new Exception("none "+pre+" have "+string.Join(",",w.EntityTypes.Where(e=>e.Code.Path.StartsWith(pre[5..8])).Select(e=>e.Code.Path)));return Sp(t.Code.ToString(),x,y,z);}
  void Spawn(int cx,int cz,int r){
    var m=typeof(Canopy).GetMethod("TrySpawn",BF);var tally=new Dictionary<string,int>();var flocks=new Dictionary<string,List<int>>();var temps=new Dictionary<string,List<float>>();var under=new Dictionary<string,int>();
    var cur=new List<Entity>();EntityDelegate on=e=>{if(e is Animal)cur.Add(e);};api.Event.OnEntitySpawn+=on;int leaves=0,tries=0,over=0;
    int natural=api.World.LoadedEntities.Values.Count(e=>e.Code.Domain=="owlwood");L("already there from worldgen: "+string.Join(",",api.World.LoadedEntities.Values.Where(e=>e.Code.Domain=="owlwood").GroupBy(e=>e.Code.Path).Select(x=>x.Key+":"+x.Count())));
    int chunks=0,withFlock=0;
    for(int x=cx-r;x<=cx+r;x++)for(int z=cz-r;z<=cz+r;z++){chunks++;int here=0;for(int k=0;k<400;k++){tries++;cur.Clear();var p=new BlockPos(x*32+w.Rand.Next(32),0,z*32+w.Rand.Next(32),0);
        if((bool)m.Invoke(null,new object[]{w,p})){here++;var n=cur[0].Code.Path;(flocks.TryGetValue(n,out var l)?l:flocks[n]=new()).Add(cur.Count);(temps.TryGetValue(n,out var tl)?tl:temps[n]=new()).Add(ba.GetClimateAt(p).Temperature);var ub=ba.GetBlock(cur[0].Pos.AsBlockPos.DownCopy());var key=n+" on "+(ub.Id==0?ba.GetBlock(cur[0].Pos.AsBlockPos.DownCopy(),2).Code.Path:ub.Code.FirstCodePart());under[key]=under.GetValueOrDefault(key)+1;}}
        if(here>0)withFlock++;if(here>1)over++;}
    api.Event.OnEntitySpawn-=on;
    T("chunk limit",over==0&&withFlock>0,"chunks "+chunks+" with flock "+withFlock+" over "+over);
    foreach(var f in flocks)L("flock "+f.Key+" n="+f.Value.Count+" sizes "+f.Value.Min()+"-"+f.Value.Max()+" temp "+temps[f.Key].Min()+".."+temps[f.Key].Max());
    foreach(var u in under)L("perch "+u.Key+" x"+u.Value);
    var mc=ba.GetMapChunk(cx,cz);
  }
}
