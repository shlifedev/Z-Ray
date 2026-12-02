# Lumera ZRay

An in-game developer console and cheat menu for Unity.

## Unity 7 플레이어 빌드

에디터에서는 설치하면 바로 쓸 수 있다. Unity 7에서 **Development Build**는 플레이어의 종류를 정하며, C# 컴파일 심볼은 별도로 설정한다. ZRay를 넣을 개발용 프로필을 **File > Build Profiles**에서 선택한 뒤 **Scripting Defines**에 `LUMERA_ZRAY`를 추가한다. ZRay가 필요한 프로필에만 이 심볼을 추가한다.

스크립트로 빌드할 때는 `BuildPipeline.BuildPlayer`를 호출하기 전에 개발 빌드에 심볼을 추가한다. 기존 빌드 스크립트에서 설정한 다른 심볼도 함께 넘긴다.

```csharp
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;

private static BuildReport BuildPlayer(BuildPlayerOptions options)
{
    if ((options.options & BuildOptions.Development) != 0)
    {
        List<string> defines = new List<string>(options.extraScriptingDefines ?? Array.Empty<string>());
        if (!defines.Contains("LUMERA_ZRAY"))
        {
            defines.Add("LUMERA_ZRAY");
        }

        options.extraScriptingDefines = defines.ToArray();
    }

    return BuildPipeline.BuildPlayer(options);
}
```

게임 코드의 ZRay 선언과 호출도 `#if UNITY_EDITOR || LUMERA_ZRAY`로 감싼다. 치트 전용 asmdef로 분리한 경우에는 같은 식을 **Define Constraints**에 넣을 수 있다.

## 커스텀 GUI에서 치트 사용하기

씬에 `ZRayHost`를 두면 정적 치트를 자동으로 등록한다. 인스턴스 치트는 `host.Register(target)`으로 추가한다. 기본 콘솔과 메뉴도 함께 쓰려면 호스트의 **Canvas Prefab**에 `ZRayCanvas` 프리팹을 연결한다. 커스텀 GUI만 쓸 때는 비워 둔다.

뷰는 호스트가 초기화된 뒤 `host.Registry.Definitions`에서 치트 이름, 분류, 설명과 파라미터를 읽는다. 예를 들어 UI Toolkit 패널을 열 때 다음 메서드를 호출하면 메뉴에 공개한 쓰기 가능한 `bool` 프로퍼티마다 토글이 하나씩 생긴다.

```csharp
#if UNITY_EDITOR || LUMERA_ZRAY
using Lumera.ZRay;
using UnityEngine.UIElements;

// root는 이 패널의 토글 목록 전용 컨테이너다.
private void BindToggles(VisualElement root, ZRayHost host)
{
    root.Clear();
    foreach (CheatDefinition cheat in host.Registry.Definitions)
    {
        if (!cheat.IsShownInMenu || cheat.Kind != ECheatKind.Value
            || !cheat.CanWrite || cheat.Parameters[0].Type != typeof(bool))
        {
            continue;
        }

        Toggle toggle = new Toggle(cheat.Name);
        toggle.SetValueWithoutNotify((bool)cheat.ReadValue());
        Label status = new Label();
        toggle.RegisterValueChangedCallback(change =>
        {
            ExecutionResult result = host.ExecuteFromMenu(cheat, new[] { change.newValue ? "true" : "false" });
            toggle.SetValueWithoutNotify((bool)cheat.ReadValue());
            status.text = result.Message;
        });
        root.Add(toggle);
        root.Add(status);
    }
}
#endif
```

메서드 치트도 같은 방식으로 호출한다. `cheat.Parameters`의 선언 순서대로 입력값을 문자열로 넘기면 호스트가 타입과 범위를 검증한다. 인자가 없으면 `System.Array.Empty<string>()`을 넘기고, 뒤쪽 선택 인자를 생략하면 선언된 기본값이 쓰인다.

패널을 연 채로 치트가 등록되거나 해제될 수 있다면 `host.Registry.Version`이 바뀔 때 목록을 갱신한다. 커스텀 패널의 열기·닫기와 게임 입력 차단은 뷰가 관리한다. `host.IsBlockingGameInput`은 기본 콘솔과 메뉴의 상태를 나타낸다.

## 메뉴 상태 기억

치트 메뉴는 접은 묶음과 왼쪽에서 고른 분류를 PlayerPrefs에 저장한다. 메뉴를 닫았다 열거나 게임을 다시 시작해도 접은 묶음은 접힌 채로, 고른 분류는 그대로 보인다. 게임 안의 메뉴와 에디터의 ZRay 창은 이 상태를 함께 쓴다. 고른 분류의 치트가 아직 등록되지 않았으면 전체를 보이다가, 등록되면 그 분류로 돌아간다.

## 메뉴 화면

치트 목록 대신 UI Toolkit 뷰를 보이는 "화면"을 메뉴에 달 수 있다. 화면은 분류와 이름으로 사이드바에 자기 줄을 얻는다. 분류 `월드`에 이름 `시계`를 주면 `월드` 밑에 `시계` 줄이 생기고, 그 줄을 고르면 치트 목록 대신 뷰만 보인다. 분류는 비우거나 `A/B` 꼴이어야 하고, 이름은 비어 있지 않고 `/`가 없어야 한다.

