using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    // Presentation only. Listen to the visible state and the actor's actual handoff.
    [DisallowMultipleComponent, DefaultExecutionOrder(60)]
    public sealed class CampusSoundstage : MonoBehaviour
    {
        public PresentationView View;
        public AudioSource Garden, Birds, Shoes, Desk, Interface;
        public AudioSource Interior, Music, Paper, Coach;
        public AudioClip[] StoneSteps, BirdCalls, WoodSteps, Keys, StudyPages;
        public AudioClip TurnPage, OpenFolio, CloseFolder, Select, Nib, Latch;
        public AudioClip Theme, Ending, PenClick, Record, CoachChime;
        [Range(0,1)] public float GardenLevel=.24f, BirdLevel=.32f, StepLevel=.55f, PaperLevel=.52f, ControlLevel=.36f;
        [Range(0,1)] public float ThemeLevel=.32f, RoomLevel=.31f, EndingLevel=.43f, CoachLevel=.19f;
        [Range(.3f,1f)] public float Stride=.64f;
        [Range(0,1)] public float DuckLevel=.59f;

        readonly System.Random variation = new System.Random(1263);
        float lastRustle, untilBird, stepDistance, lastCue, lastKey, lastStepTime, duck, nextTheme;
        int stone, wood, bird, key, leaf;
        Vector3 previous;
        bool moving, ready, left, inTitle, silent, halted, turned;
        string surface, packetOwner, stationId;
        InputField draft;
        int length;
        NpcInteractionDirector cast;
        GameObject lastControl;
        AudioSource[] channels;
        void OnEnable()
        {
            ready=moving=left=inTitle=silent=halted=turned=false;
            duck=nextTheme=stepDistance=0;
            untilBird=3.6f;
            stone=wood=bird=key=-1;
            leaf=0;
            lastRustle=lastStepTime=lastCue=lastKey=-1;
            draft=null;
            lastControl=null;
            channels=new[]{Garden,Birds,Shoes,Desk,Interface,Interior,Music,Paper,Coach};
            if(!View||!View.Gameplay||!View.Gameplay.Motor||!Garden)return;
            cast=FindFirstObjectByType<NpcInteractionDirector>();
            previous=View.Gameplay.Motor.transform.position;
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("BeforeYouPublish.QuietAudit",false))
                foreach(var channel in channels)if(channel)channel.mute=true;
#endif
            StartBed(Garden);
            StartBed(Interior);
            if(Music)Music.volume=0;
        }

        static void StartBed(AudioSource source)
        {
            if(!source||!source.clip)return;
            source.volume=0;
            source.Play();
        }

        void OnDisable()
        {
            if(channels!=null)foreach(var channel in channels)if(channel)channel.Stop();
        }

        AudioClip Pick(AudioClip[] clips,ref int previousIndex)
        {
            if(clips==null||clips.Length==0)return null;
            int index=variation.Next(clips.Length);
            if(index==previousIndex&&clips.Length>1)index=(index+1+variation.Next(clips.Length-1))%clips.Length;
            previousIndex=index;
            return clips[index];
        }

        void Cue(AudioSource channel,AudioClip clip,float level,bool vary=true)
        {
            if(!channel||!clip||level<=0||AudioListener.pause||silent||halted)return;
            // Coalesce page flicks during fast navigation. Physical handoffs use Paper.
            if(channel==Desk&&(clip==TurnPage||clip==OpenFolio||clip==CloseFolder))
            {
                if(Time.unscaledTime-lastRustle<.64f)return;
                lastRustle=Time.unscaledTime;
                // Returning to the index settles a leaf. Opening a new passage lifts it.
                if(clip==TurnPage)
                {
                    if(surface=="passage"||surface=="rubric"||surface=="task")clip=CloseFolder;
                    else if(turned)clip=OpenFolio;
                    turned=!turned;
                }
                else turned=false;
            }
            if(vary)channel.pitch=.978f+(float)variation.NextDouble()*.044f;
            channel.PlayOneShot(clip,level);
            if(channel!=Birds&&channel!=Shoes)duck=Mathf.Max(duck,channel==Coach?1.1f:.38f);
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("BeforeYouPublish.TraceCues",false))
                Debug.Log("[D02 cue] "+Time.frameCount+" "+channel.name+" "+clip.name);
