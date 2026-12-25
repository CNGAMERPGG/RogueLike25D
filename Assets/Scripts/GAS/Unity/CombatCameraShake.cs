using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(1000)]
    public sealed class CombatCameraShake : MonoBehaviour
    {
        [Range(0,1)]public float intensity=1;
        private readonly CriticalShakeEnvelope envelope=new CriticalShakeEnvelope();
        private Vector3 offset;
        public float Remaining=>envelope.Remaining;
        public Vector3 AppliedOffset=>offset;
        public int CriticalImpacts{get;private set;}
        public int AcceptedImpulses=>envelope.Accepted;
        public int MergedImpacts=>envelope.Merged;
        public static void CriticalHit()
        {
            var camera=Camera.main;if(!camera)return;
            var shake=camera.GetComponent<CombatCameraShake>();
            if(!shake)shake=camera.gameObject.AddComponent<CombatCameraShake>();
            shake.Impulse();
        }
        public void Impulse()
        {
            if(!isActiveAndEnabled||Time.deltaTime<=0||Time.timeScale<=0||PlayerProgression.ChoiceOpen)return;
            CriticalImpacts++;envelope.TryImpulse();
        }
        private void RemoveOffset(){transform.position-=offset;offset=Vector3.zero;}
        private void Update(){RemoveOffset();}
        private void LateUpdate()
        {
            if(Time.deltaTime<=0||Time.timeScale<=0||PlayerProgression.ChoiceOpen)return;
            envelope.Advance(Time.deltaTime);if(envelope.Remaining<=0)return;
            float fade=envelope.Remaining/CriticalShakeEnvelope.Duration;
            float age=CriticalShakeEnvelope.Duration-envelope.Remaining;
            float amplitude=.10f*intensity*fade*fade;
            offset=(transform.right*Mathf.Sin(age*127+.6f)+transform.up*Mathf.Sin(age*173+1.9f)*.7f)*amplitude;
            transform.position+=offset;
        }
        private void OnDisable(){RemoveOffset();envelope.Reset();}
    }
}
