using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed class ForestRoomTestEnemy : MonoBehaviour, IForestRoomCombatant
    {
        private static readonly List<ForestRoomTestEnemy> active = new List<ForestRoomTestEnemy>();
        public event Action<IForestRoomCombatant> Defeated;
        public GameObject GameObject => gameObject;
        public bool Ranged { get; private set; }
        public float Health { get; private set; }

        private Transform target;
        private ForestRoomGate gate;
        private float speed;
        private bool defeated;
        private float contactCooldown;
        private Renderer bodyRenderer;

        public void Initialize(Transform targetTransform, ForestRoomGate owner, bool ranged, int seed)
        {
            target = targetTransform;
            gate = owner;
            Ranged = ranged;
            Health = ranged ? 3f : 4f;
            speed = ranged ? 1.3f : 1.8f;
            bodyRenderer = GetComponent<Renderer>();
            if (bodyRenderer) bodyRenderer.sharedMaterial = ForestRoomTestMaterials.GetEnemyMaterial(ranged);
            transform.localScale = ranged ? new Vector3(0.7f, 1.0f, 0.7f) : new Vector3(0.9f, 1.15f, 0.9f);
            active.Add(this);
        }

        private void Update()
        {
            if (defeated || !target) return;
            Vector3 delta = target.position - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance > (Ranged ? 4.3f : 1.2f))
            {
                transform.position += delta.normalized * speed * Time.deltaTime;
                transform.position = new Vector3(transform.position.x, 0.65f, transform.position.z);
            }
            else if (contactCooldown <= 0f)
            {
                var player = target.GetComponent<ForestRoomTestPlayer>();
                if (player) player.ReceiveDamage(Ranged ? 2 : 1);
                contactCooldown = 0.65f;
            }
            contactCooldown -= Time.deltaTime;
        }

        public void ApplyDamage(float damage)
        {
            if (defeated || damage <= 0f) return;
            Health -= damage;
            if (Health <= 0f) Defeat();
        }

        public void DefeatForVerification()
        {
            if (!defeated) Defeat();
        }

        public static int DamageNearby(Vector3 origin, float radius, float damage)
        {
            int count = 0;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var enemy = active[i];
                if (!enemy) { active.RemoveAt(i); continue; }
                Vector3 delta = enemy.transform.position - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude <= radius * radius)
                {
                    enemy.ApplyDamage(damage);
                    count++;
                }
            }
            return count;
        }

        private void Defeat()
        {
            defeated = true;
            active.Remove(this);
            gate?.NotifyEnemyDefeated();
            Defeated?.Invoke(this);
            Destroy(gameObject);
        }

        private void OnDestroy() { active.Remove(this); }
    }

    internal static class ForestRoomTestMaterials
    {
        private static Material melee;
        private static Material ranged;
        private static Material player;

        public static Material GetEnemyMaterial(bool isRanged)
        {
            if (isRanged) return ranged ? ranged : ranged = Create(new Color(0.58f, 0.27f, 0.18f));
            return melee ? melee : melee = Create(new Color(0.42f, 0.18f, 0.17f));
        }

        public static Material PlayerMaterial => player ? player : player = Create(new Color(0.92f, 0.74f, 0.34f));

        private static Material Create(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            material.SetFloat("_Smoothness", 0f);
            return material;
        }
    }
}
