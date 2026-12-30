# MakeURDF

DH 파라미터로 로봇을 만들고 **URDF · USD · MJCF** 로 내보내는 윈도우 프로그램입니다.
그대로 **PyBullet · MuJoCo · Isaac Sim** 에서 씁니다.

STL 파일이나 3D 모델링 없이, 숫자 일곱 개짜리 줄을 몇 번 적는 것만으로 로봇 뼈대가 만들어집니다.

## 📖 처음이라면 — 입문 매뉴얼부터

### **▶ [양팔 로봇 스켈레톤 만들기](https://ojw5014.github.io/MakeURDF/)**

DH 열 줄로 양팔 로봇을 만들고, 관절을 돌리고, 역기구학까지 돌려보는 그림 위주 문서입니다.
그림 21장이 전부 실제 화면 캡처이고, 관절 회전과 IK 는 애니메이션으로 들어 있습니다.
브라우저에서 바로 열립니다.

> 오프라인으로 보시려면 `docs/index.html` 을 그대로 여십시오 — 그림이 파일 안에 들어 있어 단독으로 열립니다.

전체 기능 설명은 [`bin/doc/MakeUrdf_Manual.md`](bin/doc/MakeUrdf_Manual.md) 에 있습니다.

## 실행

빌드 없이 바로 쓰려면 `bin/Release/MakeUrdf.exe` 를 실행하십시오. (.NET Framework 4.0)

직접 빌드하려면 `MakeUrdf.sln` 을 Visual Studio 로 여십시오.
참조 DLL 은 `lib/` 에 동봉되어 있어 이 저장소만 클론해도 빌드됩니다.

## 무엇을 만드나

| 형식 | 파일 | 쓰는 곳 |
|------|------|---------|
| URDF | `.urdf` | PyBullet · ROS · Isaac Sim |
| USD  | `.usda` | Isaac Sim (직접 열기) |
| MJCF | `.xml`  | MuJoCo |

관절 한계 · 질량 · 관성 · mimic 커플링이 세 형식에 **같은 값으로** 실립니다.

## 폴더

```
Main*.cs            프로그램 소스 (C#, WinForms)
lib/                빌드에 필요한 참조 DLL
bin/Release/        실행 파일 일체
bin/doc/            전체 기능 매뉴얼
bin/python/         PyBullet · MuJoCo · Isaac Sim 뷰어/러너
docs/               입문 매뉴얼 (웹에 공개되는 폴더)
.claude/skills/     Claude Code 스킬 (EDH 모델링)
```

## Claude 스킬 — EDH 모델링

이 저장소에는 [Claude Code](https://claude.com/claude-code) 용 스킬 `edh-modeling` 이 들어 있습니다.
EDH 텍스트를 만들어 주고, 실제 OpenJigWare 코드로 내보내서 관절 위치 · 축 · 가동범위 · 질량이 의도와 맞는지
검사합니다. 눈으로 봐서는 알 수 없는 EDH 실수를 숫자로 잡아내려는 것입니다. 원하면 브라우저 3D 로 띄워 줍니다.

**쓰는 법**

- 이 저장소를 받아 그 폴더에서 Claude Code 를 열면 바로 쓸 수 있습니다. (`.claude/skills/edh-modeling`)
- 다른 작업 폴더에서도 쓰려면 플러그인으로 설치합니다.
  ```
  claude plugin marketplace add ojw5014/MakeURDF
  claude plugin install makeurdf@makeurdf
  ```

**이렇게 말하면 됩니다**

- "EDH 텍스트로 평행 링크 1개를 만들어 줘. 바닥 피벗 간격 30mm, 두 링크 길이 120mm, 처음 각도 아래로 45도, 모터 번호 1."
- "Fusion 에서 뽑은 부품 STL 과 관절 표가 있어. MakeUrdf 에 넣을 EDH 로 만들어 줘."
- "이 EDH 를 내보내면 질량이 이상해. 어디가 틀렸는지 봐 줘."

- "이 EDH 를 3D 로 띄워 줘."

**두 가지 길**

| 길 | 운영체제 | 필요한 것 | 되는 것 |
|---|---|---|---|
| MakeUrdf | Windows | 이 저장소의 `bin/Release`, .NET Framework 4 | 관절 · 질량 · 충돌 검사, `.ojw` 저장 |
| OpenJigWareNet | Windows · Linux · macOS | `pip install openjigware` | 관절 검사, 브라우저 3D 보기 |

OpenJigWareNet 길의 내보내기는 현재(openjigware 0.5.5) 뼈대를 질량 · 충돌에 넣으므로, 시뮬레이션용 질량은 MakeUrdf 길에서 뽑습니다.
공통으로 Python 3.10 이상과 `numpy` · `trimesh` 가 필요하고, `mujoco` · `pybullet` · `Pillow` 는 있으면 그 검사와 그림까지 만듭니다.

## 라이선스 / 문의

OpenJigWare — <https://github.com/ojw5014>
