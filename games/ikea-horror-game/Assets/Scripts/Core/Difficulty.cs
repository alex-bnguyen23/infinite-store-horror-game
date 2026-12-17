using UnityEngine;

namespace InfiniteStore
{
    public readonly struct DifficultyStage
    {
        public readonly int Employees;
        public readonly float ChaseSpeed;
        public readonly float VisibleDistance;
        public readonly float SightRange;

        public DifficultyStage(int employees, float chaseSpeed, float visibleDistance, float sightRange)
        {
            Employees = employees;
            ChaseSpeed = chaseSpeed;
            VisibleDistance = visibleDistance;
            SightRange = sightRange;
        }
    }

    // The difficulty table from docs/guide/game-rules.md, section 3.
    public static class Difficulty
    {
        public const int MaxEmployees = 12;

        static readonly float[] StageEnds = { 60f, 180f, 300f, 480f };
        static readonly DifficultyStage[] Stages =
        {
            new DifficultyStage(2, 3.5f, 12f, 12f),
            new DifficultyStage(4, 4.0f, 11f, 13f),
            new DifficultyStage(6, 5.0f, 10f, 14f),
            new DifficultyStage(8, 5.5f, 9f, 15f),
        };

        // How many times the hunt has got harder so far: 0 before 1:00, 4 from 8:00 on.
        public static int StepsPassed(float survivalSeconds)
        {
            int n = 0;
            for (int i = 0; i < StageEnds.Length; i++)
                if (survivalSeconds >= StageEnds[i]) n++;
            return n;
        }

        public static int StepCount => StageEnds.Length;

        public static DifficultyStage Evaluate(float survivalSeconds)
        {
            for (int i = 0; i < StageEnds.Length; i++)
                if (survivalSeconds < StageEnds[i]) return Stages[i];

            // 8:00 and later: one more employee every 30 s, up to the cap.
            int extra = Mathf.FloorToInt((survivalSeconds - 480f) / 30f);
            return new DifficultyStage(Mathf.Min(MaxEmployees, 8 + extra), 6.0f, 8f, 16f);
        }

        // Employees spawn beyond both what you can see and what they can see.
        public static float SpawnDistance(in DifficultyStage stage) =>
            Mathf.Max(stage.VisibleDistance, stage.SightRange) + 2f;
    }
}
