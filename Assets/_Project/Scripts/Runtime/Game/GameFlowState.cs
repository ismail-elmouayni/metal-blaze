namespace MetalSlugX.Game
{
    public enum GameFlowState : byte
    {
        Boot, Title, LoadingStage, MissionIntro, Playing, Paused, PlayerDown, ContinuePrompt,
        BossDefeatedFreeze, MissionComplete, Tally, NameEntry, HighScores, GameOver
    }
}
