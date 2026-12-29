using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    // Presentation only. All cue references and levels live on the saved soundstage.
    [DisallowMultipleComponent]
    public sealed class CampusSoundstage : MonoBehaviour
    {
        public PresentationView View;
        public AudioSource Garden, Birds, Shoes, Desk, Interface;
        public AudioClip[] StoneSteps, BirdCalls;
        public AudioClip TurnPage, OpenFolio, CloseFolder, Select, Nib, Latch;
        [Range(0,1)] public float GardenLevel=.24f, BirdLevel=.32f, StepLevel=.55f, PaperLevel=.52f, ControlLevel=.36f;
        [Range(.3f,1f)] public float Stride=.64f;
        readonly System.Random variation = new System.Random(1263);
        float untilBird=2, stepDistance, lastCue=-2, lastKey=-2;
        int lastStep=-1, bird;
        Vector3 previous;
        bool moving, ready;
        string surface;
        InputField draft;
        int length;

        void OnEnable()
        {
            ready=false;
            moving=false;
            if(!View||!View.Gameplay||!View.Gameplay.Motor)return;
            previous=View.Gameplay.Motor.transform.position;
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("BeforeYouPublish.QuietAudit",false))
                foreach(var channel in new[]{Garden,Birds,Shoes,Desk,Interface})channel.mute=true;
#endif
            Garden.volume=0;
            Garden.Play();
        }

        void OnDisable()
        {
            foreach(var channel in new[]{Garden,Birds,Shoes,Desk,Interface})if(channel)channel.Stop();
        }

        void Cue(AudioSource channel,AudioClip clip,float level)
        {
            if(!channel||!clip||level<=0||AudioListener.pause||View.Applied==null||View.Applied.Silent)return;
            channel.pitch=.967f+(float)variation.NextDouble()*.066f;
            channel.PlayOneShot(clip,level);
        }

        GameObject lastControl;
        void LateUpdate()
        {
            if(!View||View.Applied==null||!View.Gameplay||!View.Workbench||!View.Gameplay.Motor||!Garden)return;
            float dt=Mathf.Min(.12f,Time.unscaledDeltaTime);
            var motor=View.Gameplay.Motor;
            var location=motor.transform.position;
            float travel=Vector2.Distance(new Vector2(location.x,location.z),new Vector2(previous.x,previous.z));
            previous=location;
            var panel=View.Overlay.activeSelf?View.SurfaceId:View.Workbench.IsOpen?View.Workbench.ViewId:"world";
            bool halted=View.Lifecycle!=null&&View.Lifecycle.Paused;
            float inside=Mathf.InverseLerp(4.5f,6.45f,Mathf.Abs(location.x))*(1-Mathf.InverseLerp(1.2f,2.5f,location.z));
            float bed=halted||View.Applied.Silent?0:Mathf.Lerp(1,.31f,inside)*(panel=="world"?1:.66f);
            Garden.volume=Mathf.MoveTowards(Garden.volume,GardenLevel*bed,dt*.21f);
            Birds.volume=Mathf.MoveTowards(Birds.volume,BirdLevel*bed,dt*.4f);
            if(bed>0&&(untilBird-=dt)<=0&&BirdCalls.Length>0)
            {
                Birds.panStereo=bird%2==0?-.34f:.39f;
                Cue(Birds,BirdCalls[bird++%BirdCalls.Length],1);
                untilBird=12f+(float)variation.NextDouble()*11f;
            }
            if(!halted&&travel>.0001f&&travel<.5f&&motor.CurrentSpeed>.08f&&StoneSteps.Length>0)
            {
                stepDistance+=travel;
                if(!moving||stepDistance>=Stride)
                {
                    int index=variation.Next(StoneSteps.Length);
                    if(index==lastStep)index=(index+1)%StoneSteps.Length;
                    lastStep=index;
                    Shoes.panStereo=-Shoes.panStereo;
                    Cue(Shoes,StoneSteps[index],StepLevel*Mathf.Lerp(1,.74f,inside));
                    stepDistance=0;
                }
                moving=true;
            }
            else if(motor.CurrentSpeed<.04f||travel>=.5f){moving=false;stepDistance=0;}
            if(ready&&surface!=panel&&Time.unscaledTime-lastCue>.075f)
            {
                var clip=panel=="world"?CloseFolder:panel=="archive"?Latch:
                    panel=="mark"||panel=="rubric"||panel=="task"?TurnPage:
                    panel=="review"||panel=="brief"||panel=="notebook"?OpenFolio:Select;
                Cue(Desk,clip,clip==Select?ControlLevel:PaperLevel);
                lastCue=Time.unscaledTime;
            }
            surface=panel;ready=true;
            var target=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            if(ready && target && target!=lastControl && target.TryGetComponent<Button>(out var button)
                && button.IsInteractable() && Time.unscaledTime-lastCue>.14f)
            {
                Cue(Interface,Select,ControlLevel*.52f);
                lastCue=Time.unscaledTime;
            }
            lastControl=target;
            var field=target?target.GetComponent<InputField>():null;
            if(field&&field==draft&&field.isFocused&&length!=field.text.Length&&Time.unscaledTime-lastKey>.11f)
            {Cue(Interface,Nib,ControlLevel*.33f);lastKey=Time.unscaledTime;}
            draft=field;length=field?field.text.Length:0;
        }
    }
}
