using System;
using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;

namespace GanimiKava.Combat
{
    /// <summary>Melee combos and shooting with the weapons listed on the unit.</summary>
    [RequireComponent(typeof(Combatant))]
    public sealed class WeaponUser : MonoBehaviour
    {
        private readonly List<Combatant> targets = new List<Combatant>();
        private readonly List<Vec3> positions = new List<Vec3>();
        private Battlefield field;
        private Combatant self;
        private CharacterAnimator animator;
        private Cooldown reload;

        public Weapon Melee { get; private set; }
        public Weapon Ranged { get; private set; }
        public MeleeCombo Combo { get; private set; }
        public int Ammo { get; private set; }
        /// <summary>0 = no help aiming.</summary>
        public float AssistStrength;

        public void Init(Battlefield battlefield, Func<float, bool> spendStamina)
        {
            field = battlefield;
            self = GetComponent<Combatant>();
            foreach (var id in self.Unit.weaponIds)
            {
                var weapon = field.Content.Weapons[id];
                if (weapon.type == WeaponType.Melee) Melee = Melee ?? weapon;
                else Ranged = Ranged ?? weapon;
            }

            if (Melee != null) Combo = new MeleeCombo(Melee, field.Tuning, spendStamina);
            if (Ranged != null)
            {
                reload = new Cooldown(Ranged.cooldown);
                Ammo = Ranged.ammo;
            }
        }

        public void SetAnimator(CharacterAnimator driver) => animator = driver;

        public void Refill() => Ammo = Ranged != null ? Ranged.ammo : 0;

        private float Reach => Melee.range * self.Unit.stats.range;

        /// <summary>Starts or queues a swing, turning toward a close opponent when aim-assist is on.</summary>
        public void Attack(Vector3 wanted)
        {
            if (Combo == null || !self.Fighter.Alive || self.Fighter.Stunned) return;
            if (!Combo.Swinging)
            {
                field.Opponents(self.Friendly, targets, positions);
                var index = AssistStrength > 0f
                    ? Aim.BestTarget(self.Chest.ToVec3(), wanted.ToVec3(), positions, field.Tuning.meleeAssistDegrees,
                        Reach * field.Tuning.meleeAssistRangeMultiplier)
                    : -1;
                var direction = index >= 0 ? targets[index].transform.position - transform.position : wanted;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);
            }
            Combo.Press();
        }

        /// <returns>True if something was fired.</returns>
        public bool Shoot(Vector3 from, Vector3 direction)
        {
            if (Ranged == null || Ammo <= 0 || !self.Fighter.Alive || self.Fighter.Stunned || !reload.TryUse()) return false;

            field.Opponents(self.Friendly, targets, positions);
            var aim = Aim.Assist(from.ToVec3(), direction.ToVec3(), positions, AssistStrength,
                field.Tuning.aimAssistDegrees, Ranged.range * self.Unit.stats.range).ToVector3();

            Ammo--;
            if (self.Friendly) field.MakeNoise(transform.position, field.Content.Ai.noiseImpact);
            animator?.PlayShoot();
            field.Events.Publish(new Shot(from.x, from.y, from.z));
            field.Fire(self, Ranged, from, aim);
            return true;
        }

        private void Update()
        {
            reload?.Tick(Time.deltaTime);
            if (Combo == null) return;
            if (!self.Fighter.Alive || self.Fighter.Stunned)
            {
                Combo.Cancel();
                return;
            }

            var swing = Combo.Tick(Time.deltaTime);
            if (swing.Started)
            {
                animator?.PlayAttack(swing.Step);
                field.Events.Publish(new Swung(transform.position.x, transform.position.y, transform.position.z));
                if (self.Friendly) field.MakeNoise(transform.position, field.Content.Ai.noiseAttack);
            }
            if (!swing.Hit) return;

            var damage = Melee.damage * self.Unit.stats.damage * self.Fighter.DamageMultiplier * Combo.DamageScale;
            var knockback = Combo.IsFinisher ? field.Tuning.finisherKnockbackMetres : field.Tuning.knockbackMetres;
            field.Opponents(self.Friendly, targets, positions);
            var from = transform.position.ToVec3();
            var forward = transform.forward.ToVec3();
            foreach (var target in targets)
                if (Aim.InArc(from, forward, target.transform.position.ToVec3(), Reach, field.Tuning.meleeArcDegrees))
                    target.TakeHit(self, damage, transform.position, knockback);
        }
    }
}
