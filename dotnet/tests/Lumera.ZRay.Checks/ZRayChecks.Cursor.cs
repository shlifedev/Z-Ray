using System;
using static Lumera.ZRay.Checks.Checker;

namespace Lumera.ZRay.Checks;

internal static partial class ZRayChecks
{
    private static EMenuKeyResult Press(MenuCursor cursor, EMenuKey key, int count)
    {
        EMenuKeyResult result = EMenuKeyResult.Ignored;
        for (int press = 0; press < count; press++)
        {
            result = cursor.HandleKey(key);
        }

        return result;
    }

    private static void CheckCursorCategories()
    {
        Fixture fixture = new Fixture();
        CheatMenuState state = new CheatMenuState();
        CheatMenuModel model = new CheatMenuModel(fixture.Registry, new FavoriteSet(), fixture.History, null, state);
        MenuCursor cursor = new MenuCursor(model);
        Check(cursor.Pane == EMenuPane.Categories && cursor.CategoryIndex == 0 && cursor.EntryIndex < 0 && cursor.CheatOrNull == null, "커서는 고른 분류 위에서 시작하고 목록에는 고른 줄이 없다.");
        Check(cursor.HandleKey(EMenuKey.Up) == EMenuKeyResult.Ignored && model.Category == CheatMenuModel.ALL_KEY, "맨 위 분류에서 ↑는 움직이지 않는다.");

        int player = IndexOfCategory(model, "플레이어");
        Check(Press(cursor, EMenuKey.Down, player) == EMenuKeyResult.Handled && model.Category == "플레이어" && state.Category == "플레이어" && cursor.CategoryIndex == player,
            "↓는 다음 분류를 고르고, 고른 분류는 메뉴 상태에 남는다.");
        Check(FindGroup(model, "플레이어") >= 0 && FindGroup(model, "아이템") < 0 && cursor.Pane == EMenuPane.Categories, "분류를 옮기면 목록도 바로 그 분류의 것이고 커서는 분류에 남는다.");

        cursor.HandleKey(EMenuKey.Down);
        Check(model.Category == "플레이어/재화" && cursor.HandleKey(EMenuKey.Down) == EMenuKeyResult.Ignored, "맨 아래 분류에서 ↓는 움직이지 않는다.");
        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Handled && model.Category == "플레이어", "하위 분류에서 ←는 부모 분류로 간다.");
        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Handled && state.IsCategoryCollapsed("플레이어") && IndexOfCategory(model, "플레이어/재화") < 0 && model.Category == "플레이어",
            "펴진 분류에서 ←는 그 분류를 접는다.");
        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Ignored, "접혀 있고 부모도 없는 분류에서 ←는 할 일이 없다.");
        Check(cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Handled && !state.IsCategoryCollapsed("플레이어") && IndexOfCategory(model, "플레이어/재화") == player + 1 && cursor.Pane == EMenuPane.Categories,
            "접힌 분류에서 →는 펴기만 하고 목록으로 들어가지 않는다.");

        model.Category = "플레이어/재화";
        model.ToggleCategoryCollapsed("플레이어");
        cursor.Sync();
        Check(cursor.CategoryIndex == player, "고른 분류가 접힌 분류 안에 있으면 커서는 그 접힌 분류 위에 선다.");
        Check(cursor.HandleKey(EMenuKey.Up) == EMenuKeyResult.Handled && model.Category == "월드", "그 자리에서 ↑는 접힌 분류의 위 분류로 간다.");

        Press(cursor, EMenuKey.Up, IndexOfCategory(model, "월드") - IndexOfCategory(model, CheatMenuModel.FAVORITES_KEY));
        Check(model.Category == CheatMenuModel.FAVORITES_KEY && model.Entries.Count == 0 && cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Ignored
            && cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Ignored && cursor.Pane == EMenuPane.Categories,
            "목록이 빈 분류에서는 →와 Enter로 들어갈 곳이 없다.");
    }

    private static void CheckCursorPages()
    {
        Fixture fixture = new Fixture();
        MenuPageRegistry pages = new MenuPageRegistry();
        TestPage buff = new TestPage("디버그", "버프 보기");
        pages.Register(buff);
        CheatMenuState state = new CheatMenuState();
        CheatMenuModel model = new CheatMenuModel(fixture.Registry, new FavoriteSet(), fixture.History, null, state, pages);
        MenuCursor cursor = new MenuCursor(model);

        int debug = IndexOfCategory(model, "디버그");
        Press(cursor, EMenuKey.Down, debug);
        Check(model.Category == "디버그" && cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Ignored && cursor.Pane == EMenuPane.Categories, "화면만 둔 분류는 목록이 비어 →로 들어갈 수 없다.");
        Check(cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Handled && state.IsCategoryCollapsed("디버그"), "들어갈 목록이 없는 분류에서 Enter는 하위 줄을 접는다.");
        Check(cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Handled && !state.IsCategoryCollapsed("디버그"), "다시 Enter를 누르면 편다.");

        cursor.HandleKey(EMenuKey.Down);
        Check(model.PageOrNull == buff && cursor.CategoryIndex == debug + 1, "↓로 화면 줄에 서면 그 화면이 보인다.");
        Check(cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Ignored && cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Ignored && model.PageOrNull == buff, "화면 줄에서 →와 Enter는 할 일이 없다.");
        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Handled && model.Category == "디버그", "화면 줄에서 ←는 화면을 둔 분류로 간다.");
    }

    private static void CheckCursorEntries()
    {
        Fixture fixture = new Fixture();
        CheatMenuState state = new CheatMenuState();
        CheatMenuModel model = new CheatMenuModel(fixture.Registry, new FavoriteSet(), fixture.History, null, state);
        MenuCursor cursor = new MenuCursor(model);

        Check(cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Handled && cursor.Pane == EMenuPane.Entries && cursor.EntryIndex == 1 && cursor.CheatOrNull?.Id == "item.give",
            "→는 목록으로 들어가 묶음 제목을 건너뛰고 첫 치트 줄에 선다.");
        Check(cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Open && cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Activate && cursor.EntryIndex == 1,
            "치트 줄에서 →는 입력칸을 열라고, Enter는 그 줄을 쓰라고 알린다.");

        Check(cursor.HandleKey(EMenuKey.Up) == EMenuKeyResult.Handled && cursor.EntryIndex == 0 && cursor.CheatOrNull == null && cursor.HandleKey(EMenuKey.Up) == EMenuKeyResult.Ignored,
            "↑는 묶음 제목에도 서고, 맨 위에서는 움직이지 않는다.");
        Check(cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Handled && state.IsCollapsed("아이템") && model.Entries[1].IsGroup && cursor.EntryIndex == 0,
            "묶음 제목에서 Enter는 그 묶음을 접는다.");
        Check(cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Handled && !state.IsCollapsed("아이템") && cursor.EntryIndex == 0, "접힌 묶음 제목에서 Enter는 편다.");
        cursor.HandleKey(EMenuKey.Confirm);
        Check(cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Handled && !state.IsCollapsed("아이템") && cursor.EntryIndex == 0, "접힌 묶음 제목에서 →는 편다.");
        Check(cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Handled && cursor.EntryIndex == 1, "펴진 묶음 제목에서 →는 그 묶음의 첫 줄로 간다.");

        int last = model.Entries.Count - 1;
        Press(cursor, EMenuKey.Down, last);
        Check(cursor.EntryIndex == last && cursor.CheatOrNull?.Id == "player.gold.add" && cursor.HandleKey(EMenuKey.Down) == EMenuKeyResult.Ignored, "↓는 맨 아래 줄에서 멈춘다.");

        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Handled && cursor.Pane == EMenuPane.Categories && cursor.EntryIndex < 0 && cursor.CheatOrNull == null, "치트 줄에서 ←는 분류로 돌아간다.");
        Check(cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Handled && cursor.Pane == EMenuPane.Entries && cursor.EntryIndex == last, "분류를 바꾸지 않고 다시 들어오면 있던 줄로 돌아온다.");
        cursor.HandleKey(EMenuKey.Left);
        Check(cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Handled && cursor.Pane == EMenuPane.Entries && cursor.EntryIndex == last, "분류에서 Enter도 목록으로 들어간다.");

        CheatDefinition addGold = fixture.Registry.FindOrNull("player.gold.add")!;
        model.ToggleExpanded(addGold);
        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Handled && !model.IsExpanded(addGold) && cursor.Pane == EMenuPane.Entries && cursor.EntryIndex == last,
            "입력칸을 편 줄에서 ←는 먼저 입력칸을 접는다.");

        int group = FindGroup(model, "플레이어/재화");
        Press(cursor, EMenuKey.Up, last - group);
        Check(cursor.EntryIndex == group && cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Handled && state.IsCollapsed("플레이어/재화") && cursor.Pane == EMenuPane.Entries && cursor.EntryIndex == group,
            "펴진 묶음 제목에서 ←는 그 묶음을 접는다.");
        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Handled && cursor.Pane == EMenuPane.Categories, "접힌 묶음 제목에서 ←는 분류로 돌아간다.");
    }

    private static void CheckCursorFollowsItsEntry()
    {
        Fixture fixture = new Fixture();
        FavoriteSet favorites = new FavoriteSet();
        CheatMenuModel model = new CheatMenuModel(fixture.Registry, favorites, fixture.History);
        MenuCursor cursor = new MenuCursor(model);
        cursor.HandleKey(EMenuKey.Right);
        Press(cursor, EMenuKey.Down, 3);
        int element = cursor.EntryIndex;

        favorites.Toggle("player.god");
        cursor.Sync();
        Check(element == 4 && cursor.EntryIndex == element + 2 && cursor.CheatOrNull?.Id == "world.element", "위에 묶음이 생겨 목록이 밀려도 커서는 같은 치트를 따라간다.");

        favorites.Toggle("world.element");
        cursor.Sync();
        Check(model.Entries[2].DefinitionOrNull?.Id == "world.element" && cursor.EntryIndex == element + 3 && cursor.CheatOrNull?.Id == "world.element",
            "같은 치트가 즐겨찾기 묶음에도 보이면 커서는 자기 묶음의 줄에 남는다.");

        model.ToggleCollapsed("월드");
        cursor.Sync();
        Check(cursor.EntryIndex == FindGroup(model, "월드") && cursor.CheatOrNull == null && cursor.Pane == EMenuPane.Entries, "커서가 있던 묶음이 접히면 커서는 그 묶음 제목으로 간다.");

        model.ToggleCollapsed("월드");
        cursor.HandleKey(EMenuKey.Down);
        CheatDefinition? before = cursor.CheatOrNull;
        int index = cursor.EntryIndex;
        fixture.Registration.Dispose();
        IDisposable again = fixture.Registry.Register(new TestCheats());
        cursor.Sync();
        Check(before?.Id == "world.broken" && cursor.EntryIndex == index && cursor.CheatOrNull?.Id == "world.broken" && cursor.CheatOrNull != before, "치트가 다시 등록돼도 커서는 같은 id의 줄에 남는다.");

        again.Dispose();
        cursor.Sync();
        Check(model.Entries.Count == 0 && cursor.Pane == EMenuPane.Categories && cursor.EntryIndex < 0, "목록이 비면 커서는 분류로 돌아온다.");

        fixture.Registry.Register(new TestCheats());
        cursor.HandleKey(EMenuKey.Right);
        model.Category = "플레이어";
        cursor.Sync();
        Check(cursor.Pane == EMenuPane.Categories && cursor.EntryIndex < 0, "다른 곳에서 분류를 바꾸면 커서는 분류로 돌아온다.");

        cursor.MoveToEntry(3);
        Check(cursor.Pane == EMenuPane.Entries && cursor.EntryIndex == 3 && cursor.CheatOrNull?.Id == "player.level", "마우스로 누른 줄로 커서를 옮긴다.");
        cursor.MoveToEntry(model.Entries.Count);
        Check(cursor.EntryIndex == 3, "없는 줄 번호는 무시한다.");

        cursor.Reset();
        Check(cursor.Pane == EMenuPane.Categories && cursor.EntryIndex < 0 && cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Handled && cursor.EntryIndex == 1,
            "메뉴를 다시 열면 분류에서 시작하고 있던 줄은 잊는다.");
    }

    private static void CheckCursorSearch()
    {
        Fixture fixture = new Fixture();
        CheatMenuModel model = new CheatMenuModel(fixture.Registry, new FavoriteSet(), fixture.History);
        MenuCursor cursor = new MenuCursor(model);
        cursor.HandleKey(EMenuKey.Right);
        model.Query = "gold";
        cursor.Sync();
        Check(cursor.Pane == EMenuPane.Entries && cursor.EntryIndex < 0, "검색하면 키는 결과 목록을 움직이고, 고른 줄 없이 시작한다.");
        Check(cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Activate && cursor.EntryIndex == 0 && cursor.CheatOrNull?.Id == "gold.reset", "고른 줄 없이 Enter를 누르면 첫 결과를 쓴다.");
        Check(cursor.HandleKey(EMenuKey.Left) == EMenuKeyResult.Ignored && cursor.HandleKey(EMenuKey.Right) == EMenuKeyResult.Ignored && cursor.Pane == EMenuPane.Entries && cursor.EntryIndex == 0,
            "검색 중의 ←와 →는 검색칸의 것이라 커서가 처리하지 않는다.");

        model.Query = "player";
        cursor.Sync();
        int last = model.Entries.Count - 1;
        Check(last > 0 && cursor.EntryIndex < 0 && cursor.HandleKey(EMenuKey.Up) == EMenuKeyResult.Handled && cursor.EntryIndex == last, "검색어가 바뀌면 고른 줄을 잊고, 그때의 ↑는 맨 아래 결과로 간다.");
        Check(cursor.HandleKey(EMenuKey.Down) == EMenuKeyResult.Ignored && cursor.HandleKey(EMenuKey.Up) == EMenuKeyResult.Handled && cursor.EntryIndex == last - 1, "결과 목록의 끝에서 멈추고, ↑로 한 줄씩 올라간다.");

        model.Query = "없는말";
        cursor.Sync();
        Check(cursor.HandleKey(EMenuKey.Down) == EMenuKeyResult.Ignored && cursor.HandleKey(EMenuKey.Confirm) == EMenuKeyResult.Ignored && cursor.EntryIndex < 0, "결과가 없으면 할 일이 없다.");

        model.Query = "";
        cursor.Sync();
        Check(cursor.Pane == EMenuPane.Categories && cursor.EntryIndex < 0, "검색을 지우면 분류로 돌아온다.");
    }
}
