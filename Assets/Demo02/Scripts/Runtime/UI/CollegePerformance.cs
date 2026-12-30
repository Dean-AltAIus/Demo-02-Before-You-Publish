using System.Collections.Generic;
using UnityEngine;

namespace Altaius.Demo02.UI
{
    // Offsets from this frame's generic animation. Never move the motor, change
    // the sampled take, or write through a hand currently driving a prop.
    [DisallowMultipleComponent,DefaultExecutionOrder(30)]
    public sealed class CollegePerformance : MonoBehaviour
    {
        public NpcInteractionDirector Cast;
        public FacultyLightStudy Study, LearnerStudy, ColleagueStudy;
        public LeenaHudProjection Coach;
        public Transform CoachHead,CoachBody;
        public SkinnedMeshRenderer Shell;
        [Range(0,1)] public float RollDamping=.47f, LateralDamping=.36f, TwistDamping=.24f;
        [Range(0,1)] public float Gestures=1, Relaxation=.88f;
        public float WalkCentre=-2.03f; // local centimetres in AcademicLearner
        float clock, travel, leadRest, peerRest, deskAttention;
        Rig learner, lead, peer;
        Quaternion headRest, bodyRest;
        Vector3 hoverRest;
        bool lastReduced;

        sealed class Rig
        {
            public readonly Transform root;
            readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
            public Transform this[string bone] => bones[bone];
            public readonly Transform[] fingers=new Transform[24];
            public Rig(Animator animator)
            {
                root=animator.transform;
                foreach(var t in animator.GetComponentsInChildren<Transform>(true))bones[t.name]=t;
                int n=0;
                foreach(var side in new[]{"Left","Right"})
                    foreach(var digit in new[]{"Index","Middle","Ring","Little"})
                        for(int j=1;j<=3;j++)bones.TryGetValue(side+digit+j,out fingers[n++]);
            }
            // Constant curves can retain procedural rotations after Animator.Update(0).
            // Unwind the post-process before the next clip evaluation.
            Transform[] joints;
            Quaternion[] source;
            Vector3 hipPosition;
            bool recorded;
            public void Capture()
            {
                if(joints==null)
                {
                    var list=new List<Transform>();
                    foreach(var name in new[]{"Hips","Spine02","Spine","Head","LeftArm","RightArm",
                        "LeftForeArm","RightForeArm","LeftHand","RightHand","LeftUpLeg","RightUpLeg",
                        "LeftLeg","RightLeg","LeftFoot","RightFoot"})list.Add(this[name]);
                    if(bones.TryGetValue("LeftToeBase",out var leftToe))list.Add(leftToe);
                    if(bones.TryGetValue("RightToeBase",out var rightToe))list.Add(rightToe);
                    foreach(var t in fingers)if(t)list.Add(t);
                    joints=list.ToArray();
                    source=new Quaternion[joints.Length];
                }
                for(int i=0;i<joints.Length;i++)source[i]=joints[i].localRotation;
                hipPosition=joints[0].localPosition;
                recorded=true;
            }
            public void Clear()
            {
                if(!recorded || !root)return;
                recorded=false;
                for(int i=0;i<joints.Length;i++)joints[i].localRotation=source[i];
                joints[0].localPosition=hipPosition;
            }
            public void Offset(string bone,float pitch,float yaw=0,float tilt=0)
            {
                var b=bones[bone];
                b.rotation=root.rotation*Quaternion.Euler(pitch,yaw,tilt)*Quaternion.Inverse(root.rotation)*b.rotation;
            }
            public void Curl(float amount)
            {
                for(int j=0;j<fingers.Length;j++)
                {
                    if(!fingers[j])continue;
                    float angle=(j%3==0?9:j%3==1?17:7)*(.72f+.19f*(j/3%4));
                    fingers[j].localRotation*=Quaternion.AngleAxis(-amount*angle,Vector3.right);
                }
            }
        }
        readonly struct Foot
        {
            readonly Transform thigh, knee, shoe;
            readonly Vector3 target,pole;
            readonly Quaternion rotation;
            public Foot(Transform foot)
            {
                shoe=foot;knee=shoe.parent;thigh=knee.parent;
                target=shoe.position;rotation=shoe.rotation;
                pole=Vector3.ProjectOnPlane(knee.position-thigh.position,target-thigh.position);
            }
            public void Restore(Vector3 forward,Vector3 offset=default,Vector3 guide=default)
            {
                var goal=target+offset;
                Vector3 start=thigh.position;
                float a=Vector3.Distance(knee.position,start),b=Vector3.Distance(shoe.position,knee.position);
                Vector3 axis=(goal-start).normalized;
                float reach=Mathf.Clamp((goal-start).magnitude,Mathf.Abs(a-b)+.0001f,a+b-.00001f);
                var plane=guide.sqrMagnitude>0?guide:pole;
                var direction=Vector3.ProjectOnPlane(plane.sqrMagnitude<.000004f?forward:plane,axis).normalized;
                float along=(a*a-b*b+reach*reach)/(2*reach);
                var bend=axis*along+direction*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                thigh.rotation=Quaternion.FromToRotation(knee.position-start,bend)*thigh.rotation;
                knee.rotation=Quaternion.FromToRotation(shoe.position-knee.position,start+axis*reach-knee.position)*knee.rotation;
                shoe.rotation=rotation;
            }
        }
        // Use the actual turn clip's placement as the neutral footprint.
        // Each shoe stays in the old or new world frame except during its
        // own step. The upper body continues to follow the original clip.
        static void StepAcross(Rig r,CampusContactDirector contact,Arrival arrival)
        {
            float t=contact.TurnProgress,angle=contact.TurnAngle;
            if(t>=1 || Mathf.Abs(angle)<.25f || (t<=0 && !arrival.CombinedTurn))return;
            var centre=r.root.position;
            float amount=Mathf.Clamp01(Mathf.Abs(angle)/55f);
            var left=r["LeftFoot"];var right=r["RightFoot"];
            var first=new Foot(left);var second=new Foot(right);
            float unload=Mathf.Sin(Mathf.PI*t);
            r["Hips"].position-=Vector3.up*(.012f*unload*amount);
            void Step(Transform ankle,Foot chain,bool lead)
            {
                // Keep the closing shoe planted when it already faces the desk.
                float phase=arrival.CombinedTurn ? (lead ? 1 : Mathf.InverseLerp(.06f,.94f,t)) :
                    lead ? Mathf.InverseLerp(0,.44f,t) : Mathf.InverseLerp(.56f,1,t);
                float placed=Mathf.SmoothStep(0,1,phase);
                var yaw=Quaternion.AngleAxis((placed-t)*angle,Vector3.up);
                var radius=ankle.position-centre;
                radius.y=0;
                float lift=.043f*Mathf.Sqrt(amount)*Mathf.Sin(Mathf.PI*phase);
                var desired=yaw*ankle.rotation;
                chain.Restore(r.root.forward,yaw*radius-radius+Vector3.up*lift);
                ankle.rotation=desired;
            }
            Step(left,first,angle<0);
            Step(right,second,angle>0);
        }
        // Preserve a support point in world space through the stance. The
        // existing two-link solve retains the sampled knee plane and ankle roll.
        // Calibration is in metres for the saved AcademicLearner rig only.
        struct Support
        {
            bool held,tracking;
            Vector3 anchor,lastRoot,release,velocity;
            float lastRoll,heading,correction;

