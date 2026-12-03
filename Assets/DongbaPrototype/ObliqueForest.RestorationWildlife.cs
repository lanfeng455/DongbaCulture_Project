using System.Collections.Generic;
using UnityEngine;

namespace DongbaPrototype { public partial class ObliqueForest {
    // Ending-only return presentation. Navigation, boundary ink reveal and the actual
    // Being are reused; this is neither a new population system nor a nature-edit action.
    sealed class RestorationVisitor {
        public NatureMotion motion;
        public Vector3 oldHome;
        public bool retreating;
        public float boundaryBlocked;
    }
    readonly List<RestorationVisitor> restorationVisitors=new List<RestorationVisitor>(2);
    readonly HashSet<Being> restorationWildlifeSeen=new HashSet<Being>();
    readonly List<Vector3> restorationProbeRoute=new List<Vector3>(96);
    int restorationFinaleSeeded;

    bool RestorationWildlifeResponded=>restorationWildlifeSeen.Count>0;
    bool RestorationWildlifeInFlight=>restorationVisitors.Count>0;
    int RestorationWildlifeResponseCount=>restorationWildlifeSeen.Count;

    void ResetRestorationWildlife(){
        foreach(var visitor in restorationVisitors){
            var b=visitor.motion.being;
            if(b.root==null)continue;
            RestoreNaturePresentation(visitor.motion);
            b.editBusy=false;b.renderer.color=Color.white;b.route?.Clear();
            if(b.migrationState!=2)b.migrationState=0;
        }
        restorationVisitors.Clear();restorationWildlifeSeen.Clear();restorationFinaleSeeded=0;
    }

    bool RestorationSameBank(Vector3 point,Vector3 reference){
        return (point.x-RiverX(point.z))*(reference.x-RiverX(reference.z))>0;
    }

    bool RestorationVisibleAnimal(Being b){
        if(b==null||b.root==null||b.health<=0||b.editBusy||b.angry||b.migrationState==1||b.migrationState==2||
            !b.root.gameObject.activeInHierarchy||forestCompanions.Contains(b)||
            Vector3.Distance(b.root.position,Feet)>10||!RestorationSameBank(b.root.position,Feet))return false;
        var screen=cam.WorldToViewportPoint(b.renderer.bounds.center);
        return screen.z>0&&screen.x>.03f&&screen.x<.97f&&screen.y>.03f&&screen.y<.97f;
    }

    int ObserveRestorationWildlife(){
        int nearby=0;
        foreach(var b in animals)if(RestorationVisibleAnimal(b)){nearby++;restorationWildlifeSeen.Add(b);}
        return nearby;
    }

    // Project the complete sprite, not an orthographic-size approximation. The latter
    // is invalid in MR. This also rejects entrances behind the near plane correctly.
    bool RestorationEntryOutsideView(Being b,Vector3 ground){
        var bounds=b.renderer.sprite.bounds;
        var scale=b.initialScale*Mathf.Max(.42f,b.birth);
        bool left=true,right=true,below=true,above=true,behind=true;
        for(int i=0;i<4;i++){
            var local=bounds.center+new Vector3((i&1)==0?-bounds.extents.x:bounds.extents.x,
                (i&2)==0?-bounds.extents.y:bounds.extents.y,0);
            var screen=cam.WorldToViewportPoint(ground+billboard*Vector3.Scale(local,scale));
            behind&=screen.z<=cam.nearClipPlane;
            left&=screen.z>0&&screen.x<-.06f;right&=screen.z>0&&screen.x>1.06f;
            below&=screen.z>0&&screen.y<-.06f;above&=screen.z>0&&screen.y>1.06f;
        }
        return behind||left||right||below||above;
    }

    bool TryRestorationReturnArea(out Vector3 centre){
        // Follow the old clearing the player is actually repairing, not the original
        // arrival marker after the player has moved to another part of the forest.
        Being nearest=null;float distance=16;
        foreach(var tree in restorationStumps){
            if(tree.root==null||tree.health<=0||tree.targetScale<.85f||!RestorationSameBank(tree.home,Feet))continue;
            float d=Vector3.Distance(tree.home,Feet);if(d<distance){distance=d;nearest=tree;}
        }
        if(nearest!=null){centre=Vector3.Lerp(Feet,nearest.home,.35f);return true;}
        centre=Feet;return RestorationRequiredReplants==0;
    }

