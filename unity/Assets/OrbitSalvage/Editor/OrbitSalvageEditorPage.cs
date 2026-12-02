using Lumera.ZRay.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.ZRay.Samples.OrbitSalvage.Editor
{
    public sealed class OrbitSalvageEditorPage : ZRayEditorPage
    {
        public const string SCENE_PATH = "Assets/Scenes/OrbitSalvage.unity";
        public const string EDIT_MODE_TEXT = "편집 모드: 샘플 씬을 고르고 플레이를 시작하면 구조선을 조작할 수 있습니다.";
        public const string RESTART_BUTTON_TEXT = "라운드 재시작";

        public OrbitSalvageEditorPage() : base("궤도 구조", "구조 도우미")
        {
        }

        public override VisualElement CreateView(ZRayHost hostOrNull)
        {
            VisualElement root = new VisualElement();
            root.style.paddingLeft = 12.0f;
            root.style.paddingTop = 12.0f;
            return hostOrNull == null ? BuildEditModeView(root) : BuildPlayView(root, hostOrNull);
        }

        private static VisualElement BuildEditModeView(VisualElement root)
        {
            root.Add(new Label(EDIT_MODE_TEXT));
            ObjectField sceneField = new ObjectField("샘플 씬") { objectType = typeof(SceneAsset), allowSceneObjects = false };
            sceneField.SetValueWithoutNotify(AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE_PATH));
            sceneField.RegisterValueChangedCallback(change => Selection.activeObject = change.newValue);
            root.Add(sceneField);
            root.Add(new Button(() => Selection.activeObject = sceneField.value) { text = "프로젝트 창에서 선택" });
            return root;
        }

        private static VisualElement BuildPlayView(VisualElement root, ZRayHost host)
        {
            Label progress = new Label();
            Label result = new Label();
            root.Add(new Label("플레이 중: 호스트에 연결됐습니다."));
            root.Add(progress);
            Button restart = new Button(() => result.text = host.ExecuteFromMenu("salvage.restart").Message) { text = RESTART_BUTTON_TEXT };
            root.Add(restart);
            root.Add(result);
            root.schedule.Execute(() =>
            {
                OrbitSalvageGame game = Object.FindFirstObjectByType<OrbitSalvageGame>();
                progress.text = game == null ? "구조선을 찾지 못했습니다." : $"회수 {game.Collected}/{OrbitSalvageGame.TARGET_COUNT} · 남은 시간 {game.RemainingSeconds:0.0}초";
            }).Every(200);
            return root;
        }
    }
}
