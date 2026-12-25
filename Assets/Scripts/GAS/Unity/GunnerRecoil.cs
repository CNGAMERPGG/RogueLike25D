using UnityEngine;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(40)]public sealed class GunnerRecoil:MonoBehaviour
    {
        private GunnerCombat gun;private CharacterController body;private Vector3 direction;private float age,duration,distance;public bool Active{get;private set;}public float Fraction=>Active?1-Mathf.Clamp01(age/duration):0;public Vector3 LastStep{get;private set;}
        public static void Kick(GunnerCombat gun,Vector3 direction,float distance,float seconds)
        {
            var recoil=gun.GetComponent<GunnerRecoil>();if(!recoil)recoil=gun.gameObject.AddComponent<GunnerRecoil>();recoil.gun=gun;recoil.body=gun.GetComponent<CharacterController>();recoil.direction=direction.normalized;recoil.distance=distance;recoil.duration=Mathf.Max(.05f,seconds);recoil.age=0;recoil.Active=true;
        }
        private static float Ease(float t)=>1-Mathf.Pow(1-Mathf.Clamp01(t),3);
        private void Update()
        {
            LastStep=Vector3.zero;if(!Active||Time.deltaTime<=0||PlayerProgression.ChoiceOpen||CharacterSelection.IsOpen)return;
            if(!gun||!body||!body.enabled||VictoryScreen.IsOpen||gun.Actor.Model.Tags.Has("State.Dead")||gun.Actor.Model.Tags.Has("State.Stunned")||gun.Actor.Model.Tags.Has("State.Rooted")){Active=false;return;}
            float before=Ease(age/duration);age=Mathf.Min(duration,age+Time.deltaTime);var start=transform.position;body.Move(direction*distance*(Ease(age/duration)-before));foreach(var arena in FindObjectsByType<BossArenaController>())arena.ConstrainPlayer();LastStep=transform.position-start;Active=age<duration;
        }
        private void OnDisable(){Active=false;LastStep=Vector3.zero;}
    }
}
