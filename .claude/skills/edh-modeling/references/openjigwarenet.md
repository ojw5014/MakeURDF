# OpenJigWareNet 로 EDH 다루기 (Windows · Linux · macOS)

EDH 는 MakeUrdf(Windows 프로그램)만의 것이 아니다. 같은 해석기가 OpenJigWareNet(.NET 8 판 OpenJigWare)에 들어 있고, 파이썬 패키지 `openjigware` 로 어느 운영체제에서나 쓸 수 있다. 3D 화면도 그 라이브러리가 브라우저(three.js)로 띄운다. 이 스킬에서는 `scripts/ojwnet.py` 가 그 길이다.

## 준비

```
pip install openjigware
python -X utf8 scripts/ojwnet.py doctor
```

- `pythonnet` 이 같이 설치된다. .NET 8 런타임이 없으면 첫 실행 때 사용자 폴더에 내려받는다(인터넷 필요).
- 패키지에 든 것보다 새 라이브러리를 쓰려면 환경 변수 `OJW_DLL` 에 `OpenJigWare.dll`(net8.0)이 든 폴더를 준다.
- `doctor` 가 패키지 판, 라이브러리 위치, `CWebBridge` 와 EDH 검증기가 있는지를 알려 준다.

## 3D 로 띄우기

```
python -X utf8 scripts/ojwnet.py view <edh.txt> [<stl_dir>] [--port 5100] [--mode stl|skeleton|both] [--no-browser] [--seconds N]
```

`http://localhost:<port>/makeurdf.html` (MakeUrdf 화면의 웹판)과 `/index.html` (3D 만)이 열린다. 사람이 볼 때는 그대로 실행해 Ctrl+C 로 끝내고, 프로그램이 띄울 때는 `--seconds` 로 수명을 준다. 사용자가 "3D 로 보여 줘"라고 하면 이 명령을 백그라운드로 띄우고 주소를 알려 준다. 끝나면 띄운 프로세스를 정리한다.

STL 을 쓰는 모델은 `<stl_dir>` 를 꼭 준다. 주지 않으면 뼈대만 나온다(메시를 찾는 자리가 그 폴더로 정해진다).

## 내보내기와 검사

```
python -X utf8 scripts/ojwnet.py export <edh.txt> <stl_dir> <urdf_dir>
python -X utf8 scripts/check_edh.py scripts/ojwnet.py <edh.txt> <stl_dir> <work_dir> [--parts edh_parts.json] [--render <png 앞이름>]
```

`check_edh.py` 의 첫 인자에 `MakeUrdfExport.exe` 대신 `ojwnet.py` 를 주면 OpenJigWareNet 으로 내보낸 결과를 같은 방식으로 검사한다. `build_tools.py` 는 필요 없다(C# 컴파일이 없다).

## 두 길의 차이 (2026-12-30 확인, openjigware 0.5.5 = 2026-12-07 라이브러리 / MakeUrdf 2026-12-09 DLL)

같은 EDH 를 두 길로 내보내 `check_edh.py` 로 비교했다.

| 모델 | 관절 (이름 · 종류 · 위치 · 축 · 범위 · mimic) | 질량 MakeUrdf (View = STL) | 질량 OpenJigWareNet |
|---|---|---|---|
| 평행 링크 (간격 30, 길이 120) | 3개 모두 같음 | — | — |
| 자체 시험 상자 로봇 | 6개 모두 같음 | 288.469 g | 711.198 g |
| 예제 1 (뼈대 로봇) | 3개 모두 같음 | 5.0 g (All: 195.621 g) | 195.621 g |
| 예제 8 (2륜) | 2개 모두 같음 | 1062.064 g | 1360.894 g |
| 예제 14 (리드스크류) | 3개 모두 같음 | 257.65 g | 357.81 g |
| 예제 17 (sap_mini) | 16개 모두 같음 | 950.008 g | 2336.324 g |

- **관절은 믿어도 된다.** 위치, 축, 가동범위, mimic 이 두 길에서 똑같이 나왔다.
- **질량과 충돌은 아직 믿으면 안 된다.** OpenJigWareNet 의 내보내기는 언제나 View = All 로 만들고, 이 판에는 MakeUrdf 의 2026-12-09 수정(뼈대는 보이기만)이 들어 있지 않다. 그래서 뼈대 구·원통이 충돌 형상과 질량에 들어간다([pitfalls.md](pitfalls.md)의 스켈레톤 절과 같은 증상). `SetViewMode` 는 화면에만 듣고 내보내기에는 듣지 않는다.
- `check_edh.py` 는 이 경우 `problems` 에 그 사실을 적고 `pass` 는 false 로 두되, 그것 말고 문제가 없으면 `pass_except_skeleton: true` 를 함께 낸다. 뼈대만 있는 모델(예제 1, 8)은 `problems` 없이 지나가므로 `notes` 의 경고를 읽는다.
- 이 판은 `$gain`, `$physics` 를 모른다(검증기가 "알 수 없는 지시자"로 경고한다. 예제 17 에서 2건). 관절 결과에는 영향이 없다.
- 시뮬레이션에 넣을 URDF·MJCF 는 라이브러리에 뼈대 수정이 들어올 때까지 Windows 쪽(MakeUrdf 또는 `MakeUrdfExport.exe`)에서 뽑는다. 라이브러리가 바뀌면 위 표의 두 질량이 같아지는지로 바로 확인할 수 있다.

## 확인한 것과 못 한 것

- 확인: Windows 에서 `openjigware` 0.5.5 로 불러오기, 검증기, 내보내기, 위 비교, 3D 페이지 응답과 평행 링크가 그려진 화면, STL 모델의 장면 데이터에 메시가 실리는 것(`<stl_dir>` 를 줬을 때).
- 못 함: Linux·macOS 에서의 실행(패키지 설명은 지원한다고 한다), STL 모델이 브라우저에 그려진 화면을 눈으로 보는 것(자동 캡처가 메시가 오기 전에 찍혔다), claude.ai 같은 온라인 실행 환경에서의 설치.
