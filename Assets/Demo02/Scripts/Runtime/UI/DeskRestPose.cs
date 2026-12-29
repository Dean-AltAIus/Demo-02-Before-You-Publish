using UnityEngine;

namespace Altaius.Demo02.UI
{
    // The generic rig is sampled by NpcInteractionDirector. Relax the elbow poles
    // only in the desk rest pose. Leave the authored packet handoff path intact.
    [DisallowMultipleComponent, DefaultExecutionOrder(35)]
    public sealed class DeskRestPose : MonoBehaviour
    {
        public NpcInteractionDirector Director;
        public Transform Head;
        [Range(0,14)] public float Lift=8f;
        public Transform LeftArm,LeftElbow,LeftHand,RightArm,RightElbow,RightHand;
        [Range(0,1)] public float Blend=.94f;
        [Range(0,.085f)] public float Reach=.058f;
        [Range(0,.025f)] public float Settle=.009f;
        float weight=1;
        void LateUpdate()
        {
            if(!Director||!Director.isActiveAndEnabled||!Director.Lead||Director.UI.Lifecycle?.Paused==true)return;
            float desired=Director.LeadPhase=="SeatedIdle"&&!Director.Busy?1:0;
            weight=Mathf.MoveTowards(weight,desired,Time.unscaledDeltaTime*6);
            if(Director.Busy && Director.Packet)FitPacket(Director.LeadPhase,Director.LeadProgress);
            else if(weight>.001f)ApplyRest(weight);
            // Start from the sampled neck each frame. Never accumulate a rotation while paused.
            if(Head && weight>0 && Director.LeadPhase=="SeatedIdle" && Director.UI.PhysicalReviewRoomVisible)
            {
                var forward=Director.Lead.transform.forward;
                var axis=Director.Lead.transform.right;
                float current=Vector3.SignedAngle(forward,Vector3.ProjectOnPlane(Head.forward,axis),axis);
                Head.rotation=Quaternion.AngleAxis(-Mathf.Clamp(current+.8f,0,Lift)*weight,axis)*Head.rotation;
            }
        }
        // Retain the sampled fingers, clip timing and the single authored packet.
        // Only solve the two arm chains. The left wrist follows the opening
        // board and the right supports the page block, then indicates the pair.
        Transform front, back, leftTip, rightTip, leftThumb, rightThumb;
        [Range(.12f,.23f)] public float SleeveClearance=.176f;
        [Range(0f,.06f)] public float FingerClearance=.014f;

        void BindGrip()
        {
            foreach(var mesh in Director.Packet.GetComponentsInChildren<MeshFilter>(true))
            {
                if(mesh.name=="Front cover")front=mesh.transform;
                if(mesh.name=="Back cover")back=mesh.transform;
            }
            foreach(var bone in Director.Lead.GetComponentsInChildren<Transform>(true))
            {
                if(bone.name=="LeftMiddle3")leftTip=bone;
                if(bone.name=="RightIndex3")rightTip=bone;
                if(bone.name=="LeftThumb3")leftThumb=bone;
                if(bone.name=="RightThumb3")rightThumb=bone;
            }
        }

        static float Ease(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));

        public void FitPacket(string phase,float progress)
        {
            if(!front||!back)BindGrip();
            if(!front||!back||!leftTip||!rightTip||!leftThumb||!rightThumb)return;
            var root=Director.Lead.transform;
            float grip=phase=="PickupPacket"?Ease(progress*2.1f):
                phase=="RecoverToReady"?1-Ease(progress):1;
            float point=phase=="PointCurrentPair"?Ease(progress):
                phase=="RecoverPoint"?1-Ease(progress):0;
            var page=root.InverseTransformPoint(back.position);
            var raised=Ease((page.y-.823f)/.074f);
            var coverNormal=root.InverseTransformDirection(front.forward);
            // Follow the physical hinge. Slide across the board as it opens,
            // keeping the finger pads against the near edge, including on return.
            float open=Ease((1-Vector3.Dot(front.forward,back.forward))*.5f);
            float turn=Mathf.Abs(coverNormal.x);
            float reading=open*raised;
            float along=Mathf.Lerp(.084f,-.098f,open);
            var left=root.InverseTransformPoint(front.TransformPoint(new Vector3(
                along,Mathf.Lerp(-.089f,-.044f,reading),FingerClearance)));
            left.y+=open*(1-raised)*.009f;
            // As the cover rises through vertical, clear its surface with
            // the index and ring pads, including the faster closing sweep.
            float clearance=phase=="ReturnPacket"?.026f:.013f;
            left+=coverNormal*(turn*turn*clearance);
            // Set the support below the back board only when it clears the desk.
            // A plane-relative offset keeps the same purchase through pitch.
            float slope=1-Mathf.Clamp01(Vector3.Dot(back.forward,root.up));
            var right=root.InverseTransformPoint(back.TransformPoint(new Vector3(
                -.097f,-.074f,Mathf.Lerp(.019f,-.008f,raised)-slope*.019f)));
            right.y=Mathf.Max(.838f,right.y);
            right=Vector3.Lerp(right,page+new Vector3(-.004f,.019f,-.035f),point);
            var axisL=new Vector3(.66f,-.25f+.67f*reading,1);
            var axisR=new Vector3(-.55f-.24f*point,-.25f+.48f*raised-.35f*point,1);
            ReachBoard(LeftArm,LeftElbow,LeftHand,leftTip,leftThumb,-1,left,axisL,grip,raised,0);
            ReachBoard(RightArm,RightElbow,RightHand,rightTip,rightThumb,1,right,axisR,grip,raised,point);
        }