#endif
        }

        static void Fade(AudioSource source,float target,float speed,float dt)
        {
            if(source)source.volume=Mathf.MoveTowards(source.volume,target,dt*speed);
        }

        void Score(bool title,bool ending,float dt,float attenuation)
        {
            if(!Music)return;
            if(ending&&surface!="debrief"&&!silent&&!halted&&Ending)
            {
                Music.Stop();
                Music.clip=Ending;
                Music.volume=0;
                Music.Play();
                nextTheme=0;
            }
            if(title&&!inTitle)nextTheme=0;
            if(title&&!silent&&!halted&&Theme&&(!Music.isPlaying||Music.clip!=Theme))
            {
                if(nextTheme<=0)
                {
                    Music.Stop();
                    Music.clip=Theme;
                    Music.volume=0;
                    Music.Play();
                    nextTheme=Theme.length+14;
                }
                else nextTheme-=dt;
            }
            else if(title&&!halted&&Music.isPlaying)nextTheme=Mathf.Max(0,nextTheme-dt);
            inTitle=title;
            bool show=title&&Music.clip==Theme||ending&&Music.clip==Ending;
            float target=show&&!silent&&!halted?(title?ThemeLevel:EndingLevel)*attenuation:0;
            Fade(Music,target,halted?1.7f:show? .82f:.29f,dt);
            if(!show&&Music.volume<=0&&Music.isPlaying)Music.Stop();
        }

        void Pace(float travel,float speed,float room,float now)
        {
            if(halted||silent||View.Gameplay.ActiveStation||travel>=.5f||speed<.04f){moving=false;stepDistance=0;return;}
            if(travel<=.0001f||speed<.08f)return;
            stepDistance+=travel;
            if((!moving||stepDistance>=Stride)&&now-lastStepTime>.22f)
            {
                var clip=room>.55f?Pick(WoodSteps,ref wood):null;
                if(!clip)clip=Pick(StoneSteps,ref stone);
                left=!left;
                Shoes.panStereo=left?-.055f:.055f;
                Cue(Shoes,clip,StepLevel*Mathf.Lerp(.78f,1,Mathf.Clamp01(speed/1.35f)));
                stepDistance=moving?Mathf.Max(0,stepDistance-Stride):0;
                lastStepTime=now;
            }
            moving=true;
        }

        void Surface(string panel)
        {
            var station=View.Gameplay.ActiveStation;
            if(panel=="passage"&&station&&station.StationId=="studio"&&StudyPages!=null&&StudyPages.Length>0)
            {
                // Individual sheets move less air than the whole folder. Keep the
                // next sheet distinct even when the index sound was suppressed.
                if(Time.unscaledTime-lastRustle<.38f)return;
                lastRustle=Time.unscaledTime;
                Cue(Desk,StudyPages[leaf],PaperLevel*.76f);
                leaf=(leaf+1)%StudyPages.Length;
                return;
            }
            if(panel=="sources"&&station&&station.StationId=="archive"&&surface!="passage")
            {
                Cue(Desk,Latch,PaperLevel);
                return;
            }
            switch(panel)
            {
                case "coach": Cue(Coach,CoachChime,CoachLevel,false);break;
                case "preview": Cue(Desk,OpenFolio,PaperLevel);break;
                case "receipt": Cue(Desk,Record,PaperLevel*.8f);break;
                case "reviewRequest": case "review": case "brief": case "notebook": case "conversation":
                    Cue(Desk,OpenFolio,PaperLevel);break;
                case "mark": case "rubric": case "task": case "timeline": case "passage": case "sources": case "finding":
                    Cue(Desk,TurnPage,PaperLevel*.81f);break;
                case "world": case "title":
                    if(surface!="loading"&&surface!="pause")Cue(Desk,CloseFolder,PaperLevel*.75f);
                    break;
                case "loading": case "pause": case "debrief": break;
                default: Cue(Interface,PenClick,ControlLevel);break;
            }
        }

        void LateUpdate()
        {
            if(!View||View.Applied==null||!View.Gameplay||!View.Workbench||!View.Gameplay.Motor||!Garden)return;
            float dt=Mathf.Min(.12f,Time.unscaledDeltaTime), now=Time.unscaledTime;
            var motor=View.Gameplay.Motor;
            var location=motor.transform.position;
            float travel=Vector2.Distance(new Vector2(location.x,location.z),new Vector2(previous.x,previous.z));
            previous=location;
            var panel=View.Overlay.activeSelf?View.SurfaceId:View.Workbench.IsOpen?View.Workbench.ViewId:"world";
            bool pause=View.Lifecycle!=null&&View.Lifecycle.Paused;
            if((!silent&&View.Applied.Silent)||(!halted&&pause))
            {
                foreach(var channel in channels)
                    if(channel&&channel!=Music&&channel!=Garden&&channel!=Interior)channel.Stop();
                duck=0;
            }
            silent=View.Applied.Silent;
            halted=pause;
            bool title=View.TitleStage&&View.TitleStage.Owned;
            float ingress=Mathf.InverseLerp(4.5f,6.45f,Mathf.Abs(location.x))*(1-Mathf.InverseLerp(1.2f,2.5f,location.z));
            float room=title?0:Mathf.SmoothStep(0,1,ingress);
            float bed=halted||silent?0:panel=="world"?1:title? .76f:.68f;
            duck=Mathf.Max(0,duck-dt);
            float attenuation=Mathf.Lerp(1,DuckLevel,Mathf.SmoothStep(0,1,duck/.25f));
            Fade(Garden,GardenLevel*bed*Mathf.Lerp(1,.17f,room)*attenuation,.32f,dt);
            Fade(Interior,RoomLevel*bed*room*attenuation,.41f,dt);
            Fade(Birds,BirdLevel*bed*(1-room)*attenuation*(title? .72f:1f),.5f,dt);
            Score(title,panel=="debrief",dt,attenuation);
            if(bed>0&&room<.42f&&(untilBird-=dt)<=0)
            {
                Birds.panStereo=(float)variation.NextDouble()*1.1f-.55f;
                Cue(Birds,Pick(BirdCalls,ref bird),1);
                untilBird=14f+(float)variation.NextDouble()*15f;
            }
            Pace(travel,motor.CurrentSpeed,room,now);
            var currentStation=View.Gameplay.ActiveStation;
            string locationId=currentStation?currentStation.StationId:null;
            bool newShelf=panel=="sources"&&stationId!=locationId;
            if(ready&&(newShelf||surface!=panel&&now-lastCue>.075f))
            {
                Surface(panel);
                lastCue=now;
            }
            if(cast)
            {
                string owner=cast.PacketOwner;
                if(ready&&owner!=packetOwner&&room>.5f)
                {
                    bool lifting=owner=="Module lead";
                    Cue(Paper,lifting?(cast.LeadPhase=="ReturnPacket"?OpenFolio:TurnPage):CloseFolder,PaperLevel*(lifting? .62f:.73f));
                }
                packetOwner=owner;
            }
            var target=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            if(ready&&target&&target!=lastControl&&target.TryGetComponent<Button>(out var button)
                &&button.IsInteractable()&&now-lastCue>.14f)
            {
                Cue(Interface,Select,ControlLevel*.63f);
                lastCue=now;
            }
            lastControl=target;
            var field=target?target.GetComponent<InputField>():null;
            if(field&&field==draft&&field.isFocused&&length!=field.text.Length&&now-lastKey>.088f)
            {
                var ink=field.lineType==InputField.LineType.SingleLine;
                Cue(Interface,ink?Nib:Pick(Keys,ref key),ControlLevel*(ink? .43f:.60f));
                lastKey=now;
            }
            draft=field;
            length=field?field.text.Length:0;
            surface=panel;
            stationId=locationId;
            ready=true;
        }
    }
}
