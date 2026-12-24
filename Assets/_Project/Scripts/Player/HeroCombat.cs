using GanimiKava.Combat;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.UI;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Turns the player's input into attacks, shots and the hero's special ability.</summary>
    public sealed class HeroCombat : MonoBehaviour
    {
        private Battlefield field;
        private HeroController hero;
        private PlayerInputState input;
        private Combatant self;
        private WeaponUser weapons;
        private Ability ability;
        private Cooldown special;
        private TouchControls controls;
        private Hud hud;
        private Vector3 spawn;
        private float down;

        public void Init(Battlefield battlefield, HeroController controller, PlayerInputState inputState, Vector3 spawnPoint)
        {
            field = battlefield;
            hero = controller;
            input = inputState;
            spawn = spawnPoint;
            self = GetComponent<Combatant>();
            weapons = GetComponent<WeaponUser>();
            if (self.Unit.abilityId != null)
            {
                ability = field.Content.Abilities[self.Unit.abilityId];
                special = new Cooldown(ability.cooldown);
            }
        }

        public void Attach(TouchControls touchControls, Hud display)
        {
            controls = touchControls;
            hud = display;
            if (weapons.Ranged == null) controls.Hide(ControlAction.Shoot);
            if (ability == null) controls.Hide(ControlAction.Special);
        }

        private void Update()
        {
            special?.Tick(Time.deltaTime);
            if (!self.Fighter.Alive)
            {
                Fallen();
                return;
            }

            var movement = hero.Movement;
            self.Untouchable = movement.IsDodging;
            if (movement.IsDodging) weapons.Combo?.Cancel();

            var view = Camera.main.transform;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            if (input.AttackPressed && !movement.IsDodging)
            {
                // Swing where the stick points, or else where the camera looks.
                var stick = Quaternion.LookRotation(forward) * new Vector3(input.MoveX, 0f, input.MoveY);
                weapons.Attack(stick.sqrMagnitude > 0.04f ? stick : forward);
            }

            if (input.Aiming && forward.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(forward);
            if (input.ShootReleased && !movement.IsDodging) Shoot(view, forward);
            if (input.SpecialPressed) UseAbility();

            var swinging = weapons.Combo != null && weapons.Combo.Swinging;
            hero.FaceLocked = swinging || input.Aiming;
            movement.SpeedScale = self.Fighter.Stunned ? 0f
                : swinging || input.Aiming ? field.Tuning.attackMoveMultiplier
                : 1f;
        }

        // Aim at whatever is under the centre of the screen, starting from the hero's shoulder.
        private void Shoot(Transform view, Vector3 forward)
        {
            if (weapons.Ranged == null) return;
            transform.rotation = Quaternion.LookRotation(forward);
            var from = self.Chest + Vector3.up * 0.3f + transform.forward * 0.6f;

            var ray = new Ray(view.position, view.forward);
            var ahead = Vector3.Distance(view.position, from);
            var point = ray.GetPoint(weapons.Ranged.range);
            if (Physics.Raycast(ray.GetPoint(ahead), ray.direction, out var hit, weapons.Ranged.range,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                point = hit.point;

            weapons.Shoot(from, point - from);
        }

        private void UseAbility()
        {
            if (ability == null || !special.TryUse()) return;
            var p = ability.parameters;
            switch (ability.effect)
            {
                case AbilityEffect.Rally:
                    foreach (var other in field.Combatants)
                        if (other.Friendly && Vector3.Distance(other.transform.position, transform.position) <= p["radius"])
                            other.Fighter.Rally(p["damageMultiplier"], p["durationSeconds"]);
                    break;
                case AbilityEffect.HoldGround:
                    self.Fighter.Guard(p["damageTakenMultiplier"], p["durationSeconds"]);
                    break;
            }
        }

        private void Fallen()
        {
            hero.Movement.SpeedScale = 0f;
            down += Time.deltaTime;
            if (down < field.Tuning.respawnSeconds) return;

            down = 0f;
            self.Revive();
            weapons.Refill();
            var body = GetComponent<CharacterController>();
            body.enabled = false;
            transform.position = spawn;
            body.enabled = true;
        }

        private void LateUpdate()
        {
            if (hud == null) return;
            hud.ShowCombat(self.Fighter.Health / self.Fighter.MaxHealth, input.Aiming, !self.Fighter.Alive);
            controls.Note(ControlAction.Shoot, weapons.Ranged != null ? weapons.Ammo.ToString() : null);
            if (special != null)
                controls.Note(ControlAction.Special, special.Ready ? null : Mathf.CeilToInt(special.Left).ToString());
        }
    }
}
