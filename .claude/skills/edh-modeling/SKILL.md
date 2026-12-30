---
name: edh-modeling
description: OpenJigWare MakeUrdf 의 EDH(확장 DH, Extended DH) 텍스트로 로봇 3D 모델을 만들고 고치고 검증한다. CAD(Fusion 등)에서 뽑은 STL 과 관절 표를 EDH 한 장으로 옮기기, 손으로 EDH 짜기, 평행 링크(평행사변형 4절 링크)·그리퍼처럼 같은 모터 번호를 다시 쓰는 기구 만들기, 내장 예제 변형, EDH 에서 URDF·MJCF·USD 와 .ojw 내보내기, 질량·서보·가동범위 지시자($servo, $jointrange, $extramass, $gain, $physics) 넣기, 스켈레톤(뼈대 구·원통)이 모델에 섞여 질량이 불어나거나 충돌이 이상해지는 문제 진단, OpenJigWareNet(파이썬 패키지 openjigware)으로 Windows·Linux·macOS 에서 내보내고 브라우저 3D 로 띄우기까지 다룬다. 사용자가 EDH, MakeUrdf, 확장 DH, DH 파라미터로 로봇 그리기, OpenJigWare 로봇 모델, ".ojw", "Apply DH", "평행 링크", "4절 링크", "스켈레톤이 섞였다", "makeurdf 예제", "OpenJigWareNet", "openjigware", "EDH 를 3D 로 띄워"를 말하거나, 로봇을 MakeUrdf 에 넣어 URDF 로 뽑으려 하거나, `[a,d,theta,alpha],[axis,dir,init]` 꼴의 줄이 보이면 이 스킬을 반드시 먼저 읽는다. EDH 를 기억만으로 쓰면 줄 형식은 맞아 보여도 관절 위치·축 방향·질량이 조용히 틀리므로, 간단해 보이는 요청에도 쓴다.
---

# EDH 모델링 (OpenJigWare MakeUrdf)

EDH 는 MakeUrdf 의 DH 칸에 붙여 넣는 텍스트 한 장이다. 줄을 위에서 아래로 읽으며 좌표계를 옮기고, 그 자리에 모터와 형상을 놓는다. 이 한 장에서 3D 화면, URDF, MJCF, USD, `.ojw` 가 모두 나온다.

이 스킬의 중심 생각은 하나다. **EDH 는 눈으로 검토해서는 맞는지 알 수 없다. 실제 OpenJigWare 코드로 내보내서 나온 숫자를 의도한 관절 표와 비교해야 한다.** MakeUrdf 의 해석기는 관대해서 오타나 필드 수가 틀린 줄도 오류 없이 "다른 로봇"으로 바꿔 버린다. 그래서 여기 든 도구는 전부 "내보내고 비교한다"를 싸게 만드는 데 쓰인다.

## 먼저 정할 것: 세 가지 길

| 상황 | 길 | 읽을 것 |
|---|---|---|
| 실물 로봇. CAD 에서 부품 STL 을 뽑을 수 있고 관절 위치·축을 안다 | **A. 월드 STL 방식** — 관절 표와 부품 표를 `spec.json` 으로 적고 `make_edh.py` 로 생성 | [references/recipe-world-stl.md](references/recipe-world-stl.md) |
| STL 없이 뼈대나 기본 도형으로 그리는 로봇, 바퀴·직교·델타 같은 구조, 교육용 | **B. 손으로 쓰기** — 가장 가까운 내장 예제에서 시작해 고친다 | [references/edh-syntax.md](references/edh-syntax.md), [references/examples.md](references/examples.md) |
| 평행 링크(평행사변형 4절 링크) 하나. 치수 몇 개만 주고 "EDH 텍스트로" | **B′. 평행 링크 생성기** — `make_parallel_link.py` 로 만들고 `--verify` 로 고리가 닫히는지 확인 | [references/parallel-link.md](references/parallel-link.md) |
| 이미 있는 EDH 를 고치거나 검토, "질량이 이상하다", "구가 섞였다" | **C. 진단** — 그대로 내보내 보고 보고서를 읽는다 | [references/pitfalls.md](references/pitfalls.md) |

길 A 가 가능하면 A 를 쓴다. 사람이 DH 를 손으로 맞추는 것보다 틀릴 자리가 훨씬 적다. sap_mini(16축 휴머노이드, 부품 81개)가 이 방식으로 만들어졌고, `make_edh.py` 는 그 EDH 를 줄 단위로 똑같이 다시 만들어 낸다.

## 공통 순서