    bool RestorationReturnEligible(Being b){
        return b!=null&&b.root!=null&&b.health>0&&!b.editBusy&&!b.editResident&&!b.angry&&
            b.age>=2&&b.birth>.98f&&clock>=b.protectedUntil&&clock>=b.careReady&&
            b.migrationState==2&&!forestCompanions.Contains(b);
    }

    bool TryPlanRestorationEntrance(Being probe,Vector3 centre,out Vector3 goal,out Vector3 gate,out Vector3 entry){
        goal=gate=entry=Vector3.zero;
        var originalPosition=probe.root.position;var originalRoute=probe.route;
        int originalIndex=probe.routeIndex;var originalGoal=probe.navGoal;
        float originalBlocked=probe.blockedTime;
        probe.route=restorationProbeRoute;
        try{
            int attempts=0;
            for(int i=0;i<40&&attempts<3;i++){
                float angle=i*2.39996f+restorationSeeded*.9f;
                var candidate=centre+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(2.3f+(i%5)*.55f);
                float playerDistance=Vector3.Distance(candidate,Feet);
                if(playerDistance<1.7f||playerDistance>8.5f||!RestorationSameBank(candidate,Feet)||!CircleStepClear(candidate,probe))continue;
                bool reserved=false;foreach(var visitor in restorationVisitors)if(Vector3.Distance(candidate,visitor.motion.to)<1.5f)reserved=true;
                if(reserved)continue;
                attempts++;
                // The destination must share a walkable pocket with the player as well
                // as an entrance. Testing a clear dot alone is not sufficient.
                probe.root.position=Feet;
                if(!NatureRoute(probe,candidate))continue;
                if(XRTrackingControlsCamera){
                    if(NatureGate(probe,candidate,true,out var boundary,out var outside)){
                        goal=candidate;gate=boundary;entry=outside;return true;
                    }
                    continue;
                }
                int routes=0;
                for(int ring=0;ring<5&&routes<5;ring++)for(int n=0;n<20&&routes<5;n++){
                    float a=n*2.39996f;
                    var outside=candidate+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(8+ring*3.5f);
                    if(!RestorationSameBank(outside,candidate)||!CircleStepClear(outside,probe)||!RestorationEntryOutsideView(probe,outside))continue;
                    routes++;probe.root.position=outside;
                    if(NatureRoute(probe,candidate)){goal=candidate;gate=entry=outside;return true;}
                }
            }
            return false;
        }finally{
            // Probing may use a living roaming animal as the species template. Never
            // disturb that animal's position, current route or pending navigation.
            probe.root.position=originalPosition;probe.route=originalRoute;
            probe.routeIndex=originalIndex;probe.navGoal=originalGoal;probe.blockedTime=originalBlocked;
        }
    }

