using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Lumera.ZRay.Samples.OrbitSalvage.Tests
{
    public sealed partial class OrbitSalvagePlayModeTests
    {
        private const string CATEGORY_PREF_KEY = "Lumera.ZRay.MenuCategory.v1";
        private const string CHOICE_GROUP = "선택지 시험";
        private const string DEEP_CATEGORY = "깊은 분류/1/2/3/4/5/6/7/8/9/10/11/12/13/14/15/16/17/18/19/20/21/22/23/24/25/26/27/28/29/30/31/32/33/34/35/36/37/38/39/40";
        private const string DEEPEST_TITLE = "40";
        private const string SLOT_GROUP = "칸 시험";
        private const int FOCUS_FRAMES = 6;

        private enum ETestPace
        {
            Slow,
            Normal,
            Fast
        }

        private sealed class ChoiceCheats
        {
            [CheatProperty("choice.pace", Category = CHOICE_GROUP, Name = "빠르기")]
            public ETestPace Pace { get; set; }

            public int AppliedCount { get; private set; }

            [Cheat("choice.pace.set", Category = CHOICE_GROUP, Name = "빠르기 정하기")]
            public void SetPace(ETestPace pace = ETestPace.Fast)
            {
                Pace = pace;
                AppliedCount++;
            }
        }

        private sealed class SlotSuggestions : ISuggestionProvider
        {
            public void AddCandidates(SuggestionContext context, List<CandidateValue> output)
            {
                output.Add(new CandidateValue("11", "첫째 칸"));
                output.Add(new CandidateValue("12", "둘째 칸"));
            }
        }

        private sealed class SlotCheats
        {
            public int Slot { get; private set; }

            [Cheat("slot.pick", Category = SLOT_GROUP, Name = "칸 고르기")]
            public void Pick([Suggest(typeof(SlotSuggestions))] int slot)
            {
                Slot = slot;
            }
        }

        private sealed class DeepCheats
        {
            [CheatProperty("deep.flag", Category = DEEP_CATEGORY, Name = "깊은 곳")]
            public bool IsDeep { get; set; }
        }

        [UnityTest]
        public IEnumerator ArrowKeysMoveBetweenCategoriesAndCheats()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            Assert.That(Press(search, KeyCode.UpArrow), Is.True);
            Assert.That(_host.MenuState.Category, Is.EqualTo(CheatMenuModel.ALL_KEY), "맨 위 분류에서 ↑는 머문다.");
            Press(search, KeyCode.DownArrow);
            Assert.That(_host.MenuState.Category, Is.EqualTo(CheatMenuModel.FAVORITES_KEY), "↓는 다음 분류를 고른다.");

            MoveToCategory(search, SAMPLE_GROUP);
            Assert.That(CountActiveRows(canvas), Is.EqualTo(SAMPLE_CHEAT_COUNT), "분류를 옮기면 목록이 바로 그 분류로 바뀐다.");
            Assert.That(FindCategoryBackground(canvas, SAMPLE_GROUP).color == ZRayTheme.ROW_SELECTED, Is.True, "커서가 있는 분류 줄은 밝게 보인다.");
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null, "분류에 있는 동안 목록에는 고른 줄이 없다.");

            Press(search, KeyCode.RightArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.freeze"), "→는 묶음 제목을 건너뛰고 첫 치트로 들어간다.");
            Assert.That(FindCategoryBackground(canvas, SAMPLE_GROUP).color == ZRayTheme.ROW_HOVER, Is.True, "목록에 있는 동안 분류 줄은 흐리게 남는다.");
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.restart"));
            Assert.That(_host.MenuState.Category, Is.EqualTo(SAMPLE_GROUP), "목록에서의 ↑↓는 분류를 바꾸지 않는다.");

            Press(search, KeyCode.LeftArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null, "←는 분류로 돌아간다.");
            Press(search, KeyCode.RightArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.restart"), "분류를 바꾸지 않고 다시 들어오면 있던 줄로 돌아온다.");

            Press(search, KeyCode.UpArrow);
            Press(search, KeyCode.UpArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null);
            Assert.That(FindHeaderBackground(canvas, SAMPLE_GROUP).color == ZRayTheme.ROW_SELECTED, Is.True, "묶음 제목에도 설 수 있다.");
            Press(search, KeyCode.Return);
            Assert.That(_host.MenuState.IsCollapsed(SAMPLE_GROUP), Is.True, "묶음 제목에서 Enter는 묶음을 접는다.");
            Assert.That(CountActiveRows(canvas), Is.Zero);
            Assert.That(FindHeaderBackground(canvas, SAMPLE_GROUP).color == ZRayTheme.ROW_SELECTED, Is.True, "접어도 커서는 묶음 제목에 남는다.");
            Press(search, KeyCode.RightArrow);
            Assert.That(_host.MenuState.IsCollapsed(SAMPLE_GROUP), Is.False, "접힌 묶음 제목에서 →는 편다.");
            Assert.That(CountActiveRows(canvas), Is.EqualTo(SAMPLE_CHEAT_COUNT));
            Press(search, KeyCode.RightArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.freeze"), "펴진 묶음 제목에서 →는 그 묶음의 첫 줄로 간다.");

            canvas.HandleEscape();
            Assert.That(canvas.Current, Is.EqualTo(EDebuggerOverlay.None), "목록에 커서가 있어도 Esc는 지금처럼 메뉴를 닫는다.");
            canvas.Show(EDebuggerOverlay.Menu);
            yield return null;
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null, "메뉴를 다시 열면 분류에서 시작한다.");
            Assert.That(_host.MenuState.Category, Is.EqualTo(SAMPLE_GROUP), "고른 분류는 남아 있다.");
        }

        [UnityTest]
        public IEnumerator EnterUsesTheCheatUnderTheCursorAndRightOnlyOpensIt()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            Press(search, KeyCode.RightArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.freeze"));
            Press(search, KeyCode.RightArrow);
            Assert.That(_game.IsTimerFrozen, Is.False, "→는 값을 바꾸지 않는다.");
            Press(search, KeyCode.Return);
            Assert.That(_game.IsTimerFrozen, Is.True, "토글 줄에서 Enter는 값을 뒤집는다.");

            Execute("salvage.restart");
            float initialSeconds = _game.RemainingSeconds;
            Execute("salvage.time.add 7");
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.restart"));
            Press(search, KeyCode.RightArrow);
            Assert.That(_game.RemainingSeconds, Is.EqualTo(initialSeconds + 7.0f).Within(0.001f), "→는 치트를 실행하지 않는다.");
            Press(search, KeyCode.KeypadEnter);
            Assert.That(_game.RemainingSeconds, Is.EqualTo(initialSeconds).Within(0.001f), "인자가 없는 치트에서 Enter는 바로 실행한다.");

            Press(search, KeyCode.DownArrow);
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.time.add"));
            Press(search, KeyCode.Return);
            yield return WaitFrames(FOCUS_FRAMES);
            CheatRowView row = FindCursorRowOrNull(canvas);
            Assert.That(row, Is.Not.Null, "입력칸을 열어도 커서는 그 줄에 남는다.");
            Assert.That(row.Definition.Id, Is.EqualTo("salvage.time.add"));
            KeyFilteredInputField argument = row.GetComponentInChildren<KeyFilteredInputField>();
            Assert.That(argument, Is.Not.Null, "인자가 있는 치트에서 Enter는 입력칸을 연다.");
            Assert.That(_game.RemainingSeconds, Is.EqualTo(initialSeconds).Within(0.001f), "입력칸을 여는 Enter는 치트를 실행하지 않는다.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(argument.gameObject), "연 입력칸이 키를 받는다.");

            argument.text = "9";
            Press(argument, KeyCode.Return);
            Assert.That(_game.RemainingSeconds, Is.EqualTo(initialSeconds + 9.0f).Within(0.001f), "입력칸의 Enter는 적은 값으로 실행한다.");

            canvas.HandleEscape();
            yield return WaitFrames(FOCUS_FRAMES);
            Assert.That(canvas.Current, Is.EqualTo(EDebuggerOverlay.Menu), "입력칸에서의 Esc는 메뉴를 닫지 않는다.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(search.gameObject), "Esc로 입력칸에서 나오면 검색칸이 다시 키를 받는다.");
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.time.add"), "Esc로 나와도 커서는 그 줄에 남는다.");

            Press(search, KeyCode.Return);
            yield return WaitFrames(FOCUS_FRAMES);
            row = FindCursorRowOrNull(canvas);
            Assert.That(row.transform.Find("Editor").gameObject.activeSelf, Is.True, "이미 편 줄에서 Enter는 입력칸을 접지 않는다.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(row.GetComponentInChildren<KeyFilteredInputField>().gameObject), "이미 편 줄에서 Enter는 입력칸으로 다시 들어간다.");

            canvas.HandleEscape();
            yield return WaitFrames(FOCUS_FRAMES);
            Press(search, KeyCode.LeftArrow);
            row = FindCursorRowOrNull(canvas);
            Assert.That(row, Is.Not.Null, "입력칸을 접어도 커서는 그 줄에 남는다.");
            Assert.That(row.transform.Find("Editor").gameObject.activeSelf, Is.False, "입력칸을 편 줄에서 ←는 먼저 입력칸을 접는다.");
            Press(search, KeyCode.LeftArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null, "그다음 ←는 분류로 돌아간다.");
        }

        [UnityTest]
        public IEnumerator NumberFieldStepsWithArrowKeysAndAppliesOnEnter()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            Press(search, KeyCode.RightArrow);
            Press(search, KeyCode.DownArrow);
            Press(search, KeyCode.DownArrow);
            CheatRowView row = FindCursorRowOrNull(canvas);
            Assert.That(row.Definition.Id, Is.EqualTo("salvage.speed"));
            Press(search, KeyCode.RightArrow);
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField field = row.GetComponentInChildren<KeyFilteredInputField>();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(field.gameObject), "값을 적는 줄에서 →는 입력칸을 연다.");
            Assert.That(field.text, Is.EqualTo("3.5"));

            Assert.That(Press(field, KeyCode.UpArrow), Is.True);
            Assert.That(field.text, Is.EqualTo("4"), "숫자칸의 ↑는 Step만큼 올린다.");
            Assert.That(_game.Speed, Is.EqualTo(3.5f), "↑↓는 글자만 바꾼다.");
            Press(field, KeyCode.Return);
            Assert.That(_game.Speed, Is.EqualTo(4.0f), "Enter를 눌러야 적용한다.");
            Press(field, KeyCode.DownArrow);
            Press(field, KeyCode.DownArrow);
            Assert.That(field.text, Is.EqualTo("3"), "숫자칸의 ↓는 Step만큼 내린다.");
            Assert.That(_game.Speed, Is.EqualTo(4.0f));

            canvas.HandleEscape();
            yield return WaitFrames(FOCUS_FRAMES);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(search.gameObject));
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.speed"), "Esc로 나오면 커서는 그 줄에 있다.");
            Assert.That(_game.Speed, Is.EqualTo(4.0f), "적용하지 않고 나오면 값은 그대로다.");
        }

        [UnityTest]
        public IEnumerator NumberFieldKeepsSteppingWhenTheNumberLooksLikeASuggestion()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            Press(search, KeyCode.RightArrow);
            Press(search, KeyCode.DownArrow);
            Press(search, KeyCode.DownArrow);
            CheatRowView row = FindCursorRowOrNull(canvas);
            Assert.That(row.Definition.Id, Is.EqualTo("salvage.speed"));
            Press(search, KeyCode.RightArrow);
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField field = row.GetComponentInChildren<KeyFilteredInputField>();
            SuggestionListView popup = FindMenuPopup(canvas);
            Assert.That(field.text, Is.EqualTo("3.5"));

            Press(field, KeyCode.DownArrow);
            Assert.That(field.text, Is.EqualTo("3"));
            Assert.That(popup.IsVisible, Is.False, "↑↓로 바꾼 숫자에는 제안 목록을 띄우지 않는다.");
            Press(field, KeyCode.DownArrow);
            Assert.That(field.text, Is.EqualTo("2.5"), "내린 값이 현재값의 앞부분과 같아도 ↓는 계속 내린다.");

            field.text = "3";
            Assert.That(popup.IsVisible, Is.True, "글자를 치면 지금처럼 제안 목록이 뜬다.");
            Press(field, KeyCode.DownArrow);
            Assert.That(field.text, Is.EqualTo("3"), "제안 목록이 떠 있는 동안 ↑↓는 목록에서 고른다.");
            Press(field, KeyCode.Return);
            Assert.That(field.text, Is.EqualTo("3.5"), "목록에서 고른 값이 칸에 들어간다.");
        }

        [UnityTest]
        public IEnumerator NumberFieldWithItsOwnSuggestionsOpensThemWithTheDownArrow()
        {
            SlotCheats cheats = new SlotCheats();
            _host.Register(cheats);
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SLOT_GROUP);
            Press(search, KeyCode.RightArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("slot.pick"));
            Press(search, KeyCode.Return);
            yield return WaitFrames(FOCUS_FRAMES);
            CheatRowView row = FindCursorRowOrNull(canvas);
            KeyFilteredInputField field = row.GetComponentInChildren<KeyFilteredInputField>();
            SuggestionListView popup = FindMenuPopup(canvas);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(field.gameObject));

            Press(field, KeyCode.DownArrow);
            Assert.That(popup.IsVisible, Is.True, "제안 목록을 가진 숫자칸에서 ↓는 지금처럼 목록을 연다.");
            Assert.That(field.text, Is.Empty, "목록을 여는 ↓는 숫자를 바꾸지 않는다.");
            Press(field, KeyCode.DownArrow);
            Press(field, KeyCode.Return);
            Assert.That(field.text, Is.EqualTo("11"), "목록에서 고른 값이 칸에 들어간다.");
            Press(field, KeyCode.Return);
            Assert.That(cheats.Slot, Is.EqualTo(11));
        }

        [UnityTest]
        public IEnumerator EnterStepsThroughTheChoicesOfTheCursorRow()
        {
            ChoiceCheats cheats = new ChoiceCheats();
            _host.Register(cheats);
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, CHOICE_GROUP);
            Press(search, KeyCode.RightArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("choice.pace"));
            Press(search, KeyCode.RightArrow);
            Assert.That(cheats.Pace, Is.EqualTo(ETestPace.Slow), "→는 선택지를 바꾸지 않는다.");
            Press(search, KeyCode.Return);
            Assert.That(cheats.Pace, Is.EqualTo(ETestPace.Normal), "선택지 줄에서 Enter는 다음 값을 고른다.");
            Press(search, KeyCode.Return);
            Press(search, KeyCode.Return);
            Assert.That(cheats.Pace, Is.EqualTo(ETestPace.Slow), "마지막 값 다음은 첫 값이다.");
        }

        [UnityTest]
        public IEnumerator EnterOnACheatWithNothingToTypeStopsAtItsExecuteButton()
        {
            ChoiceCheats cheats = new ChoiceCheats();
            _host.Register(cheats);
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, CHOICE_GROUP);
            Press(search, KeyCode.RightArrow);
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("choice.pace.set"));
            Press(search, KeyCode.Return);
            yield return WaitFrames(FOCUS_FRAMES);
            CheatRowView row = FindCursorRowOrNull(canvas);
            Assert.That(row, Is.Not.Null);
            Assert.That(row.transform.Find("Editor/Execute").GetComponent<Image>().color == ZRayTheme.RUN_FOCUS, Is.True, "적을 칸이 없는 치트에서 Enter는 실행 버튼에 선다.");
            Assert.That(cheats.AppliedCount, Is.Zero, "실행 버튼에 서는 것만으로는 실행하지 않는다.");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
            yield return null;
            yield return null;
            Assert.That(cheats.AppliedCount, Is.EqualTo(1), "실행 버튼에서 Space는 치트를 실행한다.");
            Assert.That(cheats.Pace, Is.EqualTo(ETestPace.Fast));
        }

        [UnityTest]
        public IEnumerator CheatWithNothingToTypeOpenedByMouseLeavesTheKeyboardToTheSearchField()
        {
            ChoiceCheats cheats = new ChoiceCheats();
            _host.Register(cheats);
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, CHOICE_GROUP);
            yield return null;

            FindRow(canvas, "choice.pace.set").transform.Find("Main/Run").GetComponent<Button>().onClick.Invoke();
            yield return WaitFrames(FOCUS_FRAMES);
            CheatRowView row = FindRow(canvas, "choice.pace.set");
            Image execute = row.transform.Find("Editor/Execute").GetComponent<Image>();
            Assert.That(row.transform.Find("Editor").gameObject.activeSelf, Is.True, "입력 버튼을 누르면 지금처럼 인자 칸이 펴진다.");
            Assert.That(execute.color == ZRayTheme.RUN_FOCUS, Is.False, "마우스로 편 치트는 실행 버튼에 서지 않는다.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(search.gameObject), "마우스로 편 뒤에도 검색칸이 키를 받는다.");
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("choice.pace.set"));

            Press(search, KeyCode.Return);
            yield return WaitFrames(FOCUS_FRAMES);
            Assert.That(execute.color == ZRayTheme.RUN_FOCUS, Is.True, "그 줄에서 Enter를 누르면 실행 버튼에 선다.");
            Assert.That(cheats.AppliedCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SearchKeepsCaretKeysAndMovesThroughResults()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            Assert.That(Press(search, KeyCode.RightArrow), Is.True, "검색어가 없으면 ←→는 메뉴를 움직인다.");

            search.text = "salvage";
            Assert.That(CountActiveRows(canvas), Is.EqualTo(SAMPLE_CHEAT_COUNT));
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null, "검색을 시작하면 고른 줄 없이 시작한다.");
            Assert.That(Press(search, KeyCode.LeftArrow), Is.False, "검색어가 있으면 ←→는 검색칸의 글자 커서를 움직인다.");
            Assert.That(Press(search, KeyCode.RightArrow), Is.False);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null);

            Press(search, KeyCode.DownArrow);
            string first = FindCursorCheatIdOrNull(canvas);
            Assert.That(first, Is.Not.Null, "↓는 첫 결과에 선다.");
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Not.Null.And.Not.EqualTo(first), "↓는 다음 결과로 간다.");

            search.text = "freeze";
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null, "검색어가 바뀌면 고른 줄을 잊는다.");
            Press(search, KeyCode.Return);
            Assert.That(_game.IsTimerFrozen, Is.True, "고른 줄 없이 Enter를 누르면 첫 결과를 쓴다.");
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.freeze"));

            search.text = "";
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.Null, "검색을 지우면 분류로 돌아온다.");
            Assert.That(Press(search, KeyCode.LeftArrow), Is.True);
        }

        [UnityTest]
        public IEnumerator KeyboardFocusReturnsToTheSearchFieldUnlessSomethingElseHoldsIt()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            EventSystem eventSystem = EventSystem.current;
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(search.gameObject), "메뉴를 열면 검색칸이 키를 받는다.");

            eventSystem.SetSelectedGameObject(null);
            yield return WaitFrames(FOCUS_FRAMES);
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(search.gameObject), "마우스로 다른 곳을 눌러 선택이 풀려도 검색칸이 키를 다시 받는다.");
            Assert.That(search.isFocused, Is.True);

            MoveToCategory(search, SAMPLE_GROUP);
            Press(search, KeyCode.RightArrow);
            Press(search, KeyCode.DownArrow);
            Press(search, KeyCode.DownArrow);
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.time.add"));
            Press(search, KeyCode.Return);
            yield return WaitFrames(FOCUS_FRAMES);
            CheatRowView row = FindCursorRowOrNull(canvas);
            KeyFilteredInputField argument = row.GetComponentInChildren<KeyFilteredInputField>();
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(argument.gameObject), "입력칸을 쓰는 동안에는 검색칸이 키를 가져가지 않는다.");

            Press(argument, KeyCode.Tab);
            yield return WaitFrames(FOCUS_FRAMES);
            Assert.That(row.transform.Find("Editor/Execute").GetComponent<Image>().color == ZRayTheme.RUN_FOCUS, Is.True, "마지막 입력칸에서 Tab을 누르면 실행 버튼에 선다.");
            Assert.That(eventSystem.currentSelectedGameObject, Is.Null, "실행 버튼에 서 있는 동안에도 검색칸이 키를 가져가지 않는다.");
        }

        [UnityTest]
        public IEnumerator SearchFieldTakesTheKeyboardBackWhenTheFieldInUseDisappears()
        {
            Execute("salvage.speed 3.5");
            Execute("salvage.freeze false");
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, CheatMenuModel.RECENT_KEY);
            Press(search, KeyCode.RightArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.freeze"));
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.speed"));
            Press(search, KeyCode.RightArrow);
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField field = FindCursorRowOrNull(canvas).GetComponentInChildren<KeyFilteredInputField>();
            EventSystem eventSystem = EventSystem.current;
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(field.gameObject));

            Press(field, KeyCode.Return);
            yield return WaitFrames(FOCUS_FRAMES);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.speed"), "쓴 치트가 맨 위로 올라가도 커서는 그 치트를 따라간다.");
            Assert.That(field.gameObject.activeInHierarchy, Is.False, "쓰던 입력칸이 있던 줄에는 이제 입력칸이 없는 치트가 온다.");
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(search.gameObject), "쓰던 입력칸이 사라지면 검색칸이 키를 다시 받는다.");
            Assert.That(search.isFocused, Is.True);
        }

        [UnityTest]
        public IEnumerator FieldOpenedWithAQuickMouseClickKeepsTheKeyboard()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                ZRayCanvas canvas = OpenMenu();
                yield return WaitFrames(FOCUS_FRAMES);
                KeyFilteredInputField search = FindSearch(canvas);
                MoveToCategory(search, SAMPLE_GROUP);
                yield return null;
                EventSystem eventSystem = EventSystem.current;

                CheatRowView speed = FindRow(canvas, "salvage.speed");
                yield return ClickQuickly(mouse, FindPoint((RectTransform)speed.transform, 0.3f));
                yield return WaitFrames(FOCUS_FRAMES);
                KeyFilteredInputField value = speed.GetComponentInChildren<KeyFilteredInputField>();
                Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(value.gameObject), "마우스로 누른 값 줄의 입력칸이 키를 받고, 검색칸이 도로 가져가지 않는다.");
                Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.speed"), "마우스로 누른 줄로 커서가 따라온다.");

                CheatRowView add = FindRow(canvas, "salvage.time.add");
                yield return ClickQuickly(mouse, FindPoint((RectTransform)add.transform.Find("Main/Run"), 0.5f));
                yield return WaitFrames(FOCUS_FRAMES);
                KeyFilteredInputField argument = add.GetComponentInChildren<KeyFilteredInputField>();
                Assert.That(argument, Is.Not.Null, "입력 버튼을 누르면 인자 입력칸이 열린다.");
                Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(argument.gameObject), "입력 버튼으로 연 인자 입력칸도 검색칸에 키를 뺏기지 않는다.");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator ClickedRowBecomesTheCursor()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            Execute("salvage.freeze true");
            Execute("salvage.time.add 7");
            float seconds = _game.RemainingSeconds;

            FindRow(canvas, "salvage.restart").transform.Find("Main/Run").GetComponent<Button>().onClick.Invoke();
            Assert.That(_game.RemainingSeconds, Is.LessThan(seconds), "실행 버튼은 지금처럼 치트를 실행한다.");
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.restart"), "마우스로 누른 줄로 커서가 따라온다.");
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.speed"), "키보드는 누른 줄에서 이어서 움직인다.");

            FindHeaderLabel(canvas, SAMPLE_GROUP).GetComponentInParent<Button>().onClick.Invoke();
            Assert.That(_host.MenuState.IsCollapsed(SAMPLE_GROUP), Is.True);
            Assert.That(FindHeaderBackground(canvas, SAMPLE_GROUP).color == ZRayTheme.ROW_SELECTED, Is.True, "마우스로 누른 묶음 제목으로 커서가 따라온다.");
            Press(search, KeyCode.RightArrow);
            Assert.That(_host.MenuState.IsCollapsed(SAMPLE_GROUP), Is.False);
        }

        [UnityTest]
        public IEnumerator ValueChangedWithTheMouseBecomesTheCursor()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            Press(search, KeyCode.RightArrow);
            Press(search, KeyCode.DownArrow);
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.restart"));

            FindRow(canvas, "salvage.freeze").transform.Find("Main/Value/Switch").GetComponent<Button>().onClick.Invoke();
            Assert.That(_game.IsTimerFrozen, Is.True, "줄 안의 스위치는 지금처럼 값을 뒤집는다.");
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.freeze"), "줄 안의 스위치로 값을 바꿔도 커서가 그 줄로 따라온다.");
            Press(search, KeyCode.Return);
            Assert.That(_game.IsTimerFrozen, Is.False, "이어서 누른 Enter는 방금 만진 줄에 듣는다.");
        }

        [UnityTest]
        public IEnumerator CategoryChosenWithKeysIsSavedWhenIdleAndWhenTheMenuCloses()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            float deadline = Time.realtimeSinceStartup + 5.0f;
            while (Time.realtimeSinceStartup < deadline && ReadSavedCategory() != SAMPLE_GROUP)
            {
                yield return null;
            }

            Assert.That(ReadSavedCategory(), Is.EqualTo(SAMPLE_GROUP), "키로 고른 분류는 잠시 뒤 저장된다.");

            Press(search, KeyCode.UpArrow);
            string chosen = _host.MenuState.Category;
            Assert.That(chosen, Is.Not.EqualTo(SAMPLE_GROUP));
            canvas.Show(EDebuggerOverlay.None);
            Assert.That(ReadSavedCategory(), Is.EqualTo(chosen), "저장을 기다리는 중에 메뉴를 닫으면 바로 저장한다.");
        }

        [UnityTest]
        public IEnumerator CategoryChosenWithKeysIsSavedWhenTheMenuTurnsOffBeforeTheSave()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            Assert.That(ReadSavedCategory(), Is.Not.EqualTo(SAMPLE_GROUP), "키로 고른 분류는 누를 때마다 저장하지 않는다.");

            GameObject menu = canvas.GetComponentInChildren<CheatMenuView>().gameObject;
            menu.SetActive(false);
            Assert.That(ReadSavedCategory(), Is.EqualTo(SAMPLE_GROUP), "저장을 기다리는 중에 메뉴가 닫히지 않고 꺼져도 바로 저장한다.");
            menu.SetActive(true);
        }

        [UnityTest]
        public IEnumerator SpacesAloneInTheSearchFieldLeaveTheArrowKeysToTheMenu()
        {
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, SAMPLE_GROUP);
            search.text = " ";
            Assert.That(Press(search, KeyCode.RightArrow), Is.True, "빈칸만 적힌 검색칸은 검색 중이 아니라서 ←→가 메뉴를 움직인다.");
            Assert.That(FindCursorCheatIdOrNull(canvas), Is.EqualTo("salvage.freeze"));
        }

        [UnityTest]
        public IEnumerator CategoryListScrollsToKeepTheCursorInView()
        {
            _host.Register(new DeepCheats());
            ZRayCanvas canvas = OpenMenu();
            yield return WaitFrames(FOCUS_FRAMES);
            KeyFilteredInputField search = FindSearch(canvas);
            MoveToCategory(search, DEEP_CATEGORY);
            yield return null;
            RectTransform row = FindCategoryBackground(canvas, DEEPEST_TITLE).rectTransform;
            ScrollRect scroll = row.GetComponentInParent<ScrollRect>();
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height), "분류가 한 화면을 넘어야 이 검사가 뜻이 있다.");
            Assert.That(IsInsideViewport(scroll, row), Is.True, "↓로 화면 밖의 분류까지 내려가면 분류 목록이 따라 내려간다.");

            canvas.Show(EDebuggerOverlay.None);
            scroll.content.anchoredPosition = Vector2.zero;
            canvas.Show(EDebuggerOverlay.Menu);
            yield return null;
            row = FindCategoryBackground(canvas, DEEPEST_TITLE).rectTransform;
            Assert.That(IsInsideViewport(scroll, row), Is.True, "메뉴를 열면 고른 분류가 보이는 곳에서 시작한다.");
        }

        private ZRayCanvas OpenMenu()
        {
            ZRayCanvas canvas = _host.GetComponentInChildren<ZRayCanvas>();
            canvas.Show(EDebuggerOverlay.Menu);
            return canvas;
        }

        private void MoveToCategory(KeyFilteredInputField search, string category)
        {
            for (int press = 0; press < 64 && _host.MenuState.Category != category; press++)
            {
                Press(search, KeyCode.DownArrow);
            }

            Assert.That(_host.MenuState.Category, Is.EqualTo(category), "↓로 분류를 차례로 지나갈 수 있어야 한다.");
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                yield return null;
            }
        }

        private static bool Press(KeyFilteredInputField field, KeyCode key)
        {
            Assert.That(field.isFocused, Is.True, $"키를 받을 칸({field.name})이 포커스를 갖고 있어야 한다.");
            return field.KeyFilterOrNull(new Event { type = EventType.KeyDown, keyCode = key });
        }

        private static IEnumerator ClickQuickly(Mouse mouse, Vector2 point)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left, true));
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Null, "누르는 순간 선택이 풀려야 실제 클릭과 같은 흐름이다.");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return null;
        }

        private static Vector2 FindPoint(RectTransform rect, float across)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return new Vector2(Mathf.Lerp(corners[1].x, corners[2].x, across), (corners[0].y + corners[1].y) * 0.5f);
        }

        private static bool IsInsideViewport(ScrollRect scroll, RectTransform row)
        {
            Vector3[] rowCorners = new Vector3[4];
            Vector3[] viewCorners = new Vector3[4];
            row.GetWorldCorners(rowCorners);
            scroll.viewport.GetWorldCorners(viewCorners);
            return rowCorners[0].y >= viewCorners[0].y - 0.5f && rowCorners[1].y <= viewCorners[1].y + 0.5f;
        }

        private static string ReadSavedCategory()
        {
            return Uri.UnescapeDataString(PlayerPrefs.GetString(CATEGORY_PREF_KEY, ""));
        }

        private static KeyFilteredInputField FindSearch(ZRayCanvas canvas)
        {
            foreach (KeyFilteredInputField field in canvas.GetComponentsInChildren<KeyFilteredInputField>())
            {
                if (field.name == "Search")
                {
                    return field;
                }
            }

            throw new AssertionException("치트 메뉴에서 검색칸을 찾지 못했다.");
        }

        private static SuggestionListView FindMenuPopup(ZRayCanvas canvas)
        {
            SuggestionListView popupOrNull = canvas.GetComponentInChildren<CheatMenuView>().GetComponentInChildren<SuggestionListView>(true);
            if (popupOrNull == null)
            {
                throw new AssertionException("치트 메뉴에서 제안 목록을 찾지 못했다.");
            }

            return popupOrNull;
        }

        private static CheatRowView FindRow(ZRayCanvas canvas, string id)
        {
            foreach (CheatRowView row in canvas.GetComponentsInChildren<CheatRowView>())
            {
                if (row.Definition.Id == id)
                {
                    return row;
                }
            }

            throw new AssertionException($"치트 메뉴에서 {id} 줄을 찾지 못했다.");
        }

        private static CheatRowView FindCursorRowOrNull(ZRayCanvas canvas)
        {
            foreach (CheatRowView row in canvas.GetComponentsInChildren<CheatRowView>())
            {
                if (row.transform.Find("Background").GetComponent<Image>().color == ZRayTheme.ROW_SELECTED)
                {
                    return row;
                }
            }

            return null;
        }

        private static string FindCursorCheatIdOrNull(ZRayCanvas canvas)
        {
            CheatRowView rowOrNull = FindCursorRowOrNull(canvas);
            return rowOrNull == null ? null : rowOrNull.Definition.Id;
        }

        private static Image FindHeaderBackground(ZRayCanvas canvas, string title)
        {
            return FindHeaderLabel(canvas, title).GetComponentInParent<GroupHeaderView>().GetComponent<Image>();
        }

        private static Image FindCategoryBackground(ZRayCanvas canvas, string title)
        {
            foreach (CategoryRowView row in canvas.GetComponentsInChildren<CategoryRowView>())
            {
                if (row.transform.Find("Label").GetComponent<TextMeshProUGUI>().text == title)
                {
                    return row.GetComponent<Image>();
                }
            }

            throw new AssertionException($"치트 메뉴에서 분류 {title}을 찾지 못했다.");
        }
    }
}
