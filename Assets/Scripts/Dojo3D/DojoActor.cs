using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    // The motion data and the strike timings come from the same 60 Hz skeleton bake.
    // Horizontal travel and jump elevation are applied by the motor, never by the mesh.
    internal sealed class DojoActor : IDisposable
    {
#pragma warning disable 0649
        [Serializable] internal class Cut
        {
            public float a,b,hit,yaw;
            public int damage;
        }

        [Serializable] internal class Move
        {
            public string id,key,label,dominant,motion;
            public int rank;
            public float duration,join,seat,contact,reach,radius,angle,width,lift,hang,landing;
            public Cut[] cuts;
            [NonSerialized] public float[] samples;
            [NonSerialized] public int frames;

            public bool MobileAttack => motion is "jump" or "dash";
            public bool LandingSlam(int cut) => id=="JD" ||
                (motion=="jump" && key=="cleave" && cut==cuts.Length-1);
            public bool Evading(float time) => id=="dash" ? time<=.164f :
                (motion=="dash" || id.Length==2 && id.Contains("F")) && time<=.09f;
            public float FrameAt(float t) => Mathf.Clamp01(t/duration)*(frames-1);

            public float TravelAt(float t)
            {
                float frame=FrameAt(t);
                int i=Math.Min(frames-2,(int)frame);
                int stride=samples.Length/frames;
                return Mathf.LerpUnclamped(samples[i*stride],samples[(i+1)*stride],frame-i);
            }
        }
#pragma warning restore 0649
        readonly Transform[] bones;
        readonly DojoArtPose.Joint[] joints;
        readonly Vector3[] startPos,startScale;
        readonly Quaternion[] startRot;
        readonly Dictionary<string,Move> moves=new Dictionary<string,Move>();
        readonly Mesh mesh;
        readonly Material ink;
        readonly Transform edge;
        public Transform Body {get;}
        public Vector3 Hilt => edge.position;
        public Vector3 Tip => edge.TransformPoint(new Vector3(-.113f,1.286f,0));
        public Move this[string id] => moves[id];
        public bool Contains(string id) => moves.ContainsKey(id);
        static string Text(BinaryReader r) => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

        public DojoActor(Transform parent)
        {
            Body=new GameObject("Soot • 太刀").transform;
            Body.SetParent(parent,false);
            var bytes=Resources.Load<TextAsset>("Dojo3D/Soot");
            using var r=new BinaryReader(new MemoryStream(bytes.bytes));
            if (r.ReadInt32()!=305) throw new InvalidDataException("Dojo model version");
            int n=r.ReadInt32();
            bones=new Transform[n];
            joints=new DojoArtPose.Joint[n];
            startPos=new Vector3[n];
            startRot=new Quaternion[n];
            startScale=new Vector3[n];
            var bind=new Matrix4x4[n];
            for (int j=0;j<n;j++)
            {
                var node=bones[j]=new GameObject(Text(r)).transform;
                joints[j]=DojoArtPose.Bind(node.name);
                int par=r.ReadInt32();
                node.SetParent(par<0 ? Body : bones[par],false);
                if (node.name=="Blade_Edge") edge=node;
                for (int k=0;k<16;k++) bind[j][k]=r.ReadSingle();
            }
            int size=r.ReadInt32();
            var pos=new Vector3[size];
            var normal=new Vector3[size];
            var color=new Color[size];
            var weights=new BoneWeight[size];
            for (int j=0;j<size;j++)
            {
                pos[j]=V(r);normal[j]=V(r);
                color[j]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
                weights[j]=new BoneWeight
                {
                    boneIndex0=r.ReadInt32(),weight0=r.ReadSingle(),boneIndex1=r.ReadInt32(),weight1=r.ReadSingle(),
                    boneIndex2=r.ReadInt32(),weight2=r.ReadSingle(),boneIndex3=r.ReadInt32(),weight3=r.ReadSingle()
                };
            }
            var indices=new int[r.ReadInt32()];
            for (int i=0;i<indices.Length;i++) indices[i]=r.ReadInt32();
            mesh=new Mesh {name="Soot",vertices=pos,normals=normal,colors=color,bindposes=bind,boneWeights=weights,triangles=indices};
            ink=new Material(Shader.Find("Moonwell/Dojo3D/Cat"));
            var skin=Body.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.bones=bones;skin.rootBone=bones[0];skin.sharedMesh=mesh;skin.sharedMaterial=ink;
            skin.localBounds=new Bounds(Vector3.up,Vector3.one*12);
            skin.updateWhenOffscreen=true;
            ReadMotions(r);
            // Read the add-on against this exact skeleton. A stale pack must not
            // silently bind a channel to another bone when an artist edits the rig.
            var mobile=Resources.Load<TextAsset>("Dojo3D/SootMobility");
            if (!mobile) throw new InvalidDataException("Missing Dojo3D/SootMobility.bytes");
            using var extra=new BinaryReader(new MemoryStream(mobile.bytes));
            if(extra.ReadInt32()!=306 || extra.ReadInt32()!=n) throw new InvalidDataException("Dojo mobility version");
            foreach(var bone in bones)
                if(Text(extra)!=bone.name) throw new InvalidDataException("Dojo mobility skeleton: "+bone.name);
            ReadMotions(extra);
            DojoWeaponRules.Default.ValidateClips(Contains);
            Sample(moves["idle"],0,1);
        }

        void ReadMotions(BinaryReader r)
        {
            int n=bones.Length;
            int count=r.ReadInt32();
            for (int j=0;j<count;j++)
            {
                var move=JsonUtility.FromJson<Move>(Text(r));
                move.frames=r.ReadInt32();
                move.samples=new float[move.frames*(2+n*10)];
                int len=move.samples.Length*4;
                if (r.Read(System.Runtime.InteropServices.MemoryMarshal.AsBytes(move.samples.AsSpan()))!=len)
                    throw new EndOfStreamException(move.id);
                moves.Add(move.id,move);
            }
            if(r.BaseStream.Position!=r.BaseStream.Length) throw new InvalidDataException("Trailing Dojo motion data");
        }
        internal void SetHurt(float value) => ink.SetFloat("_Hurt",value);

        public void Capture()
        {
            for (int j=0;j<bones.Length;j++)
            {
                startPos[j]=bones[j].localPosition;startScale[j]=bones[j].localScale;startRot[j]=bones[j].localRotation;
            }
        }
        public Vector2 Sample(Move move,float t,float blend,DojoArt art=DojoArt.None)
        {
            float frame=move.FrameAt(t);
            int i=Math.Min(move.frames-2,(int)frame),stride=2+10*bones.Length;
            int a=i*stride,b=a+stride;
            float u=frame-i;
            float[] d=move.samples;
            float Next() => Mathf.LerpUnclamped(d[a++],d[b++],u);
            Quaternion Q(int j) => new Quaternion(d[j],d[j+1],d[j+2],d[j+3]);
            Vector3 Vec() => new Vector3(Next(),Next(),Next());
            Vector2 root=new Vector2(Next(),Next());
            bool variant=art!=DojoArt.None && move.cuts.Length>0;
            var offsets=variant ? new DojoArtPose(art,move,t) : default;
            for (int j=0;j<bones.Length;j++)
            {
                var p=Vec();
                var q=Quaternion.Lerp(Q(a),Q(b),u);
                a+=4;b+=4;
                var s=Vec();
                if (variant && joints[j]!=DojoArtPose.Joint.Other)
                {
                    var basis=joints[j]==DojoArtPose.Joint.Shoulder
                        ? Quaternion.Inverse(bones[j].parent.rotation)*Body.rotation : Quaternion.identity;
                    q=offsets.Apply(joints[j],q,basis);
                }
                if (blend<1)
                {
                    p=Vector3.Lerp(startPos[j],p,blend);
                    q=Quaternion.Slerp(startRot[j],q,blend);
                    s=Vector3.Lerp(startScale[j],s,blend);
                }
                bones[j].SetLocalPositionAndRotation(p,q);
                bones[j].localScale=s;
            }
            return root;
        }
        public void Dispose()
        {
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(ink);
        }
    }
}
