using TempestOrigins.Core;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    public sealed class GameKernel : MonoBehaviour
    {
        public static GameKernel Instance { get; private set; }
        public SceneTransitionManager Transition { get; private set; }
        public SeasonStore Saves { get; private set; }
        public InputRouter Input { get; private set; }
        public SaveV3Envelope Active { get; private set; }
        public string Notice { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var skills = SkillCatalog.FromJson(Resources.Load<TextAsset>("Data/skills").text);
            var graph = SkillTreeGraph.Load(Resources.Load<TextAsset>("Data/skill_tree").text, skills);
            Saves = new SeasonStore(Application.persistentDataPath, graph);
            Notice = Saves.ImportFirstBoot();
            Input = new InputRouter();
            Transition = gameObject.AddComponent<SceneTransitionManager>();
        }

        private void Start()
        {
            Transition.Go("Chapter1");
        }

        public bool Checkpoint(Chapter1SaveData chapter)
        {
            if (Active == null) return false;
            var next = SeasonSaves.FromChapter(chapter, Active.SlotId, Active);
            Notice = Saves.Save(next);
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
