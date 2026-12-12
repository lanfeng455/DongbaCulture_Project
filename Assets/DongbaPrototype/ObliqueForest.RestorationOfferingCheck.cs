using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
namespace DongbaPrototype { public partial class ObliqueForest {
    IEnumerator CheckRestorationOffering(bool mr,Action<bool,string> check){
        check(RestorationOfferingActive&&!ForestCareAvailable&&!ForestDamageAvailable,"Arrival speech ends with care still locked and a personal axe offering required");
        int damage=damageCount,care=careCount;var position=Feet;
        SkipCurrentSegment();SkipCurrentSegment();yield return null;
        check(RestorationOfferingActive&&!restorationAxePlaced&&restorationRestingAxe==null&&!ForestCareAvailable&&Feet==position,"Skipping speech cannot place the axe or unlock repair");
        float deadline=Time.realtimeSinceStartup+10;
        while(!NearRestorationHearth&&Time.realtimeSinceStartup<deadline){
            var delta=ForestSpawn-Feet;
#if UNITY_EDITOR
            if(mr){xrSimStick=new Vector2(delta.x,delta.z).normalized;yield return null;continue;}
#endif
            var keys=new System.Collections.Generic.List<Key>();if(delta.x<-.1f)keys.Add(Key.A);else if(delta.x>.1f)keys.Add(Key.D);if(delta.z<-.1f)keys.Add(Key.S);else if(delta.z>.1f)keys.Add(Key.W);
            EndingKeys(keys.ToArray());yield return null;
        }
#if UNITY_EDITOR
        if(mr){xrSimStick=Vector2.zero;xrSimX=false;}else
#endif
        EndingKeys();
        yield return null;yield return null;
        check(NearRestorationHearth,"Player can approach the actual hearth on normal ground");
#if UNITY_EDITOR
        if(mr){xrSimX=true;yield return null;yield return null;xrSimX=false;}else
#endif
        {yield return PressForestPermissionKey(Key.E);}
        check(restorationAxePlacing&&!ForestCareAvailable,"E / X begins the visible hand-to-hearth action, not instant care");
        yield return new WaitForSeconds(.85f);
        check(restorationAxePlaced&&restorationRestingAxe!=null&&restorationRestingAxe.gameObject.activeInHierarchy&&Vector3.Distance(restorationRestingAxe.position,HearthPosition)<1.2f,"The axe remains visibly laid beside the original hearth");
        check(journeyStage==JourneyStage.RestorationPlay&&ForestCareAvailable&&!ForestDamageAvailable,"Only the completed personal offering unlocks peaceful restoration");
        check(damageCount==damage&&careCount==care,"Laying down the axe awards no ecology and resets no earlier damage");
        var prop=restorationRestingAxe;TryPlaceRestorationAxe();
        check(restorationRestingAxe==prop&&!restorationAxePlacing,"The offering cannot duplicate its resting prop");
    }
}}