**런타임 화면**은 게임 안 메뉴와 에디터 창에 모두 뜬다. `ZRayPage`를 상속하고 `host.RegisterPage(page)`로 등록한다. 반환된 `IDisposable`을 해제하면 화면이 사라진다. `CreateView()`는 화면을 고를 때마다 불리므로 뷰의 상태는 화면 객체가 들고 있어야 한다.

```csharp
#if UNITY_EDITOR || LUMERA_ZRAY
using System;
using Lumera.ZRay;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class ClockPage : ZRayPage
{
    public ClockPage() : base("월드", "시계")
    {
    }

    public override VisualElement CreateView()
    {
        Label label = new Label();
        label.schedule.Execute(() => label.text = Time.time.ToString("0.0")).Every(100);
        return label;
    }
}

public sealed class ClockPageInstaller : MonoBehaviour
{
    [SerializeField] private ZRayHost _host;

    private IDisposable _registration;

    private void Start()
    {
        _registration = _host.RegisterPage(new ClockPage());
    }

    private void OnDestroy()
    {
        _registration?.Dispose();
    }
}
#endif
```

**에디터 화면**은 ZRay 에디터 창(Shift+F1)에만 뜬다. 게임 안 메뉴에는 보이지 않고, 사이드바에서 제목 왼쪽에 `E` 표시가 붙는다. `ZRayEditorPage`를 상속해 Editor 폴더나 `Lumera.ZRay.Editor`를 참조하는 Editor asmdef에 두면 등록 없이 자동으로 뜬다. public 매개변수 없는 생성자가 있어야 한다. 생성자가 예외를 던지거나 생성자가 없으면 경고를 남기고 그 화면만 건너뛴다.

```csharp
using Lumera.ZRay;
using Lumera.ZRay.Editor;
using UnityEditor;
using UnityEngine.UIElements;

public sealed class SceneInfoPage : ZRayEditorPage
{
    public SceneInfoPage() : base("도구", "씬 정보")
    {
    }

    public override VisualElement CreateView(ZRayHost hostOrNull)
    {
        string text = hostOrNull == null ? "편집 모드입니다." : $"플레이 중입니다. 치트 {hostOrNull.Registry.Definitions.Count}개.";
        return new Label(text + " 선택: " + Selection.activeObject);
    }
}
```

에디터 화면은 플레이하지 않을 때도 에디터 창에서 고르고 쓸 수 있다. 이때는 전체·즐겨찾기·최근 사용·프로퍼티 줄과 검색칸이 빠지고 에디터 화면만 남는다. 고른 줄은 게임 안 메뉴와 같은 PlayerPrefs 키에 저장되어 플레이에 들어가도 이어진다.

- `CreateView(hostOrNull)`의 `hostOrNull`은 플레이 중이고 씬에 살아 있는 `ZRayHost`가 있을 때만 그 호스트이고, 그 밖에는 `null`이다.
- 뷰는 화면을 고를 때, 플레이에 들어가거나 나올 때, 연결된 호스트가 바뀔 때마다 새로 만든다. 이전 뷰가 붙잡은 호스트를 계속 쓰지 않는다.
- 에디터 화면의 바탕과 글자색은 에디터 테마(밝은 테마, 어두운 테마)를 따른다. `ObjectField` 같은 에디터 컨트롤을 그대로 쓸 수 있다. 런타임 화면은 에디터 창에서도 게임 안과 같은 어두운 바탕에 그린다.
- 같은 경로에 에디터 화면과 런타임 화면이 모두 있으면 줄은 하나이고 런타임 화면이 이긴다. `E` 표시도 붙지 않는다. 런타임 화면이 없어지면 에디터 화면이 보인다.
- 에디터 창에서 에디터 화면을 고른 채 게임 안 메뉴를 열면 그 화면은 게임 안 메뉴에 없으므로 전체가 보인다. 고른 줄은 잊지 않아서, 에디터 창으로 돌아오면 그 화면이 다시 보인다.
- 같은 경로를 쓰는 에디터 화면이 둘이면 타입 `FullName` 순으로 앞선 것만 쓰고 경고를 남긴다.

## 색 값

`UnityEngine.Color`와 `Color32` 타입의 프로퍼티와 인자를 쓸 수 있다. 콘솔에서는 `#RRGGBB`나 `#RRGGBBAA`로 적는다. `#RGB`와 `#RGBA`도 받고 `#`은 빼도 된다. 값은 항상 `#RRGGBBAA`로 보인다.

```csharp
[CheatProperty("draw.grid.color", Category = "그리기", Name = "격자 색")]
public Color GridColor { get; set; } = new Color32(255, 255, 255, 115);
```

치트 메뉴에서는 입력칸 옆에 색 상자가 생긴다. 상자를 누르면 색 선택기가 열리고, 색상·채도·명도와 투명도를 끌어서 고른다. 프로퍼티는 마우스를 뗄 때 한 번 적용하고, 메서드 인자는 "실행"을 누를 때 넘긴다. 선택기는 바깥을 누르거나 Esc, ×로 닫는다. 에디터의 ZRay 창에서는 Unity 색 필드로 고른다.

## License

The bundled Galmuri11 font is licensed under the [SIL Open Font License 1.1](Runtime/Unity/Fonts/Galmuri-OFL.txt).
