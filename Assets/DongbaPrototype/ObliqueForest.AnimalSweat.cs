using System.Collections.Generic;
using UnityEngine;

namespace DongbaPrototype { public partial class ObliqueForest {
    // 动物逃跑时的卡通流汗：从动物头顶朝侧上方先后弹出两滴汗（dongba_yu 贴图），
    // 抛物线下落后淡出。用对象池 SpriteRenderer 实现，不依赖粒子系统材质。
    [Header("动物逃跑流汗")]
    [Tooltip("是否开启动物逃跑时的卡通流汗效果")]
    public bool AnimalSweatEnabled = true;
    [Tooltip("汗滴贴图在 Resources/ApprovedArt 中的名称（默认 dongba_yu）")]
    public string AnimalSweatTexture = "dongba_yu";
    [Tooltip("每滴汗的高度相对动物高度的比例")]
    [Range(.12f, .6f)] public float AnimalSweatSize = .34f;
    [Tooltip("两滴汗之间的间隔（秒，不同时出现）")]
    [Range(.08f, .6f)] public float AnimalSweatInterval = .22f;
    [Tooltip("每滴汗从弹出到消失的时长（秒）")]
    [Range(.3f, 1.2f)] public float AnimalSweatDuration = .6f;
    [Tooltip("汗滴向上初速度（世界单位/秒）")]
    public float AnimalSweatRiseSpeed = 1.75f;
    [Tooltip("汗滴向侧方初速度（世界单位/秒）")]
    public float AnimalSweatSideSpeed = 1.05f;
    [Tooltip("汗滴下落重力（世界单位/秒²）")]
    public float AnimalSweatGravity = 5.2f;
    [Tooltip("汗滴颜色（alpha 同时控制峰值不透明度）")]
    public Color AnimalSweatColor = new Color(1f, 1f, 1f, .95f);
    [Tooltip("同时存在的汗滴对象上限（对象池大小）")]
    [Range(4, 32)] public int AnimalSweatPoolSize = 16;

    sealed class AnimalSweatDrop {
        public Transform root;
        public SpriteRenderer image;
        public Vector3 velocity;
        public float age, size, tilt, spin;
    }

    sealed class AnimalSweatState {
        public bool wasFleeing;
        public int pendingDrops;
        public float nextDropAt, side;
    }

    readonly Dictionary<Being, AnimalSweatState> animalSweatStates = new Dictionary<Being, AnimalSweatState>();
    readonly List<AnimalSweatDrop> animalSweatDrops = new List<AnimalSweatDrop>();
    Sprite animalSweatSprite;
    bool animalSweatReady;

    void SetupAnimalSweat(){
        if(animalSweatReady)return;
        var texture=Resources.Load<Texture2D>("ApprovedArt/"+AnimalSweatTexture);
        if(texture==null)return;
        animalSweatSprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100f);
        int count=Mathf.Clamp(AnimalSweatPoolSize,4,32);
        for(int i=0;i<count;i++){
            var root=new GameObject("Animal sweat drop "+i).transform;
            var image=root.gameObject.AddComponent<SpriteRenderer>();
            image.sprite=animalSweatSprite;image.color=Color.clear;
            var upright=root.gameObject.AddComponent<XRUprightBillboard>();upright.Initialize(this,cam,billboard);
            root.gameObject.SetActive(false);
            animalSweatDrops.Add(new AnimalSweatDrop{root=root,image=image});
        }
        animalSweatReady=true;
    }

    void ResetAnimalSweat(){
        animalSweatStates.Clear();
        foreach(var drop in animalSweatDrops)if(drop.root!=null)drop.root.gameObject.SetActive(false);
    }

