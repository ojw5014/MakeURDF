# 도구

전부 `scripts/` 에 있다. 파이썬은 `python -X utf8` 로 돌린다(한글 주석). OpenJigWareNet 길(`ojwnet.py`)은 운영체제를 가리지 않고 `pip install openjigware` 만 있으면 된다. MakeUrdf 길에 필요한 것: Windows, .NET Framework 4 의 `csc.exe`(Windows 에 들어 있다), Python 3.10 이상과 `numpy`, `trimesh`. `mujoco` 와 `pybullet`, `Pillow` 는 있으면 쓰고 없으면 그 검사만 건너뛴다.

## 한눈에

| 스크립트 | 하는 일 |
|---|---|
| `build_tools.py` | MakeUrdf 의 DLL 을 복사하고 헤드리스 도구 둘을 컴파일한다 |
| `selftest.py` | 상자 로봇으로 생성기와 검사기를 끝까지 돌려 본다. 작은 `spec.json` 의 본보기이기도 하다 |
| `make_edh.py` | `spec.json` → EDH + 부품 STL + `edh_parts.json` (월드 STL 방식) |
| `ojwnet.py` | OpenJigWareNet(`pip install openjigware`) 길: `doctor`, `export`, `view`(브라우저 3D). `check_edh.py` 의 첫 인자로 exe 대신 줄 수 있다 ([openjigwarenet.md](openjigwarenet.md)) |
| `make_parallel_link.py` | 평행 링크 하나의 EDH 를 치수에서 만들고, `--verify` 로 내보내서 고리가 닫히는지 본다 ([parallel-link.md](parallel-link.md)) |
| `check_edh.py` | EDH 를 실제 OpenJigWare 코드로 내보내고 결과를 검사한다 |
| `edh_to_ojw.py` | EDH → `.ojw` (EDH 원문 포함), 복원 확인 |
| `extract_examples.py` | MakeUrdf `Main.cs` 에서 내장 예제를 뽑는다 |
| `fusion_export_world_stl.py` | Fusion 안에서 도는 스크립트. 부품별 월드 좌표 STL |
| `MakeUrdfExport.cs`, `EdhToOjw.cs` | 헤드리스 도구의 소스. `build_tools.py` 가 컴파일한다 |

## build_tools.py

```
python -X utf8 scripts/build_tools.py "<MakeUrdf>\bin\Release" <tools_dir>
```

`<tools_dir>` 에 DLL 사본과 `MakeUrdfExport.exe`, `EdhToOjw.exe`, `traits.json` 이 생긴다. 도구는 32비트다.

`traits.json` 은 빌드에 따라 달라지는 두 동작을 작은 시험 로봇을 내보내 판별한 결과다. 출력에도 나온다.

| 키 | 값 | 뜻 |
|---|---|---|
| `dll_build_time` | 시각 | OpenJigWare.dll 빌드 시각 (DLL 안에 찍힌 값. 파일 시각은 저장소를 받은 시각일 수 있어 쓰지 않는다) |
| `prismatic_jointrange` | `deg` / `mm` | 직선 관절의 `$jointrange` 를 도로 읽는 옛 동작인지 mm 로 읽는지 |
| `skeleton_in_all_view` | `visual_only` / `body` | View = All 에서 뼈대가 그림 전용인지, 충돌·질량을 갖는지 |

`body` 로 나오면 그 빌드에서는 형상이 있는 로봇을 반드시 View = STL 로 내보낸다([pitfalls.md](pitfalls.md) 1절).

MakeUrdf 폴더는 건드리지 않는다. 읽기만 한다.

## check_edh.py

```
python -X utf8 scripts/check_edh.py <tools_dir>\MakeUrdfExport.exe <edh.txt> <stl_dir> <work_dir>
        [--parts edh_parts.json] [--view STL|All|Skeleton] [--free-base] [--render <png 앞이름>]
```

MakeUrdf 의 [View URDF] 와 같은 호출 순서(DH 해석 → 문법 검사 → 뼈대·메시 생성 → URDF → 물리 자동기입 → Isaac 후처리 → MJCF)를 창 없이 돌린다. `<work_dir>` 는 **비우고** 다시 채운다.

