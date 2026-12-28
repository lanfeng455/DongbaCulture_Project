using UnityEngine;
using UnityEngine.XR;

namespace DongbaPrototype
{
    public partial class ObliqueForest
    {
        [System.NonSerialized] public bool XRExperienceReady;
        bool xrWasReady, xrJumpHeld, xrAttackHeld, xrCareHeld, xrLanguageHeld;
#if UNITY_EDITOR
        bool xrSimulating; Vector2 xrSimStick; bool xrSimA, xrSimTrigger, xrSimX;
#endif
        InputDevice xrLeftDevice, xrRightDevice;
        Vector3 xrMoveForward = Vector3.forward;

        public void ConfigureXRHUD(float worldUnitsPerMetre)
        {
            ConfigureWorldXRHUD(worldUnitsPerMetre);
        }

        static bool XRButton(InputDevice device, InputFeatureUsage<bool> feature)
        {
            return device.isValid && device.TryGetFeatureValue(feature, out bool pressed) && pressed;
        }

        Vector3 ReadXRInput(Vector3 keyboardMove, bool storyLocked)
        {
            if (!XRTrackingControlsCamera) return keyboardMove;
#if UNITY_EDITOR
            if(xrSimulating)return ProcessXRInput(xrSimStick,xrSimA,xrSimTrigger,xrSimX,false,storyLocked,false);
#endif
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool jump = XRButton(right, CommonUsages.primaryButton); // A
            // Right trigger = high-frequency care / feed / replant; Left trigger = axe / attack.
            bool care = XRButton(right, CommonUsages.triggerButton);
            if (right.isValid && right.TryGetFeatureValue(CommonUsages.trigger, out float rightTrigger)) care |= rightTrigger > .65f;
            bool attack = XRButton(left, CommonUsages.triggerButton);
            if (left.isValid && left.TryGetFeatureValue(CommonUsages.trigger, out float leftTrigger)) attack |= leftTrigger > .65f;
            bool connectedChanged = !xrLeftDevice.Equals(left) || !xrRightDevice.Equals(right);
            xrLeftDevice = left; xrRightDevice = right;
            ReadStorySkipHold(XRButton(right,CommonUsages.secondaryButton),XRExperienceReady&&xrWasReady&&!connectedChanged);
            left.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick);
            ReadNatureXR(left,right,XRExperienceReady&&xrWasReady&&!connectedChanged&&!storyLocked);
            ReadSandboxPhotoXR(left,XRExperienceReady&&xrWasReady&&!connectedChanged&&!storyLocked);
            UpdateXRHelpInput(XRButton(right,CommonUsages.secondaryButton),!CanSkipSegment&&!NatureOwnsInput&&XRExperienceReady&&xrWasReady&&!connectedChanged&&!storyLocked);
            bool language=XRButton(right,CommonUsages.primary2DAxisClick);
            return ProcessXRInput(stick,jump,attack,care,language,storyLocked,connectedChanged);
        }

        Vector3 ProcessXRInput(Vector2 stick,bool jump,bool attack,bool care,bool language,bool storyLocked,bool connectedChanged)
        {
            bool armed=XRExperienceReady&&xrWasReady&&!connectedChanged;
            bool jumpDown=armed&&jump&&!xrJumpHeld;
            bool attackDown=armed&&attack&&!xrAttackHeld;
            bool careDown=armed&&care&&!xrCareHeld;
            bool languageDown=armed&&language&&!xrLanguageHeld;
            xrJumpHeld=jump;xrAttackHeld=attack;xrCareHeld=care;xrLanguageHeld=language;xrWasReady=XRExperienceReady;
            if(!XRExperienceReady)return Vector3.zero;
            // The folded controls own these holds; releasing cannot leak into feed/jump.
            if(xrHelpOpen){
                if(languageDown)DongbaLanguage.Set(DongbaLanguage.Chinese?DongbaLocale.English:DongbaLocale.Chinese,true);
                xrModeHold=care?xrModeHold+Time.unscaledDeltaTime:0;
                xrRestartHold=jump?xrRestartHold+Time.unscaledDeltaTime:0;
                if(xrModeHold>=1f||xrRestartHold>=1f){
                    bool restarting=xrModeHold<1f;
                    bool story=xrModeHold>=1f?!StoryModeEnabled:StoryModeEnabled;
                    if(restarting){if(story)DongbaStorySave.Clear();else ForgetSandboxSession();}
                    xrModeHold=xrRestartHold=0;StartForestMode(story);
                    if(restarting&&story)BeginNewStorySave();
                    else if(story&&DongbaStorySave.Available)DongbaInterface.Instance?.ResumeStoryFromWorld();
                    else if(story)BeginNewStorySave();
                }
                return Vector3.zero;
            }
            xrModeHold=xrRestartHold=0;
            bool dialogue=fatherIntroActive||ManualStoryDialogueActive;
            if(jumpDown&&dialogue){
                if(!TryCompleteForestSubtitle()){
                    if(fatherIntroActive)AdvanceFatherIntro();else AdvanceManualStoryDialogue();
                }
            }
            if(languageDown&&!dialogue)DongbaLanguage.Set(DongbaLanguage.Chinese?DongbaLocale.English:DongbaLocale.Chinese,true);
            if(NatureOwnsInput)return armed&&!storyLocked?XRStickMovement(stick):Vector3.zero;
            if(!storyLocked&&!dialogue&&armed){
                if(!HomewardPaperVisible&&jumpDown&&jumpAge<0){jumpAge=0;PlayForestSfx("jump",Feet);}
                if(attackDown&&ForestDamageAvailable&&eastPaperProgress<=0&&attackAge<0){
                    var desired=XRStickMovement(stick);
                    if(desired.sqrMagnitude>0){heading=desired.normalized;if(Mathf.Abs(desired.x)>.001f)facing=desired.x>0?1:-1;}
                    BeginAxeAttack();
                }
                if(careDown&&ForestInteractionInputAvailable&&eastPaperProgress<=0)Care();
            }
            if(storyLocked||dialogue||!armed)return Vector3.zero;
            return XRStickMovement(stick);
        }

        Vector3 XRStickMovement(Vector2 stick){
            if(ReelPresentationVisible&&!HomewardRevealing) return new Vector3(Mathf.Abs(stick.x)>.18f?stick.x:0,0,0);
            const float deadzone = .18f;
            float magnitude = Mathf.Min(stick.magnitude, 1);
            if (magnitude <= deadzone) return Vector3.zero;
            var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (forward.sqrMagnitude > .01f) xrMoveForward = forward.normalized;
            var rightward = Vector3.Cross(Vector3.up, xrMoveForward);
            var direction = rightward * stick.x + xrMoveForward * stick.y;
            return direction.normalized * ((magnitude - deadzone) / (1 - deadzone));
        }
    }
}
