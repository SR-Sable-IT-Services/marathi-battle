using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using UnityEngine;

namespace GanimiKava.Services
{
    /// <summary>A jointed figure built from simple shapes and posed by code: soldiers, riders, elephants and carts.
    /// A real model registered under the unit's asset key replaces it.</summary>
    public sealed class FigureBody : MonoBehaviour
    {
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
        private static Material template;

        private readonly List<Transform> mountLegs = new List<Transform>();
        private readonly List<Transform> wheels = new List<Transform>();
        private FigureTuning tuning;
        private Transform tumble, hips, torso, leftLeg, rightLeg, leftArm, rightArm, trunk;
        private float hipHeight, phase, moving, crouch, fallen, actionTime, actionLength;
        private FigureAction action;
        private Vector3 last;
        private bool mounted;

        public bool Crouching { get; set; }
        public bool Fallen { get; set; }

        public void Build(Unit unit, Weapon weapon, FigureTuning figure)
        {
            tuning = figure;
            tumble = Joint("Tumble", transform, new Vector3(0f, 0.9f, 0f));
            var cloth = unit.role == UnitRole.Hero ? figure.heroColor
                : unit.role == UnitRole.Squad ? figure.squadColor : figure.enemyColor;

            if (unit.category == UnitCategory.SupplyCart) Cart(cloth);
            else if (unit.category == UnitCategory.Elephant) Elephant(cloth);
            else
            {
                mounted = unit.category == UnitCategory.LightCavalry || unit.category == UnitCategory.HeavyCavalry;
                if (mounted) Horse();
                Person(unit, weapon, cloth, mounted ? 1.45f : 0.9f);
                if (unit.category == UnitCategory.Artillery) Cannon();
            }
            last = transform.position;
        }

        public void Play(FigureAction next)
        {
            if (tuning == null) return;
            action = next;
            actionTime = 0f;
            actionLength = next == FigureAction.Shoot ? tuning.shootSeconds
                : next == FigureAction.Hit ? tuning.hitSeconds
                : next == FigureAction.Dodge ? tuning.dodgeSeconds
                : tuning.attackSeconds;
        }

        private void LateUpdate()
        {
            if (tuning == null) return;
            var delta = Time.deltaTime;
            if (delta <= 0f) return;

            var travelled = transform.position - last;
            last = transform.position;
            travelled.y = 0f;
            // A jump of metres is a respawn, not a step.
            var metres = travelled.magnitude < 2f ? travelled.magnitude : 0f;
            phase += metres / tuning.strideMetres;
            moving = Mathf.MoveTowards(moving, Mathf.Clamp01(metres / delta / 2.5f), delta * 6f);
            crouch = Mathf.MoveTowards(crouch, Crouching && !mounted ? 1f : 0f, delta * 6f);
            fallen = Mathf.MoveTowards(fallen, Fallen ? 1f : 0f, delta / tuning.fallSeconds);
            if (action != FigureAction.None && (actionTime += delta) >= actionLength) action = FigureAction.None;

            var pose = FigurePose.At(tuning, phase, moving, crouch, action,
                action == FigureAction.None ? 0f : actionTime / actionLength, fallen);

            for (var i = 0; i < mountLegs.Count; i++)
            {
                var swing = Mathf.Sin((phase * 0.6f + i * 0.27f) * Mathf.PI * 2f) * moving * tuning.legSwingDegrees;
                mountLegs[i].localRotation = Quaternion.Euler(Fallen ? 0f : swing, 0f, 0f);
            }
            foreach (var wheel in wheels) wheel.Rotate(metres / 0.55f * Mathf.Rad2Deg, 0f, 0f, Space.Self);
            if (trunk != null) trunk.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.5f) * 8f
                                                                      - (action == FigureAction.None ? 0f : 45f), 0f, 0f);

            // Mounts and carts topple sideways; people fall backwards.
            var sideways = mounted || mountLegs.Count > 0 || wheels.Count > 0;
            tumble.localRotation = Quaternion.Euler(sideways ? pose.Roll : pose.Roll - pose.Fall, 0f, sideways ? pose.Fall : 0f);
            tumble.localPosition = new Vector3(0f, Mathf.Lerp(0.9f, 0.3f, fallen) - (mounted ? 0f : pose.Drop * 0.5f), 0f);
            if (torso == null) return;

            hips.localPosition = new Vector3(0f, hipHeight - (mounted ? 0f : pose.Drop) - 0.9f, 0f);
            torso.localRotation = Quaternion.Euler(pose.Lean, pose.Twist, 0f);
            // Riders sit astride; only those on foot walk.
            leftLeg.localRotation = Quaternion.Euler(mounted ? -75f : -pose.LeftLeg - pose.Drop * 90f, 0f, mounted ? -18f : 0f);
            rightLeg.localRotation = Quaternion.Euler(mounted ? -75f : -pose.RightLeg - pose.Drop * 90f, 0f, mounted ? 18f : 0f);
            leftArm.localRotation = Quaternion.Euler(-pose.LeftArm, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(-pose.RightArm, pose.RightArmSide, 0f);
        }

