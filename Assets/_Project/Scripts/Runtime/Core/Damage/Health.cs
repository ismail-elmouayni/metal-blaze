using System;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Thin MonoBehaviour adapter around <see cref="HealthModel"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(0.1f)] private float maxHealth = 1f;
        [SerializeField] private Team team = Team.Enemy;

        private HealthModel _model;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;

        public HealthModel Model
        {
            get
            {
                if (_model == null) Build(maxHealth, team);
                return _model;
            }
        }

        public bool IsAlive => Model.IsAlive;
        public Team Team => Model.Team;

        public void Configure(float max, Team newTeam)
        {
            maxHealth = max;
            team = newTeam;
            Build(max, newTeam);
        }

        public DamageResult TakeDamage(in DamageInfo info) => Model.Apply(info);

        private void Build(float max, Team newTeam)
        {
            if (_model != null)
            {
                _model.Damaged -= OnModelDamaged;
                _model.Died -= OnModelDied;
            }
            _model = new HealthModel(max, newTeam);
            _model.Damaged += OnModelDamaged;
            _model.Died += OnModelDied;
        }

        private void OnModelDamaged(DamageInfo info) => Damaged?.Invoke(info);
        private void OnModelDied(DamageInfo info) => Died?.Invoke(info);

        private void Awake()
        {
            if (_model == null) Build(maxHealth, team);
        }

        private void Update() => _model?.Tick(Time.deltaTime);
    }
}
