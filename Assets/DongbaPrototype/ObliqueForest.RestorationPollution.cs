using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DongbaPrototype { public partial class ObliqueForest {

    // 归家污染层：进场时满地断木 + 天色暗幕 + 乌烟 + 【砍】字幻影，
    // 全部由修复进度（RestorationObjective 的百分比）驱动渐消。
    // 只在 IsRestorationEnding 阶段存在；开场/寻父阶段不创建。
    // 树的倒伏复用组员风暴折断标记（windBroken），不碰 damageCount/Balance。
    [Header("归家污染层")]
    [Tooltip("进场时把还站着的树标记为风暴折断（满地断木；生态分不变）")]
    public bool PollutionFellStandingTrees = true;
    [Tooltip("天色暗幕颜色（暴雨将至的阴沉基调）")]
    public Color PollutionSkyColor = new Color(.30f,.34f,.40f,1f);
    [Tooltip("暗幕峰值浓度（0=不变暗）")]
    [Range(0f,1f)] public float PollutionSkyPeak = .55f;
    [Tooltip("乌烟团数量")]
    [Range(0,16)] public int PollutionSmokeCount = 6;
    [Tooltip("乌烟团峰值透明度")]
    [Range(0f,1f)] public float PollutionSmokePeak = .40f;
    [Tooltip("每几个树桩放一个「砍林」幻影")]
    [Range(1,10)] public int PollutionPhantomSpacing = 3;
    [Tooltip("幻影峰值透明度")]
    [Range(0f,1f)] public float PollutionPhantomPeak = .78f;
    [Tooltip("幻影高度（世界单位，从地面算）")]
    public float PollutionPhantomHeight = 1.15f;
    [Tooltip("幻影字号（世界单位高度）")]
    public float PollutionPhantomSize = 1.05f;
    [Tooltip("撒种幻影停留时长范围（秒，随机取中间值；之后淡出）")]
    public Vector2 PollutionSowHold = new Vector2(5f,10f);
    [Tooltip("撒种幻影淡出时长（秒）")]
    public float PollutionSowFade = 2f;
    [Tooltip("主角光圈内圈半径（世界单位，完全照亮）")]
    public float PollutionSpotlightInner = 3.2f;
    [Tooltip("主角光圈外圈半径（世界单位，完全变暗）")]
    public float PollutionSpotlightOuter = 8f;
    [Tooltip("主角光圈中心离地高度")]
    public float PollutionSpotlightHeight = .8f;
    [Tooltip("主角光圈呼吸幅度（半径相对值，0=不呼吸）")]
    [Range(0f,.08f)] public float PollutionSpotlightFlicker = .02f;
    [Tooltip("幻影光圈内圈半径（世界单位）")]
    public float PollutionPhantomLightInner = .8f;
    [Tooltip("幻影光圈外圈半径（世界单位）")]
    public float PollutionPhantomLightOuter = 2.1f;
    [Tooltip("保护自然的幻影颜色（撒种：深墨色，光圈亮区是纸色，白字会看不见）")]
    public Color PollutionPhantomColor = new Color(.24f,.19f,.14f,1f);
    [Tooltip("破坏自然的幻影颜色（砍林/打猎：紫红）")]
    public Color PollutionHarmPhantomColor = new Color(.62f,.18f,.42f,1f);
    [Tooltip("闪电间隔范围（秒，随机取中间值；x=最短 y=最长）")]
    public Vector2 PollutionLightningInterval = new Vector2(4f,9f);
    [Tooltip("闪电落点照亮区域直径（世界单位）")]
    public float PollutionLightningRadius = 10f;
    [Tooltip("闪电照亮区域峰值亮度")]
    [Range(0f,1f)] public float PollutionLightningBrightness = .55f;
    [Tooltip("闪电光色")]
    public Color PollutionLightningColor = new Color(.85f,.92f,1f,1f);
    [Tooltip("闪电光柱长度（世界单位，从地面到天空）")]
    public float PollutionLightningHeight = 9f;
    [Tooltip("闪电音效 key（Resources/Audio/ForestSfx 中的 clip 名；不存在时静默）")]
    public string PollutionThunderSfx = "thunder";

    // 运行时对象（Begin 创建 / Reset 销毁）
    Image pollutionSky;
    Material pollutionSkyMaterial;
    readonly List<SpriteRenderer> pollutionSmoke = new List<SpriteRenderer>();
    readonly List<PollutionPhantom> pollutionPhantoms = new List<PollutionPhantom>();
    readonly List<Vector3> pollutionSmokeOrigins = new List<Vector3>();
    SpriteRenderer pollutionLightningBolt, pollutionLightningFlash;
    float pollutionPhase;
    float pollutionLightningTimer, pollutionLightningAge = -1f;
    int pollutionLightningIndex, pollutionSowIndex;
    Vector3 pollutionLightningPoint;

    // 归家修复阶段的锁玩家评论：放下斧头后的独白 + 首次补种/喂养/闪电后的评价（各播一次）
    bool restorationMonologueSpoken, restorationFirstTreeSpoken, restorationFirstFeedSpoken, restorationFirstLightningSpoken;
    float restorationCommentAt = -1f;
    string[] restorationCommentLines;

    class PollutionPhantom{
        public SpriteRenderer image;
        public float lifetime; // >0 = 限时幻影（撒种）：停留+淡出总秒数；<=0 = 跟随修复进度淡出
        public float hold;     // 限时幻影的停留秒数
        public float age;
        public bool harmful;   // 破坏自然（砍林/打猎）→ 紫红色；保护自然（撒种）→ 正常色
        public Being tree;     // 砍林幻影关联的树（补种时移除同位置的砍林幻影）
    }

    const int k_MaxPhantomLights = 16;
    readonly Vector4[] pollutionLightBuffer = new Vector4[k_MaxPhantomLights];
    readonly float[] pollutionLightDistance = new float[k_MaxPhantomLights];

    static readonly int k_spotCenterID = Shader.PropertyToID("_MaskCenter");
    static readonly int k_spotRadiusID = Shader.PropertyToID("_MaskRadius");
    static readonly int k_spotInnerID = Shader.PropertyToID("_InnerRadius");
    static readonly int k_spotCanvasSizeID = Shader.PropertyToID("_CanvasSize");
    static readonly int k_spotExtraLightsID = Shader.PropertyToID("_ExtraLights");

    static Sprite pollutionSmokeSpriteCache, pollutionCutSpriteCache, pollutionHuntSpriteCache, pollutionSowSpriteCache, pollutionPlaceholderSpriteCache, pollutionGlowSpriteCache, pollutionLightningSpriteCache;

    // 修复进度 0..1（与 RestorationObjective 屏幕百分比同一条曲线）；污染浓度 = 1 - 进度
    float PollutionSeverity => Mathf.Clamp01(1f - Mathf.InverseLerp(restorationStartingBalance, FlourishThreshold, Balance));

    // Snapshot of the scroll actually opened in this journey, separate from lifetime collection.
    internal int ShownToShu {get;set;}
    readonly Sprite[] homeSigns=new Sprite[5];
    bool Witnessed(MemoryScroll.Sign sign)=>(ShownToShu&(1<<(int)sign))!=0;

    void RecallSign(int i,Vector3 point,float hold){
        if(homeSigns[i]==null){
            var texture=MemoryScroll.LoadInk(i);
            if(texture==null)return;
            homeSigns[i]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
        }
        var sprite=homeSigns[i];
        SpawnPollutionPhantom(point,900+i,sprite,hold,1.3f,false,null);
        var echo=pollutionPhantoms[pollutionPhantoms.Count-1];
        echo.image.flipX=false; // Preserve the reading direction of the dictionary crop.
        echo.image.transform.localScale=Vector3.one*(1.42f/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));
        echo.image.gameObject.name="Journey memory "+(MemoryScroll.Sign)i;
    }
    void ReleaseHomeSigns(){
        for(int i=0;i<homeSigns.Length;i++){
            if(homeSigns[i]==null)continue;
            Destroy(homeSigns[i].texture);
            Destroy(homeSigns[i]);
            homeSigns[i]=null;
        }
    }
    string[] RecallJourneyAtHearth(){
        if(ShownToShu==0)return RestorationAxeMonologueLines;
        int count=0;
        for(int i=0;i<5;i++)if((ShownToShu&(1<<i))!=0)count++;
        int index=0;
        for(int i=0;i<5;i++){
            if((ShownToShu&(1<<i))==0)continue;
            float x=index++-(count-1)*.5f;
            RecallSign(i,Feet+Vector3.right*(x*1.82f)+Vector3.up*(5.7f-.17f*x*x),4f+.22f*index);
        }
        var lines=(string[])RestorationAxeMonologueLines.Clone();
        lines[1]="Gaolequ: Now I see what Shu meant when he asked about the fallen trees.";
        return lines;
    }

    void BeginRestorationPollution(){
        ResetRestorationPollution();

        // 1. 满地断木：只打标记（渲染循环自动切断口树桩图），不计 damageCount
        if(PollutionFellStandingTrees){
            foreach(var tree in plants){
                if(tree.editBusy||!tree.tree||tree.health<=0)continue;
                tree.health=0;tree.windBroken=true;tree.fall=1;tree.shake=0;
                if(tree.leafImages!=null)foreach(var image in tree.leafImages)image.enabled=false;
            }
        }

        // 2. 天色暗幕：全屏 UI，压在最底层（不遮字幕/提示）；聚光 shader 在玩家/幻影处挖亮圈
        if(forestCanvas!=null){
            pollutionSky=StoryOverlay("Restoration pollution sky",forestCanvas.transform,Color.clear);
            pollutionSky.transform.SetAsFirstSibling();
            var shader=Resources.Load<Shader>("RestorationSpotlight");
            if(shader!=null){
                pollutionSkyMaterial=new Material(shader);
                pollutionSky.material=pollutionSkyMaterial;
            }
        }

        // 3. 乌烟团：世界物体，散布林地上空，缓慢漂动
        for(int i=0;i<PollutionSmokeCount;i++){
            var root=new GameObject("Restoration smoke drift "+i).transform;
            var image=root.gameObject.AddComponent<SpriteRenderer>();
            image.sprite=PollutionSmokeSprite();image.color=Color.clear;
            var upright=root.gameObject.AddComponent<XRUprightBillboard>();upright.Initialize(this,cam,billboard);
            float scatterX=FlowerScatter(700+i*17,41);
            float scatterZ=FlowerScatter(701+i*17,43);
            var origin=new Vector3(
                Mathf.Lerp(-ForestHalfWidth+4,ForestHalfWidth-4,scatterX),
                Mathf.Lerp(2.6f,4.8f,FlowerScatter(702+i*17,47)),
                Mathf.Lerp(-ForestHalfDepth+4,ForestHalfDepth-4,scatterZ));
            pollutionSmokeOrigins.Add(origin);
            float worldSize=Mathf.Lerp(3.2f,5.4f,FlowerScatter(703+i*17,53));
            root.localScale=Vector3.one*(worldSize/PollutionSmokeSprite().bounds.size.y);
            root.SetPositionAndRotation(origin,billboard);
            image.sortingOrder=DepthOrder(origin.z)+6;
            root.gameObject.SetActive(true);
            pollutionSmoke.Add(image);
        }

        // 4. 幻影：被砍的树桩用「砍林」字，被猎杀的动物用「打猎」字
        var stumps=new List<Being>();
        foreach(var tree in plants)if(tree.tree&&tree.health<=0)stumps.Add(tree);
        stumps.Sort((a,b)=>a.home.x.CompareTo(b.home.x));
        pollutionPhase=0;
        var cutSprite=PollutionGlyphSprite("cut_forest_glyph",ref pollutionCutSpriteCache);
        var huntSprite=PollutionGlyphSprite("hunt_glyph",ref pollutionHuntSpriteCache);
        for(int i=0;i<stumps.Count;i+=PollutionPhantomSpacing)SpawnPollutionPhantom(stumps[i].home+Vector3.right*.6f+Vector3.up*PollutionPhantomHeight,i,cutSprite,-1f,0f,true,stumps[i]);
        int animalIndex=0;
        foreach(var animal in animals)if(animal.health<=0){SpawnPollutionPhantom(animal.root.position+Vector3.right*.6f+Vector3.up*PollutionPhantomHeight,900+animalIndex*13,huntSprite,-1f,0f,true,null);animalIndex++;}

        // 5. 闪电：光柱 + 落点亮斑（初始隐藏，间隔触发；排序在暗幕之上、字幕之下）
        {
            var boltRoot=new GameObject("Restoration lightning bolt").transform;
            pollutionLightningBolt=boltRoot.gameObject.AddComponent<SpriteRenderer>();
            pollutionLightningBolt.sprite=PollutionLightningSprite();pollutionLightningBolt.color=Color.clear;
            var boltUpright=boltRoot.gameObject.AddComponent<XRUprightBillboard>();boltUpright.Initialize(this,cam,billboard);
            boltRoot.localScale=Vector3.one*(PollutionLightningHeight/PollutionLightningSprite().bounds.size.y);
            boltRoot.SetPositionAndRotation(Vector3.zero,billboard);
            pollutionLightningBolt.sortingOrder=30006;
            boltRoot.gameObject.SetActive(false);

            var flashRoot=new GameObject("Restoration lightning flash").transform;
            pollutionLightningFlash=flashRoot.gameObject.AddComponent<SpriteRenderer>();
            pollutionLightningFlash.sprite=PollutionGlowSprite();pollutionLightningFlash.color=Color.clear;
            var flashUpright=flashRoot.gameObject.AddComponent<XRUprightBillboard>();flashUpright.Initialize(this,cam,billboard);
            flashRoot.localScale=Vector3.one*(PollutionLightningRadius/PollutionGlowSprite().bounds.size.y);
            flashRoot.SetPositionAndRotation(Vector3.zero,billboard);
            pollutionLightningFlash.sortingOrder=30005;
            flashRoot.gameObject.SetActive(false);
        }
        pollutionLightningTimer=1.2f+FlowerScatter(17,151)*1.5f;

        TickRestorationPollution(0);
    }

    void SpawnPollutionPhantom(Vector3 position,int seed,Sprite sprite,float hold,float fade,bool harmful,Being tree){
        if(sprite==null)sprite=PollutionPlaceholderSprite();
        var root=new GameObject("Restoration phantom glyph "+seed).transform;
        var image=root.gameObject.AddComponent<SpriteRenderer>();
        image.sprite=sprite;image.color=Color.clear;
        var upright=root.gameObject.AddComponent<XRUprightBillboard>();upright.Initialize(this,cam,billboard);
        root.SetPositionAndRotation(position,billboard);
        root.localScale=Vector3.one*(PollutionPhantomSize/sprite.bounds.size.y);
        image.sortingOrder=DepthOrder(position.z)+8;
        // 原素材都朝右，幻影在实体右上方 → 水平镜像，让它朝向实体
        image.flipX=true;
        root.gameObject.SetActive(true);
        var phantom=new PollutionPhantom();
        phantom.image=image;
        phantom.lifetime=hold+fade;
        phantom.hold=hold;
        phantom.harmful=harmful;
        phantom.tree=tree;
        pollutionPhantoms.Add(phantom);
    }

    // 排一条锁玩家的评论（延迟 delay 秒后由 UpdateRestorationEnding 播；一次只排一条）
    void QueueRestorationComment(string[] lines,float delay){
        restorationCommentLines=lines;restorationCommentAt=clock+delay;
    }

    // 归家修复阶段首次喂养动物后：播一次评价
    void OnRestorationFed(){
        if(restorationFirstFeedSpoken||!IsRestorationEnding||journeyStage!=JourneyStage.RestorationPlay)return;
        restorationFirstFeedSpoken=true;
        if(Witnessed(MemoryScroll.Sign.Divide)){
            RecallSign((int)MemoryScroll.Sign.Divide,Feet+Vector3.left*1.3f+Vector3.up*1.8f,2.8f);
            QueueRestorationComment(new[]{"Gaolequ: Half for you. I saved the other half for your little ones."},.85f);
        }else QueueRestorationComment(RestorationFirstFeedLines,.85f);
    }

    // 归家补种后：移除同位置的「砍林」幻影，并在树旁留下一枚「撒种」幻影（停留数秒后渐渐消失）
    void OnRestorationReplanted(Being tree){
        if(!restorationFirstTreeSpoken&&IsRestorationEnding&&journeyStage==JourneyStage.RestorationPlay){
            restorationFirstTreeSpoken=true;
            if(Witnessed(MemoryScroll.Sign.Pick)){
                RecallSign((int)MemoryScroll.Sign.Pick,tree.home+Vector3.left*.86f+Vector3.up*PollutionPhantomHeight,2.8f);
                QueueRestorationComment(new[]{"Gaolequ: I used to pick these up for the squirrel. This one stays in the ground.",RestorationFirstTreeLines[1]},.85f);
            }else QueueRestorationComment(RestorationFirstTreeLines,.85f);
        }
        if(pollutionSky==null&&pollutionPhantoms.Count==0)return;
        for(int i=pollutionPhantoms.Count-1;i>=0;i--){
            var phantom=pollutionPhantoms[i];
            if(phantom.tree!=tree)continue;
            if(phantom.image!=null)Destroy(phantom.image.gameObject);
            pollutionPhantoms.RemoveAt(i);
        }
        pollutionSowIndex++;
        float hold=Mathf.Lerp(PollutionSowHold.x,PollutionSowHold.y,FlowerScatter(pollutionSowIndex,401));
        var sprite=PollutionGlyphSprite("sow_glyph",ref pollutionSowSpriteCache);
        SpawnPollutionPhantom(tree.home+Vector3.right*.6f+Vector3.up*PollutionPhantomHeight,700+pollutionSowIndex*11,sprite,hold,PollutionSowFade,false,tree);
    }

    // 每帧驱动：挂在 UpdateRestorationEnding 开头，归家全阶段生效
    void TickRestorationPollution(float dt){
        float severity=PollutionSeverity;
        pollutionPhase+=dt;

        // 闪电推进（先算强度：暗幕在闪电瞬间会整体变亮）
        // 闪电只在父亲剧情结束、允许自由活动后（RestorationPlay）才开始计时
        bool lightningAllowed=journeyStage==JourneyStage.RestorationPlay&&!ManualStoryDialogueActive&&narrativeBeat==NarrativeBeat.None;
        float lightningIntensity=0f;
        if(severity<=0f||!lightningAllowed){
            HidePollutionLightning();
            pollutionLightningAge=-1f;
        }else if(PollutionLightningInterval.y>0f){
            if(pollutionLightningAge<0f){
                pollutionLightningTimer-=dt;
                if(pollutionLightningTimer<=0f)BeginPollutionLightning();
            }
            if(pollutionLightningAge>=0f){
                pollutionLightningAge+=dt;
                lightningIntensity=PollutionLightningIntensity(pollutionLightningAge);
                if(pollutionLightningAge>=.5f){
                    pollutionLightningAge=-1f;
                    lightningIntensity=0f;
                    pollutionLightningIndex++;
                    pollutionLightningTimer=Mathf.Lerp(PollutionLightningInterval.x,PollutionLightningInterval.y,FlowerScatter(pollutionLightningIndex,163));
                }
            }
        }

        // 暗幕：随修复进度放晴；闪电瞬间整体提亮
        if(pollutionSky!=null){
            var color=PollutionSkyColor;
            color.a=PollutionSkyPeak*severity*(1f-.55f*lightningIntensity);
            pollutionSky.color=color;
        }
        TickPollutionSpotlight();

        // 乌烟：透明度随进度变稀 + 原地缓慢漂动
        for(int i=0;i<pollutionSmoke.Count;i++){
            var image=pollutionSmoke[i];if(!image.gameObject.activeSelf)continue;
            float drift=Mathf.Sin(pollutionPhase*.35f+FlowerScatter(704+i*17,59)*6.28f);
            image.transform.position=pollutionSmokeOrigins[i]+Vector3.right*(drift*.55f);
            var color=image.color;color.a=PollutionSmokePeak*severity;
            image.color=color;
            if(severity<=0f)image.gameObject.SetActive(false);
        }

        // 幻影：砍林/打猎随修复进度淡出；撒种停留数秒后淡出（都带轻微呼吸）
        float breathe=1f+Mathf.Sin(pollutionPhase*1.3f)*.12f;
        for(int i=0;i<pollutionPhantoms.Count;i++){
            var phantom=pollutionPhantoms[i];
            var image=phantom.image;
            if(image==null||!image.gameObject.activeSelf)continue;
            float alpha;
            if(phantom.lifetime>0f){
                phantom.age+=dt;
                if(phantom.age>=phantom.lifetime){image.gameObject.SetActive(false);continue;}
                float fadeSeconds=Mathf.Max(.001f,phantom.lifetime-phantom.hold);
                float fade=Mathf.Clamp01((phantom.lifetime-phantom.age)/fadeSeconds);
                alpha=PollutionPhantomPeak*fade;
            }else{
                if(severity<=0f){image.gameObject.SetActive(false);continue;}
                alpha=PollutionPhantomPeak*severity;
            }
            var phantomColor=phantom.harmful?PollutionHarmPhantomColor:PollutionPhantomColor;
            image.color=new Color(phantomColor.r,phantomColor.g,phantomColor.b,Mathf.Clamp01(alpha*phantomColor.a*breathe));
        }

        // 闪电表现：光柱 + 落点亮斑（排序在暗幕之上）
        bool visible=lightningIntensity>0f;
        if(pollutionLightningBolt!=null&&pollutionLightningBolt.gameObject.activeSelf!=visible)pollutionLightningBolt.gameObject.SetActive(visible);
        if(pollutionLightningFlash!=null&&pollutionLightningFlash.gameObject.activeSelf!=visible)pollutionLightningFlash.gameObject.SetActive(visible);
        if(visible){
            if(pollutionLightningBolt!=null){
                pollutionLightningBolt.color=new Color(PollutionLightningColor.r,PollutionLightningColor.g,PollutionLightningColor.b,Mathf.Clamp01(lightningIntensity*severity));
                pollutionLightningBolt.transform.position=pollutionLightningPoint+Vector3.up*(PollutionLightningHeight*.5f);
            }
            if(pollutionLightningFlash!=null){
                pollutionLightningFlash.color=new Color(PollutionLightningColor.r,PollutionLightningColor.g,PollutionLightningColor.b,PollutionLightningBrightness*lightningIntensity*severity);
                pollutionLightningFlash.transform.position=pollutionLightningPoint+Vector3.up*.8f;
            }
        }
    }

    // 聚光遮罩驱动：玩家亮圈 + 最近的若干幻影小亮圈（世界单位 → 屏幕像素）
    void TickPollutionSpotlight(){
        if(pollutionSkyMaterial==null||cam==null)return;
        float pixelsPerWorld=1f;
        if(cam.orthographic)pixelsPerWorld=Screen.height/(cam.orthographicSize*2f);
        else{
            float distance=Vector3.Distance(cam.transform.position,Feet);
            pixelsPerWorld=Screen.height/(2f*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Max(distance,.1f));
        }
        float flick=1f+Mathf.Sin(pollutionPhase*2.1f)*PollutionSpotlightFlicker;
        Vector3 screen=cam.WorldToScreenPoint(Feet+Vector3.up*PollutionSpotlightHeight);
        pollutionSkyMaterial.SetVector(k_spotCenterID,new Vector4(screen.x-Screen.width*.5f,screen.y-Screen.height*.5f,0f,0f));
        pollutionSkyMaterial.SetVector(k_spotRadiusID,new Vector4(PollutionSpotlightOuter*pixelsPerWorld*flick,PollutionSpotlightOuter*pixelsPerWorld*flick,0f,0f));
        pollutionSkyMaterial.SetVector(k_spotInnerID,new Vector4(PollutionSpotlightInner*pixelsPerWorld*flick,PollutionSpotlightInner*pixelsPerWorld*flick,0f,0f));
        pollutionSkyMaterial.SetVector(k_spotCanvasSizeID,new Vector4(Screen.width,Screen.height,0f,0f));

        // 收集离玩家最近的幻影作为附加光圈
        for(int i=0;i<k_MaxPhantomLights;i++)pollutionLightBuffer[i]=Vector4.zero;
        int count=0;
        float innerPx=PollutionPhantomLightInner*pixelsPerWorld;
        float outerPx=PollutionPhantomLightOuter*pixelsPerWorld;
        for(int i=0;i<pollutionPhantoms.Count;i++){
            var phantom=pollutionPhantoms[i];
            var image=phantom.image;
            if(image==null||!image.gameObject.activeSelf)continue;
            Vector3 sp=cam.WorldToScreenPoint(image.transform.position);
            if(sp.z<=0f)continue;
            float distance=Vector3.SqrMagnitude(image.transform.position-Feet);
            Vector4 light=new Vector4(sp.x-Screen.width*.5f,sp.y-Screen.height*.5f,innerPx,outerPx);
            if(count<k_MaxPhantomLights){
                pollutionLightBuffer[count]=light;pollutionLightDistance[count]=distance;count++;
            }else{
                int far=0;
                for(int j=1;j<k_MaxPhantomLights;j++)if(pollutionLightDistance[j]>pollutionLightDistance[far])far=j;
                if(distance<pollutionLightDistance[far]){
                    pollutionLightBuffer[far]=light;pollutionLightDistance[far]=distance;
                }
            }
        }
        pollutionSkyMaterial.SetVectorArray(k_spotExtraLightsID,pollutionLightBuffer);
    }

    void BeginPollutionLightning(){
        pollutionLightningAge=0f;
        pollutionLightningIndex++;
        float ox=(FlowerScatter(pollutionLightningIndex,131)-.5f)*12f;
        float oz=(FlowerScatter(pollutionLightningIndex,137)-.5f)*8f;
        Vector3 point=Feet+new Vector3(ox,0f,oz);
        point.x=Mathf.Clamp(point.x,-ForestHalfWidth+2f,ForestHalfWidth-2f);
        point.z=Mathf.Clamp(point.z,-ForestHalfDepth+2f,ForestHalfDepth-2f);
        pollutionLightningPoint=point;
        if(!string.IsNullOrEmpty(PollutionThunderSfx))PlayForestSfx(PollutionThunderSfx,point,1f);
        if(!restorationFirstLightningSpoken){
            restorationFirstLightningSpoken=true;
            QueueRestorationComment(RestorationFirstLightningLines,.7f);
        }
    }

    void HidePollutionLightning(){
        if(pollutionLightningBolt!=null&&pollutionLightningBolt.gameObject.activeSelf)pollutionLightningBolt.gameObject.SetActive(false);
        if(pollutionLightningFlash!=null&&pollutionLightningFlash.gameObject.activeSelf)pollutionLightningFlash.gameObject.SetActive(false);
    }

    // 闪电强度曲线：快起 → 第一闪 → 短暗 → 第二闪 → 衰减（总长 0.5 秒）
    static float PollutionLightningIntensity(float age){
        if(age<.06f)return age/.06f;
        if(age<.12f)return 1f;
        if(age<.17f)return .35f;
        if(age<.22f)return .9f;
        return Mathf.Clamp01(1f-(age-.22f)/.28f);
    }

    // 归家重置/重开时销毁全部运行时对象（树由 RestartRun 全量复活，无需处理）
    void ResetRestorationPollution(){
        if(pollutionSky!=null){Destroy(pollutionSky.gameObject);pollutionSky=null;}
        if(pollutionSkyMaterial!=null){Destroy(pollutionSkyMaterial);pollutionSkyMaterial=null;}
        foreach(var image in pollutionSmoke)if(image!=null)Destroy(image.gameObject);
        pollutionSmoke.Clear();pollutionSmokeOrigins.Clear();
        foreach(var phantom in pollutionPhantoms)if(phantom.image!=null)Destroy(phantom.image.gameObject);
        pollutionPhantoms.Clear();
        ReleaseHomeSigns();
        if(pollutionLightningBolt!=null){Destroy(pollutionLightningBolt.gameObject);pollutionLightningBolt=null;}
        if(pollutionLightningFlash!=null){Destroy(pollutionLightningFlash.gameObject);pollutionLightningFlash=null;}
        for(int i=0;i<k_MaxPhantomLights;i++)pollutionLightBuffer[i]=Vector4.zero;
        pollutionPhase=0;pollutionLightningTimer=0f;pollutionLightningAge=-1f;pollutionLightningIndex=0;pollutionSowIndex=0;
        restorationMonologueSpoken=restorationFirstTreeSpoken=restorationFirstFeedSpoken=restorationFirstLightningSpoken=false;
        restorationCommentAt=-1f;restorationCommentLines=null;
    }

    // 程序化烟团贴图：64x64 径向 alpha 渐变（中心 0.5 → 边缘 0）
    static Sprite PollutionSmokeSprite(){
        if(pollutionSmokeSpriteCache!=null)return pollutionSmokeSpriteCache;
        const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=(x-size*.5f)/(size*.5f),dy=(y-size*.5f)/(size*.5f);
            float distance=Mathf.Sqrt(dx*dx+dy*dy);
            float alpha=Mathf.Clamp01((1f-distance)*1.15f)*.5f;
            alpha*=alpha;
            pixels[y*size+x]=new Color32(255,255,255,(byte)(alpha*255));
        }
        texture.SetPixels32(pixels);texture.Apply();
        pollutionSmokeSpriteCache=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),64);
        return pollutionSmokeSpriteCache;
    }

    // 从 ApprovedArt 加载字符贴图（cut_forest_glyph / hunt_glyph / sow_glyph）；缺失时回退占位图
    static Sprite PollutionGlyphSprite(string resourceName,ref Sprite cache){
        if(cache!=null)return cache;
        var texture=Resources.Load<Texture2D>("ApprovedArt/"+resourceName);
        if(texture==null)return null;
        cache=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100f);
        return cache;
    }

    // 程序化幻影占位：64x64 白色斜十字刀痕（正式美术缺失时兜底）
    static Sprite PollutionPlaceholderSprite(){
        if(pollutionPlaceholderSpriteCache!=null)return pollutionPlaceholderSpriteCache;
        const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            // 两条对角粗线，各 6 像素宽，交叉成 X 形刀痕
            float d1=Mathf.Abs(x-y),d2=Mathf.Abs((size-1-x)-y);
            bool mark=d1<6f||d2<6f;
            pixels[y*size+x]=mark?new Color32(255,255,255,255):new Color32(0,0,0,0);
        }
        texture.SetPixels32(pixels);texture.Apply();
        pollutionPlaceholderSpriteCache=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),64);
        return pollutionPlaceholderSpriteCache;
    }

    // 程序化柔光贴图：64x64 径向 alpha 渐变（中心亮 → 边缘平滑衰减），光圈/亮斑共用
    static Sprite PollutionGlowSprite(){
        if(pollutionGlowSpriteCache!=null)return pollutionGlowSpriteCache;
        const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=(x-size*.5f)/(size*.5f),dy=(y-size*.5f)/(size*.5f);
            float d=Mathf.Clamp01(Mathf.Sqrt(dx*dx+dy*dy));
            float alpha=Mathf.Pow(1f-d,2.2f);
            pixels[y*size+x]=new Color32(255,255,255,(byte)(alpha*255));
        }
        texture.SetPixels32(pixels);texture.Apply();
        pollutionGlowSpriteCache=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),64);
        return pollutionGlowSpriteCache;
    }

    // 程序化闪电贴图：96x512 锯齿主干 + 分叉，柔边发光
    static Sprite PollutionLightningSprite(){
        if(pollutionLightningSpriteCache!=null)return pollutionLightningSpriteCache;
        const int w=96,h=512;
        var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var alpha=new float[w*h];

        // 主干：自上而下 14 个折点连成锯齿
        var main=new Vector2[14];
        for(int i=0;i<main.Length;i++){
            float t=i/(float)(main.Length-1);
            float sway=(FlowerScatter(i+3,307)-.5f)*w*.62f;
            main[i]=new Vector2(Mathf.Clamp(w*.5f+sway,w*.16f,w*.84f),Mathf.Lerp(h-1,0,t));
        }
        for(int i=0;i<main.Length-1;i++)DrawLightningSegment(alpha,w,h,main[i],main[i+1],1.9f,10f,.55f);

        // 两条分叉细支
        for(int b=0;b<2;b++){
            var prev=main[3+b*4];
            float dir=(FlowerScatter(b+11,313)-.5f)*2f;
            if(Mathf.Abs(dir)<.35f)dir=dir>=0f?.6f:-.6f;
            for(int k=0;k<5;k++){
                float len=Mathf.Lerp(38f,20f,k/4f);
                var next=prev+new Vector2(dir*len*(.7f+.5f*FlowerScatter(b*7+k+21,317)),-len);
                next.x=Mathf.Clamp(next.x,4f,w-5f);next.y=Mathf.Clamp(next.y,2f,h-3f);
                DrawLightningSegment(alpha,w,h,prev,next,1.2f,6.5f,.38f);
                prev=next;
                dir+=(FlowerScatter(b*7+k+41,331)-.5f)*.8f;
            }
        }

        var pixels=new Color32[w*h];
        for(int i=0;i<pixels.Length;i++){
            byte a=(byte)(Mathf.Clamp01(alpha[i])*255f);
            pixels[i]=new Color32(255,255,255,a);
        }
        texture.SetPixels32(pixels);texture.Apply();
        pollutionLightningSpriteCache=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),64);
        return pollutionLightningSpriteCache;
    }

    // 在一张 alpha 累积缓冲上画一条发光线段：亮芯 + 柔光晕
    static void DrawLightningSegment(float[] alpha,int w,int h,Vector2 a,Vector2 b,float coreRadius,float glowRadius,float glowStrength){
        int minX=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-glowRadius-1f));
        int maxX=Mathf.Min(w-1,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+glowRadius+1f));
        int minY=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-glowRadius-1f));
        int maxY=Mathf.Min(h-1,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+glowRadius+1f));
        float vx=b.x-a.x,vy=b.y-a.y;
        float len2=Mathf.Max(vx*vx+vy*vy,.0001f);
        for(int y=minY;y<=maxY;y++){
            for(int x=minX;x<=maxX;x++){
                float wx=x-a.x,wy=y-a.y;
                float t=Mathf.Clamp01((wx*vx+wy*vy)/len2);
                float dx=x-(a.x+vx*t),dy=y-(a.y+vy*t);
                float d=Mathf.Sqrt(dx*dx+dy*dy);
                float core=Mathf.Clamp01(1f-(d-coreRadius)/1.4f);
                float glow=Mathf.Pow(Mathf.Clamp01(1f-d/glowRadius),2f)*glowStrength;
                float value=Mathf.Clamp01(core+glow);
                int idx=y*w+x;
                if(value>alpha[idx])alpha[idx]=value;
            }
        }
    }
}}
