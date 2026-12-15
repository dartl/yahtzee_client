using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>
    /// Throw impulses + top-face readout via Vector3.Dot against Vector3.up.
    /// Integrates with <see cref="DicePhysicsController"/> / <see cref="ProceduralDiceTray"/>.
    /// </summary>
    public static class DiceRoller
    {
        public static readonly Vector3[] LocalFaceNormals =
        {
            Vector3.zero,
            Vector3.up,      // 1
            Vector3.forward, // 2
            Vector3.right,   // 3
            Vector3.left,    // 4
            Vector3.back,    // 5
            Vector3.down     // 6
        };

        /// <summary>
        /// When true, face axes match Resources/Dice/Die_D6.fbx
        /// (+X = 4, −X = 3). Procedural mesh uses <see cref="LocalFaceNormals"/> as-is.
        /// </summary>
        public static bool UseAuthoredFaceMap;

        /// <summary>Local outward normal of the face that shows <paramref name="value"/> pips.</summary>
        public static Vector3 FaceNormal(int value)
        {
            if (value < 1 || value > 6)
                value = Mathf.Clamp(value, 1, 6);

            if (UseAuthoredFaceMap)
            {
                // Authored FBX has 3/4 swapped vs the procedural/Blender convention.
                if (value == 3)
                    return Vector3.left;
                if (value == 4)
                    return Vector3.right;
            }

            return LocalFaceNormals[value];
        }

        public static void Throw(Rigidbody body, Vector3 force, Vector3 torque)
        {
            if (body == null)
                return;

            body.isKinematic = false;
            body.useGravity = true;
            body.WakeUp();
            body.AddForce(force, ForceMode.VelocityChange);
            body.AddTorque(torque, ForceMode.VelocityChange);
        }

        public static void ThrowToward(Rigidbody body, Vector3 worldTarget, float force, float torqueMagnitude)
        {
            if (body == null)
                return;

            var flat = worldTarget - body.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = Vector3.forward;
            flat.Normalize();

            var loft = Random.Range(0.55f, 0.95f);
            var sway = Vector3.Cross(Vector3.up, flat) * Random.Range(-0.28f, 0.28f);
            var direction = (flat + Vector3.up * loft + sway).normalized;
            var spin = Random.onUnitSphere;
            if (spin.sqrMagnitude < 0.0001f)
                spin = Vector3.right;

            Throw(body, direction * force, spin.normalized * torqueMagnitude);
        }

        /// <summary>
        /// Soft vertical drop into the pit (legacy helper).
        /// </summary>
        public static void ThrowIntoPit(Rigidbody body, Vector3 worldTarget, float force, float torqueMagnitude)
        {
            ThrowLikeHand(body, worldTarget, force, torqueMagnitude);
        }

        /// <summary>
        /// Hand dump into a wooden tray: forward toss into the pit + gravity + strong tumble.
        /// </summary>
        public static void ThrowLikeHand(Rigidbody body, Vector3 worldTarget, float force, float torqueMagnitude)
        {
            if (body == null)
                return;

            var flat = worldTarget - body.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = Random.insideUnitSphere;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = Vector3.forward;
            flat.Normalize();

            var sway = Vector3.Cross(Vector3.up, flat) * Random.Range(-0.16f, 0.16f);
            // Keep a lively hop — landing zone (south vs north) is chosen by the aim target, not by cutting loft.
            var loft = Random.Range(0.75f, 1.05f);
            var direction = (flat * 0.55f + Vector3.up * loft + Vector3.down * 0.25f + sway).normalized;
            var tumbleAxis = Vector3.Cross(flat, Vector3.up);
            if (tumbleAxis.sqrMagnitude < 0.0001f)
                tumbleAxis = Vector3.right;
            tumbleAxis.Normalize();
            var spin = (tumbleAxis * Random.Range(0.65f, 0.95f) + Random.onUnitSphere * 0.3f).normalized;

            Throw(body, direction * force, spin * torqueMagnitude);
        }

        public static void SetVelocitySafe(Rigidbody body, Vector3 linear, Vector3 angular)
        {
            if (body == null || body.isKinematic)
                return;

            body.linearVelocity = linear;
            body.angularVelocity = angular;
        }

        public static bool IsSettled(Rigidbody body, float linearThreshold = 0.05f, float angularThreshold = 0.08f)
        {
            if (body == null)
                return true;

            if (body.IsSleeping())
                return true;

            return body.linearVelocity.sqrMagnitude <= linearThreshold * linearThreshold
                && body.angularVelocity.sqrMagnitude <= angularThreshold * angularThreshold;
        }

        public static int ReadTopFace(Transform die)
        {
            if (die == null)
                return 1;

            return ReadTopFace(die.rotation);
        }

        public static int ReadTopFace(Quaternion rotation)
        {
            var best = 1;
            var bestDot = -2f;
            for (var value = 1; value <= 6; value++)
            {
                var worldNormal = rotation * FaceNormal(value);
                var dot = Vector3.Dot(worldNormal, Vector3.up);
                if (dot <= bestDot)
                    continue;

                bestDot = dot;
                best = value;
            }

            return best;
        }

        public static bool TryClampInsideTray(Rigidbody body, ProceduralDiceTray tray, float pad = 0.08f)
        {
            // Clamp to felt pit only — full inner bounds include the keep shelf mouth.
            if (body == null || tray == null || !tray.TryGetPitArea(out var min, out var max))
                return false;

            var p = body.position;
            var minY = tray.FeltSurfaceY + 0.02f;
            var padX = pad;
            var padNorth = pad;
            // Keep a wider buffer at the south rim so dice bounce off the keep lip, not into it.
            var padSouth = Mathf.Max(pad * 2.2f, (max.z - min.z) * 0.10f);
            var clamped = new Vector3(
                Mathf.Clamp(p.x, min.x + padX, max.x - padX),
                Mathf.Max(p.y, minY),
                Mathf.Clamp(p.z, min.z + padSouth, max.z - padNorth));

            var moved = (clamped - p).sqrMagnitude > 0.00001f;
            if (moved)
                body.position = clamped;

            if (!body.isKinematic)
            {
                var vel = body.linearVelocity;
                if (p.x < min.x + padX && vel.x < 0f)
                    vel.x = -vel.x * 0.35f;
                if (p.x > max.x - padX && vel.x > 0f)
                    vel.x = -vel.x * 0.35f;
                if (p.z < min.z + padSouth && vel.z < 0f)
                    vel.z = -vel.z * 0.35f;
                if (p.z > max.z - padNorth && vel.z > 0f)
                    vel.z = -vel.z * 0.35f;
                if (p.y < minY && vel.y < 0f)
                    vel.y = -vel.y * 0.2f;

                body.linearVelocity = vel * (moved ? 0.55f : 1f);
                if (moved)
                    body.angularVelocity *= 0.55f;
            }

            return moved;
        }
    }
}
