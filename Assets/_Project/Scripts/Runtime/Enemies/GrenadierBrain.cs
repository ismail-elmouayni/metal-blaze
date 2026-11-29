using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    public sealed class GrenadierBrain : MonoBehaviour, IEnemyBrain
    {
        [SerializeField] private GrenadierData data;

        private EnemyFsm _fsm;

        public StateMachine Machine => _fsm?.Machine;

        public void Begin(IEnemyContext context, EnemyData enemyData, SpawnKind kind)
        {
            var d = enemyData as GrenadierData ?? data;
            _fsm = EnemyStateFactory.CreateGrenadier(context, d, kind);
            _fsm.Begin();
        }

        public void OnDeath() => _fsm?.Die();

        private void Update() => _fsm?.Tick(Time.deltaTime);
    }
}
