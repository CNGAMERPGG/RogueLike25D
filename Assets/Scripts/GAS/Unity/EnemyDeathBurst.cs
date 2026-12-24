using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class EnemyDeathBurst:MonoBehaviour
    {
        private Material material;private float age;
        public static void Spawn(Vector3 point,Color color)
        {
            var root=new GameObject("Enemy dissolving fragments",typeof(ParticleSystem));
            root.transform.position=point;
            var effect=root.AddComponent<EnemyDeathBurst>();
            var particles=root.GetComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;main.loop=false;main.playOnAwake=false;main.duration=0.8f;main.maxParticles=32;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=new ParticleSystem.MinMaxCurve(0.35f,0.7f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(0.5f,1.5f);
            main.startSize=new ParticleSystem.MinMaxCurve(0.05f,0.13f);main.startColor=Color.Lerp(color,new Color(1,0.7f,0.25f),0.5f);
            main.gravityModifier=-0.06f;
            var emission=particles.emission;emission.enabled=false;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=0.4f;
            var fade=particles.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(color,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(gradient);
            effect.material=new Material(Resources.Load<Material>("Gameplay/SwordSlash"));
            var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=effect.material;
            renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            particles.Play();particles.Emit(24);
        }
        private void Update(){if(PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;if(age>0.95f)Destroy(gameObject);}
        private void OnDestroy(){if(material)Destroy(material);}
    }
}
