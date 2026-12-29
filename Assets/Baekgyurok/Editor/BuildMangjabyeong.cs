using System;
using System.IO;
using System.Linq;
using Baekgyurok.Playground;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// 망자병 동작별 스프라이트 시트와 애니메이션 클립, 컨트롤러 생성
    ///
    /// 연관 스크립트
    /// - MangjabyeongDrawing.cs에 대기 그림을 전달하고 대기와 걷기, 추격 프레임 픽셀을 받음
    /// - MangjabyeongDrawing.Chase.cs에서 칼을 넣고 뽑는 프레임 픽셀을 받음
    /// - MangjabyeongDrawing.Attack.cs에서 공격 프레임 픽셀을 받음
    /// - MangjabyeongDrawing.Reaction.cs에서 피격과 사망 프레임 픽셀을 받음
    /// - MangjabyeongMotion.cs에서 게임과 공유하는 프레임별 길이를 받음
    /// </summary>
    public static class BuildMangjabyeong
    {
        // 자산 경로와 이름

        // 부위를 나눌 원본 대기 그림
        private const string Idle = "Assets/Baekgyurok/Art/MortalVillage/Mangjabyeong_Idle.png";

        // 생성 자산을 저장하는 폴더
        private const string Out = "Assets/Baekgyurok/Playground/Generated/Mangjabyeong/";

        // 걷기와 추격을 전환하는 컨트롤러 매개변수
        private const string Chasing = "Chasing";

        // 켜져 있는 동안 사망 상태를 유지하는 컨트롤러 매개변수
        private const string Dead = "Dead";

        // 공격과 반응 프레임 길이의 단위가 되는 초당 틱 수
        private const int ActionRate = MangjabyeongMotion.TickRate;


        // 동작별 생성

        // 대기 자산만 다시 만들고 열린 씬은 변경하지 않음, 전환 없이 MangjabyeongPose.cs에서 직접 재생
        [MenuItem("Baekgyurok/Rebuild Mangjabyeong idle")]
        public static void BuildIdle()
        {
            BuildLoop("Idle", MangjabyeongMotion.IdleRate, MangjabyeongDrawing.DrawIdle);
        }


        // 걷기 자산만 다시 만들고 열린 씬은 변경하지 않음
        [MenuItem("Baekgyurok/Rebuild Mangjabyeong walk")]
        public static void BuildWalk()
        {
            BuildLoop("Walk", MangjabyeongMotion.WalkRate, MangjabyeongDrawing.DrawWalk);
        }


        // 추격 자산만 다시 만들고 열린 씬은 변경하지 않음
        [MenuItem("Baekgyurok/Rebuild Mangjabyeong chase")]
        public static void BuildChase()
        {
            BuildLoop("Chase", MangjabyeongMotion.ChaseRate, MangjabyeongDrawing.DrawChase);
        }


        // 칼을 넣고 기다리거나 뽑는 자산만 다시 만들고 열린 씬은 변경하지 않음, 전환 없이 MangjabyeongPose.cs에서 직접 재생
        [MenuItem("Baekgyurok/Rebuild Mangjabyeong sheathing")]
        public static void BuildSheathing()
        {
            BuildLoop("Ready", MangjabyeongMotion.IdleRate, MangjabyeongDrawing.DrawReady);
            BuildLink("Sheathe", MangjabyeongMotion.SheatheTicks, MangjabyeongDrawing.DrawSheathe);
            BuildLink("RunSheathe", MangjabyeongMotion.RunSheatheTicks, MangjabyeongDrawing.DrawRunSheathe);
            BuildLink("Unsheathe", MangjabyeongMotion.UnsheatheTicks, MangjabyeongDrawing.DrawUnsheathe);
            BuildLink("ReturnIdle", MangjabyeongMotion.ReturnIdleTicks, MangjabyeongDrawing.DrawReturnIdle);
            BuildLink("ReturnIdleDown", MangjabyeongMotion.ReturnIdleTicks, MangjabyeongDrawing.DrawReturnIdleDown);
        }


        // GDD-013 망자병의 두 공격 자산만 다시 만들고 열린 씬은 변경하지 않음
        [MenuItem("Baekgyurok/Rebuild Mangjabyeong attacks")]
        public static void BuildAttacks()
        {
            BuildAttack("Slash", MangjabyeongMotion.SlashTicks, MangjabyeongDrawing.DrawSlash);
            BuildAttack("Lunge", MangjabyeongMotion.LungeTicks, MangjabyeongDrawing.DrawLunge);
        }


        // GDD-006 경직과 처치 연출에 쓰는 피격과 사망 자산만 다시 만들고 열린 씬은 변경하지 않음
        [MenuItem("Baekgyurok/Rebuild Mangjabyeong reactions")]
        public static void BuildReactions()
        {
            var controller = Build("Hit", ActionRate, MangjabyeongMotion.HitTicks, false,
                MangjabyeongDrawing.AttackWidth, MangjabyeongDrawing.DrawHit);
            ConnectHit(controller);
            Save("Hit", controller);

            // 칼집에 넣은 상태의 피격은 MangjabyeongPose.cs에서 직접 재생
            BuildLink("HitSheathed", MangjabyeongMotion.HitTicks, MangjabyeongDrawing.DrawHitSheathed);

            controller = Build("Death", ActionRate, MangjabyeongMotion.DeathTicks, false,
                MangjabyeongDrawing.AttackWidth, MangjabyeongDrawing.DrawDeath);
            ConnectDeath(controller);
            Save("Death", controller);
        }


        // 모든 프레임의 길이가 같은 반복 동작 생성
        private static void BuildLoop(string motion, int rate, Func<Color32[], int, Color32[]> draw)
        {
            var ticks = Enumerable.Repeat(1, MangjabyeongDrawing.Frames).ToArray();
            var controller = Build(motion, rate, ticks, true, MangjabyeongDrawing.Width, draw);
            ConnectMovement(controller);
            Save(motion, controller);
        }


        // 프레임마다 길이가 다른 단발 공격 생성
        private static void BuildAttack(string motion, int[] ticks, Func<Color32[], int, Color32[]> draw)
        {
            var controller = Build(motion, ActionRate, ticks, false, MangjabyeongDrawing.AttackWidth, draw);
            ConnectAttack(controller, motion);
            Save(motion, controller);
        }


        // 다른 상태와 자동으로 전환되지 않는 연결 동작 생성
        private static void BuildLink(string motion, int[] ticks, Func<Color32[], int, Color32[]> draw)
        {
            Save(motion, Build(motion, ActionRate, ticks, false, MangjabyeongDrawing.AttackWidth, draw));
        }


        // 한 동작의 시트와 클립을 만들고 같은 이름의 상태에 연결
        private static AnimatorController Build(string motion, int rate, int[] ticks, bool loop, int width,
            Func<Color32[], int, Color32[]> draw)
        {
            Directory.CreateDirectory(Out);

            // 임포트 설정과 관계없이 원본 픽셀을 직접 읽음
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(File.ReadAllBytes(Idle))) throw new IOException(Idle);
            var pixels = texture.GetPixels32();
            UnityEngine.Object.DestroyImmediate(texture);

            // 앞선 프레임 길이를 누적하여 스프라이트 키 시각 계산
            var sprites = SaveSheet("Mangjabyeong_" + motion, ticks.Length, width, frame => draw(pixels, frame));
            var keys = new ObjectReferenceKeyframe[ticks.Length];
            int elapsed = 0;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].time = elapsed / (float)rate;
                keys[i].value = sprites[i];
                elapsed += ticks[i];
            }

            // clip.length가 마지막 키를 기준으로 계산되므로 마지막 프레임의 끝에도 같은 키 추가
            if (ticks[ticks.Length - 1] > 1)
                ArrayUtility.Add(ref keys, new ObjectReferenceKeyframe
                {
                    time = (elapsed - 1) / (float)rate, value = sprites[sprites.Length - 1]
                });

            var clip = SaveClip("Mangjabyeong_" + motion, rate, elapsed / (float)rate, loop, keys);

            // 다른 상태는 보존하고 해당 동작의 클립만 교체
            string path = Out + "Mangjabyeong.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var state = Find(controller, motion);
            if (!state) state = controller.layers[0].stateMachine.AddState(motion);
            state.motion = clip;
            return controller;
        }


        // 변경된 컨트롤러와 생성 자산 저장
        private static void Save(string motion, AnimatorController controller)
        {
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("MANGJABYEONG " + motion.ToUpperInvariant() + " SAVED");
        }


        // 스프라이트 시트

        // 모든 프레임을 가로 한 줄에 담은 이미지 저장
        private static Sprite[] SaveSheet(string name, int count, int width, Func<int, Color32[]> draw)
        {
            const int height = MangjabyeongDrawing.Height;
            var sheet = new Texture2D(width * count, height, TextureFormat.RGBA32, false);
            for (int i = 0; i < count; i++)
                sheet.SetPixels32(i * width, 0, width, height, draw(i));

            string path = Out + name + ".png";
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);

            // 픽셀이 번지지 않는 기존 캐릭터와 같은 임포트 설정
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 32;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;

            // 기본 한도 2048보다 긴 시트가 축소되어 흐려지지 않도록 필요한 만큼 확대
            importer.maxTextureSize = Mathf.Max(2048, Mathf.NextPowerOfTwo(width * count));

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            Slice(importer, name, count, width);
            importer.SaveAndReimport();

            // 축소된 시트는 도트가 번지므로 사용하지 않음
            int imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path).width;
            if (imported != width * count)
                throw new InvalidOperationException($"{path} imported at {imported} px instead of {width * count} px");

            // 이름순으로 정렬하여 프레임 순서 고정
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            if (sprites.Length != count)
                throw new InvalidOperationException(path + " sprite count " + sprites.Length);
            return sprites;
        }


        // 시트를 프레임 크기로 나누고 발바닥 가운데를 기준점으로 지정
        private static void Slice(TextureImporter importer, string name, int count, int width)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            // 다시 생성해도 클립 참조가 유지되도록 같은 이름의 기존 ID 재사용
            var previous = provider.GetSpriteRects();
            var rects = new SpriteRect[count];
            for (int i = 0; i < rects.Length; i++)
            {
                string frameName = $"{name}_{i + 1:00}";
                var old = previous.FirstOrDefault(r => r.name == frameName);
                rects[i] = new SpriteRect
                {
                    name = frameName,
                    spriteID = old != null ? old.spriteID : GUID.Generate(),
                    rect = new Rect(i * width, 0, width, MangjabyeongDrawing.Height),
                    alignment = SpriteAlignment.BottomCenter,
                    pivot = new Vector2(.5f, 0)
                };
            }

            provider.SetSpriteRects(rects);

            // 이름과 ID의 대응을 함께 저장해야 재생성 후에도 참조 유지
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            provider.Apply();
        }


        // 클립과 컨트롤러

        // 기존 참조를 유지하며 스프라이트 클립 저장
        private static AnimationClip SaveClip(string name, int rate, float length, bool loop, ObjectReferenceKeyframe[] keys)
        {
            string path = Out + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.frameRate = rate;
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);

            // 마지막 프레임도 지정한 길이만큼 유지
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }


        // 걷기와 추격이 모두 준비된 뒤 한 번만 전환 추가
        private static void ConnectMovement(AnimatorController controller)
        {
            var walk = Find(controller, "Walk");
            var chase = Find(controller, "Chase");
            if (!walk || !chase || HasParameter(controller, Chasing)) return;

            controller.layers[0].stateMachine.defaultState = walk;
            controller.AddParameter(Chasing, AnimatorControllerParameterType.Bool);
            Link(walk, chase, AnimatorConditionMode.If, Chasing);
            Link(chase, walk, AnimatorConditionMode.IfNot, Chasing);
        }


        // 이동 중 같은 이름의 트리거로 시작하고 끝나면 직전 이동 상태로 복귀
        private static void ConnectAttack(AnimatorController controller, string motion)
        {
            if (HasParameter(controller, motion)) return;

            // 이동 상태 없이 공격만 연결하면 복귀할 곳이 없음
            var walk = Find(controller, "Walk");
            var chase = Find(controller, "Chase");
            if (!walk || !chase || !HasParameter(controller, Chasing))
                throw new InvalidOperationException("Build Mangjabyeong walk and chase first");

            var attack = Find(controller, motion);
            controller.AddParameter(motion, AnimatorControllerParameterType.Trigger);
            Link(walk, attack, AnimatorConditionMode.If, motion);
            Link(chase, attack, AnimatorConditionMode.If, motion);
            LinkBack(attack, walk, chase);
        }


        // 이동과 공격, 피격 중 언제든 피격을 처음부터 재생하고 끝나면 이동 상태로 복귀
        private static void ConnectHit(AnimatorController controller)
        {
            if (HasParameter(controller, "Hit")) return;

            // 일부 상태가 없으면 그 동작 중에는 피격이 재생되지 않음
            var states = new[] { "Walk", "Chase", "Slash", "Lunge", "Hit" }.Select(n => Find(controller, n)).ToArray();
            if (states.Any(s => !s))
                throw new InvalidOperationException("Build Mangjabyeong walk, chase and attacks first");

            var hit = states[4];
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            foreach (var state in states) Link(state, hit, AnimatorConditionMode.If, "Hit");
            LinkBack(hit, states[0], states[1]);
        }


        // 어떤 상태에서든 사망으로 전환하고 Dead를 끄면 재사용할 수 있도록 걷기로 복귀
        private static void ConnectDeath(AnimatorController controller)
        {
            if (HasParameter(controller, Dead)) return;

            var death = Find(controller, "Death");
            controller.AddParameter(Dead, AnimatorControllerParameterType.Bool);

            // 사망이 반복해서 처음부터 시작되지 않도록 자기 전환 차단
            var transition = controller.layers[0].stateMachine.AddAnyStateTransition(death);
            transition.hasExitTime = false;
            transition.duration = 0;
            transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.If, 0, Dead);
            Link(death, Find(controller, "Walk"), AnimatorConditionMode.IfNot, Dead);
        }


        // 단발 동작을 끝까지 재생한 뒤 직전 이동 상태로 복귀
        private static void LinkBack(AnimatorState action, AnimatorState walk, AnimatorState chase)
        {
            foreach (var back in new[]
            {
                Link(action, chase, AnimatorConditionMode.If, Chasing),
                Link(action, walk, AnimatorConditionMode.IfNot, Chasing)
            })
            {
                back.hasExitTime = true;
                back.exitTime = 1;
            }
        }


        // 이름이 같은 애니메이션 상태 검색
        private static AnimatorState Find(AnimatorController controller, string name)
        {
            return controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
        }


        // 컨트롤러 매개변수 존재 여부
        private static bool HasParameter(AnimatorController controller, string name)
        {
            return controller.parameters.Any(p => p.name == name);
        }


        // 픽셀 프레임이 섞이지 않도록 즉시 전환
        private static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0;
            transition.AddCondition(mode, 0, parameter);
            return transition;
        }
    }
}
