using System;

namespace MetalSlugX.Level
{
    /// <summary>Wave bookkeeping for one encounter. A wave ends when all its enemies have spawned and none are alive.</summary>
    public sealed class EncounterModel
    {
        public enum State : byte { Idle, Active, Cleared }

        private readonly int _waveCount;
        private readonly Func<int, int> _entriesInWave;
        private int _spawnedInWave;

        public EncounterModel(int waveCount, Func<int, int> entriesInWave)
        {
            _waveCount = waveCount;
            _entriesInWave = entriesInWave;
        }

        public State Current { get; private set; }
        public int WaveIndex { get; private set; }
        public int Alive { get; private set; }

        public event Action<int> WaveStarted;
        public event Action Cleared;

        public void Start()
        {
            if (Current != State.Idle) return;
            Current = State.Active;
            BeginWave(0);
        }

        public void OnSpawned()
        {
            if (Current != State.Active) return;
            Alive++;
            _spawnedInWave++;
        }

        public void OnEnemyGone()
        {
            if (Current != State.Active) return;
            if (Alive > 0) Alive--;
            CheckWaveDone();
        }

        public void Restart()
        {
            Alive = 0;
            _spawnedInWave = 0;
            Current = State.Active;
            BeginWave(0);
        }

        private void BeginWave(int index)
        {
            WaveIndex = index;
            _spawnedInWave = 0;
            WaveStarted?.Invoke(index);
            CheckWaveDone();
        }

        private void CheckWaveDone()
        {
            if (Current != State.Active) return;
            if (Alive > 0 || _spawnedInWave < _entriesInWave(WaveIndex)) return;
            if (WaveIndex + 1 < _waveCount)
            {
                BeginWave(WaveIndex + 1);
                return;
            }
            Current = State.Cleared;
            Cleared?.Invoke();
        }
    }
}