    bool TryRestoreEndingWildlife(int grown){
        restorationReturnCheck="grown="+grown+", balance="+Balance+", guided="+restorationSeeded;
        if(grown<RestorationRequiredReplants||Balance<0)return false;
        int nearby=ObserveRestorationWildlife();
        int wanted=RestorationFinaleActive?6:2;
        if(nearby>=wanted){restorationReturnCheck="wildlife already responding nearby="+nearby;return false;}
        if((RestorationFinaleActive?restorationFinaleSeeded:restorationSeeded)>=wanted||restorationVisitors.Count>=(RestorationFinaleActive?2:1)){restorationReturnCheck="guided returns already scheduled";return false;}
        if(!TryRestorationReturnArea(out var centre)){restorationReturnCheck="waiting near a restored old clearing";return false;}

        Being returning=null,template=null;float best=float.MaxValue;int living=0;
        foreach(var b in animals){
            if(b.health>0)living++;
            if(b.root==null||b.renderer==null||b.renderer.sprite==null||forestCompanions.Contains(b))continue;
            if(template==null&&!b.editBusy&&!b.editResident)template=b;
            if(!RestorationReturnEligible(b))continue;
            float distance=(b.home-centre).sqrMagnitude;
            if(distance<best){best=distance;returning=b;}
        }
        if(returning!=null)template=returning;
        if(template==null){restorationReturnCheck="no existing species template";return false;}
        if(returning==null&&living+forestCompanions.Count>=AnimalPopulationLimit){restorationReturnCheck="population limit";return false;}
        if(!TryPlanRestorationEntrance(template,centre,out var goal,out var gate,out var entry)){
            restorationReturnCheck="no connected entrance; keep exploring and caring";return false;
        }
        // Only allocate after both connected routes have been found. No repeated
        // Add/Destroy attempts, no resurrection and no withdrawal from the recall pool.
        if(returning==null){AddAnimal(entry,template.speciesIndex);returning=animals[animals.Count-1];populationCapacity[returning.populationRegion]++;}
        var oldHome=returning.home;
        NaturePrepare(returning);
        var motion=new NatureMotion{being=returning,action=NatureAction.Recall,from=entry,to=goal,
            gate=gate,outside=entry,scale=returning.initialScale*returning.birth,
            phase=XRTrackingControlsCamera?0:1};
        returning.root.position=entry;NatureSetHome(returning,goal);
        returning.renderer.color=XRTrackingControlsCamera?Color.clear:Color.white;
        if(returning.shadow!=null){var shadowImage=returning.shadow.GetComponent<SpriteRenderer>();if(shadowImage!=null){var tint=shadowImage.color;tint.a=XRTrackingControlsCamera?0:.15f;shadowImage.color=tint;}}
        returning.root.gameObject.SetActive(true);returning.opacity=1;
        returning.protectedUntil=Mathf.Max(returning.protectedUntil,clock+25);
        if(!XRTrackingControlsCamera)NatureRoute(returning,goal);
        restorationVisitors.Add(new RestorationVisitor{motion=motion,oldHome=oldHome});
        restorationSeeded++;if(RestorationFinaleActive)restorationFinaleSeeded++;returnsStarted++;
        restorationReturnCheck=XRTrackingControlsCamera?"walking in through forest boundary ink reveal":"walking in from outside the camera";
        return true;
    }

    void UpdateRestorationWildlife(float dt){
        if(!IsRestorationEnding||dt<=0||(ManualStoryDialogueActive&&!narrativeClosingDialogue)||fatherIntroActive)return;
        if(Balance>=0)ObserveRestorationWildlife();
        for(int i=restorationVisitors.Count-1;i>=0;i--){
            var visitor=restorationVisitors[i];var m=visitor.motion;var b=m.being;
            if(b.root==null||b.health<=0||!animals.Contains(b)||forestCompanions.Contains(b)){
                if(b.root!=null)b.editBusy=false;restorationVisitors.RemoveAt(i);continue;
            }
            var previous=b.root.position;m.age+=dt;bool done=TickNatureAnimal(m,dt);
            if(m.phase==0){
                visitor.boundaryBlocked=(b.root.position-previous).sqrMagnitude<.000001f?visitor.boundaryBlocked+dt:0;
                if(visitor.boundaryBlocked>6){m.phase=2;visitor.retreating=true;}
            }
            // A changed crowd can obstruct a formerly valid route. Once on the actual
            // terrain, release it to the normal route/retry AI instead of locking it in
            // a cinematic forever. It stays alive and visible; no timeout teleport.
            if(!done&&!visitor.retreating&&m.age>36&&AnimalTerrainClear(b.root.position))done=true;
            if(!done)continue;
            RestoreNaturePresentation(m);b.editBusy=false;b.renderer.color=Color.white;
            if(visitor.retreating){
                NatureSetHome(b,visitor.oldHome);b.migrationState=2;b.route?.Clear();b.root.gameObject.SetActive(false);
                restorationReturnCheck="boundary obstructed; visitor stayed in surrounding forest";
            }else{
                b.migrationState=Vector3.Distance(b.root.position,b.home)<1?0:3;
                b.fleeing=b.angry=false;b.proximityFleeUntil=0;b.navRefresh=clock+.1f;
                b.socialReadyAt=clock+1.5f;b.protectedUntil=Mathf.Max(b.protectedUntil,clock+12);
                if(b.migrationState==0)b.route?.Clear();
                if(RestorationVisibleAnimal(b))restorationWildlifeSeen.Add(b);
                restorationReturnCheck=b.migrationState==0?"visitor arrived and resumed ordinary life":"visitor continues with ordinary navigation";
            }
            restorationVisitors.RemoveAt(i);
        }
    }
}}