    void UpdateAnimalSweat(float dt){
        if(!AnimalSweatEnabled){
            if(animalSweatStates.Count>0)ResetAnimalSweat();
            return;
        }
        if(!animalSweatReady)SetupAnimalSweat();
        if(!animalSweatReady)return;

        // 1. 检测逃跑开始/结束：开始时安排两滴汗，间隔由 nextDropAt 控制
        foreach(var b in animals){
            if(b==null)continue;
            bool fleeing=b.root!=null&&b.health>0&&b.fleeing&&!b.angry&&b.migrationState!=2&&b.root.gameObject.activeInHierarchy;
            animalSweatStates.TryGetValue(b,out var state);
            if(fleeing){
                if(state==null){
                    state=new AnimalSweatState{wasFleeing=true,pendingDrops=2,nextDropAt=clock,side=b.renderer.flipX?-1f:1f};
                    animalSweatStates.Add(b,state);
                }else if(!state.wasFleeing){
                    state.wasFleeing=true;state.pendingDrops=2;state.nextDropAt=clock;state.side=b.renderer.flipX?-1f:1f;
                }
            }else if(state!=null){
                state.wasFleeing=false;state.pendingDrops=0;
            }
        }

        // 2. 到点弹出一滴汗；第二滴在第一滴之后 AnimalSweatInterval 秒才出现
        foreach(var pair in animalSweatStates){
            var b=pair.Key;var state=pair.Value;
            if(!state.wasFleeing||state.pendingDrops<=0||clock<state.nextDropAt)continue;
            if(SpawnAnimalSweatDrop(b,state,2-state.pendingDrops)){
                state.pendingDrops--;
                if(state.pendingDrops>0)state.nextDropAt=clock+AnimalSweatInterval;
            }else state.nextDropAt=clock+.05f; // 对象池暂时用完时稍后重试
        }

        // 3. 更新已经飞出的汗滴
        for(int i=0;i<animalSweatDrops.Count;i++)UpdateAnimalSweatDrop(animalSweatDrops[i],dt);
    }

    bool SpawnAnimalSweatDrop(Being b,AnimalSweatState state,int index){
        AnimalSweatDrop drop=null;
        for(int i=0;i<animalSweatDrops.Count;i++)if(!animalSweatDrops[i].root.gameObject.activeSelf){drop=animalSweatDrops[i];break;}
        if(drop==null||b.renderer==null||b.renderer.sprite==null)return false;
        var bounds=b.renderer.bounds;
        float animalHeight=Mathf.Max(.2f,bounds.size.y);
        float dropHeight=Mathf.Clamp(animalHeight*AnimalSweatSize,.11f,.42f);
        float side=state.side;
        // 从头顶偏侧一点的位置冒出；第二滴略高、略偏外，避免两滴完全重叠
        Vector3 origin=new Vector3(
            bounds.center.x+side*bounds.extents.x*.30f,
            bounds.max.y-bounds.size.y*(index==0?.10f:.02f),
            b.root.position.z);
        drop.age=0f;
        drop.size=dropHeight/Mathf.Max(.001f,animalSweatSprite.bounds.size.y);
        drop.velocity=new Vector3(side*AnimalSweatSideSpeed*(index==0?.85f:1.12f),AnimalSweatRiseSpeed*(index==0?1f:1.14f),0f);
        drop.tilt=side*(index==0?-8f:14f);
        drop.spin=side*(index==0?42f:-56f);
        drop.root.SetPositionAndRotation(origin,billboard);
        drop.root.localScale=Vector3.zero;
        drop.image.sortingOrder=DepthOrder(b.root.position.z)+2;
        var color=AnimalSweatColor;color.a=0f;drop.image.color=color;
        drop.root.gameObject.SetActive(true);
        return true;
    }

    void UpdateAnimalSweatDrop(AnimalSweatDrop drop,float dt){
        if(!drop.root.gameObject.activeSelf)return;
        drop.age+=dt;
        float duration=Mathf.Max(.1f,AnimalSweatDuration);
        if(drop.age>=duration){drop.root.gameObject.SetActive(false);return;}
        drop.velocity.y-=AnimalSweatGravity*dt;
        drop.root.position+=drop.velocity*dt;
        float t=drop.age/duration;
        // 卡通弹出：快速放大并轻微回弹；末尾淡出
        float pop=t<.16f?Mathf.SmoothStep(0f,1f,t/.16f)*1.12f:Mathf.Lerp(1.12f,1f,Mathf.Clamp01((t-.16f)/.22f));
        float fade=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.62f,1f,t));
        drop.root.localScale=Vector3.one*(drop.size*pop);
        drop.root.rotation=billboard*Quaternion.Euler(0f,0f,drop.tilt+drop.spin*drop.age);
        var color=AnimalSweatColor;color.a*=fade;drop.image.color=color;
    }
}}
