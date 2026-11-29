namespace MetalSlugX.Enemies
{
    /// <summary>Terminal state: no movement, no attacks, death animation.</summary>
    public sealed class EnemyDeadState : EnemyStateBase
    {
        private readonly int _variants;
        private readonly System.Random _rng;

        public EnemyDeadState(IEnemyContext ctx, int variants, System.Random rng) : base(ctx)
        {
            _variants = variants < 1 ? 1 : variants;
            _rng = rng ?? new System.Random();
        }

        protected override void OnEnter()
        {
            Ctx.MoveHorizontal(0f);
            Ctx.View.SetTelegraph(false);
            Ctx.View.PlayDeath(_rng.Next(0, _variants));
        }
    }
}