            public void Apply(Transform ankle,Transform toe,Transform actor,float dt)
            {
                var heel=ankle.position;
                var ball=toe.position;
                float rise=heel.y-actor.position.y;
                float tip=ball.y-actor.position.y;
                float roll=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.127f,.153f,rise));
                var axis=ball-heel;
                float bearing=Mathf.Atan2(axis.x,axis.z)*Mathf.Rad2Deg;
                // A cut can relocate the entire rig. A quick change of heading
                // only moves the sampled ankle and must not drop the anchor.
                if(tracking && (actor.position-lastRoot).sqrMagnitude>.0625f)this=default;
                lastRoot=actor.position;
                tracking=true;
                if(held && (rise>.168f || tip>.056f))held=false;
                if(!held && rise<.132f && tip<.047f)
                {
                    held=true;
                    heading=bearing+correction;
                    anchor=heel+release+Quaternion.AngleAxis(correction,Vector3.up)*axis*roll;
                    lastRoll=roll;
                }
                if(held)
                {
                    correction=Mathf.DeltaAngle(bearing,heading);
                    var planted=Quaternion.AngleAxis(correction,Vector3.up)*axis;
                    anchor+=planted*(roll-lastRoll);
                    lastRoll=roll;
                    // Rotate the unloaded heel about the ball on toe-off.
                    if(roll>.82f)
                    {
                        heading=Mathf.MoveTowardsAngle(heading,bearing,dt*300);
                        correction=Mathf.DeltaAngle(bearing,heading);
                        planted=Quaternion.AngleAxis(correction,Vector3.up)*axis;
                    }
                    release=anchor-(heel+planted*roll);
                    release.y=0;
                    velocity=Vector3.zero;
                }
                else
                {
                    correction=Mathf.MoveTowards(correction,0,dt*620);
                    release=Vector3.SmoothDamp(release,Vector3.zero,ref velocity,.066f,3.8f,dt);
                }
                // The rounded toe extends beyond the last joint. At mid-swing
                // the tip can graze the floor even with a high ankle. Fade
                // clearance in and out on the measured, unloaded part of the arc.
                float free=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.044f,.065f,tip)) *
                           Mathf.SmoothStep(0,1,Mathf.InverseLerp(.134f,.169f,rise));
                var offset=release;
                if(!held)offset.y=.018f*free;
                if(offset.sqrMagnitude>.00000001f)new Foot(ankle).Restore(actor.forward,offset);
                if(Mathf.Abs(correction)>.001f)ankle.rotation=Quaternion.AngleAxis(correction,Vector3.up)*ankle.rotation;
            }
        }
        // A contact owns its travel distance and stop clock. The manually
        // sampled animation can change underneath this pair of world anchors.
        readonly struct Print
        {
            public readonly Vector3 point;
            public readonly Quaternion rotation;
            public Print(Vector3 p,Quaternion q){point=p;rotation=q;}
            public Print(Transform ankle):this(ankle.position,ankle.rotation){}
            public Print InFrame(Vector3 origin,Quaternion yaw)
                =>new Print(origin+yaw*point,yaw*rotation);
            public static Print Relative(Transform root,Transform ankle)
            {
                var inverse=Quaternion.Inverse(root.rotation);
                return new Print(inverse*(ankle.position-root.position),inverse*ankle.rotation);
            }
        }

        sealed class Arrival
        {
            // The saved idle and first turn pose share the same two shoes.
            // Keep their actual asymmetric offsets and bind rotations.
            Print neutralL,neutralR,left,right;
            Quaternion toeL,toeR;
            Vector3 origin,heading;
            Quaternion facing;
            float distance,stride,travelled,overlap,firstFraction;
            int count,index;
            bool ready,active,swingLeft;
            Vector3 hipOffset,hipVelocity;
            float brakeTime;
            public bool CombinedTurn { get; private set; }
            public void Reset(){active=false;}
            public void Remember(Rig r)
            {
                var l=r["LeftFoot"];var h=r["RightFoot"];
                float height=r.root.position.y+.11875f;
                if(Mathf.Abs(l.position.y-height)>.0005f || Mathf.Abs(h.position.y-height)>.0005f)return;
                neutralL=Print.Relative(r.root,l);
                neutralR=Print.Relative(r.root,h);
                toeL=r["LeftToeBase"].localRotation;
                toeR=r["RightToeBase"].localRotation;
                ready=true;
            }

            void Begin(Rig r,CampusContactDirector contact,Vector3 delta)
            {
                left=new Print(r["LeftFoot"]);right=new Print(r["RightFoot"]);
                if(!ready)
                {
                    neutralL=Print.Relative(r.root,r["LeftFoot"]);
                    neutralR=Print.Relative(r.root,r["RightFoot"]);
                }
                origin=r.root.position;
                distance=delta.magnitude;
                heading=distance>.0001f?delta/distance:r.root.forward;
                facing=Quaternion.LookRotation(heading);
                // Swing the unloaded or trailing shoe first. The initial
                // half stride starts with the feet side by side.
                float rise=left.point.y-right.point.y;
                swingLeft=Mathf.Abs(rise)>.008f?rise>0:Vector3.Dot(right.point-left.point,heading)>=-.006f;
                count=Mathf.Max(1,Mathf.CeilToInt(distance/.515f+.4f));
                stride=distance/(count-.4f);
                // A tiny sidestep can take just one motor tick. Finish its
                // first swing during the existing stop before changing feet.
                float speed=Mathf.Max(.01f,contact.Gameplay.Motor.MoveSpeed);
                overlap=contact.StopClip?Mathf.Clamp((.165f-distance/speed)/Mathf.Max(.001f,contact.StopClip.length),0,.46f):0;
                firstFraction=(distance/speed)/Mathf.Max(.0001f,distance/speed+(contact.StopClip?contact.StopClip.length*overlap:0));
                hipOffset=r["Hips"].position-r.root.position;
                hipVelocity=Vector3.zero;
                CombinedTurn=false;
                brakeTime=0;
                travelled=0;index=0;active=true;
            }

            static Print Swing(Print from,Print to,float t,Print neutral)
            {
                if(t<=0)return from;
                if(t>=1)return to;
                float span=Vector3.Distance(from.point,to.point);
                float amount=Mathf.Clamp01(span/.33f+Quaternion.Angle(from.rotation,to.rotation)/180f);
                float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.065f,.935f,t));
                var angle=Quaternion.Slerp(from.rotation,to.rotation,u);
                var p=Vector3.Lerp(from.point,to.point,u);
                // Turn the heel up about the toe on departure and lower the
                // toe about the heel on arrival. Pitch is in shoe space via
                // the measured neutral ankle rotation, not the bone's X axis.
                float arc=Mathf.Sin(Mathf.PI*t);
                float pitch=amount*arc*(t<.5f?19f:10f)*Mathf.Cos(Mathf.PI*t);
                p.y+=(.032f*amount+.034f*Mathf.Clamp01(span/.52f))*arc;
                var frame=angle*Quaternion.Inverse(neutral.rotation);
                var pivot=frame*new Vector3(0,-.11875f,t<.5f?.146f:-.043f);
                var rock=Quaternion.AngleAxis(pitch,frame*Vector3.right);
                return new Print(p+(pivot-rock*pivot),rock*angle);
            }

            static float LowerBy(Transform ankle,Vector3 goal)
            {
                var knee=ankle.parent;var hip=knee.parent;
                float length=Vector3.Distance(hip.position,knee.position)+Vector3.Distance(knee.position,ankle.position)-.00015f;
                var d=hip.position-goal;
                float height=Mathf.Sqrt(Mathf.Max(0,length*length-d.x*d.x-d.z*d.z));
                return Mathf.Max(0,d.y-height);
            }
            static void Place(Transform ankle,Print pose,Vector3 guide)
            {
                new Foot(ankle).Restore(guide,pose.point-ankle.position,guide);
                ankle.rotation=pose.rotation;
            }

            public void Apply(Rig r,CampusContactDirector contact)
            {
                bool stopping=contact.VisiblePhase=="Stop";
                var delta=contact.StanceDelta;
                if(!active)Begin(r,contact,delta);
                var l=left;var h=right;
                if(distance>.0001f)
                {
                    travelled=stopping?distance:Mathf.Max(travelled,distance-delta.magnitude);
                    // Each intermediate shoe lands midway through its ensuing
                    // support interval. Commit once, even across skipped frames.
                    while(index<count-1 && travelled>=(index+.6f)*stride)
                    {
                        var centre=origin+heading*((index+1.1f)*stride);
                        centre.y=r.root.position.y;
                        if(swingLeft)left=neutralL.InFrame(centre,facing);
                        else right=neutralR.InFrame(centre,facing);
                        index++;swingLeft=!swingLeft;
                    }
                    l=left;h=right;
                    float start=index==0?0:(index-.4f)*stride;
                    float phase=Mathf.InverseLerp(start,(index+.6f)*stride,travelled);
                    bool last=index==count-1;
                    var centreGoal=origin+heading*((index+1.1f)*stride);
                    centreGoal.y=r.root.position.y;
                    var yaw=facing;
                    if(last)
                    {
                        // The controller may settle inside its tolerance,
                        // or still be rotating on a very short move.
                        centreGoal=stopping?r.root.position:r.root.position+delta;
                        var motor=contact.Gameplay.Motor;
                        float remaining=delta.magnitude/Mathf.Max(.01f,motor.MoveSpeed);
                        yaw=stopping?r.root.rotation:Quaternion.RotateTowards(r.root.rotation,facing,motor.TurnSpeed*remaining);
                        if(overlap>0)phase=stopping?
                            Mathf.Lerp(firstFraction,1,contact.StopProgress/overlap):phase*firstFraction;
                    }
                    else phase=Mathf.Clamp01(phase/.94f);
                    if(swingLeft)l=Swing(left,neutralL.InFrame(centreGoal,yaw),phase,neutralL);
                    else h=Swing(right,neutralR.InFrame(centreGoal,yaw),phase,neutralR);
                    if(stopping)
                    {
                        float close=Mathf.InverseLerp(overlap,.86f,contact.StopProgress);
                        float turn=contact.ClosingYaw;
                        CombinedTurn=contact.TurnClip && Mathf.Abs(turn)>.25f && Mathf.Abs(turn)<72f &&
                            (swingLeft ? turn>0 : turn<0);
                        if(CombinedTurn)yaw=Quaternion.AngleAxis(turn,Vector3.up)*yaw;
                        if(swingLeft)h=Swing(right,neutralR.InFrame(centreGoal,yaw),close,neutralR);
                        else l=Swing(left,neutralL.InFrame(centreGoal,yaw),close,neutralL);
                    }
                }
                // Keep both targets inside their actual two-link reach.
                // Only the captured pelvis moves, never the controller.
                var a=r["LeftFoot"];var b=r["RightFoot"];
                var pelvis=r["Hips"];
                if(stopping && contact.StopClip)
                {
                    // Preserve weight across the clip change, using the actual
                    // stop clock so pausing does not advance the recovery.
                    float at=contact.StopProgress*contact.StopClip.length;
                    float tick=Mathf.Max(0,at-brakeTime);
                    var target=pelvis.position-r.root.position;
                    if(tick>0)hipOffset=Vector3.SmoothDamp(hipOffset,target,ref hipVelocity,.105f,1.1f,tick);
                    float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,.97f,contact.StopProgress));
                    pelvis.position=r.root.position+Vector3.Lerp(hipOffset,target,settle);
                    brakeTime=at;
                }
                float drop=Mathf.Max(LowerBy(a,l.point),LowerBy(b,h.point));
                if(drop>0)r["Hips"].position-=Vector3.up*drop;
                hipOffset=pelvis.position-r.root.position;
                Place(a,l,r.root.forward-r.root.right*.08f);
                Place(b,h,r.root.forward+r.root.right*.08f);
                if(ready)
                {
                    r["LeftToeBase"].localRotation=toeL;
                    r["RightToeBase"].localRotation=toeR;
                }
            }
        }
        readonly Arrival arrival=new Arrival();


        Support leftSupport,rightSupport;
        void Balance(Rig r,float weight)
        {
            var hips=r["Hips"];
            var left=new Foot(r["LeftFoot"]);var right=new Foot(r["RightFoot"]);
            var spine=r["Spine02"].rotation;
            var axis=r.root.InverseTransformDirection(hips.right);
            float roll=Mathf.Asin(Mathf.Clamp(axis.y,-1,1))*Mathf.Rad2Deg;
            float twist=Mathf.Atan2(axis.z,axis.x)*Mathf.Rad2Deg;
            var shift=hips.localPosition;
            shift.x=Mathf.Lerp(shift.x,WalkCentre,LateralDamping*weight);
            hips.localPosition=shift;
            r.Offset("Hips",0,twist*TwistDamping*weight,-roll*RollDamping*weight);
            r["Spine02"].rotation=spine;
            left.Restore(r.root.forward);
            right.Restore(r.root.forward);
        }

        static float Beat(float phase,float at,float span)
            =>Mathf.SmoothStep(1,0,Mathf.Abs(phase-at)/span);

        // Carry a little weight through each wrist on the forward swing.
        // Work from anatomical directions because the two bind axes differ.
        static void FollowArm(Rig r, Transform elbow, Transform wrist, Transform knuckle, Transform thumb, float gait)
        {
            Vector3 arm=(wrist.position-elbow.position).normalized;
            Vector3 hand=(knuckle.position-wrist.position).normalized;
            Vector3 line=Vector3.Slerp(arm,-r.root.up,.25f);
            var relax=Quaternion.FromToRotation(hand,line);
            wrist.rotation=Quaternion.Slerp(Quaternion.identity,relax,.85f*gait)*wrist.rotation;
            var axis=(knuckle.position-wrist.position).normalized;
            var current=Vector3.ProjectOnPlane(thumb.position-wrist.position,axis);
            var forward=Vector3.ProjectOnPlane(r.root.forward,axis);
            float twist=Mathf.Clamp(Vector3.SignedAngle(current,forward,axis),-34,34);
            wrist.rotation=Quaternion.AngleAxis(twist*.77f*gait,axis)*wrist.rotation;
        }
        void Student(Rig r,float gait,float motion)
        {
            if(gait>.001f)Balance(r,gait);
            float t=clock%18.7f, rest=1-gait;
            float look=Beat(t,3.5f,1.9f)*rest*motion, read=Beat(t,9.1f,2.1f)*rest*motion;
            float settle=Beat(t,15.3f,2.65f)*rest*motion;
            r.Offset("Spine",1.4f*read,3.6f*look-2*settle,-1.7f*settle);
            r.Offset("Head",7*read-2*look,14*look-9*settle,2.5f*settle-1.8f*read);
            r.Offset("LeftArm",3*rest);
            r.Offset("RightArm",5*rest);
            r.Offset("LeftForeArm",-11*rest-4*read);
            r.Offset("RightForeArm",-15*rest-6*settle);
            r.Offset("LeftHand",4*rest,-3*rest);
            r.Offset("RightHand",5*rest,4*rest);
            if(gait>0)
            {
                FollowArm(r,r["LeftForeArm"],r["LeftHand"],r["LeftMiddle1"],r["LeftThumb3"],gait);
                FollowArm(r,r["RightForeArm"],r["RightHand"],r["RightMiddle1"],r["RightThumb3"],gait);
            }
            r.Curl(Relaxation*(1+.19f*settle)*(1-.92f*deskAttention));
        }
        void Faculty(Rig r,float rest,float motion)
        {
            float t=clock%21.1f;
            float page=Beat(t,4,2.4f)*motion*rest, consider=Beat(t,10.75f,1.95f)*motion*rest;
            float returnLook=Beat(t,17.8f,1.52f)*motion*rest;
            r.Offset("Head",9*page-2*consider+3*returnLook,-8*page+7*consider+3*returnLook,3*consider-2*returnLook);
            r.Offset("LeftHand",-3*rest,6*rest);
            r.Offset("RightHand",-3*rest,-7*rest);
            r.Curl(.23f*rest*Relaxation);
        }
        void Colleague(Rig r,float rest,float motion)
        {
            float t=clock%16.9f;
            float check=Beat(t,2.65f,1.63f)*motion*rest, scan=Beat(t,8,2.21f)*motion*rest;
            float ease=Beat(t,13.5f,1.9f)*motion*rest;
            r.Offset("Head",8*check-2*scan,-9*check+12*scan-4*ease,3*ease);
            r.Offset("Spine",1.5f*check,4*scan-3*check,1.8f*ease);
            r.Offset("LeftArm",6*rest);
            r.Offset("RightArm",3*rest);
            r.Offset("LeftForeArm",-16*rest-8*ease);
            r.Offset("RightForeArm",-9*rest-4*check);
            r.Offset("LeftHand",4*rest);
            r.Offset("RightHand",5*rest);
        }
        void Portrait(bool reduced)
        {
            if(!Coach || !CoachHead || !CoachBody || !Shell)return;
            bool authored=Coach.isActiveAndEnabled && Coach.VisibleState!="Attention";
            if(authored && !reduced)
            {
                Shell.SetBlendShapeWeight(0,0);
                return;
            }
            float t=clock%15.7f,amount=reduced?0:Gestures;
            float turn=Beat(t,2.8f,1.55f),down=Beat(t,8.25f,1.45f),tip=Beat(t,12.4f,1.7f);
            float blink=Beat(t,3.3f,.15f)+Beat(t,7.64f,.14f)+Beat(t,13.1f,.16f);
            CoachBody.localPosition=hoverRest+Vector3.up*(amount*(.012f*Mathf.Sin(1.74f*clock)+.014f*tip));
            CoachBody.localRotation=bodyRest*Quaternion.Euler(0,(2*turn-2*tip)*amount,0);
            CoachHead.localRotation=headRest*Quaternion.Euler(amount*(6*down-2*turn),amount*(6*turn-5*tip),amount*(4*tip-2*turn));
            Shell.SetBlendShapeWeight(0,100*amount*blink);
            if(Coach.PortraitCamera && !Coach.UsePngFallback && Coach.PortraitCamera.targetTexture &&
               (lastReduced!=reduced || (!reduced && (blink>0 || Time.frameCount%2==0))))
                Coach.PortraitCamera.enabled=true;
            lastReduced=reduced;
        }
        void Awake()
        {
            if(CoachHead && CoachBody)
            {
                headRest=CoachHead.localRotation;
                bodyRest=CoachBody.localRotation;
                hoverRest=CoachBody.localPosition;
            }
        }
        // The Animator references survive an editor script reload. The
        // managed bone dictionaries do not. Recover them before LateUpdate
        // without capturing the coach's animated pose as a new rest pose.
        void OnEnable()
        {
            if(!Cast || !Cast.Learner || !Cast.Learner.Learner || !Cast.Lead || !Cast.Colleague)
            {enabled=false;return;}
            learner??=new Rig(Cast.Learner.Learner);
            lead??=new Rig(Cast.Lead);
            peer??=new Rig(Cast.Colleague);
        }
        // Redirect the elbow about the shoulder to wrist axis while preserving
        // both endpoints and the palm's world rotation on the page.
        static void ClearSleeve(Rig r,Transform upper,Transform elbow,Transform wrist,float side)
        {
            Vector3 at=r.root.InverseTransformPoint(elbow.position);
            Vector3 point=r.root.InverseTransformPoint(wrist.position);
            float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.038f,point.x*side));
            if(reach<.001f || at.z>.22f)return;
            var armAxis=(wrist.position-upper.position).normalized;
            var aim=Vector3.ProjectOnPlane(r.root.forward*.97f+r.root.right*(side*.86f)-r.root.up*.48f,armAxis);
            var bend=Vector3.ProjectOnPlane(elbow.position-upper.position,armAxis);
            if(aim.sqrMagnitude<.001f || bend.sqrMagnitude<.000025f)return;
            float angle=Vector3.SignedAngle(bend,aim,armAxis);
            var old=wrist.rotation;
            upper.rotation=Quaternion.AngleAxis(angle*reach*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.13f,at.z)),armAxis)*upper.rotation;
            wrist.rotation=old;
        }

        // Work in metres from the clip stance. Follow the outer corner
        // until the sheet tips over, then let gravity finish the turn.
        static void FolioArm(Rig r, bool left, bool brace, Vector3 edge, float phase, float weight)
        {
            var shoulder=r[left?"LeftArm":"RightArm"];
            var elbow=r[left?"LeftForeArm":"RightForeArm"];
            var wrist=r[left?"LeftHand":"RightHand"];
            var finger=r[left?"LeftMiddle3":"RightMiddle3"];
            var thumb=r[left?"LeftThumb3":"RightThumb3"];
            float side=left?-1:1;
            var tip=finger.position-wrist.position;
            var grip=Quaternion.LookRotation(tip,thumb.position-wrist.position);
            var axis=new Vector3(-.40f*side,-.31f,1);
            Vector3 support=new Vector3(.408f*side,.976f,.212f);
            if(brace)axis=new Vector3(.18f*side,-1.12f,1);
            else
            {
                float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.535f,.91f,phase));
                axis.x=side*Mathf.Lerp(-.44f,.07f,Mathf.SmoothStep(0,1,phase*2));
                axis.y-=.16f*Mathf.Sin(Mathf.PI*phase);
                var follow=r.root.InverseTransformPoint(edge)-axis.normalized*tip.magnitude;
                follow.y+=.012f;
                // Hold the forearm in front of the torso on the return arc.
                follow.z=Mathf.Max(follow.z,.208f+.064f*Mathf.Sin(Mathf.PI*phase));
                support=Vector3.Lerp(follow,new Vector3(.175f*side,.982f,.25f),release);
                support.y+=.086f*Mathf.Sin(Mathf.PI*release);
                axis.x-=side*release*.38f;
            }
            var toHand=Quaternion.LookRotation(r.root.TransformDirection(axis),
                r.root.TransformDirection(new Vector3(-side,-.18f,0)));
            var pose=Quaternion.Slerp(wrist.rotation,toHand*Quaternion.Inverse(grip)*wrist.rotation,weight);
            SolveArm(r,shoulder,elbow,wrist,side,support,pose,weight);
        }

        // At the review desk, follow the discussion with an open hand.
        // Targets are relative to the learner, not the inspection camera.
        static void Attend(Rig r,bool left,float weight,float lift)
        {
            var shoulder=r[left?"LeftArm":"RightArm"];
            var elbow=r[left?"LeftForeArm":"RightForeArm"];
            var wrist=r[left?"LeftHand":"RightHand"];
            var tip=r[left?"LeftMiddle3":"RightMiddle3"];
            var thumb=r[left?"LeftThumb3":"RightThumb3"];
            float side=left?-1:1;
            var grip=Quaternion.LookRotation(tip.position-wrist.position,thumb.position-wrist.position);
            var aim=r.root.TransformDirection(new Vector3(-side*.32f,-.19f+lift*.14f,1));
            var across=r.root.TransformDirection(new Vector3(-side,.13f+lift*.24f,0));
            var pose=Quaternion.Slerp(wrist.rotation,Quaternion.LookRotation(aim,across)*Quaternion.Inverse(grip)*wrist.rotation,weight);
            var support=new Vector3(side*(left?.242f:.218f),(left?.902f:.983f)+lift*.036f,left?.242f:.286f);
            SolveArm(r,shoulder,elbow,wrist,side,support,pose,weight);
        }

        static void SolveArm(Rig r,Transform shoulder,Transform elbow,Transform wrist,float side,Vector3 support,Quaternion pose,float weight)
        {
            var target=Vector3.Lerp(wrist.position,r.root.TransformPoint(support),weight);
            Vector3 origin=shoulder.position;
            float a=Vector3.Distance(origin,elbow.position),b=Vector3.Distance(elbow.position,wrist.position);
            var aim=(target-origin).normalized;
            float reach=Mathf.Clamp(Vector3.Distance(origin,target),Mathf.Abs(a-b)+.001f,a+b-.0002f);
            var pole=r.root.TransformDirection(new Vector3(1.28f*side,-.42f,-.55f));
            var guide=Vector3.ProjectOnPlane(pole,aim).normalized;
            var plane=Vector3.ProjectOnPlane(elbow.position-origin,aim);
            if(plane.sqrMagnitude>.000001f && weight<1)
                guide=Vector3.Slerp(plane.normalized,guide,weight).normalized;
            float along=(a*a-b*b+reach*reach)/(2*reach);
            var bend=aim*along+guide*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-origin,bend)*shoulder.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,origin+aim*reach-elbow.position)*elbow.rotation;
            wrist.rotation=pose;
        }

        void ClearOffsets()
        {
            learner?.Clear();
            lead?.Clear();
            peer?.Clear();
        }
        void Update()
        {
            if(Cast && Cast.UI && Cast.UI.Lifecycle?.Paused!=true)ClearOffsets();
        }
        static readonly int Shoes=Shader.PropertyToID("_CollegeShoes");
        static readonly int SoleEnds=Shader.PropertyToID("_CollegeSoleEnds");
        static readonly int Lift=Shader.PropertyToID("_CollegeLift");
        void OnDisable()
        {
            ClearOffsets();
            leftSupport=rightSupport=default;
            arrival.Reset();
            Shader.SetGlobalVector(Lift, Vector4.zero);
        }
        void GroundLearner()
        {
            Vector3 l=learner["LeftFoot"].position,r=learner["RightFoot"].position;
            Vector3 a=learner["LeftToeBase"].position,b=learner["RightToeBase"].position;
            Shader.SetGlobalVector(Shoes,new Vector4(l.x,l.z,r.x,r.z));
            Shader.SetGlobalVector(SoleEnds,new Vector4(a.x,a.z,b.x,b.z));
            // Falloff to the actual soles of the court shoes, in metres.
            Shader.SetGlobalVector(Lift,new Vector4(
                1-Mathf.InverseLerp(.122f,.27f,l.y),1-Mathf.InverseLerp(.04f,.18f,a.y),
                1-Mathf.InverseLerp(.122f,.27f,r.y),1-Mathf.InverseLerp(.04f,.18f,b.y)));
        }
        void LateUpdate()
        {
            if(!Cast || !Cast.UI || Cast.UI.Lifecycle?.Paused==true)return;
            bool reduced=Cast.UI.Applied?.ReducedMotion==true;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(!reduced)clock+=dt;
            Portrait(reduced);
            if(!Cast.isActiveAndEnabled || !Cast.UI.Host || Cast.UI.Host.Session==null){GroundLearner();return;}
            float motion=reduced?0:Gestures;
            learner.Capture();
            lead.Capture();
            peer.Capture();
            var contact=Cast.Learner;
            bool arriving=contact.Busy && (contact.VisiblePhase=="Travel" || contact.VisiblePhase=="Stop");
            if(!arriving)arrival.Reset();
            if(!contact.Busy || contact.VisiblePhase=="Travel")
            {
                var motor=contact.Gameplay.Motor;
                float speed=Mathf.Clamp01(motor.CurrentSpeed/Mathf.Max(.01f,motor.MoveSpeed));
                travel=Mathf.MoveTowards(travel,speed,dt*6);
                Student(learner,travel,motion);
                if(speed<.001f && travel<.001f)arrival.Remember(learner);
                if(!arriving && travel>.001f)
                {
                    leftSupport.Apply(learner["LeftFoot"],learner["LeftToeBase"],learner.root,dt);
                    rightSupport.Apply(learner["RightFoot"],learner["RightToeBase"],learner.root,dt);
                }
                else leftSupport=rightSupport=default;
            }
            else
            {
                travel=0;
                leftSupport=rightSupport=default;
                if(contact.VisiblePhase=="Turn")StepAcross(learner,contact,arrival);
                if(contact.VisiblePhase=="Contact" || contact.VisiblePhase=="Recovery" || contact.VisiblePhase=="Approach")
                {
                    var r=learner;
                    if(contact.ReadFolio(out bool left,out var edge,out var phase,out var blend))
                    {
                        FolioArm(r,left,false,edge,phase,blend);
                        FolioArm(r,!left,true,edge,phase,blend);
                    }
                    else
                    {
                        ClearSleeve(r,r["RightArm"],r["RightForeArm"],r["RightHand"],1);
                        ClearSleeve(r,r["LeftArm"],r["LeftForeArm"],r["LeftHand"],-1);
                    }
                }
            }
            if(arriving)arrival.Apply(learner,contact);
            GroundLearner();
            // Only blend from settled free hands. Prop clips always have priority.
            bool free=!contact.Busy && travel<.02f;
            var relative=Cast.Lead.transform.InverseTransformPoint(learner.root.position);
            bool facing=Vector3.Dot(learner.root.forward,Cast.Lead.transform.forward)<-.94f;
            bool nearDesk=free && facing && Mathf.Abs(relative.x)<.34f && relative.z>1.56f && relative.z<1.85f;
            float target=nearDesk && Cast.UI.PhysicalReviewRoomVisible?1:0;
            deskAttention=!free?0:reduced?target:Mathf.MoveTowards(deskAttention,target,dt*2.8f);
            if(deskAttention>0)
            {
                float amount=Mathf.SmoothStep(0,1,deskAttention);
                Attend(learner,true,amount,motion*Beat(clock%7.3f,2.5f,1.1f));
                Attend(learner,false,amount,motion*Beat(clock%9.2f,5.7f,.92f));
            }
            bool atDesk=!Cast.Busy && Cast.LeadPhase=="SeatedIdle";
            leadRest=atDesk?Mathf.MoveTowards(leadRest,1,dt*4):0;
            if(leadRest>0)Faculty(lead,leadRest,motion);
            if(Cast.Busy && (Cast.LeadPhase=="PointCurrentPair" || Cast.LeadPhase=="RecoverPoint"))
            {
                float u=Mathf.SmoothStep(0,1,Cast.LeadProgress);
                if(Cast.LeadPhase=="RecoverPoint")u=1-u;
                // Keep the index straight. Bend the other fingers in a relaxed fan.
                for(int j=15;j<24;j++)
                {
                    var joint=lead.fingers[j];
                    float bend=(j%3==0?21:j%3==1?41:18)*(1+.08f*(j/3-5));
                    if(joint)joint.localRotation*=Quaternion.AngleAxis(-u*bend,Vector3.right);
                }
            }
            if(Study)Study.Blink=motion*(Beat(clock%9.7f,2.25f,.14f)+Beat(clock%9.7f,7,.16f));
            if(LearnerStudy)LearnerStudy.Blink=motion*(Beat(clock%10.4f,3.37f,.145f)+Beat(clock%10.4f,8.22f,.15f));
            if(ColleagueStudy)ColleagueStudy.Blink=motion*(Beat(clock%11.3f,1.91f,.155f)+Beat(clock%11.3f,6.35f,.16f)+Beat(clock%11.3f,10.11f,.135f));
            peerRest=Cast.ColleaguePhase=="Idle"?Mathf.MoveTowards(peerRest,1,dt*4):0;
            if(peerRest>0)Colleague(peer,peerRest,motion);
        }
    }
}