        private void Person(Unit unit, Weapon weapon, string cloth, float height)
        {
            hipHeight = height;
            hips = Joint("Hips", tumble, new Vector3(0f, height - 0.9f, 0f));
            leftLeg = Joint("LeftLeg", hips, new Vector3(-0.14f, 0f, 0f));
            rightLeg = Joint("RightLeg", hips, new Vector3(0.14f, 0f, 0f));
            foreach (var leg in new[] { leftLeg, rightLeg })
            {
                Part(PrimitiveType.Cube, leg, new Vector3(0f, -0.42f, 0f), new Vector3(0.18f, 0.84f, 0.2f), tuning.woodColor);
                Part(PrimitiveType.Cube, leg, new Vector3(0f, -0.86f, 0.06f), new Vector3(0.19f, 0.1f, 0.32f), tuning.mountColor);
            }

            torso = Joint("Torso", hips, Vector3.zero);
            Part(PrimitiveType.Cube, torso, new Vector3(0f, 0.34f, 0f), new Vector3(0.46f, 0.66f, 0.28f), cloth, true);
            Part(PrimitiveType.Cube, torso, new Vector3(0f, 0.06f, 0f), new Vector3(0.5f, 0.12f, 0.32f), tuning.woodColor);
            Part(PrimitiveType.Sphere, torso, new Vector3(0f, 0.86f, 0f), Vector3.one * 0.3f, tuning.skinColor);

            if (unit.role == UnitRole.Enemy)
            {
                Part(PrimitiveType.Sphere, torso, new Vector3(0f, 0.97f, 0f), new Vector3(0.34f, 0.2f, 0.34f), tuning.metalColor);
                Part(PrimitiveType.Cube, torso, new Vector3(0f, 1.1f, 0f), new Vector3(0.04f, 0.14f, 0.04f), tuning.metalColor);
            }
            else
            {
                // A pagdi, with a tail behind.
                var wrap = unit.role == UnitRole.Hero ? tuning.heroColor : "#f0e6d2";
                Part(PrimitiveType.Sphere, torso, new Vector3(0f, 0.98f, -0.02f), new Vector3(0.38f, 0.2f, 0.4f), wrap);
                Part(PrimitiveType.Cube, torso, new Vector3(0.06f, 0.84f, -0.18f), new Vector3(0.1f, 0.26f, 0.04f), wrap);
            }

            leftArm = Joint("LeftArm", torso, new Vector3(-0.31f, 0.6f, 0f));
            rightArm = Joint("RightArm", torso, new Vector3(0.31f, 0.6f, 0f));
            foreach (var arm in new[] { leftArm, rightArm })
            {
                Part(PrimitiveType.Cube, arm, new Vector3(0f, -0.27f, 0f), new Vector3(0.13f, 0.56f, 0.15f), cloth);
                Part(PrimitiveType.Sphere, arm, new Vector3(0f, -0.58f, 0f), Vector3.one * 0.13f, tuning.skinColor);
            }

            Hold(weapon);
            // The round shield of a swordsman or spearman.
            if (weapon != null && weapon.type == WeaponType.Melee)
                Part(PrimitiveType.Cylinder, leftArm, new Vector3(-0.1f, -0.4f, 0.08f), new Vector3(0.44f, 0.025f, 0.44f),
                    tuning.mountColor).localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // In the hand, pointing forward when the arm hangs at rest.
        private void Hold(Weapon weapon)
        {
            if (weapon == null) return;
            var hand = new Vector3(0f, -0.58f, 0f);
            if (weapon.type == WeaponType.Bow)
            {
                for (var i = -2; i <= 2; i++)
                    Part(PrimitiveType.Cube, leftArm, hand + new Vector3(0f, -0.06f * Mathf.Abs(i), i * 0.2f),
                        new Vector3(0.05f, 0.05f, 0.22f), tuning.woodColor);
            }
            else if (weapon.type == WeaponType.Thrown)
                Part(PrimitiveType.Sphere, rightArm, hand + Vector3.down * 0.22f, Vector3.one * 0.14f, tuning.metalColor);
            else if (weapon.id == "spear")
            {
                Part(PrimitiveType.Cube, rightArm, hand + Vector3.forward * 0.55f, new Vector3(0.05f, 0.05f, 2.1f), tuning.woodColor);
                Part(PrimitiveType.Cube, rightArm, hand + Vector3.forward * 1.72f, new Vector3(0.09f, 0.03f, 0.26f), tuning.metalColor);
            }
            else
            {
                Part(PrimitiveType.Cube, rightArm, hand + Vector3.forward * 0.52f, new Vector3(0.035f, 0.09f, 0.95f), tuning.metalColor);
                Part(PrimitiveType.Cube, rightArm, hand + Vector3.forward * 0.05f, new Vector3(0.05f, 0.2f, 0.05f), tuning.woodColor);
            }
        }

        private void Horse()
        {
            var body = tumble;
            Part(PrimitiveType.Cube, body, new Vector3(0f, 0.15f, 0f), new Vector3(0.5f, 0.55f, 1.5f), tuning.mountColor, true);
            Part(PrimitiveType.Cube, body, new Vector3(0f, 0.55f, 0.82f), new Vector3(0.26f, 0.75f, 0.3f), tuning.mountColor)
                .localRotation = Quaternion.Euler(35f, 0f, 0f);
            Part(PrimitiveType.Cube, body, new Vector3(0f, 0.9f, 1.18f), new Vector3(0.24f, 0.26f, 0.55f), tuning.mountColor);
            Part(PrimitiveType.Cube, body, new Vector3(0f, 0.15f, -0.85f), new Vector3(0.1f, 0.6f, 0.1f), "#1d1712");
            Legs(body, 0.18f, 0.55f, -0.05f, 0.85f, 0.13f, tuning.mountColor);
        }

        private void Elephant(string cloth)
        {
            var body = tumble;
            var hide = tuning.elephantColor;
            Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.75f, -0.1f), new Vector3(1.8f, 1.8f, 2.7f), hide, true);
            Part(PrimitiveType.Sphere, body, new Vector3(0f, 1.25f, 1.45f), Vector3.one * 1.15f, hide);
            foreach (var side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Cube, body, new Vector3(side * 0.68f, 1.25f, 1.3f), new Vector3(0.1f, 0.9f, 0.7f), hide);
                Part(PrimitiveType.Cube, body, new Vector3(side * 0.25f, 0.7f, 2.05f), new Vector3(0.09f, 0.09f, 0.75f), "#efe8d8");
            }
            trunk = Joint("Trunk", body, new Vector3(0f, 1.15f, 1.95f));
            Part(PrimitiveType.Cube, trunk, new Vector3(0f, -0.6f, 0.12f), new Vector3(0.28f, 1.3f, 0.28f), hide);
            Part(PrimitiveType.Cube, body, new Vector3(0f, 1.75f, -0.2f), new Vector3(1.1f, 0.5f, 1.3f), cloth);
            Legs(body, 0.55f, 0.75f, 0.05f, 0.95f, 0.45f, hide);
        }

        private void Legs(Transform body, float halfWidth, float halfLength, float top, float length, float thickness, string colour)
        {
            foreach (var x in new[] { -halfWidth, halfWidth })
            foreach (var z in new[] { -halfLength, halfLength })
            {
                var leg = Joint("MountLeg", body, new Vector3(x, top, z));
                Part(PrimitiveType.Cube, leg, new Vector3(0f, -length / 2f, 0f), new Vector3(thickness, length, thickness), colour);
                mountLegs.Add(leg);
            }
        }

        private void Cart(string cloth)
        {
            var bed = tumble;
            Part(PrimitiveType.Cube, bed, new Vector3(0f, -0.1f, 0f), new Vector3(1.2f, 0.18f, 1.8f), tuning.woodColor, true);
            Part(PrimitiveType.Cube, bed, new Vector3(0f, 0.3f, -0.15f), new Vector3(1f, 0.6f, 1.2f), cloth, true);
            Part(PrimitiveType.Cube, bed, new Vector3(0f, -0.15f, 1.3f), new Vector3(0.1f, 0.1f, 1f), tuning.woodColor);
            foreach (var x in new[] { -0.72f, 0.72f })
            {
                var wheel = Joint("Wheel", bed, new Vector3(x, -0.35f, -0.1f));
                for (var turn = 0f; turn < 180f; turn += 45f)
                    Part(PrimitiveType.Cube, wheel, Vector3.zero, new Vector3(0.1f, 1.1f, 0.14f), tuning.mountColor)
                        .localRotation = Quaternion.Euler(turn, 0f, 0f);
                wheels.Add(wheel);
            }
        }

        private void Cannon()
        {
            Part(PrimitiveType.Cylinder, transform, new Vector3(0.9f, 0.6f, 0.3f), new Vector3(0.3f, 0.75f, 0.3f), "#2b2b2e", true)
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(PrimitiveType.Cube, transform, new Vector3(0.9f, 0.3f, 0.1f), new Vector3(0.55f, 0.35f, 0.9f), tuning.woodColor);
        }

        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private static Transform Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, string colour,
            bool shadow = false)
        {
            var part = new GameObject(type.ToString(), typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = MeshOf(type);

            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(colour);
            // Only the big pieces throw shadows: a whole army's fingers would cost too much.
            renderer.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return part.transform;
        }

        // Borrowed from a primitive, so the mesh and shader are sure to be in the build.
        private static Mesh MeshOf(PrimitiveType type)
        {
            if (meshes.TryGetValue(type, out var mesh) && mesh != null) return mesh;

            var sample = GameObject.CreatePrimitive(type);
            meshes[type] = mesh = sample.GetComponent<MeshFilter>().sharedMesh;
            if (template == null) template = sample.GetComponent<MeshRenderer>().sharedMaterial;
            Destroy(sample);
            return mesh;
        }

        private static Material MaterialFor(string colour)
        {
            if (materials.TryGetValue(colour, out var material) && material != null) return material;

            ColorUtility.TryParseHtmlString(colour, out var parsed);
            materials[colour] = material = new Material(template) { color = parsed };
            return material;
        }
    }
}