| 산출물 | 내용 |
|---|---|
| `urdf\robot_stl.urdf` | PyBullet·MuJoCo 용 |
| `urdf\robot_stl_isaac.urdf` | Isaac 용 (mimic 제거, 이름 정규화) |
| `urdf\robot_stl.xml` | MJCF |
| `urdf\stl\` | 쓰인 STL 사본 |
| `export_log.txt` | 내보내기 로그. `[EDH 검증]`, `[Physics]` 줄 |
| `check_report.json` | 검사 결과. 이것을 읽는다 |

`check_report.json` 의 항목:

- `export_log` — 문법 경고, STL 누락, 물리 자동기입 요약(지시자 적용 건수, 총질량)
- `geometry` — `visual:mesh`, `collision:sphere` 등 종류별 개수. 뼈대 섞임 판단에 쓴다
- `joints` — 관절마다 이름, 종류, 0자세의 월드 위치(mm)와 축, 가동범위(도 또는 mm), 힘·속도 한계, mimic
- `links`, `mass` — 링크별 질량과 총질량(g)
- `mujoco` — MJCF 를 읽었는지, 몸 수, 0자세 접촉 수, 뿌리에 자유 관절이 있는지
- `openjigware_build` — `traits.json` 내용
- `notes` — 문법상 맞지만 실수인 경우가 많은 것: 같은 모터 번호로 생긴 mimic 관절, 기본 범위(±180°)로 남은 관절, 이 빌드의 직선 관절 범위 해석, 지시자 적용 건수, MJCF 자유 관절. 매번 읽는다
- `problems` — 문제 목록. 비어 있어야 한다
- `pass` — true / false. 종료 코드 0 / 1

`--parts` 를 주면 `make_edh.py` 가 쓴 표와 대조한다: 0자세에서 STL 이 조립 좌표 그대로인지, 관절 위치·축·종류·가동범위, 부품이 맞는 링크에 붙었는지, 임의 자세 100개의 순기구학, 링크 질량(0.1 g).

`--view All` 과 `--view Skeleton` 은 뼈대 동작을 볼 때 쓴다. 뼈대만 있는 로봇(예제 1·2)은 `--view All` 로 검사한다.

`--render view` 는 `view_front.png`, `view_side.png`, `view_back.png` 를 쓴다. Read 로 열어 직접 본다.

손으로 쓴 EDH 는 `--parts` 없이 돌리고 `joints` 를 의도와 대조한다. 대조할 때 쓸 만한 기준: 관절 수, 각 관절의 위치가 CAD 나 스케치의 치수와 같은가, 축 방향이 기대한 쪽인가, 좌우가 Y 부호로 맞는가.

## make_edh.py

```
python -X utf8 scripts/make_edh.py <spec.json> <out_dir> [<tools_dir>]
```

`<out_dir>\<name>_edh.txt` (UTF-8, CRLF), `<out_dir>\stl\<prefix><part>.stl`, `<out_dir>\edh_parts.json`. 입력 형식은 스크립트 머리말과 [recipe-world-stl.md](recipe-world-stl.md) 3절. 관절 번호 중복, 체인에 빠진 관절, 베이스에서 이어지지 않는 체인은 오류로 멈춘다.

생성된 EDH 를 손으로 고쳐야 하면(예: mimic 추가) 고친 내용을 `spec.json` 옆에 적어 둔다. 다시 생성하면 사라지기 때문이다.

## edh_to_ojw.py

```
python -X utf8 scripts/edh_to_ojw.py <tools_dir>\EdhToOjw.exe <edh.txt> <stl_dir> <out.ojw> [pan tilt swing x y z scale]
```

`.ojw` 는 XML 텍스트다. EDH 원문은 `<section name="edh" nl="crlf"><![CDATA[…]]></section>` 에 들어간다. XML 처리기가 CDATA 안의 줄 끝을 LF 로 바꾸므로, 직접 읽을 때는 `nl="crlf"` 이면 LF 를 CRLF 로 되돌려야 원문과 같아진다.

EDH 꺼내기: `EdhToOjw.exe restore <file.ojw> <out_edh.txt>`.

## MakeUrdf 에 넣기

검사를 통과한 EDH 를 사용자가 MakeUrdf 창에서 쓰게 하려면:

1. STL 을 `<MakeUrdf>\bin\Release\stl\` 에 복사한다. 이름이 겹치는 파일이 있는지 먼저 본다(다른 로봇의 파일일 수 있다). 겹치면 덮어쓰지 말고 접두사를 바꾼다.
2. EDH 텍스트를 DH Parameters 칸에 붙여 넣고 **Apply DH** 를 누른다. View 는 STL.
3. Log 탭에서 `[EDH 검증] 문법 경고` 가 없는지 본다.

MakeUrdf 폴더는 사용자의 소스 저장소(SVN / Git)인 경우가 많다. STL 을 넣는 것은 그 저장소의 작업 사본을 바꾸는 일이니, 넣기 전에 사용자에게 말하고, 커밋은 요청받았을 때만 한다. 내장 예제로 넣는 것(`Main.cs` 수정)은 프로그램 소스를 바꾸는 일이므로 요청받았을 때만 한다.

다른 PC 로 넘길 때는 EDH 텍스트, STL 폴더, (있으면) `.ojw`, 검사 결과 요약을 한 묶음으로 준다. 받는 쪽 MakeUrdf 의 DLL 빌드가 다르면 뼈대와 물리 표 동작이 다를 수 있다고 적는다.

## 직접 도구를 부를 때

```
MakeUrdfExport.exe <edh.txt> <stl_dir> <urdf_dir> <All|Skeleton|STL> <fixedBase 0|1> <physics 0|1> <exportScene 0|1>
EdhToOjw.exe save|check|restore|export …   (소스 머리말 참고)
```

`MakeUrdfExport.exe` 는 로그를 현재 폴더에 쓴다. 빈 작업 폴더로 옮긴 뒤 부른다.
