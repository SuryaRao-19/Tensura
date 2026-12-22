using System.IO;
using TempestOrigins.Core;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    public sealed class GameKernel : MonoBehaviour
    {
        public static GameKernel Instance { get; private set; }
        public SceneTransitionManager Transition { get; private set; }
        public SkillTreeGraph Tree { get; private set; }
        public SeasonStore Saves { get; private set; }
        public UnityEngine.Audio.AudioMixer Mixer { get; private set; }
        public InputRouter Input { get; private set; }
        public SaveV3Envelope Active { get; private set; }
        public string Notice { get; private set; }

        public GameSettingsData Settings { get; private set; }
        public bool Replaying { get; private set; }
        private string SettingsPath => Path.Combine(Application.persistentDataPath, "settings.json");
        public static readonly Vector2Int[] Sizes = { Vector2Int.zero, new Vector2Int(1280,720),
            new Vector2Int(1600,900), new Vector2Int(1920,1080), new Vector2Int(2560,1440) };
        private static readonly FullScreenMode[] Modes = { FullScreenMode.FullScreenWindow, FullScreenMode.Windowed,
            FullScreenMode.ExclusiveFullScreen };

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var skills = SkillCatalog.FromJson(Resources.Load<TextAsset>("Data/skills").text);
            Tree = SkillTreeGraph.Load(Resources.Load<TextAsset>("Data/skill_tree").text, skills);
            Saves = new SeasonStore(Application.persistentDataPath, Tree);
            Notice = Saves.ImportFirstBoot();
            Settings = GameSettingsService.Load(SettingsPath);
            ApplyDisplay();
            Mixer = Resources.Load<UnityEngine.Audio.AudioMixer>("TempestAudio");
            Input = new InputRouter();
            Transition = gameObject.AddComponent<SceneTransitionManager>();
        }

        private void Start()
        {
            Transition.Go("MainMenu");
        }

        public void ApplyDisplay()
        {
            Settings.Clamp();
            var res = Sizes[Settings.ResolutionIndex];
            if (res == Vector2Int.zero) res = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            Screen.SetResolution(res.x, res.y, Modes[Settings.WindowMode]);
            QualitySettings.vSyncCount = Settings.VerticalSync ? 1 : 0;
            Application.targetFrameRate = Settings.FrameCap;
        }

        public bool SaveSettings() => GameSettingsService.Save(SettingsPath, Settings);

        public string Play(SaveV3Envelope save, bool replay = false, bool create = false)
        {
            if (!SeasonMenu.Playable(save) || Transition.Busy || !Application.CanStreamedLevelBeLoaded("WorldStage"))
                return "World unavailable";
            if (create)
            {
                string error = Saves.Save(save);
                if (error != "") return error;
            }
            Notice = "";
            Active = save;
            Replaying = replay;
            Transition.Go("WorldStage");
            return "";
        }

        public void StartChapterReplay(int index, string difficulty)
        {
            if (Transition.Busy) return;
            Active = SeasonCampaignCatalog.ChapterReplay(index, difficulty);
            Replaying = true;
            if (index <= 7) Transition.Go("Chapter" + index);
            else ActLaunchContext.Launch(index);
        }

        public string ApplyTraining(SaveV3Envelope draft)
        {
            if (Active == null || draft == null || Active.SlotId != draft.SlotId ||
                !SeasonSaves.Valid(draft, Active.SlotId, Tree)) return "Invalid training changes";
            string error = Replaying ? "" : Saves.Save(draft);
            if (error == "") Active = draft;
            return error;
        }

        public void Home()
        {
            if (Transition.Go("MainMenu"))
            {
                Active = null;
                Replaying = false;
            }
        }

        public bool Checkpoint(Chapter1SaveData chapter)
        {
            if (Active == null) return false;
            var next = SeasonSaves.FromChapter(chapter, Active.SlotId, Active);
            next.Difficulty = SeasonSaves.Difficulties[(int)Settings.Difficulty];
            Notice = Replaying ? "" : Saves.Save(next);
            if (Notice != "") return false;
            Active = next;
            return true;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Input?.Dispose();
            Instance = null;
        }
    }
}
