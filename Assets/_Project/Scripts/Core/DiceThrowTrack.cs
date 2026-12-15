using System;
using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>One baked dice-throw clip (shared across face multisets).</summary>
    [Serializable]
    public sealed class DiceThrowTrack
    {
        public int dieCount = 5;
        public float step = 0.02f;
        public int sampleCount;
        public Vector3[] positions;   // sampleCount * dieCount, die-major
        public Quaternion[] rotations;

        public Vector3 GetPosition(int die, int sample)
        {
            return positions[die * sampleCount + sample];
        }

        public Quaternion GetRotation(int die, int sample)
        {
            return rotations[die * sampleCount + sample];
        }

        public void SetPose(int die, int sample, Vector3 position, Quaternion rotation)
        {
            var index = die * sampleCount + sample;
            positions[index] = position;
            rotations[index] = rotation;
        }

        public static DiceThrowTrack Allocate(int dieCount, int sampleCount, float step)
        {
            dieCount = Mathf.Clamp(dieCount, 1, 5);
            sampleCount = Mathf.Max(2, sampleCount);
            return new DiceThrowTrack
            {
                dieCount = dieCount,
                sampleCount = sampleCount,
                step = Mathf.Max(0.008f, step),
                positions = new Vector3[dieCount * sampleCount],
                rotations = new Quaternion[dieCount * sampleCount]
            };
        }

        public DiceThrowTrack Clone()
        {
            var copy = Allocate(dieCount, sampleCount, step);
            if (positions != null)
                Array.Copy(positions, copy.positions, positions.Length);
            if (rotations != null)
                Array.Copy(rotations, copy.rotations, rotations.Length);
            return copy;
        }
    }
}
