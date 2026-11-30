using System;
using UnityEngine;

namespace BossAI.Boss
{
    [Serializable]
    public class BossSkillData
    {
        // Parameters default
        public int skillId;
        public string displayName;
        public AnimationClip clip;

        public float windup = 0.45f;
        public float active = 0.15f;
        public float recover = 0.6f;

        public float range = 3f;
        public float damage = 10f;

        public bool isDash;
        public float dashSpeed = 12f;
        public float dashDistance = 4f;

        public float cooldown;
        //New variables for phase 2
        public bool isWave;
        public bool isSweep;
        public bool isStorm;
        public float spawnAtNormalized = 0.7f;
        public float waveSpeed = 6f;
        public float waveMaxDistance = 20f; 
    }
}
