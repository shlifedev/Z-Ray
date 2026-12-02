using System;
using System.Collections;
using Lumera.ZRay.Editor;
using Lumera.ZRay.Samples.OrbitSalvage.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Lumera.ZRay.Samples.OrbitSalvage.Tests
{
    public sealed class ZRayWindowEditorPageTests
    {
        private const string PAGE_TITLE = "구조 도우미";
        private const double WAIT_SECONDS = 20.0;
        private static readonly string[] PREF_KEYS =
        {
            "Lumera.ZRay.MenuCategory.v1", "Lumera.ZRay.CollapsedGroups.v1", "Lumera.ZRay.CollapsedCategories.v1"
        };
        private static readonly string[] BUILT_IN_TITLES = { "전체", "즐겨찾기", "최근 사용", "프로퍼티" };

        private const string ACTIVE_KEY = "Lumera.ZRay.Tests.Active";
        private const string OPTIONS_ENABLED_KEY = "Lumera.ZRay.Tests.OptionsEnabled";
        private const string OPTIONS_KEY = "Lumera.ZRay.Tests.Options";
        private const string SCENE_KEY = "Lumera.ZRay.Tests.Scene";
        private const string SAVED_PREF_PREFIX = "Lumera.ZRay.Tests.Pref.";

        // 도메인 리로드를 넘는 테스트는 리로드 뒤에 SetUp이 다시 불리고 인스턴스 필드가 사라진다.
        // 되돌릴 값은 SessionState에 두고, 이미 저장했으면 SetUp을 건너뛴다.
        [SetUp]
        public void SetUp()
        {
            if (SessionState.GetBool(ACTIVE_KEY, false))
            {
                return;
            }

            SessionState.SetBool(ACTIVE_KEY, true);
            foreach (string key in PREF_KEYS)
            {
                SessionState.SetString(SAVED_PREF_PREFIX + key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : "");
                PlayerPrefs.DeleteKey(key);
            }

            SessionState.SetBool(OPTIONS_ENABLED_KEY, EditorSettings.enterPlayModeOptionsEnabled);
            SessionState.SetInt(OPTIONS_KEY, (int)EditorSettings.enterPlayModeOptions);
            SessionState.SetString(SCENE_KEY, EditorSceneManager.GetActiveScene().path);
            CloseWindows();
        }

        [TearDown]
        public void TearDown()
        {
            CloseWindows();
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }

            EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(OPTIONS_ENABLED_KEY, false);
            EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt(OPTIONS_KEY, 0);
            foreach (string key in PREF_KEYS)
            {
                string savedOrNull = SessionState.GetString(SAVED_PREF_PREFIX + key, "");
                PlayerPrefs.DeleteKey(key);
                if (!string.IsNullOrEmpty(savedOrNull))
                {
                    PlayerPrefs.SetString(key, savedOrNull);
                }
            }

            PlayerPrefs.Save();
            string scenePath = SessionState.GetString(SCENE_KEY, "");
            SessionState.SetBool(ACTIVE_KEY, false);
            if (EditorApplication.isPlaying)
            {
                return;
            }

            if (scenePath.Length > 0)
            {
                EditorSceneManager.OpenScene(scenePath);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void EditMode_ShowsEditorPageWithMarkAndHidesBuiltInRows()
        {
            ZRayWindow window = OpenWindow();
            VisualElement root = window.rootVisualElement;
            Assert.AreEqual(DisplayStyle.None, root.Q(className: "idle").resolvedStyle.display, "대기 카드가 숨는다.");
            VisualElement row = FindRowOrNull(root, PAGE_TITLE);
            Assert.IsNotNull(row, "샘플 에디터 화면 줄이 있다.");
            Label mark = row.Q<Label>(className: "category-editor");
            Assert.IsNotNull(mark, "화면 줄에 E 표시가 있다.");
            Assert.AreEqual("E", mark.text);
            foreach (string title in BUILT_IN_TITLES)
            {
                Assert.IsNull(FindRowOrNull(root, title), $"편집 모드에서는 '{title}' 줄이 없다.");
            }
        }

        [Test]
        public void EditMode_SelectingRowShowsEditModeView()
        {
            ZRayWindow window = OpenWindow();
            VisualElement root = window.rootVisualElement;
            Click(FindRowOrNull(root, PAGE_TITLE));
            Assert.IsTrue(HasText(root, OrbitSalvageEditorPage.EDIT_MODE_TEXT), "편집 모드용 안내가 보인다.");
            Assert.IsFalse(HasText(root, OrbitSalvageEditorPage.RESTART_BUTTON_TEXT), "플레이 중 조작은 보이지 않는다.");
        }

        [UnityTest]
        public IEnumerator PlayMode_RebuildsViewWithoutDomainReload()
        {
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            yield return RunPlayCycle();
        }

        [UnityTest]
        public IEnumerator PlayMode_RebuildsViewWithDomainReload()
        {
            EditorSettings.enterPlayModeOptionsEnabled = false;
            EditorSceneManager.OpenScene(OrbitSalvageEditorPage.SCENE_PATH);
            ZRayWindow window = OpenWindow();
            Click(FindRowOrNull(window.rootVisualElement, PAGE_TITLE));
            Assert.IsTrue(HasText(window.rootVisualElement, OrbitSalvageEditorPage.EDIT_MODE_TEXT));

            yield return new EnterPlayMode(true);
            yield return WaitUntil(static () => HasText(EditorWindow.GetWindow<ZRayWindow>().rootVisualElement, OrbitSalvageEditorPage.RESTART_BUTTON_TEXT), "도메인 리로드 뒤에도 플레이 중 내용으로 뷰가 다시 만들어진다.");

            yield return new ExitPlayMode();
            yield return WaitUntil(static () => HasText(EditorWindow.GetWindow<ZRayWindow>().rootVisualElement, OrbitSalvageEditorPage.EDIT_MODE_TEXT), "도메인 리로드 뒤에도 편집 모드용 뷰로 돌아온다.");
        }

        [UnityTest]
        public IEnumerator PlayMode_RebuildsViewWhenSceneHasNoHost()
        {
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ZRayWindow window = OpenWindow();
            VisualElement root = window.rootVisualElement;
            Click(FindRowOrNull(root, PAGE_TITLE));
            TextElement editView = FindTextOrNull(root, OrbitSalvageEditorPage.EDIT_MODE_TEXT);
            Assert.IsNotNull(editView);

            EditorApplication.EnterPlaymode();
            yield return WaitUntil(() => EditorApplication.isPlaying, "플레이에 들어간다.");
            yield return WaitUntil(() => editView.panel == null && HasText(root, OrbitSalvageEditorPage.EDIT_MODE_TEXT), "씬에 호스트가 없어도 플레이에 들어가면 뷰를 새로 만든다.");
            Assert.IsNull(FindRowOrNull(root, BUILT_IN_TITLES[0]), "호스트가 없으면 플레이 중에도 치트 줄이 없다.");
            TextElement playView = FindTextOrNull(root, OrbitSalvageEditorPage.EDIT_MODE_TEXT);

            EditorApplication.ExitPlaymode();
            yield return WaitUntil(() => !EditorApplication.isPlaying, "플레이를 나온다.");
            yield return WaitUntil(() => playView.panel == null && HasText(root, OrbitSalvageEditorPage.EDIT_MODE_TEXT), "씬에 호스트가 없어도 플레이를 나오면 뷰를 새로 만든다.");
        }

        // 이 Unity 버전의 test runner에서 EnterPlayMode와 ExitPlayMode는 도메인 리로드를 끈 설정에서 플레이에 들어가지 못해 EditorApplication API를 직접 부른다.
        private static IEnumerator RunPlayCycle()
        {
            EditorSceneManager.OpenScene(OrbitSalvageEditorPage.SCENE_PATH);
            ZRayWindow window = OpenWindow();
            Click(FindRowOrNull(window.rootVisualElement, PAGE_TITLE));
            Assert.IsTrue(HasText(window.rootVisualElement, OrbitSalvageEditorPage.EDIT_MODE_TEXT));

            EditorApplication.EnterPlaymode();
            yield return WaitUntil(() => EditorApplication.isPlaying, "플레이에 들어간다.");
            window = EditorWindow.GetWindow<ZRayWindow>();
            yield return WaitUntil(() => HasText(window.rootVisualElement, OrbitSalvageEditorPage.RESTART_BUTTON_TEXT), "플레이 중 내용으로 뷰가 다시 만들어진다.");
            VisualElement root = window.rootVisualElement;
            Assert.IsFalse(HasText(root, OrbitSalvageEditorPage.EDIT_MODE_TEXT));
            foreach (string title in BUILT_IN_TITLES)
            {
                Assert.IsNotNull(FindRowOrNull(root, title), $"플레이 중에는 '{title}' 줄이 돌아온다.");
            }

            Assert.IsNotNull(FindRowOrNull(root, PAGE_TITLE).Q<Label>(className: "category-editor"), "플레이 중에도 에디터 화면에는 E 표시가 있다.");

            EditorApplication.ExitPlaymode();
            yield return WaitUntil(() => !EditorApplication.isPlaying, "플레이를 나온다.");
            window = EditorWindow.GetWindow<ZRayWindow>();
            yield return WaitUntil(() => HasText(window.rootVisualElement, OrbitSalvageEditorPage.EDIT_MODE_TEXT), "편집 모드용 뷰로 돌아온다.");
            Assert.IsNull(FindRowOrNull(window.rootVisualElement, BUILT_IN_TITLES[0]));
        }

        private static IEnumerator WaitUntil(Func<bool> condition, string message)
        {
            double deadline = EditorApplication.timeSinceStartup + WAIT_SECONDS;
            while (!condition())
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    Assert.Fail($"{WAIT_SECONDS}초 안에 이뤄지지 않았다: {message}");
                }

                yield return null;
            }
        }

        private static ZRayWindow OpenWindow()
        {
            ZRayWindow window = EditorWindow.GetWindow<ZRayWindow>();
            window.Show();
            return window;
        }

        private static void CloseWindows()
        {
            foreach (ZRayWindow window in Resources.FindObjectsOfTypeAll<ZRayWindow>())
            {
                window.Close();
            }
        }

        private static VisualElement FindRowOrNull(VisualElement root, string title)
        {
            foreach (VisualElement row in root.Query(className: "category").ToList())
            {
                Label label = row.Q<Label>(className: "category-title");
                if (label != null && label.text.Contains(title))
                {
                    return row;
                }
            }

            return null;
        }

        private static bool HasText(VisualElement root, string text)
        {
            return FindTextOrNull(root, text) != null;
        }

        private static TextElement FindTextOrNull(VisualElement root, string text)
        {
            foreach (TextElement element in root.Query<TextElement>().ToList())
            {
                if (element.text == text && IsDisplayed(element))
                {
                    return element;
                }
            }

            return null;
        }

        private static bool IsDisplayed(VisualElement element)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }

        private static void Click(VisualElement target)
        {
            Assert.IsNotNull(target);
            using (ClickEvent click = ClickEvent.GetPooled())
            {
                click.target = target;
                target.SendEvent(click);
            }
        }
    }
}
