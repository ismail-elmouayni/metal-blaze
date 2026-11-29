using System.Linq;
using MetalSlugX.Game;
using MetalSlugX.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace MetalSlugX.Tests.EditMode.Game
{
    public sealed class ExtraLifeTrackerTests
    {
        [Test] // AC-13, I-1
        public void Update_Thresholds_20k_70k_120k()
        {
            var t = new ExtraLifeTracker(20000, 50000);
            Assert.That(t.Update(19999), Is.EqualTo(0));
            Assert.That(t.Update(20000), Is.EqualTo(1));
            Assert.That(t.Update(69999), Is.EqualTo(0));
            Assert.That(t.Update(70000), Is.EqualTo(1));
            Assert.That(t.Update(119999), Is.EqualTo(0));
            Assert.That(t.Update(120000), Is.EqualTo(1));
        }

        [Test]
        public void BigJump_AwardsMultiple()
        {
            var t = new ExtraLifeTracker(20000, 50000);
            Assert.That(t.Update(125000), Is.EqualTo(3));
        }

        [Test]
        public void Reset_AfterContinue()
        {
            var t = new ExtraLifeTracker(20000, 50000);
            t.Update(25000); t.Reset();
            Assert.That(t.Update(20000), Is.EqualTo(1));
        }
    }

    public sealed class AccuracyTrackerTests
    {
        [Test]
        public void Percent_IsRoundedHitsOverShots_AndZeroSafe()
        {
            var a = new AccuracyTracker();
            Assert.That(a.Percent, Is.EqualTo(0));
            for (int i = 0; i < 3; i++) a.Shot();
            a.Hit();
            Assert.That(a.Percent, Is.EqualTo(33));
        }
    }

    public sealed class TallyCalculatorTests
    {
        [Test] // AC-17
        public void Compute_KnownInputs_ExpectedLines()
        {
            var r = TallyCalculator.Compute(12000, 3, 80, 100.9f, 7, MbxData.Scoring());
            Assert.That(r.PrisonerBonus, Is.EqualTo(3000));
            Assert.That(r.AccuracyBonus, Is.EqualTo(4000));
            Assert.That(r.TimeBonus, Is.EqualTo((240 - 100) * 25));
            Assert.That(r.GrenadeBonus, Is.EqualTo(700));
            Assert.That(r.Total, Is.EqualTo(12000 + 3000 + 4000 + 3500 + 700));
        }

        [Test]
        public void Compute_AccuracyCappedAt5000()
        {
            var r = TallyCalculator.Compute(0, 0, 100, 0f, 0, MbxData.Scoring());
            Assert.That(r.AccuracyBonus, Is.EqualTo(5000));
        }

        [Test]
        public void Compute_TimeBonusFloorsAtZero()
        {
            var r = TallyCalculator.Compute(0, 0, 0, 999f, 0, MbxData.Scoring());
            Assert.That(r.TimeBonus, Is.EqualTo(0));
        }
    }

    public sealed class HighScoreTableTests
    {
        private static HighScoreEntry E(string n, int s) => new HighScoreEntry { name = n, score = s };

        [Test] // AC-19
        public void Insert_SortsDesc_KeepsTop5()
        {
            var t = new HighScoreTable(5, new[] { E("A", 100), E("B", 500), E("C", 300), E("D", 200), E("E", 400) });
            int rank = t.Insert(E("F", 450));
            Assert.That(rank, Is.EqualTo(1));
            Assert.That(t.Entries.Count, Is.EqualTo(5));
            Assert.That(t.Entries.Select(e => e.score), Is.EqualTo(new[] { 500, 450, 400, 300, 200 }));
        }

        [Test]
        public void Insert_TooLow_ReturnsMinusOne()
        {
            var t = new HighScoreTable(2, new[] { E("A", 100), E("B", 200) });
            Assert.That(t.Insert(E("C", 50)), Is.EqualTo(-1));
        }

        [Test]
        public void Insert_Tie_OlderEntryWins()
        {
            var t = new HighScoreTable(5, new[] { E("OLD", 100) });
            t.Insert(E("NEW", 100));
            Assert.That(t.Entries[0].name, Is.EqualTo("OLD"));
        }

        [Test]
        public void Qualifies_ZeroNever_FullTableNeedsBeatLast()
        {
            var t = new HighScoreTable(2, new[] { E("A", 100), E("B", 200) });
            Assert.That(t.Qualifies(0), Is.False);
            Assert.That(t.Qualifies(100), Is.False);
            Assert.That(t.Qualifies(101), Is.True);
            Assert.That(new HighScoreTable(5, new HighScoreEntry[0]).Qualifies(1), Is.True);
        }
    }

    public sealed class PlayerPrefsHighScoreStoreTests
    {
        private const string Key = "mbx.test.highscores";
        [SetUp] public void SetUp() { PlayerPrefs.DeleteKey(Key); }
        [TearDown] public void TearDown() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }

        [Test] // AC-19
        public void SaveLoad_RoundTrip()
        {
            var store = new PlayerPrefsHighScoreStore(Key, 5);
            var t = new HighScoreTable(5, new HighScoreEntry[0]);
            t.Insert(new HighScoreEntry { name = "ZZZ", score = 99999 });
            store.Save(t);
            var loaded = new PlayerPrefsHighScoreStore(Key, 5).Load();
            Assert.That(loaded.Entries[0].name, Is.EqualTo("ZZZ"));
            Assert.That(loaded.Entries[0].score, Is.EqualTo(99999));
        }

        [Test]
        public void Load_Empty_ReturnsDefaultTable()
        {
            var loaded = new PlayerPrefsHighScoreStore(Key, 5).Load();
            Assert.That(loaded.Entries.Count, Is.EqualTo(5));
            Assert.That(loaded.Entries[0].name, Is.EqualTo("RHE"));
            Assert.That(loaded.Entries[0].score, Is.EqualTo(50000));
        }

        [Test]
        public void Load_Corrupt_ReturnsDefaultTable()
        {
            PlayerPrefs.SetString(Key, "{not json");
            Assert.That(new PlayerPrefsHighScoreStore(Key, 5).Load().Entries.Count, Is.EqualTo(5));
        }
    }

    public sealed class NameEntryAndContinueModelTests
    {
        [Test]
        public void NameEntry_CycleConfirm_ProducesThreeLetterName()
        {
            var m = new NameEntryModel();
            m.Cycle(1); m.Confirm();   // B
            m.Cycle(2); m.Confirm();   // C
            m.Cycle(3); m.Confirm();   // D
            Assert.That(m.IsDone, Is.True);
            Assert.That(m.Name.TrimEnd(), Is.EqualTo("BCD").Or.EqualTo("BCD"));
        }

        [Test]
        public void ContinueModel_CountsDownAndExpires()
        {
            var c = new ContinueModel(10f);
            Assert.That(c.SecondsLeft, Is.EqualTo(10));
            c.Tick(4.5f);
            Assert.That(c.Expired, Is.False);
            c.Tick(5.6f);
            Assert.That(c.Expired, Is.True);
        }
    }

    public sealed class GameSessionTests
    {
        private static GameSession Make() => new GameSession(MbxData.Rules(), MbxData.Scoring());

        [Test]
        public void NewGame_ResetsCounters()
        {
            var s = Make(); s.NewGame();
            Assert.That((s.Score, s.Lives, s.Credits, s.PrisonersRescued), Is.EqualTo((0, 3, 3, 0)));
        }

        [Test]
        public void AddScore_CrossingThreshold_AwardsLifeAndRaisesEvent()
        {
            var s = Make(); s.NewGame();
            int ev = 0; s.ExtraLifeAwarded += () => ev++;
            s.AddScore(20000);
            Assert.That((s.Lives, ev), Is.EqualTo((4, 1)));
        }

        [Test]
        public void LoseLife_ReturnsTrueAtZero()
        {
            var s = Make(); s.NewGame();
            Assert.That(s.LoseLife(), Is.False);
            Assert.That(s.LoseLife(), Is.False);
            Assert.That(s.LoseLife(), Is.True);
        }

        [Test]
        public void TryContinue_ResetsScoreKeepsRunBest_UsesCredit()
        {
            var s = Make(); s.NewGame(); s.AddScore(5000);
            Assert.That(s.TryContinue(), Is.True);
            Assert.That((s.Score, s.RunBestScore, s.Credits, s.Lives), Is.EqualTo((0, 5000, 2, 3)));
        }

        [Test]
        public void TryContinue_NoCredits_False()
        {
            var s = Make(); s.NewGame();
            for (int i = 0; i < 3; i++) Assert.That(s.TryContinue(), Is.True);
            Assert.That(s.TryContinue(), Is.False);
        }

        [Test]
        public void Tick_OnlyAccumulatesWhileTimerRunning()
        {
            var s = Make(); s.NewGame();
            s.Tick(1f); Assert.That(s.ElapsedSeconds, Is.EqualTo(0f));
            s.SetTimerRunning(true); s.Tick(2f);
            Assert.That(s.ElapsedSeconds, Is.EqualTo(2f).Within(0.001f));
        }
    }

    /// <summary>
    /// GameFlowMachine tests. The spec does not say how Boot -> Title happens; Begin() assumes the first Tick leaves Boot.
    /// </summary>
    public sealed class GameFlowMachineTests
    {
        private FakeFlowHost _host;
        private GameSession _session;
        private FakeHighScoreStore _store;
        private GameFlowMachine _m;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeFlowHost();
            var rules = MbxData.Rules();
            _session = new GameSession(rules, MbxData.Scoring());
            _store = new FakeHighScoreStore();
            _m = new GameFlowMachine(_host, _session, _store, rules, MbxData.Scoring(), MbxData.Mission());
        }

        private void Advance(float seconds)
        {
            for (float t = 0; t < seconds; t += 0.1f) _m.Tick(0.1f);
        }

        private void ToPlaying()
        {
            _m.Tick(0f);
            _m.OnStartPressed();
            _m.OnMenuStartGame();
            _m.OnStageReady();
            Advance(2.5f + 0.8f + 0.3f);
            Assert.That(_m.State, Is.EqualTo(GameFlowState.Playing), "setup: should be Playing");
            _session.SetTimerRunning(true);
        }

        private void Die()
        {
            _m.OnPlayerDied();
            Advance(1.4f);
        }

        [Test] // AC-12
        public void ZeroLives_ShowsContinue10s_StartContinues()
        {
            ToPlaying();
            Die(); Die();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.Playing));
            Die();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.ContinuePrompt));
            Assert.That(_host.ContinueSecondsShown, Is.InRange(9, 10));
            int respawns = _host.Count("RespawnPlayer");
            _m.OnStartPressed();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.Playing));
            Assert.That(_host.Count("RespawnPlayer"), Is.EqualTo(respawns + 1));
            Assert.That(_session.Credits, Is.EqualTo(2));
        }

        [Test]
        public void ContinueExpired_GameOver()
        {
            ToPlaying();
            Die(); Die(); Die();
            Advance(10.5f);
            Assert.That(_m.State, Is.EqualTo(GameFlowState.GameOver));
            Assert.That(_host.Count("ShowGameOver"), Is.EqualTo(1));
        }

        [Test]
        public void FourthContinue_NotOffered()
        {
            ToPlaying();
            for (int c = 0; c < 3; c++)
            {
                Die(); Die(); Die();
                Assert.That(_m.State, Is.EqualTo(GameFlowState.ContinuePrompt), "continue #" + (c + 1));
                _m.OnStartPressed();
            }
            Die(); Die(); Die();
            Assert.That(_m.State, Is.Not.EqualTo(GameFlowState.ContinuePrompt));
            Advance(0.1f);
            Assert.That(_m.State, Is.EqualTo(GameFlowState.GameOver));
        }

        [Test]
        public void Continue_ResetsScoreKeepsRunBest()
        {
            ToPlaying();
            _session.AddScore(5000);
            Die(); Die(); Die();
            _m.OnStartPressed();
            Assert.That(_session.Score, Is.EqualTo(0));
            Assert.That(_session.RunBestScore, Is.EqualTo(5000));
        }

        [Test] // AC-17
        public void BossDefeated_Freeze_MissionComplete_Tally()
        {
            ToPlaying();
            _m.OnBossDefeated(7);
            Assert.That(_m.State, Is.EqualTo(GameFlowState.BossDefeatedFreeze));
            Assert.That(_host.IndexOf("SetGameplayInput:False"), Is.GreaterThanOrEqualTo(0));
            Advance(1.4f);
            Assert.That(_m.State, Is.EqualTo(GameFlowState.BossDefeatedFreeze), "freeze lasts 1.5 s");
            Advance(0.3f);
            Assert.That(_m.State, Is.EqualTo(GameFlowState.MissionComplete));
            Advance(2.2f);
            Assert.That(_m.State, Is.EqualTo(GameFlowState.Tally));
            Assert.That(_host.Count("ShowTally"), Is.EqualTo(1));
            Assert.That(_host.LastTally.GrenadeBonus, Is.EqualTo(700));
        }

        [Test] // AC-19
        public void FullRun_Title_Stage_Tally_NameEntry_HighScores_Title()
        {
            ToPlaying();
            _session.AddScore(90000);
            _m.OnBossDefeated(0);
            Advance(1.6f + 2.2f);
            _m.OnTallyFinished();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.NameEntry));
            _m.OnNameEntered("ABC");
            Assert.That(_m.State, Is.EqualTo(GameFlowState.HighScores));
            Assert.That(_store.SaveCount, Is.EqualTo(1));
            Assert.That(_store.Table.Entries.Any(e => e.name == "ABC"), Is.True);
            _m.OnHighScoresDismissed();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.Title));
        }

        [Test]
        public void LowScore_SkipsNameEntry_GoesToHighScores()
        {
            ToPlaying();
            _m.OnBossDefeated(0);
            Advance(1.6f + 2.2f);
            _m.OnTallyFinished();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.HighScores));
        }

        [Test]
        public void Pause_FromPlaying_ThenResume()
        {
            ToPlaying();
            _m.OnPausePressed();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.Paused));
            _m.OnPausePressed();
            Assert.That(_m.State, Is.EqualTo(GameFlowState.Playing));
        }
    }
}
