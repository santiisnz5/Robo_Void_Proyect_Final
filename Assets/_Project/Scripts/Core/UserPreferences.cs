using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class UserPreferences
    {
        private const string Prefix = "RobotSurvivor.v2.";
        internal ChallengeJournal Journal { get; }
        public float Master { get; private set; } = .8f;
        public float Music { get; private set; } = .35f;
        public float Effects { get; private set; } = .75f;
        public float Sensitivity { get; private set; } = 1;
        public bool Lightweight { get; private set; }
        public bool ShowMetrics { get; private set; }
        public bool DebugTools { get; private set; }
        public int BestPhase { get; private set; }
        public int BestKills { get; private set; }
        public float BestTime { get; private set; }
        public int Victories { get; private set; }
        public int Attempts { get; private set; }
        public UserPreferences()
        {
            Master = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Master", .8f));
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Music", .35f));
            Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Effects", .75f));
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Sensitivity", 1), .25f, 3);
            Lightweight = PlayerPrefs.GetInt(Prefix + "Lightweight", 1) == 1;
            ShowMetrics = PlayerPrefs.GetInt(Prefix + "Metrics", 0) == 1;
            BestPhase = PlayerPrefs.GetInt(Prefix + "BestPhase", 0); BestKills = PlayerPrefs.GetInt(Prefix + "BestKills", 0);
            BestTime = PlayerPrefs.GetFloat(Prefix + "BestTime", 0); Victories = PlayerPrefs.GetInt(Prefix + "Victories", 0);
            Attempts = PlayerPrefs.GetInt(Prefix + "Attempts", 0);
            Journal = new ChallengeJournal(Prefix);
        }
        public void Configure(float master, float music, float effects, float sensitivity, bool light, bool metrics, bool debug)
        {
            Master = Mathf.Clamp01(master); Music = Mathf.Clamp01(music); Effects = Mathf.Clamp01(effects);
            Sensitivity = Mathf.Clamp(sensitivity, .25f, 3); Lightweight = light; ShowMetrics = metrics; DebugTools = debug;
        }
        public void RegisterAttempt()
        {
            Attempts++;
            Save();
        }

        public void Record(int phase, int kills, float time, bool won)
        {
            BestPhase = Mathf.Max(BestPhase, phase); BestKills = Mathf.Max(BestKills, kills); BestTime = Mathf.Max(BestTime, time);
            if (won) Victories++;
            Save();
        }

        public int ChallengeProgress(ChallengeDefinition challenge) => Journal.Progress(challenge);
        public bool Completed(ChallengeDefinition challenge) => Journal.Completed(challenge);
        public bool IsUnlocked(UnlockCategory category, int rewardId)
        {
            var challenge = Challenges.ForReward(category, rewardId);
            return challenge == null || Completed(challenge);
        }

        public void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "Master", Master); PlayerPrefs.SetFloat(Prefix + "Music", Music); PlayerPrefs.SetFloat(Prefix + "Effects", Effects);
            PlayerPrefs.SetFloat(Prefix + "Sensitivity", Sensitivity); PlayerPrefs.SetInt(Prefix + "Lightweight", Lightweight ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Metrics", ShowMetrics ? 1 : 0); PlayerPrefs.SetInt(Prefix + "BestPhase", BestPhase);
            PlayerPrefs.SetInt(Prefix + "BestKills", BestKills); PlayerPrefs.SetFloat(Prefix + "BestTime", BestTime); PlayerPrefs.SetInt(Prefix + "Victories", Victories);
            PlayerPrefs.SetInt(Prefix + "Attempts", Attempts);
            PlayerPrefs.Save();
        }
    }
}