        void ReachBoard(Transform arm,Transform elbow,Transform wrist,Transform finger,
            Transform thumb,int side,Vector3 target,Vector3 axis,float grip,float lifted,float point)
        {
            if(!arm||!elbow||!wrist)return;
            var root=Director.Lead.transform;
            var tip=finger.position-wrist.position;
            var local=target-axis.normalized*tip.magnitude;
            local.x=side*Mathf.Max(Mathf.Abs(local.x),.143f);
            local.z=Mathf.Max(local.z,SleeveClearance);
            local.y=Mathf.Max(.843f,local.y);
            var rest=new Vector3(side*.22f,.846f,.246f);
            local=Vector3.Lerp(rest,local,grip);
            local.y+=.048f*Mathf.Sin(grip*Mathf.PI)+.042f*Mathf.Sin(point*Mathf.PI);
            var goal=root.TransformPoint(local);
            var a=arm.position;
            float ab=Vector3.Distance(a,elbow.position),bc=Vector3.Distance(elbow.position,wrist.position);
            var line=(goal-a).normalized;
            float d=Mathf.Clamp((goal-a).magnitude,Mathf.Abs(ab-bc)+.001f,ab+bc-.003f);
            float along=(ab*ab-bc*bc+d*d)/(2*d);
            var pole=Vector3.ProjectOnPlane(root.right*(side*.63f)-root.forward*.31f-Vector3.up,line).normalized;
            var bend=line*along+pole*Mathf.Sqrt(Mathf.Max(0,ab*ab-along*along));
            var source=Quaternion.LookRotation(tip,thumb.position-wrist.position);
            var aim=Vector3.Slerp(root.TransformDirection(new Vector3(0,-.13f,1)),
                (root.TransformPoint(target)-a-line*d).normalized,grip);
            var across=root.TransformDirection(new Vector3(-side,.08f,0));
            if(side==-1)across=Vector3.Slerp(across,root.TransformDirection(new Vector3(.32f,1,0)),lifted);
            if(side==1)across=Vector3.Slerp(across,root.TransformDirection(new Vector3(.22f,1,0)),lifted);
            var hand=Quaternion.LookRotation(aim,across)*Quaternion.Inverse(source)*wrist.rotation;
            arm.rotation=Quaternion.FromToRotation(elbow.position-a,bend)*arm.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,a+line*d-elbow.position)*elbow.rotation;
            wrist.rotation=hand;
        }

        public void ApplyRest(float amount)
        {
            Fit(LeftArm,LeftElbow,LeftHand,-1,amount*Blend);
            Fit(RightArm,RightElbow,RightHand,1,amount*Blend);
        }
        void Fit(Transform arm,Transform elbow,Transform hand,int side,float amount)
        {
            if(!arm||!elbow||!hand)return;
            var root=Director.Lead.transform;
            var a=arm.position;var e=elbow.position;var h=hand.position;
            float upper=Vector3.Distance(a,e),lower=Vector3.Distance(e,h);
            var delta=h+root.forward*Reach-Vector3.up*Settle-a;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.003f);
            if(d<.001f)return;
            var direction=delta.normalized;
            var pole=Vector3.ProjectOnPlane(-Vector3.up+root.right*(side*.4f)-root.forward*.35f,direction).normalized;
            float mid=(upper*upper-lower*lower+d*d)/(2*d);
            var bend=a+direction*mid+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-mid*mid));
            var wrist=hand.rotation;
            var upperRotation=arm.localRotation;var lowerRotation=elbow.localRotation;
            arm.rotation=Quaternion.FromToRotation(e-a,bend-a)*arm.rotation;
            elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,a+direction*d-elbow.position)*elbow.rotation;
            arm.localRotation=Quaternion.Slerp(upperRotation,arm.localRotation,amount);
            elbow.localRotation=Quaternion.Slerp(lowerRotation,elbow.localRotation,amount);
            hand.rotation=wrist;
        }
    }
}
