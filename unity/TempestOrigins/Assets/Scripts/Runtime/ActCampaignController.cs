using System;
using System.Collections.Generic;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    public static class ActLaunchContext
    {
        public static int ActIndex = 2;
        public static bool WaitingForBossResult;

        public static void Launch(int actIndex)
        {
            ActIndex = Mathf.Clamp(actIndex, 2, SeasonCampaignCatalog.Acts.Count - 1);
            WaitingForBossResult = false;
            if (GameKernel.Instance != null)
                GameKernel.Instance.Transition.Go("ActStage");
            else
                SceneManager.LoadScene("ActStage");
        }
    }

    /// <summary>
    /// Reusable Season 1 Act Runner (Acts 02–11, Episodes 3–24) integrating
    /// dual-portrait DialogueStageUI, dramatic hex-seal wipe into BossBattle.unity,
    /// ConstellationOverlayUI, canonical unlocks (Human Form, Gluttony, Party Assists,
    /// Stronghold Tiers), and the Season 1 Finale screen.
    /// </summary>
    public sealed class ActCampaignController : MonoBehaviour
    {
        private enum Stage { Hub, OpeningDialogue, ClosingDialogue, Finale }

        private SeasonActDef act;
        private Stage stage = Stage.OpeningDialogue;
        private DialogueGraph graph;
        private DialogueSession session;
        private DialogueStageUI dialogueUi;
        private ConstellationOverlayUI constellation;
        private MenuCanvas ui;
        private ProceduralSfx sfx;
        private SaveV3Envelope workingSave;
        private VolumeProfile bloomProfile;
        private bool hudDirty = true;

        private void Awake()
        {
            act = SeasonCampaignCatalog.Get(ActLaunchContext.ActIndex);
            var kernel = GameKernel.Instance;
            workingSave = kernel?.Active ?? SeasonSaves.New(1, "Normal");

            var cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Act Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.043f, 0.051f, 0.063f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var vol = gameObject.AddComponent<Volume>();
            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.threshold.value = 0.92f;
            bloom.intensity.value = 0.42f;
            vol.sharedProfile = bloomProfile;
            vol.isGlobal = true;

            sfx = gameObject.AddComponent<ProceduralSfx>();
            if (kernel != null) sfx.ApplySettings(kernel.Settings);
            sfx.SetZoneMusic(act.Backdrop == "tempest_square" ? "tempest_square" : "cave");

            var dAsset = Resources.Load<TextAsset>("Data/dialogues/" + act.DialogueFile);
            if (dAsset != null) graph = DialogueGraph.Load(dAsset.text, act.Id);

            session = new DialogueSession(new HashSet<string>(workingSave.ReadDialogue));
            var settings = kernel != null ? kernel.Settings : new GameSettingsData();
            dialogueUi = new DialogueStageUI(transform, session, settings, sfx);
            if (kernel?.Tree != null)
            {
                constellation = new ConstellationOverlayUI(transform, kernel.Tree, sfx, (applied, msg) =>
                {
                    if (applied && kernel.Active != null) workingSave = kernel.Active;
                    hudDirty = true;
                });
            }

            ui = new MenuCanvas(transform, () => sfx.Play("ui_click"), overlay: false);
            var bgTex = Resources.Load<Texture2D>("Environments/" + act.Backdrop);
            if (bgTex != null) Art(ui.Stage, bgTex, 0, 0, 1600, 900, new Color(0.45f, 0.44f, 0.56f, 1f));
            Box(ui.Stage, 0, 0, 1600, 900, new Color32(10, 12, 18, 130));

            if (ActLaunchContext.WaitingForBossResult)
            {
                ActLaunchContext.WaitingForBossResult = false;
                if (BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == act.BossId)
                {
                    SeasonCampaignCatalog.ApplyActCompletion(workingSave, act);
                    if (kernel?.Active != null) kernel.ApplyTraining(workingSave);
                    OpenDialogue(act.ClosingDialogueId, Stage.ClosingDialogue);
                    return;
                }
                stage = Stage.Hub;
                hudDirty = true;
                return;
            }

            OpenDialogue(act.OpeningDialogueId, Stage.OpeningDialogue);
        }

        private void OpenDialogue(string convId, Stage nextStage)
        {
            if (graph == null) { stage = Stage.Hub; hudDirty = true; return; }
            var conv = graph.Get(convId);
            if (conv == null) { stage = Stage.Hub; hudDirty = true; return; }
            stage = nextStage;
            session.Begin(conv);
            dialogueUi.Open($"ACT {act.Index:00}   ·   {act.Title.ToUpperInvariant()}   ({act.Episodes})", false, act.Backdrop, false);
        }

        private void Update()
        {
            if (constellation != null && constellation.IsOpen)
            {
                constellation.Tick();
                return;
            }

            if (stage == Stage.OpeningDialogue || stage == Stage.ClosingDialogue)
            {
                dialogueUi.Step(Mathf.Min(Time.deltaTime, 0.05f));
                if (session.Finished)
                {
                    dialogueUi.Close();
                    if (stage == Stage.OpeningDialogue)
                    {
                        LaunchBoss();
                    }
                    else
                    {
                        stage = act.Index == SeasonCampaignCatalog.Acts.Count - 1 ? Stage.Finale : Stage.Hub;
                        hudDirty = true;
                    }
                }
                return;
            }

            if (hudDirty)
            {
                hudDirty = false;
                if (stage == Stage.Finale) DrawFinale();
                else DrawHub();
            }
        }

        private void LaunchBoss()
        {
            if (string.IsNullOrEmpty(act.BossId))
            {
                stage = Stage.Hub;
                hudDirty = true;
                return;
            }
            ActLaunchContext.WaitingForBossResult = true;
            BossLaunchContext.Launch(act.BossId, "ActStage", showcase: false);
        }

        private void DrawHub()
        {
            ui.Clear();
            var page = ui.Page;
            bool cleared = workingSave.StoryFlags.Contains(act.FlagOnComplete);

            Box(page, 260, 140, 1080, 620, new Color32(14, 17, 24, 242));
            Box(page, 260, 140, 1080, 4, cleared ? Gold : Purple);
            Text(page, $"ACT {act.Index:00}   ·   {act.Episodes}", 304, 168, 980, 28, 17, Purple, true);
            Text(page, act.Title.ToUpperInvariant(), 304, 198, 980, 56, 36, Gold, true);

            string status = cleared
                ? $"CLEARED!   •   Lv {workingSave.Progression.Level}   •   {workingSave.Progression.Coins} S   •   Stronghold Tier {workingSave.StrongholdTier}"
                : $"Active Encounter: {act.BossId.Replace('_', ' ').ToUpperInvariant()}";
            Text(page, status, 304, 264, 980, 32, 19, cleared ? new Color(0.45f, 1f, 0.65f) : Color.white);

            string unlocks = $"Rewards: +{act.RewardXp} XP  •  +{act.RewardCoins} S  •  +{act.RewardSp} SP";
            if (act.UnlocksHumanForm) unlocks += "  •  HUMAN FORM UNLOCK!";
            if (act.UnlocksGluttony) unlocks += "  •  GLUTTONY EVOLUTION!";
            if (act.RecruitsParty.Length > 0) unlocks += "  •  Allies: " + string.Join(", ", act.RecruitsParty);
            Text(page, unlocks, 304, 308, 980, 34, 16, Muted);

            // Showcase act cast portraits
            float px = 304f;
            foreach (var key in act.AllowedCast)
            {
                if (px > 1200f) break;
                var tex = AnimePortraitLoader.LoadExpression(key, "neutral", out _);
                if (tex != null)
                {
                    Box(page, px - 2, 362, 104, 104, Panel);
                    Art(page, tex, px, 364, 100, 100, Color.white);
                    px += 112f;
                }
            }

            ui.Button("Replay Story", 304, 514, 236, 54, () => OpenDialogue(act.OpeningDialogueId, Stage.OpeningDialogue));
            ui.Button("Fight Boss (JRPG)", 558, 514, 256, 54, LaunchBoss, primary: !cleared);
            ui.Button("Skill Tree", 832, 514, 236, 54, () => constellation?.Open(workingSave));
            ui.Button("Main Menu", 1086, 514, 210, 54, ReturnMenu);

            if (act.Index + 1 < SeasonCampaignCatalog.Acts.Count)
            {
                var next = SeasonCampaignCatalog.Get(act.Index + 1);
                ui.Button($"Next: Act {next.Index:00} — {next.Title}  →", 304, 594, 992, 62,
                    () => ActLaunchContext.Launch(next.Index), primary: cleared);
            }
            else
            {
                ui.Button("View Season 1 Finale  →", 304, 594, 992, 62, () => { stage = Stage.Finale; hudDirty = true; }, primary: true);
            }
        }

        private void DrawFinale()
        {
            ui.Clear();
            var page = ui.Page;
            Box(page, 210, 120, 1180, 660, new Color32(12, 15, 22, 248));
            Box(page, 210, 120, 1180, 5, Gold);
            Text(page, "SEASON 1 COMPLETE", 250, 156, 1100, 64, 44, Gold, true);
            Text(page, "TEMPEST ORIGINS  ·  CHRONICLE OF JURA (EPISODES 1–24)", 250, 224, 1100, 32, 19, Purple, true);
            Text(page, "From a rainy crossing to Veldora's pact, Shizu's wish, the Orc Disaster, King Gazel, Milim, Charybdis, and the Dwelling of the Spirits—your journey across Season 1 is complete.",
                250, 276, 1100, 74, 20, Color.white);

            var cast = new[] { "rimuru_human", "veldora", "milim", "ramiris", "benimaru", "shuna", "shion", "chloe" };
            for (int i = 0; i < cast.Length; i++)
            {
                var tex = AnimePortraitLoader.LoadExpression(cast[i], "neutral", out _);
                if (tex != null) Art(page, tex, 260 + i * 134, 378, 122, 122, Color.white);
            }

            Text(page, $"Level {workingSave.Progression.Level}   •   {workingSave.Progression.Coins} Silver   •   Stronghold Tier {workingSave.StrongholdTier}   •   Party Assists: {workingSave.PartyUnlocked.Count}",
                250, 534, 1100, 36, 19, Gold);
            Text(page, "New Game+ ready from Chapter Select — revisit any Act or Boss Trial anytime!", 250, 578, 1100, 30, 17, Muted);

            ui.Button("Chapter Select", 340, 650, 280, 58, ReturnMenu, primary: true);
            ui.Button("Boss Trials (JRPG)", 660, 650, 280, 58, () => BossLaunchContext.Launch("charybdis", "MainMenu", true));
            ui.Button("Main Menu", 980, 650, 280, 58, ReturnMenu);
        }

        private void ReturnMenu()
        {
            if (GameKernel.Instance != null) GameKernel.Instance.Home();
            else SceneManager.LoadScene("MainMenu");
        }

        private void OnDestroy()
        {
            if (bloomProfile != null)
            {
                foreach (var c in bloomProfile.components) Destroy(c);
                Destroy(bloomProfile);
            }
        }
    }
}
