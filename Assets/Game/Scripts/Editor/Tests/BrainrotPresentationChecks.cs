using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BrainrotBattlegroundChecks
    {
        static Camera reviewSide, reviewGame;
        static RenderTexture reviewTexture;
        static Texture2D reviewPixels;
        static string reviewRoot;
        static readonly List<string> reviewNames = new List<string>();
        static readonly Dictionary<string, int> reviewFrameCounts = new Dictionary<string, int>();
        static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tools/Brainrots/Review One Brainrot Moves And Combos")]
        public static void ReviewOne() => RunPresentation("Review");

        public static void RunPresentation(string label)
        {
            SessionState.SetString(Pending + ".Label", label);
            SessionState.SetBool(Pending + ".Presentation", true);
            Run();
        }

        static void SetAi(BrainrotEnemy ai, string field, object value)
            => typeof(BrainrotEnemy).GetField(field, PrivateInstance).SetValue(ai, value);
        static bool AiCall(BrainrotEnemy ai, string method, params object[] args)
            => (bool)typeof(BrainrotEnemy).GetMethod(method, PrivateInstance).Invoke(ai, args);

        static IEnumerator ReviewPresentation()
        {
            reviewRoot = Path.GetDirectoryName(activeReport); Directory.CreateDirectory(reviewRoot); reviewNames.Clear(); reviewFrameCounts.Clear();
            report.AppendLine("One Pipi Kiwi; actual Animator/CC movement; gameplay + side cameras; VFX off for silhouette review.");
            deadline = EditorApplication.timeSinceStartup + 300;
            foreach (var combat in Object.FindObjectsByType<CharacterCombat>(FindObjectsSortMode.None))
                if (!combat.GetComponent<PlayerController>()) combat.gameObject.SetActive(false);
            foreach (var feedback in Object.FindObjectsByType<CombatFeedback>(FindObjectsSortMode.None)) feedback.enabled = false;
            player = Object.FindFirstObjectByType<PlayerController>().GetComponent<CharacterCombat>();
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); temporary.Add(floor); floor.layer = 10;
            floor.name = "Temporary one-brainrot review arena";
            floor.transform.position = new Vector3(0, -.5f, 1000); floor.transform.localScale = new Vector3(100, 1, 100);
            var lineMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            lineMaterial.color = new Color(.25f, .32f, .38f);
            for (int i = -5; i <= 15; i++)
            {
                var line = new GameObject("Metre " + i).AddComponent<LineRenderer>();
                line.sharedMaterial = lineMaterial; line.positionCount = 2; line.widthMultiplier = .025f;
                line.SetPosition(0, new Vector3(-6, .015f, 1000 + i)); line.SetPosition(1, new Vector3(6, .015f, 1000 + i));
            }
            ResetPlayer(); Cursor.lockState = CursorLockMode.None;
            reviewGame = Camera.main;
            reviewSide = new GameObject("Temporary side review camera").AddComponent<Camera>();
            reviewSide.enabled = false; reviewSide.orthographic = true; reviewSide.orthographicSize = 6.2f;
            reviewSide.transform.position = new Vector3(16, 5.5f, 1004); reviewSide.transform.LookAt(new Vector3(0, 2.6f, 1004));
            reviewSide.clearFlags = CameraClearFlags.SolidColor; reviewSide.backgroundColor = new Color(.12f, .16f, .20f);
            reviewSide.nearClipPlane = .05f; reviewSide.farClipPlane = 150;
            reviewTexture = new RenderTexture(384, 288, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            reviewTexture.Create(); reviewPixels = new Texture2D(384, 288, TextureFormat.RGB24, false);
            yield return .25f;
            SaveReviewFrame(reviewSide, Path.Combine(reviewRoot, "Warmup.png"));
            var ai = Spawn(new Vector3(0, .06f, 1003));
            ai.GetComponent<CombatFeelTarget>().enabled = false;
            foreach (var item in new[] { new {name="Idle",speed=0f,duration=2.2f},
                new {name="Walk",speed=.45f,duration=1.1f}, new {name="Run",speed=1f,duration=.6f} })
            {
                ai.Combat.Animation.Resume(); ai.Combat.Animation.animator.SetFloat("MoveSpeed", item.speed);
                foreach (float delay in ObserveReview(ai, item.name, item.duration, null)) yield return delay;
            }
            Remove(ai); yield return .08f;
            foreach (int variant in new[] { 0, 1, 2, 3, -2, 4, 6, 7, 8, 5 })
            {
                ResetPlayer(); ai = Spawn(new Vector3(0, .06f, 1003)); ai.GetComponent<CombatFeelTarget>().enabled = false;
                yield return .04f;
                bool started;
                if (variant == 5)
                {
                    ai.enabled = true; yield return .04f;
                    Array.Clear((float[])typeof(BrainrotEnemy).GetField("cooldownUntil", PrivateInstance).GetValue(ai), 0, 10);
                    SetAi(ai, "nextAttack", Time.time + 100);
                    started = ai.TryBeginBullRush();
                }
                else started = variant == -2 ? ai.Combat.TryAttack(true) : ai.Combat.TryAttackVariant(variant);
                string name = variant == -2 ? "HeavyAttack" : ai.Combat.weapon.LightAttack(variant).animatorState;
                Check(started, "Review starts " + name);
                float maximum = variant == 5 ? 4.2f : (variant == -2 ? ai.Combat.weapon.heavy : ai.Combat.weapon.LightAttack(variant)).Duration(ai.Combat.EffectiveAttackSpeed) + .4f;
                bool seenAttack = ai.Combat.IsAttacking; int observedLegs = 0;
                Func<bool> finished = () =>
                {
                    observedLegs = Mathf.Max(observedLegs, ai.BullRushRetreatsCompleted);
                    if (ai.Combat.IsAttacking) seenAttack = true;
                    if (seenAttack && !ai.Combat.IsAttacking) { ai.enabled = false; return true; }
                    return false;
                };
                foreach (float delay in ObserveReview(ai, name, maximum, finished)) yield return delay;
                Check(!ai.Combat.IsAttacking, name + " completes");
                if (variant == 5) Check(observedLegs == 2, "Real Bull Rush contains two complete retreats");
                Remove(ai); yield return .08f;
            }
            for (int direction = 0; direction < 4; direction++)
            {
                ResetPlayer(); ai = Spawn(new Vector3(0, .06f, 1005.5f)); ai.GetComponent<CombatFeelTarget>().enabled = false;
                yield return .05f;
                Vector3 motion = direction == 0 ? ai.transform.forward : direction == 1 ? -ai.transform.forward
                    : direction == 2 ? -ai.transform.right : ai.transform.right;
                Check(ai.Combat.TryEnemyDash(motion, ai.tuning.dashDistance, ai.tuning.dashDuration, true), "Review starts dash " + direction);
                foreach (float delay in ObserveReview(ai, "Dash_" + direction, ai.tuning.dashDuration + .3f, null)) yield return delay;
                Check(ai.Combat.DodgeTravelled >= ai.tuning.dashDistance * .9f, "Dash " + direction + " covers real configured distance");
                Remove(ai); yield return .05f;
            }
            foreach (string reaction in new[] { "HitReaction", "GuardReaction", "Broken", "Dead" })
            {
                ResetPlayer(); ai = Spawn(new Vector3(0, .06f, 1003)); ai.GetComponent<CombatFeelTarget>().enabled = false;
                if (reaction == "Broken") ai.Combat.Posture.Add(ai.Combat.Posture.maximum + 1);
                else if (reaction == "Dead") ai.Combat.Health.Damage(ai.Combat.Health.maximum);
                else ai.Combat.Interrupt(.3f, reaction == "GuardReaction");
                foreach (float delay in ObserveReview(ai, reaction, reaction == "Dead" ? .9f : .7f, null)) yield return delay;
                Remove(ai); yield return .05f;
            }
            int[][] combos = { new[] {0,1}, new[] {2,1,0}, new[] {0,-2} };
            foreach (int[] sequence in combos)
            {
                ResetPlayer(); ai = Spawn(new Vector3(0, .06f, 1002.4f)); ai.GetComponent<CombatFeelTarget>().enabled = false;
                ai.enabled = true; yield return .04f;
                Array.Clear((float[])typeof(BrainrotEnemy).GetField("cooldownUntil", PrivateInstance).GetValue(ai), 0, 10);
                SetAi(ai, "nextAttack", Time.time + 100);
                Check(AiCall(ai, "TrySelectedAttack", sequence[0], false), "Starts real AI combo " + string.Join("-", sequence));
                var queue = (int[])typeof(BrainrotEnemy).GetField("combo", PrivateInstance).GetValue(ai);
                for (int i = 1; i < sequence.Length; i++) queue[i - 1] = sequence[i];
                SetAi(ai, "comboCount", sequence.Length - 1); SetAi(ai, "comboNext", 0);
                uint initial = ai.Combat.AttackSequence;
                Func<bool> finished = () => { if (ai.Combat.AttackSequence >= initial + sequence.Length - 1 && !ai.Combat.IsAttacking) { ai.enabled = false; return true; } return false; };
                foreach (float delay in ObserveReview(ai, "Combo_" + string.Join("_", sequence), 7, finished)) yield return delay;
                Check(ai.Combat.AttackSequence >= initial + sequence.Length - 1, "AI executed every step " + string.Join("-", sequence));
                Remove(ai); yield return .08f;
            }
            foreach (int variant in new[] { 3, 7, 4 })
            {
                ResetPlayer(); ai = Spawn(new Vector3(0, .06f, 1002.3f)); ai.GetComponent<CombatFeelTarget>().enabled = false;
                ai.tuning.mobilityDashChance = 1;
                ai.enabled = true; yield return .04f;
                Array.Clear((float[])typeof(BrainrotEnemy).GetField("cooldownUntil", PrivateInstance).GetValue(ai), 0, 10);
                SetAi(ai, "nextAttack", Time.time + 100);
                Check(AiCall(ai, "TryMobilityPreparation", variant, 2.3f), "Starts real dash-to-special " + variant);
                bool seen = false;
                Func<bool> finished = () => { if (ai.Combat.IsAttacking) seen = true; if (seen && !ai.Combat.IsAttacking) { ai.enabled = false; return true; } return false; };
                foreach (float delay in ObserveReview(ai, "Combo_Dash_" + variant, 5, finished)) yield return delay;
                Check(seen, "Dash links to special " + variant);
                Check(ai.Combat.hitDetection.SwingConnected, "Dash-to-special " + variant + " reaches the stationary defender");
                Remove(ai); yield return .08f;
            }
            ResetPlayer(); ai = Spawn(new Vector3(0, .06f, 1003)); ai.GetComponent<CombatFeelTarget>().enabled = false;
            ai.enabled = true; yield return .04f;
            Array.Clear((float[])typeof(BrainrotEnemy).GetField("cooldownUntil", PrivateInstance).GetValue(ai), 0, 10);
            SetAi(ai, "nextAttack", Time.time + 100);
            Check(ai.TryBeginBullRush(), "Starts reviewed Bull Rush miss");
            bool evaded = false, rushSeen = false; Vector3 lockedHeading = Vector3.zero; int missLegs = 0;
            Func<bool> rushFinished = () =>
            {
                missLegs = Mathf.Max(missLegs, ai.BullRushRetreatsCompleted);
                if (ai.Combat.IsAttacking) rushSeen = true;
                if (ai.Combat.IsAttacking && ai.AttackHeadingLocked && !evaded)
                { lockedHeading = ai.transform.forward; Place(player, new Vector3(4, .06f, 1000)); evaded = true; }
                if (rushSeen && !ai.Combat.IsAttacking) { ai.enabled = false; return true; }
                return false;
            };
            foreach (float delay in ObserveReview(ai, "BullRush_Miss", 4.5f, rushFinished)) yield return delay;
            Check(missLegs == 2 && evaded && Vector3.Dot(lockedHeading, ai.transform.forward) > .995f,
                "Rush locks its straight direction before a side evade");
            Check(!ai.Combat.hitDetection.SwingConnected, "Side evade makes the charge miss");
            Remove(ai); yield return .08f;

            foreach (int variant in new[] { 4, 7 })
            {
                ResetPlayer(); ai = Spawn(new Vector3(0, .06f, 1002.2f)); ai.GetComponent<CombatFeelTarget>().enabled = false;
                player.transform.rotation = Quaternion.LookRotation(ai.transform.position - player.transform.position);
                ai.Combat.TryAttackVariant(variant);
                float hp = player.Health.Current; bool guarded = false;
                Func<bool> parried = () =>
                {
                    if (!guarded && ai.Combat.IsAttacking && ai.Combat.AttackNormalizedTime >= ai.Combat.CurrentAttack.activeStart
                        - .08f / ai.Combat.CurrentAttack.Duration(ai.Combat.EffectiveAttackSpeed))
                    { player.SetGuard(true); guarded = true; }
                    return !ai.Combat.IsAttacking;
                };
                foreach (float delay in ObserveReview(ai, "Parry_" + variant, 2.8f, parried)) yield return delay;
                Check(guarded && !ai.Combat.IsAttacking && Mathf.Approximately(hp, player.Health.Current),
                    "Actual parry ends reviewed multi-hit special " + variant);
                player.SetGuard(false); Remove(ai); yield return .08f;
            }
            WriteReviewGallery();
            yield return .1f;
        }

        static IEnumerable<float> ObserveReview(BrainrotEnemy ai, string name, float maximum, Func<bool> finished)
        {
            string directory = Path.Combine(reviewRoot, name); Directory.CreateDirectory(directory); reviewNames.Add(name);
            var csv = new StringBuilder("seconds,x,z,attack,normalized,dash,retreats,motionY,pitch,roll,scaleY,hits,rootY,modelMinY,modelMaxY,screenCenterY\n");
            var model = ai.transform.Find("Visual/Motion/Impact/Model");
            if (!model) model = ai.transform.Find("Visual/Motion/Model");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            float began = Time.time, captureAt = 0, completedAt = -1;
            int frame = 0; Vector3 origin = ai.transform.position; float farthest = 0;
            while (Time.time - began < maximum)
            {
                if (finished != null && finished() && completedAt < 0) completedAt = Time.time;
                if (completedAt >= 0 && Time.time - completedAt >= .18f) break;
                var combat = ai.Combat; var motion = ai.transform.Find("Visual/Motion");
                farthest = Mathf.Max(farthest, Vector3.Distance(origin, ai.transform.position));
                if (Time.time >= captureAt)
                {
                    string key = frame.ToString("D3", CultureInfo.InvariantCulture);
                    SaveReviewFrame(reviewGame, Path.Combine(directory, "game_" + key + ".png"));
                    SaveReviewFrame(reviewSide, Path.Combine(directory, "side_" + key + ".png"));
                    var bounds = renderers[0].bounds;
                    foreach (var mesh in renderers) bounds.Encapsulate(mesh.bounds);
                    csv.AppendFormat(CultureInfo.InvariantCulture, "{0:F3},{1:F3},{2:F3},{3},{4:F3},{5},{6},{7:F3},{8:F1},{9:F1},{10:F3},{11},{12:F3},{13:F3},{14:F3},{15:F3}\n",
                        Time.time - began, ai.transform.position.x, ai.transform.position.z, combat.CurrentAttack != null ? combat.CurrentAttack.animatorState : "-",
                        combat.AttackNormalizedTime, combat.IsDodging, ai.BullRushRetreatsCompleted, motion.localPosition.y,
                        motion.localEulerAngles.x, motion.localEulerAngles.z, motion.localScale.y, combat.hitDetection.ContactCount,
                        ai.transform.position.y, bounds.min.y, bounds.max.y, reviewGame.WorldToViewportPoint(bounds.center).y);
                    frame++; captureAt = Time.time + 1f / 12;
                }
                yield return 0;
            }
            File.WriteAllText(Path.Combine(directory, "timeline.csv"), csv.ToString());
            reviewFrameCounts[name] = frame;
            report.AppendLine(name + ": frames=" + frame + ", maximum actor displacement=" + farthest.ToString("F2", CultureInfo.InvariantCulture));
            File.WriteAllText(Path.Combine(reviewRoot, "Progress.txt"), report.ToString());
            BuildReviewSheet(directory, "game", frame); BuildReviewSheet(directory, "side", frame);
        }

        static void SaveReviewFrame(Camera camera, string path)
        {
            if (!camera) return;
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            try
            {
                camera.targetTexture = reviewTexture; camera.Render(); RenderTexture.active = reviewTexture;
                reviewPixels.ReadPixels(new Rect(0, 0, 384, 288), 0, 0); reviewPixels.Apply();
                File.WriteAllBytes(path, reviewPixels.EncodeToPNG());
            }
            finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; }
        }
        static void BuildReviewSheet(string directory, string view, int count)
        {
            if (count <= 0) return;
            const int cells = 16, columns = 4;
            var sheet = new Texture2D(384 * columns, 288 * 4, TextureFormat.RGB24, false);
            var cell = new Texture2D(2, 2, TextureFormat.RGB24, false);
            for (int i = 0; i < cells; i++)
            {
                int frame = Mathf.RoundToInt(i * (count - 1) / (float)(cells - 1));
                cell.LoadImage(File.ReadAllBytes(Path.Combine(directory, view + "_" + frame.ToString("D3") + ".png")));
                sheet.SetPixels(i % columns * 384, (3 - i / columns) * 288, 384, 288, cell.GetPixels());
            }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(directory, view + "_sheet.png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet); Object.DestroyImmediate(cell);
        }
        static void WriteReviewGallery()
        {
            var html = new StringBuilder("<!doctype html><meta charset=utf-8><title>Brainrot actual motion review</title><style>body{background:#172330;color:#eef;font:16px system-ui;margin:24px}section{display:flex;gap:16px;margin:12px 0 24px}img{width:48%;height:auto}a{color:#9de}button,input{margin:8px}details img{width:48%}</style><h1>Один брейнрот: реальные анимации и связки</h1><p>Запись Play Mode: игровая камера слева, боковая справа; разметка через метр. Воспроизведение — 12 снятых кадров в секунду, без VFX.</p>");
            foreach (string name in reviewNames)
                html.Append("<article data-name='" + name + "' data-count='" + reviewFrameCounts[name] + "'><h2>" + name
                    + "</h2><button>▶ / ❚❚</button><input type=range min=0 max='" + (reviewFrameCounts[name] - 1)
                    + "' value=0><a href='" + name + "/timeline.csv'>Замеры</a><section><img class=game src='" + name
                    + "/game_000.png'><img class=side src='" + name + "/side_000.png'></section><details><summary>Все ключевые кадры</summary><img src='"
                    + name + "/game_sheet.png'><img src='" + name + "/side_sheet.png'></details></article>");
            html.Append("<script>for(const a of document.querySelectorAll('article')){const s=a.querySelector('input'),n=a.dataset.name,c=+a.dataset.count;let play=false;const show=()=>{const f=String(s.value).padStart(3,'0');a.querySelector('.game').src=n+'/game_'+f+'.png';a.querySelector('.side').src=n+'/side_'+f+'.png'};a.querySelector('button').onclick=()=>play=!play;s.oninput=()=>{play=false;show()};setInterval(()=>{if(play){s.value=(+s.value+1)%c;show()}},1000/12)}</script>");
            File.WriteAllText(Path.Combine(reviewRoot, "index.html"), html.ToString());
        }
        static void CleanupReview()
        {
            if (reviewTexture) { reviewTexture.Release(); Object.DestroyImmediate(reviewTexture); }
            if (reviewPixels) Object.DestroyImmediate(reviewPixels);
            reviewTexture = null; reviewPixels = null; reviewSide = reviewGame = null;
        }
    }
}
