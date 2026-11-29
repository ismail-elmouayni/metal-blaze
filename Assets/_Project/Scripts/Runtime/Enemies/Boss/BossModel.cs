using System;

namespace MetalSlugX.Enemies
{
    /// <summary>Boss HP -> phase, attack schedule and summon timer. Pure C#.</summary>
    public sealed class BossModel
    {
        private static readonly BossAttack[] Phase1Cycle = { BossAttack.Charge, BossAttack.Shells };
        private static readonly BossAttack[] Phase2Cycle = { BossAttack.Charge, BossAttack.Shells, BossAttack.Spray };
        private static readonly BossAttack[] Phase3Cycle = { BossAttack.Charge, BossAttack.Spray, BossAttack.Shells };

        private readonly BossData _data;
        private int _attackIndex;
        private float _summonTimer;

        public BossModel(BossData data, System.Random rng)
        {
            _data = data;
            Phase = 1;
        }

        public int Phase { get; private set; }
        public bool IsPanicking { get; private set; }
        public BossPhaseData PhaseData => _data.Phases[Phase - 1];
        public float WeakSpotMultiplier => PhaseData.weakSpotMultiplier;

        public event Action<int> PhaseChanged;

        public void OnHealthChanged(float normalized)
        {
            IsPanicking = normalized <= _data.PanicAt;
            int target = normalized > _data.Phase2Threshold ? 1 : normalized > _data.Phase3Threshold ? 2 : 3;
            while (Phase < target)
            {
                Phase++;
                _attackIndex = 0;
                _summonTimer = 0f;
                PhaseChanged?.Invoke(Phase);
            }
        }

        public BossAttack NextAttack()
        {
            var cycle = Phase == 1 ? Phase1Cycle : Phase == 2 ? Phase2Cycle : Phase3Cycle;
            var attack = cycle[_attackIndex % cycle.Length];
            _attackIndex++;
            return attack;
        }

        /// <summary>Phase >= 2: true every summonInterval seconds.</summary>
        public bool TickSummon(float dt)
        {
            if (Phase < 2) return false;
            _summonTimer += dt;
            if (_summonTimer < _data.SummonInterval) return false;
            _summonTimer -= _data.SummonInterval;
            return true;
        }
    }
}
