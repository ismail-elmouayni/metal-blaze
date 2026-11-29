using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    public sealed class GatlingCartBrain : MonoBehaviour, IEnemyBrain
    {
        [SerializeField] private GatlingCartData data;

        private EnemyFsm _fsm;

        public StateMachine Machine => _fsm?.Machine;

        public void Begin(IEnemyContext context, EnemyData enemyData, SpawnKind kind)
        {
            var d = enemyData as GatlingCartData ?? data;
            _fsm = EnemyStateFactory.CreateGatling(context, d, kind);
            _fsm.Begin();
        }

        public void OnDeath() => _fsm?.Die();

        private void Update() => _fsm?.Tick(Time.deltaTime);
    }
}
