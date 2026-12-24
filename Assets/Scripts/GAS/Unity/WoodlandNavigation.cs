using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WoodlandNavigation:MonoBehaviour
    {
        private static readonly RaycastHit[] hits=new RaycastHit[32];
        private int preferredSide=1;
        public static Vector3 Steer(AbilitySystemComponent actor,CharacterController body,Vector3 desired)
        {
            var environment=WoodlandEnvironment.Current;
            if(!environment||!environment.library||desired.sqrMagnitude<0.001f)return desired;
            var navigation=actor.GetComponent<WoodlandNavigation>();if(!navigation)navigation=actor.gameObject.AddComponent<WoodlandNavigation>();
            return navigation.Resolve(body,desired,1<<environment.library.obstacleLayer);
        }
        private Vector3 Resolve(CharacterController body,Vector3 desired,int mask)
        {
            if(Clear(body,desired,mask))return desired;
            float[] angles={35,65,95,130};
            foreach(float angle in angles)for(int pass=0;pass<2;pass++)
            {
                int side=pass==0?preferredSide:-preferredSide;
                var candidate=Quaternion.AngleAxis(angle*side,Vector3.up)*desired;
                if(!Clear(body,candidate,mask))continue;preferredSide=side;return candidate;
            }
            return Vector3.zero;
        }
        private bool Clear(CharacterController body,Vector3 direction,int mask)
        {
            float radius=body.radius*Mathf.Abs(body.transform.lossyScale.x)+0.05f;
            Vector3 foot=body.transform.position;foot.y=0;
            int count=Physics.CapsuleCastNonAlloc(foot+Vector3.up*0.45f,foot+Vector3.up*1.3f,radius,direction.normalized,hits,0.9f,mask,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(hits[i].collider&&hits[i].collider.GetComponent<WoodlandProp>())return false;
            return true;
        }
    }
}