1. **MakeUrdf 폴더를 찾는다.** `MakeUrdf\bin\Release\OpenJigWare.dll` 이 있는 곳이다. 이 스킬이 MakeURDF 저장소 안(`.claude\skills\edh-modeling`)에 있으면 저장소 맨 위 폴더가 그곳이다. 따로 설치했으면 `OpenJigWare\trunk\OpenJigWare\MakeUrdf` 같은 자리를 찾아보고, 없으면 사용자에게 묻는다(받는 곳: https://github.com/ojw5014/MakeURDF). 이 길은 Windows 와 .NET Framework 4 를 쓴다. Windows 가 아니거나 MakeUrdf 폴더가 없으면 OpenJigWareNet 길로 간다(아래 "OpenJigWareNet 과 3D 로 띄우기"). 그때는 2단계를 건너뛰고 4단계의 `<tools_dir>\MakeUrdfExport.exe` 자리에 `scripts/ojwnet.py` 를 적는다. 메뉴얼은 그 폴더의 `bin\doc\MakeUrdf_Manual.md` 다.
2. **도구를 만든다** (한 번, DLL 이 바뀌면 다시). 결과물은 임시 폴더에 둔다.
   ```
   python -X utf8 scripts/build_tools.py "<MakeUrdf>\bin\Release" <tools_dir>
   python -X utf8 scripts/selftest.py <tools_dir> <work_dir>      # PASS 가 나와야 한다
   ```
   `build_tools.py` 는 DLL 빌드 시각과 함께, 빌드마다 달라지는 두 동작(직선 관절 범위의 단위, View = All 에서 뼈대가 몸이 되는지)을 실제로 내보내 판별해서 출력한다. `selftest.py` 는 상자 로봇으로 줄 규약·관절 종류·가동범위 처리를 한 번에 확인한다. DLL 이 달라져 규약이 바뀌었으면 여기서 먼저 드러난다.
3. **EDH 를 만든다** (길 A, B, C).
4. **내보내고 검사한다.**
   ```
   python -X utf8 scripts/check_edh.py <tools_dir>\MakeUrdfExport.exe <edh.txt> <stl_dir> <work_dir> [--parts edh_parts.json] [--render <png 앞이름>]
   ```
   종료 코드 0 과 `"pass": true` 가 나와야 한다. `problems` 에 한 줄이라도 있으면 고치고 다시 돌린다. `notes` 는 문법상 맞지만 실수인 경우가 많은 것들(번호 중복으로 생긴 mimic, 기본 범위로 남은 관절 등)이니 하나씩 의도한 것인지 판단한다. 길 A 는 `--parts` 를 꼭 붙인다(관절 위치·축·가동범위·부품 소속·질량·임의 자세까지 대조한다). 길 B 는 `--parts` 없이 돌리고, 출력의 `joints` 목록(월드 기준 관절 위치·축)을 의도와 사람이 대조한다.
5. **그림으로 한 번 본다.** `--render` 가 만든 PNG 를 직접 열어 본다. 숫자가 다 맞아도 좌우가 바뀐 메시나 뒤집힌 부품은 그림에서 바로 보인다.
6. **넘긴다.** 필요하면 `.ojw` 로 저장하고(아래), MakeUrdf 예제 폴더에 넣을 때는 [references/tools.md](references/tools.md)의 "MakeUrdf 에 넣기"를 따른다.

## 꼭 알아야 하는 규칙

자세한 문법은 [references/edh-syntax.md](references/edh-syntax.md)에 있다. 아래는 틀리면 조용히 망가지는 것들이다.

- **줄 하나 = `[A, D, Theta, Alpha],[Axis, Dir, Init(, Type, Num)]`.** 변환 순서는 Rz(Theta) → Tz(D) → Tx(A) → Rx(Alpha) 다. 길이는 mm, 각도는 도. `Axis = -1` 이면 이동·회전만 하는 줄이고, 0 이상이면 그 번호의 모터다.
- **모터는 지금 좌표계의 Z 축을 돈다.** 그래서 모터 줄 앞에서 Z 를 관절 축 방향으로 돌려 놓아야 한다. 모터 줄 자체는 `[0,0,0,0],[n,dir,0]` 처럼 순수 회전만 담는 것이 관례다. 이동은 별도 줄에 쓴다.
- **좌표는 X 앞, Y 왼쪽, Z 위.** `Init=1` 줄은 좌표계를 원점으로 되돌리고 새 체인을 시작한다. 팔다리마다 체인 하나다.
- **`@` 줄은 형상이다.** 지금 좌표계에 STL 이나 기본 도형을 붙인다. 모터 줄 뒤에 있는 `@` 줄은 그 모터가 움직이는 링크에 속한다.
- **같은 모터 번호를 두 번 쓰면 따라 움직이는 관절(mimic)이 된다.** 실수로 번호가 겹치면 관절 하나가 사라진 것처럼 보인다. 일부러 쓰는 경우(그리퍼, 평행 링크)는 [references/parallel-link.md](references/parallel-link.md)와 예제 3·18 을 본다.
- **`Dir=1` 은 축을 뒤집는다.** URDF 의 axis 가 반대가 되고, `$jointrange` 는 뒤집힌 축 기준으로 읽힌다. 좌우 대칭 동작을 만들려는 것이 아니라면 `Dir=0` 으로 두고 Z 를 원하는 쪽으로 돌려 놓는 편이 덜 헷갈린다.
- **직선 관절(`Dir=2`)의 `$jointrange` 단위는 OpenJigWare 빌드마다 다르다.** 2026-12-13 까지의 DLL 은 값을 도로 읽어 라디안으로 바꾼 뒤 미터 자리에 쓴다(30 mm 를 주려면 `degrees(0.030) = 1.7189`). 2026-12-25 소스부터는 mm 로 읽는다. `build_tools.py` 가 지금 빌드를 판별해 `traits.json` 에 적고, `make_edh.py` 가 그에 맞게 쓴다. 손으로 쓸 때는 `check_edh.py` 의 `joints` 에서 mm 값을 확인한다.
- **모르는 `$` 지시자와 잘못된 축 번호는 경고 없이 무시된다.** `$jointrage, 1, …` 같은 오타는 문법 검사도 통과한다. 축은 `T1` 처럼 쓰고(오타 시 경고가 난다), 검사 보고서의 `notes` 에서 기본 범위(±180°)로 남은 관절과 지시자 적용 건수를 본다.

## 스켈레톤(뼈대) 문제

MakeUrdf 는 DH 줄마다 구와 원통으로 뼈대를 그린다. 이것이 내보낸 모델에 **몸으로** 들어가면 질량이 두세 배로 불고, 발밑이나 관절에 숨은 구가 충돌을 일으킨다. 실제로 세 번 겪은 문제다(휴머노이드가 한 발로 못 선 원인, sap_mini 가 0.95 kg 대신 2.3~2.5 kg 로 나온 원인). 경위는 [references/pitfalls.md](references/pitfalls.md) 1절에 있다.

지금 규칙은 이렇다.

- 실물 형상(STL 이나 `@[#n…]` 기본 도형)이 **하나라도 있는** 로봇: 뼈대는 그림일 뿐이다. View 를 All 로 내보내도 뼈대는 visual 에만 들어가고 질량·충돌은 없다. 단, 2026-12-09 이후의 OpenJigWare.dll 에서만 그렇다. 옛 DLL, 파이썬판, 웹판은 여전히 뼈대를 몸으로 넣는다.
- 실물 형상이 **없는** 로봇(예제 1·2): 뼈대가 곧 몸이다. View = All 이나 Skeleton 으로 내보내야 하고, STL 로 내보내면 1 g 짜리 자리표시 구만 남은 빈 로봇이 된다.
- 어느 쪽이든 믿지 말고 센다. `check_edh.py` 는 visual 과 collision 의 mesh / sphere / cylinder / box 개수를 세고, 메시가 있는 로봇에서 충돌용 구·원통이 "메시 없는 링크 수"보다 많으면 문제로 보고한다. 헤드리스 내보내기는 기본이 View = STL 이다.
- 메시가 없는 구조용 링크(체인 뿌리 등)는 1 mm 자리표시 구와 1 g 씩을 받는다. 그래서 URDF 총질량이 부품 합보다 몇 g 많다. `$gain`·`$physics` 줄이 있으면 이 값이 1 mg 로 줄어든다.

## 질량과 서보

- 부품 질량 = 1.05 g/cm³ × STL 부피 + `$extramass`. 목표 질량이 있으면 `$extramass, 파일.stl, (목표 − 1.05 × 부피)` 로 맞춘다. 음수도 된다.
- `$extramass` 가 붙은 부품은 MakeUrdf 가 최소 1 g 로 올린다. 1.5 g 미만 부품에는 `$extramass` 를 쓰지 말고 그 차이를 같은 링크의 큰 부품에 얹는다(`make_edh.py` 가 한다).
- `$servo, T<번호>, <기종>, <서보 몸체 STL>` 은 그 STL 의 질량을 서보 표 값으로 고정하고 관절의 힘·속도 한계를 채운다. 표에 있는 기종은 [references/edh-syntax.md](references/edh-syntax.md)에 있다. 표에 없는 기종은 `$servo` 를 빼고 몸체 질량을 `$extramass` 로 준다.
- 질량이 추정인지 실측인지 EDH 주석과 보고에 적는다. 나중에 시뮬레이션이 실물과 안 맞을 때 가장 먼저 의심받는 값이기 때문이다.

## .ojw 로 저장

MakeUrdf 3D 화면의 우클릭 File > Save 와 같은 파일을 텍스트 형식으로 만들고, 그 안에 EDH 원문을 넣어 되살릴 수 있게 한다.

```
python -X utf8 scripts/edh_to_ojw.py <tools_dir>\EdhToOjw.exe <edh.txt> <stl_dir> <out.ojw>
```

"byte-identical" 두 줄과 STL 참조 수가 맞아야 한다. `.ojw` 의 표준 칸만으로는 `$` 줄과 Init 표시가 빠져 EDH 를 복원할 수 없으므로, 이 도구가 쓰는 확장 구역 `edh` 가 필요하다.

## 사용자에게 보고할 때

사용자가 "EDH 텍스트만 코드 블록으로"처럼 답의 형식을 정했으면 그대로 따른다. 코드 블록 하나만 내고, 설명은 EDH 의 `//` 주석에 넣는다. 검사는 답하기 전에 똑같이 하고, 하지 못했을 때만 블록 밑에 한 줄로 알린다. 형식 지정이 없는 일반 작업에서는 아래를 따른다.

EDH 작업은 "됐다"고만 하면 사용자가 믿을 근거가 없다. 다음을 숫자로 적는다.

- 검사 결과: 문법 경고 수, `check_edh.py` 통과 여부, 관절 수, 메시 수, visual / collision 의 구·원통 수
- 총질량과 그 근거(실측, 카탈로그, 추정을 구분). 메시 없는 링크 몫이 몇 g 인지
- 0자세가 어떤 자세인지, 관절 + 방향의 규약, 모터 번호와 실물 ID 의 관계
- 확인하지 못한 것: MakeUrdf 창에서 직접 열어 보지 않았다면 그렇게 적는다. 헤드리스 검사는 같은 DLL 코드를 쓰지만 화면 조작(IK 클릭, 뷰어 실행)은 대신하지 못한다

## OpenJigWareNet 과 3D 로 띄우기

EDH 는 Windows 의 MakeUrdf 만의 것이 아니다. 같은 해석기가 OpenJigWareNet(.NET 8)에 있고 `pip install openjigware` 로 Windows·Linux·macOS 에서 쓴다. 3D 화면도 그 라이브러리가 브라우저로 띄운다.

```
python -X utf8 scripts/ojwnet.py doctor
python -X utf8 scripts/ojwnet.py view <edh.txt> [<stl_dir>] [--port 5100] [--seconds N]     # 3D: http://localhost:5100/makeurdf.html
python -X utf8 scripts/check_edh.py scripts/ojwnet.py <edh.txt> <stl_dir> <work_dir> [--parts edh_parts.json]
```

사용자가 "3D 로 보여 줘"라고 하면 `view` 를 백그라운드로 띄우고 주소를 알려 준다. STL 을 쓰는 모델은 `<stl_dir>` 를 꼭 준다.

두 길의 관절 결과(위치·축·가동범위·mimic)는 같다. 다만 지금 배포된 openjigware 0.5.5 는 내보낼 때 뼈대를 충돌과 질량에 넣는다(MakeUrdf 의 2026-12-09 수정이 아직 없다). 그래서 이 길에서는 관절을 검사하고 3D 로 보는 데까지 쓰고, 시뮬레이션에 넣을 질량·충돌은 Windows 쪽에서 뽑는다. `check_edh.py` 가 이 상황을 `notes` 와 `pass_except_skeleton` 으로 알려 준다. 비교 숫자와 한계는 [references/openjigwarenet.md](references/openjigwarenet.md)에 있다.

## 참고 파일

- [references/edh-syntax.md](references/edh-syntax.md) — 줄 형식, `@` 줄, 기본 도형 번호, `$` 지시자 전부, `!` 와 Type, 서보 표
- [references/parallel-link.md](references/parallel-link.md) — 평행 링크: 같은 모터 번호를 다시 쓰는 원리, 확인된 본보기, 생성기, 변형
- [references/recipe-world-stl.md](references/recipe-world-stl.md) — 길 A 의 전 과정: CAD 에서 STL 뽑기, `spec.json`, 0자세 바꾸기, 좌우 대칭, 끝점
- [references/pitfalls.md](references/pitfalls.md) — 스켈레톤 경위, 조용히 틀리는 것들, 시뮬레이터로 넘길 때의 함정
- [references/examples.md](references/examples.md) — 내장 예제 18개와 파일 예제의 색인, 무엇을 배울 수 있는지. 원문은 `references/examples/`
- [references/openjigwarenet.md](references/openjigwarenet.md) — OpenJigWareNet 길: 설치, 3D 로 띄우기, 내보내기, MakeUrdf 와의 차이(뼈대와 질량)
- [references/tools.md](references/tools.md) — 스크립트 사용법, 산출 파일, MakeUrdf 예제 폴더에 넣기, 환경
