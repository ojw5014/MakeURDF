// ================================================================
// 로봇팔 세팅 탭 — 로봇 정의 페이지 · 실습 카드 · 수직 눈 확인 (2026-10-04)
//   측정·실습이 쓰는 로봇 정의 = ① 공구 끝 (IK 수식 체인의 끝 — 첫 '!' 바로 앞 DH 줄, '!' 가 없으면 체인 끝)
//   ② 꺾는 손목 (공구를 바닥으로 수직으로 꺾는 관절 — 공구 끝 앞 마지막 관절)
//   ③ 바닥으로 수직 (공구축 = 손목 원점 → 공구 끝 이 3D 의 −Z 일 때의 관절 합 피치1 + 피치2 + 손목 = downsum).
//     10-13: 보통은 자동 — 3D FK 로 잰 값 (DLL SagDef_Check 의 DownSumMeasDeg) 을 읽기만 하는 줄로 보인다 (입력 없음, sagarm.txt downsum=auto).
//     고급 보기의 '직접 정함' 체크를 켜면 숫자 칸이 보이고 그 값을 쓴다 (V7 대조 — 예전 파일의 downsum=90 은 직접 정함으로 읽힌다).
//   정본은 <urdf>\sagarm.txt 의 7키 (robot·func·posids·wrist·holdids·tcplen·downsum — DLL CSagArmSetup). 다른 곳은 채워 쓰거나 대조만 한다.
//   확인·계산은 전부 DLL (Ojw.C3d.SagDef_* — COjw_12_3D_SagDef.cs): 칸이 바뀔 때마다 후보 정의를 지금 3D 와 대조하고 (캐시 — 가볍다)
//   맞을 때만 [확인·저장]. 저장은 고급 페이지 입력과 같은 길 — 파일과 맞춤(ArmSetup_SyncCfg) → DLL 키 규칙(ArmSetup_CheckCfg) → sagarm.txt (ArmSetup_SaveCfg),
//   저장하지 못하면 대화창으로 까닭. [확인·저장] 이 꺼져 있으면 상태 줄·툴팁이 까닭을 말한다 (저장된 정의와 같음 = 저장할 것 없음 / 3D 와 맞지 않음 / 작업 중).
//   계획 기구학은 지금 3D 의 수식으로 맞춘다 (DLL SagRun_Prepare — UI 스레드, 3D 컨트롤은 DLL 이 처음 한 번만 만들고 DH 행이 바뀌면 수식만 바꾼다):
//   로봇팔 세팅 탭을 보고 있을 때 3D 모델을 다시 해석하면 MakeAll 끝에서 (ArmDef_ModelChanged), 아니면 탭을 볼 때·작업 전에. 맞추지 못하면 로그에 ★ 까닭.
//   본보기 = <urdf>\sagarm_defs\<이름>.txt (정의 7키만) — 고르면 칸만 채운다 (저장 안 함). 작업은 본보기를 읽지 않는다.
//   3D 표시 (DLL ToolMark_Set — 공구 끝 빨강 · 공구축 초록(수직)/파랑 · 손목 주황): 로봇팔 세팅 탭에서 이 페이지를 보는 동안은 고치는 중인 후보 정의로,
//   탭 안의 다른 페이지에서는 실습 카드의 [3D 표시] 체크와 저장된 정의로, 탭 밖이면 끔. 수직 눈 확인 대화창이 떠 있는 동안은 그 작업의 정의로 늘 켠다.
//   수직 눈 확인 (선택 사항 — 10-15): 이 페이지의 [수직 눈 확인] 이 눈 확인만 하는 작업(DLL SagPrac_EyeJob — 펼치기 → 묻기 →
//   기록 → 원위치, 바닥은 누르지 않고 실습 진행은 그대로)을 띄운다 — 실물은 확인창 [예] 뒤에만 (기본 [아니오]), 연결이 없으면 3D 로만 미리 본다 (기록 없음).
//   작업 스레드로 묻고 → UI 스레드로 Invoke 해 대화창 (기본 [아니오]). 실습·③ 측정·⑤ 닿기 시험은 기록이 없어도 시작한다 (묻지 않는다).
//   10-13: 묻는 자리는 베이스 가까운 반경 130 (먼 자리는 처짐이 펜을 기울인다), DLL 이 엔코더로 공구를 수직으로 붙잡은 뒤 묻는다.
//   [아니오] 면 손목 미세 조정 창 (Prac_EyeFine — 코드로 만든 작은 비모달 창, 작업 스레드가 요청을 기다린다: −0.5/−0.1/+0.1/+0.5°·0 으로·[수직임]·[취소]·[중단]).
//   10-15: [수직임] 은 손목 영점을 고치지 않는다 — 그때의 엔코더 공구 기울기로 '손목 공구 기울기 보정' 을 배운다 (엔코더 밖 기울기 — 영점·펜 장착·브래킷 등,
//     DLL 이 맞추고 판정). 지금 걸린 보정과 다르면 (결과 EyeAns "기울기") 끝난 뒤 묻고 (기본 [아니오]) → DLL SagRun_TiltApply (적용 중 처짐 보정 모델에 넣기 —
//     백업 + 1초 전환, 모델이 없으면 기울기만 있는 모델) → 눈 확인 기록 (ArmDef_EyeTiltFix). '먼 자리도 재기' (chkDefEyeFar) 면 반경 250 에서도 재어 자세 항까지.
//     [기울기 보정 지우기] (btnDefTiltClear) = 적용 중 모델에서 그 항만 지운다 (DLL SagRun_TiltClear — 백업 + 1초 전환, 모터 영점은 그대로) → 눈 확인은 다시.
//     지금 걸린 보정은 lblDefTilt 에 ("공구 기울기 보정 +5.2° (일정)").
//   10-15: 눈 확인 관문을 없앴다 (예전 ArmDef_EyeGate) — 실습 1단계가 기록의 기울기 서명을 지워 2단계가 늘 '눈 확인 전' 으로 거절됐다.
//   카드·이 페이지의 눈 확인 줄은 '안 함 (선택)' 을 회색으로 보인다.
//   UI 스레드는 작업을 기다리지 않으므로 (ArmSetup_Run → Extra_Run 스레드) 서로 멈추지 않는다.
//   컨트롤은 Main.Designer.cs 에 있다 (tabArmSetup → tabArmInner → tabArmDef '로봇 정의', 카드는 tabArmPrac).
//   꺾는 손목 없음 (10-13): ② 콤보 끝의 '없음 (꺾는 손목 없음)' = sagarm.txt wrist=none (DLL WristID −1). 공구 끝 = 피치 관절 체인 끝 (공구 끝 거리는 팔꿈치에서),
//   ③ 은 해당 없음 (숫자 칸·'직접 정함' 끔), 수직 눈 확인 해당 없음 ([수직 눈 확인] 끔 — DLL 작업 입구는 로그 한 줄 남기고 통과), 손목 수직 유지 끔.
// ================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using OpenJigWare;

namespace MakeUrdf
{
    public partial class Main
    {
        private bool m_bArmDefInit = false;               // 정의 페이지 준비됨 (ArmDef_Init)
        private bool m_bArmDefUiSync = false;             // 정의 칸을 코드로 바꾸는 중 (이벤트 무시)
        private bool m_bArmDefDownEdited = false;         // ③ 을 사용자가 고침 — 구조(① ②·베이스·피치)가 바뀌어도 3D 에서 잰 값으로 다시 채우지 않는다
        private bool m_bArmDefLenEdited = false;          // 공구 끝 거리(고급)를 사용자가 고침 — 같은 규칙
        private bool m_bArmDefCanSave = false;            // 후보 정의가 3D 와 맞고 저장된 정의와 다름 ([확인·저장] — 놀 때만 켠다)
        private Ojw.C3d.CSagArmCfg m_ArmDefCand = null;   // 칸의 후보 정의 (칸을 읽지 못하면 null)
        private Ojw.C3d.CSagDefCheck m_ArmDefChk = null;  // 그 확인 (DLL SagDef_Check)
        private bool m_bArmEyeAsking = false;             // 수직 눈 확인 대화창이 떠 있음 — 3D 표시를 그 작업의 정의로 켠다
        private Ojw.C3d.CSagArmCfg m_ArmEyeCfg = null;    // 그 작업의 정의
        private string m_strArmPrepWhy = "";              // 마지막으로 계획 기구학을 지금 3D 로 맞추지 못한 까닭 (같은 까닭은 로그에 한 번)
        private string m_strArmDefSaveTip = "";           // [확인·저장] 툴팁 — 꺼진 까닭 또는 하는 일 (ArmDef_Labels 가 정한다)
        private bool m_bArmDefSaveTipShown = false;       // 꺼진 [확인·저장] 위 툴팁을 띄웠다 (ArmDef_SaveTipMove)
        private Form m_frmArmEyeFine = null;              // 손목 미세 조정 창 (수직 눈 확인 [아니오] 뒤 — 작업 스레드가 띄우고 닫는다, Prac_EyeFine)
        private readonly List<int> m_lstArmDefFuncs = new List<int>();          // cmbDefTcp 항목의 수식 번호
        private readonly List<int> m_lstArmDefWrists = new List<int>();         // cmbDefWrist 항목의 관절 번호 (−1 = 없음 — 꺾는 손목 없음)
        private const int ARMDEF_NO_SEL = -2;             // ② 에서 고른 것이 없음 (−1 은 '없음 (꺾는 손목 없음)' 항목)
        private const string ARMDEF_WRIST_NONE = "없음 (꺾는 손목 없음)";
        private string m_strArmDefEyeTip = null;          // [수직 눈 확인] 의 본래 툴팁 (손목 없음이면 까닭으로 바꾼다)
        private readonly List<string> m_lstArmDefPresets = new List<string>();  // cmbDefPreset 항목 [2..] 의 본보기 파일 (전체 경로)
        private const int ARMDEF_PRESET_FIRST = 2;        // cmbDefPreset: [0] 지금 설정 (sagarm.txt) · [1] OMX follower (내장) · [2..] 본보기 파일
        // 수직 눈 확인 안내 (기록이 없을 때 — 실습 카드 툴팁·정의 페이지 눈 확인 줄 툴팁). 10-15: 선택 사항
        private const string ARMDEF_EYE_HOWTO = "수직 눈 확인 안 함 — 선택 사항입니다 (실습·측정은 이 확인 없이 합니다). 하고 싶으면 '로봇 정의' 페이지의 [수직 눈 확인] — 팔을 베이스 가까운 자리 위 옮기는 높이에서 수직 자세로 펼쳐 (엔코더로 수직을 붙잡고) 실물 펜이 수직인지 묻고, 기울어 있으면 그 기울기를 '공구 기울기 보정' 으로 배웁니다 (바닥은 누르지 않고 실습 진행은 그대로)";

        // ════════════════════════════════════════════════════════════
        // 실패 안내·실습 카드
        // ════════════════════════════════════════════════════════════

        /// <summary>정의 확인 실패 종류별 안내 — 작업 버튼이 꺼진 까닭 뒤에 (실습 안내 줄·실습 확인창·고급 페이지 맨 아래 줄)</summary>
        private static string ArmDef_KinHint(Ojw.C3d.ESagDefFail kind)
        {
            switch (kind)
            {
                case Ojw.C3d.ESagDefFail.NoModel: return "3D 에 로봇 모델(수식)이 없습니다 — 로봇 모델을 불러온 뒤 이 탭을 다시 여십시오 (OMX follower 는 예제 5·6)";
                case Ojw.C3d.ESagDefFail.Def: return "'로봇 정의' 페이지([정의 바꾸기])에서 고치십시오";
                case Ojw.C3d.ESagDefFail.Model:
                case Ojw.C3d.ESagDefFail.Changed: return "3D 가 바뀌었습니다 — 이 탭을 다시 여십시오";
                case Ojw.C3d.ESagDefFail.NoKin: return "앱을 다시 켜십시오";
                default: return "이 탭을 다시 여십시오";
            }
        }

        /// <summary>까닭 + 종류별 안내 (" — " 로 잇는다). 까닭이 이미 그 안내(또는 안내의 끝 말 — '이 탭을 다시 여십시오' 등)를 담고 있으면 까닭만 —
        /// 같은 말을 두 번 보이지 않는다 (DLL 의 '계획 기구학을 만들지 못했습니다 — 앱을 다시 켜십시오' 같은 글)</summary>
        private static string ArmDef_WhyHint(string why, Ojw.C3d.ESagDefFail kind)
        {
            string h = ArmDef_KinHint(kind);
            if (string.IsNullOrEmpty(why)) return h;
            int k = h.LastIndexOf(" — ", StringComparison.Ordinal);
            string tail = (k >= 0) ? h.Substring(k + 3) : h;
            if (why.IndexOf(h, StringComparison.Ordinal) >= 0 || why.IndexOf(tail, StringComparison.Ordinal) >= 0) return why;
            return why + " — " + h;
        }

        /// <summary>실습 카드 (lblPracDef) — 정의 확인 상태 · 꺾는 손목 · 수직 눈 확인 (쉬운 말). 툴팁 = DLL 확인 요약·숫자·눈 확인 시각.
        /// 확인 상태는 탭을 볼 때·3D 모델이 바뀔 때의 기구학 확인 (m_bArmKinOk·m_eArmKinKind), 눈 확인은 실습 상태 파일 (DLL SagPrac_EyeNeeded)</summary>
        private void Prac_DefLine()
        {
            if (IsDisposed) return;
            CultureInfo ci = CultureInfo.InvariantCulture;
            Ojw.C3d.CSagArmCfg arm = (m_ArmCfg != null) ? m_ArmCfg.Arm : null;
            string s, eye = "";
            Color c;
            bool bEyeNeed = true;
            Ojw.C3d.CSagDefCheck chk = null;
            try
            {
                if (m_C3d != null && arm != null)
                {
                    if (m_strArmCfgDir != null) bEyeNeed = m_C3d.SagPrac_EyeNeeded(m_strArmCfgDir, m_ArmConn, arm, out eye);
                    chk = m_C3d.SagDef_Check(arm);
                }
            }
            catch (Exception ex) { eye = ""; chk = null; ArmMotor_Log("실습 카드 오류: " + ex.Message); }
            if (arm != null && m_bArmKinOk)
            {
                s = arm.NoWrist ? "로봇 정의 확인됨 · 꺾는 손목 없음"
                                : "로봇 정의 확인됨 · 손목 " + arm.WristID.ToString(ci) + "번" + (bEyeNeed ? "" : " · 수직 눈 확인 끝");   // 눈 확인은 선택 — 안 했으면 말하지 않는다 (10-15)
                c = Color.DarkGreen;
            }
            else if (m_strArmKinWhy == null || m_strArmKinWhy.Length == 0)
            {
                s = "로봇 정의 확인 전 — 이 탭을 다시 여십시오";
                c = SystemColors.GrayText;
            }
            else
            {
                switch (m_eArmKinKind)
                {
                    case Ojw.C3d.ESagDefFail.NoModel: s = "★3D 에 로봇 모델 없음"; break;
                    case Ojw.C3d.ESagDefFail.Model:
                    case Ojw.C3d.ESagDefFail.Changed: s = "★3D 가 바뀜 — 이 탭을 다시 여십시오"; break;
                    case Ojw.C3d.ESagDefFail.NoKin: s = "★계획 기구학 없음 — 앱을 다시 켜십시오"; break;
                    default: s = "★로봇 정의 확인 안 됨 — [정의 바꾸기]"; break;
                }
                c = Color.Firebrick;
            }
            string tip;
            if (!m_bArmKinOk && m_strArmKinWhy != null && m_strArmKinWhy.Length > 0)   // 맞지 않으면 까닭 + 안내 한 줄 (DLL 요약은 같은 까닭이라 빼고 숫자만)
                tip = "★" + ArmDef_WhyHint(m_strArmKinWhy, m_eArmKinKind) + ((chk != null && chk.Detail.Length > 0) ? "\r\n" + chk.Detail : "");
            else tip = (chk != null) ? chk.Summary + ((chk.Detail.Length > 0) ? "\r\n" + chk.Detail : "") : "";
            if (arm != null && arm.NoWrist) tip += ((tip.Length > 0) ? "\r\n" : "") + eye + " — 공구 기울기가 자세마다 바뀌어 묻지 않습니다 (실물 작업은 이 확인 없이 시작)";
            else tip += ((tip.Length > 0) ? "\r\n" : "") + (bEyeNeed ? ARMDEF_EYE_HOWTO : eye + " — 다시 하려면 '로봇 정의' 페이지의 [수직 눈 확인]");
            if (lblPracDef.Text != s) lblPracDef.Text = s;
            if (lblPracDef.ForeColor != c) lblPracDef.ForeColor = c;
            tipArmExp.SetToolTip(lblPracDef, tip);
            bool bLink = false;                                              // [눈 확인하기] 링크는 감춘다 (10-15 — 눈 확인은 선택 사항, '로봇 정의' 페이지에서)
            if (lnkPracEye.Visible != bLink) lnkPracEye.Visible = bLink;
            ArmDef_EyeLabel(bEyeNeed, eye);
            ArmDef_TiltLabel();
        }

        /// <summary>정의 페이지의 공구 기울기 보정 줄 (lblDefTilt) — 적용 중 모델의 손목 공구 기울기 보정 (DLL SagPrac_TiltText). 손목 없음은 해당 없음</summary>
        private void ArmDef_TiltLabel()
        {
            if (IsDisposed) return;
            string s = "";
            try { s = (m_C3d != null) ? m_C3d.SagPrac_TiltText() : ""; } catch { s = ""; }
            bool bOn = m_C3d != null && m_C3d.SagPrac_HasTilt;
            ArmSetup_SetLabel(lblDefTilt, s, bOn ? Color.DarkGreen : SystemColors.GrayText);
            tipArmExp.SetToolTip(lblDefTilt, (bOn ? s + " — 적용 중 처짐 보정 모델의 항: 출력 단이 손목 명령에서 τ 를 빼 실물 공구를 수직으로 둔다 (+ = 공구 끝이 베이스 쪽)"
                                                  : "공구 기울기 보정 없음 — 수직 눈 확인 [수직임] 으로 배울 수 있다") +
                                         "\r\n엔코더 밖 기울기 (영점·펜 장착·브래킷 등) — 모터 영점과 별개");
        }

        /// <summary>정의 페이지의 눈 확인 줄 (lblDefEye — [수직 눈 확인] 옆): 끝 (시각, 초록) / ★확인 전 (빨강). 툴팁 = 하는 곳·하는 일</summary>
        private void ArmDef_EyeLabel(bool bNeed, string eye)
        {
            if (IsDisposed) return;
            if (m_ArmCfg != null && m_ArmCfg.Arm.NoWrist)                     // 꺾는 손목 없음 — 해당 없음 (DLL SagPrac_EyeNeeded 의 글)
            {
                string sn = (eye != null && eye.Length > 0) ? eye : Ojw.C3d.SAGPRAC_EYE_NA;
                ArmSetup_SetLabel(lblDefEye, sn, SystemColors.GrayText);
                tipArmExp.SetToolTip(lblDefEye, sn + " — 꺾는 손목이 없어 공구 기울기가 자세마다 바뀝니다 ('바닥으로 수직' 자세가 없음). 실물 ③ 측정·⑤ 닿기 시험·실습은 이 확인 없이 시작합니다");
                return;
            }
            string s = bNeed ? "수직 눈 확인 안 함 (선택 사항)" : ((eye != null && eye.Length > 0) ? eye : "수직 눈 확인 끝");
            ArmSetup_SetLabel(lblDefEye, s, bNeed ? SystemColors.GrayText : Color.DarkGreen);
            tipArmExp.SetToolTip(lblDefEye, bNeed ? ARMDEF_EYE_HOWTO : s + " — 저장된 정의·지금 모터 영점·공구 기울기 보정으로 확인함 (선택 사항 — 영점·정의·기울기 보정을 바꾸면 기록은 '안 함' 으로)");
        }

        // ════════════════════════════════════════════════════════════
        // 수직 눈 확인만 ([수직 눈 확인] · 실습 카드 [눈 확인하기] — DLL SagPrac_EyeJob)
        // ════════════════════════════════════════════════════════════

        /// <summary>[수직 눈 확인] (정의 페이지) — 연결이 있으면 실물 (확인창 [예] 뒤에만), 없으면 3D 로만 미리 보기 (까닭을 묻고)</summary>
        private void btnDefEye_Click(object sender, EventArgs e)
        {
            bool bConn = m_ArmConn != null && m_ArmConn.IsConnected;
            ArmDef_EyeRun(!bConn, true);
        }

        /// <summary>[눈 확인하기] (실습 카드, 기록이 없을 때만 보임) — [3D만] 체크대로 (실물은 확인창 [예] 뒤에만)</summary>
        private void lnkPracEye_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) { ArmDef_EyeRun(chkPracDry.Checked, false); }

        /// <summary>수직 눈 확인만 (DLL SagPrac_EyeJob — 정의 확인 → 펼치기 (베이스 가까운 자리 반경 130 위, 옮기는 높이, 바닥으로 수직 자세) → 실물은 엔코더로 공구를 수직으로
        /// 붙잡기 → 묻기 → [예] 면 기록 / [아니오] 면 손목 미세 조정 → 원위치·토크 시작 상태. 바닥은 누르지 않고 실습 진행은 그대로).
        /// 저장된 정의(sagarm.txt)로 한다 — 정의 페이지에 저장하지 않은 칸이 있으면 알리고 멈춘다.
        /// 놀 때만, 작업 전 공통 확인(Prac_Prepare — 계획 기구학·설정 맞춤·정의와 3D)을 지나야. 실물: 시작 전 경고(ArmSetup_CheckStart) → 확인창 (기본 [아니오]) →
        /// 연결 다시 확인. 3D 만: bAskDry 면 까닭(연결 없음)을 알리고 묻는다. 작업은 실습·고급 페이지와 같은 길 (Prac_Start → ArmSetup_Run 잠금·로그 창·[중단]),
        /// 묻는 대화창은 Prac_EyeAsk, 미세 조정 창은 Prac_EyeFine, 끝난 뒤 처리는 Prac_After (공구 기울기 보정 제안 → ArmDef_EyeTiltFix, 실패면 까닭) → 카드·이 페이지의 눈 확인 줄.
        /// '먼 자리도 재기' (chkDefEyeFar) 면 반경 250 에서도 (DLL CSagPracCfg.EyeFar)</summary>
        private void ArmDef_EyeRun(bool bDry, bool bAskDry)
        {
            const string T = "수직 눈 확인";
            if (ArmSetup_AnyBusy())
            {
                ArmMotor_MsgBox(T + " — 로봇팔이 동작 중입니다 (작업·조그·⑨·3D 모션). 끝난 뒤 다시 누르십시오.", MessageBoxIcon.Information);
                return;
            }
            Ojw.C3d.CSagArmCfg arm;
            string strDir;
            if (!Prac_Prepare(T, out arm, out strDir)) return;
            if (arm.NoWrist)
            {
                ArmMotor_MsgBox(T + " — " + Ojw.C3d.SAGPRAC_EYE_NA + ".\r\n꺾는 손목이 없는 팔은 공구 기울기가 자세마다 바뀌어 '바닥으로 수직' 자세가 없습니다. 실물 ③ 측정·⑤ 닿기 시험·실습은 이 확인 없이 시작합니다.", MessageBoxIcon.Information);
                return;
            }
            if (ArmDef_PageShown() && m_ArmDefCand != null && !ArmDef_Same(m_ArmDefCand, m_ArmCfg.Arm))
            {
                ArmMotor_MsgBox(T + " — 이 페이지에 저장하지 않은 칸이 있습니다.\r\n수직 눈 확인은 저장된 정의(" + Ojw.C3d.CSagArmSetup.FILE + ")로 합니다. " +
                                "먼저 [확인·저장] 을 누르거나, 본보기에서 '지금 설정' 을 골라 칸을 되돌린 뒤 다시 누르십시오.", MessageBoxIcon.Information);
                return;
            }
            string strEye;
            bool bNeed = m_C3d.SagPrac_EyeNeeded(strDir, bDry ? null : m_ArmConn, arm, out strEye);
            Ojw.C3d.CSagPracCfg pcfg = new Ojw.C3d.CSagPracCfg();      // 눈 확인 자리·자동 수직 유지·미세 조정 (DLL 기본값 — 반경 130, 요 0)
            pcfg.EyeFar = chkDefEyeFar.Checked;                         // 먼 자리(반경 250)에서도 — 두 점으로 공구 기울기의 자세 항 (10-15)
            string strFar = pcfg.EyeFar ? string.Format(CultureInfo.InvariantCulture, "· 그다음 먼 자리 (반경 {0:0}, 같은 높이 규칙) 에서 한 번 더 묻습니다 — 두 자리로 기울기가 자세에 따라 바뀌는지 맞춥니다\r\n", pcfg.EyeFarRadius) : "";
            if (bDry)
            {
                if (bAskDry && !ArmMotor_Confirm(T + " — 연결이 없어 3D 로만 미리 봅니다 (실물은 움직이지 않고 기록·적용하지 않음).\r\n\r\n" +
                                                 string.Format(CultureInfo.InvariantCulture, "· 3D 팔이 휴지 자세에서 펼쳐 베이스 가까운 자리 (반경 {0:0}) 위 옮기는 높이에서 '바닥으로 수직' 자세로 멈춥니다\r\n", pcfg.EyeRadius) +
                                                 "· [아니오] 를 고르면 손목 미세 조정 창과 공구 기울기 보정 계산을 미리 볼 수 있습니다\r\n" + strFar +
                                                 "· 실물로 하려면 위 연결 줄에서 먼저 연결한 뒤 다시 누르십시오\r\n\r\n[예] 3D 로 보기   [아니오] 취소", T)) return;
            }
            else
            {
                if (!ArmSetup_CheckStart(T, arm)) return;                // 연결 없음·구성 바뀜이면 알리고 멈춘다 (방향 확인 안 된 축은 계속/취소)
                bool bTq = m_ArmConn != null && m_ArmConn.IsTorqueOn;
                string s = T + " — 로봇팔이 실제로 움직입니다.\r\n\r\n" +
                           string.Format(CultureInfo.InvariantCulture, "· 휴지 자세에서 펼쳐 베이스 가까운 자리 (반경 {0:0}) 위 옮기는 높이에서 '바닥으로 수직' 자세로 멈춥니다 — 바닥은 누르지 않습니다\r\n", pcfg.EyeRadius) +
                           "· 엔코더로 공구를 수직으로 붙잡은 뒤 (손목만 조금 움직임) '실물 펜이 바닥에 수직입니까?' 를 묻습니다 — 옆과 앞에서 보고 답하십시오\r\n" +
                           "· [예] 면 기록, [아니오] 면 손목 미세 조정 창 — 손목을 0.1·0.5° 씩 천천히 기울여 수직을 맞추고 [수직임] (그 기울기를 '공구 기울기 보정' 으로 배워 넣을지 묻습니다 — 모터 영점은 바꾸지 않음)\r\n" +
                           strFar +
                           "· 지금 " + m_C3d.SagPrac_TiltText() + (m_C3d.SagPrac_HasTilt ? " — 이 보정을 건 채 봅니다 ([예] 면 이 보정을 확인)" : "") + "\r\n" +
                           "· " + (bNeed ? "이 로봇·정의·모터 영점·공구 기울기 보정으로 아직 확인하지 않았습니다 (선택 사항)" : strEye + " — 다시 확인합니다") + " · 실습 진행(단계·결과)은 바뀌지 않습니다\r\n" +
                           ArmSetup_PortLine(arm) + ArmSetup_PathLine(arm) +
                           (bTq ? "· 토크는 이미 켜져 있음 — 끝나면 휴지 자세로 돌아가 토크 ON 그대로\r\n" : "· 지금 자세(휴지)를 읽어 두고 토크를 켭니다 — 끝나면 그 자세로 돌아가 토크를 끕니다\r\n") +
                           "· 팔 둘레를 비우고 손을 떼십시오. [중단] 은 언제든 — 원위치합니다.\r\n\r\n[예] 시작   [아니오] 취소";
                if (!ArmMotor_Confirm(s, T)) return;
                if (!ArmSetup_CheckConn(T)) return;
            }
            Ojw.C3d.DSagEyeAsk eyeAsk = Prac_EyeAsk(arm);              // 묻는 대화창 (기본 [아니오]) — 묻는 동안 3D 표시를 이 정의로
            Ojw.C3d.DSagEyeFine eyeFine = Prac_EyeFine(arm);           // [아니오] 뒤 손목 미세 조정 창 (비모달 — 작업 스레드가 요청을 기다린다)
            Prac_Start(T, bDry, false, delegate(Ojw.CSim2Real.DLog log, Ojw.CSim2Real.DIsStopped stop)
            {
                return m_C3d.SagPrac_EyeJob(m_ArmConn, arm, pcfg, strDir, bDry, eyeAsk, eyeFine, log, stop);
            });
        }

        /// <summary>계획 기구학을 지금 3D 로 맞춘다 (DLL SagRun_Prepare — UI 스레드, 작업·학습·계획 중이면 DLL 이 바꾸지 않는다).
        /// 맞추지 못하면 로그에 ★ 까닭 (같은 까닭은 한 번 — 정의 확인·작업 입구가 거절하며 같은 까닭을 보인다). 시작 때 준비하지 못했으면 하지 않는다</summary>
        private void ArmDef_Prepare()
        {
            if (!m_bArmPrepared || m_C3d == null || IsDisposed) return;
            string why;
            bool bOk;
            try { bOk = m_C3d.SagRun_Prepare(out why); }
            catch (Exception ex) { bOk = false; why = "★오류: " + ex.Message; }
            if (bOk) { m_strArmPrepWhy = ""; return; }
            if (why == m_strArmPrepWhy) return;
            m_strArmPrepWhy = why;
            ArmMotor_Log("★계획 기구학 — " + why);
        }

        private void chkPracDefShow_CheckedChanged(object sender, EventArgs e) { ArmDef_UpdateMark(); }

        private void btnPracDef_Click(object sender, EventArgs e) { tabArmInner.SelectedTab = tabArmDef; }

        // ════════════════════════════════════════════════════════════
        // 3D 표시·3D 모델이 바뀜
        // ════════════════════════════════════════════════════════════

        /// <summary>로봇팔 세팅 탭을 보고 있나 (바깥 탭)</summary>
        private bool ArmDef_TabShown() { return tabRight.SelectedTab == tabArmSetup; }

        /// <summary>정의 페이지를 보고 있나 (로봇팔 세팅 탭 + 안쪽 탭 '로봇 정의')</summary>
        private bool ArmDef_PageShown() { return ArmDef_TabShown() && tabArmInner.SelectedTab == tabArmDef; }

        /// <summary>3D 표시 (DLL ToolMark_Set — 공구 끝·공구축·꺾는 손목) — 수직 눈 확인 중이면 그 작업의 정의로 켬, 로봇팔 세팅 탭 밖이면 끔,
        /// 정의 페이지를 보는 동안은 후보 정의로 켬 (칸을 읽지 못하면 저장된 정의), 탭 안의 다른 페이지에서는 저장된 정의로 실습 카드 [3D 표시] 체크대로.
        /// 체크·탭(안·바깥)·정의가 바뀔 때마다, sagarm.txt 를 다시 읽은 뒤, 3D 모델이 바뀐 뒤</summary>
        private void ArmDef_UpdateMark()
        {
            if (IsDisposed || m_C3d == null) return;
            try
            {
                Ojw.C3d.CSagArmCfg saved = (m_ArmCfg != null) ? m_ArmCfg.Arm : null;
                Ojw.C3d.CSagArmCfg c;
                bool bShow;
                if (m_bArmEyeAsking) { c = (m_ArmEyeCfg != null) ? m_ArmEyeCfg : saved; bShow = true; }
                else if (!ArmDef_TabShown()) { c = saved; bShow = false; }
                else if (ArmDef_PageShown()) { c = (m_ArmDefCand != null) ? m_ArmDefCand : saved; bShow = true; }
                else { c = saved; bShow = chkPracDefShow.Checked; }
                m_C3d.ToolMark_Set(c, bShow && c != null);
            }
            catch (Exception ex) { ArmMotor_Log("3D 표시 오류: " + ex.Message); }
        }

        /// <summary>바깥 탭을 바꿀 때 (Main.cs tabRight_SelectedIndexChanged 끝) — 3D 표시를 탭에 맞춘다 (밖이면 끔)</summary>
        private void ArmDef_TopTabChanged()
        {
            if (IsDisposed) return;
            ArmDef_UpdateMark();
        }

        /// <summary>MakeAll 끝 (3D 모델을 다시 해석한 뒤) — 로봇팔 세팅 탭을 보고 있으면 계획 기구학을 새 수식으로 (ArmDef_Prepare: 작업·학습·계획 중이면 DLL 이
        /// 바꾸지 않는다, DH 행이 같으면 DLL 이 그대로 둔다) 하고 가벼운 기구학 확인 (정의 확인은 DLL 캐시 — 목록·계획 다시 읽기는 탭을 다시 볼 때), 정의 페이지면
        /// 콤보·확인. 탭 밖이면 계획 기구학은 탭을 볼 때 맞춘다 (만들기 탭의 끌기처럼 MakeAll 이 잦아도 가볍게). 3D 표시는 늘. 잠금 중이면 하지 않는다 (MakeAll 도 미룬다)</summary>
        private void ArmDef_ModelChanged()
        {
            if (m_bArmLocked || !m_bArmPrepared || m_C3d == null || IsDisposed) return;
            try
            {
                if (ArmDef_TabShown())
                {
                    if (!ArmSetup_AnyBusy()) ArmDef_Prepare();
                    if (m_ArmCfg != null && !ArmSetup_AnyBusy())
                    {
                        ArmSetup_CheckKin();
                        ArmSetup_StatusLine();
                        ArmSetup_UpdateEnable();
                    }
                    if (m_bArmDefInit && ArmDef_PageShown()) { ArmDef_RefreshLists(); ArmDef_Validate(); }
                }
                ArmDef_UpdateMark();
            }
            catch (Exception ex) { ArmMotor_Log("로봇 정의 — 3D 모델 바뀜 처리 오류: " + ex.Message); }
        }

        /// <summary>안쪽 탭을 바꿀 때 — 정의 페이지로 오면 계획 기구학을 지금 3D 로 (UI 스레드), 본보기·콤보 다시, 확인. 3D 표시도</summary>
        private void tabArmInner_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (m_bArmDefInit && ArmDef_PageShown())
            {
                try
                {
                    ArmDef_Prepare();
                    ArmDef_FillPresets(null);
                    ArmDef_RefreshLists();
                    ArmDef_Validate();
                }
                catch (Exception ex) { ArmMotor_Log("로봇 정의 페이지 갱신 오류: " + ex.Message); }
            }
            ArmDef_UpdateMark();
        }

        /// <summary>ArmSetup_OnShown 끝 — 정의 페이지의 콤보 항목을 지금 3D 로 (고른 값·고친 칸은 그대로), 확인, 3D 표시</summary>
        private void ArmDef_OnShown()
        {
            if (!m_bArmDefInit || IsDisposed) return;
            try { ArmDef_FillPresets(null); ArmDef_RefreshLists(); ArmDef_Validate(); }
            catch (Exception ex) { ArmMotor_Log("로봇 정의 페이지 갱신 오류: " + ex.Message); }
            ArmDef_UpdateMark();
        }

        // ════════════════════════════════════════════════════════════
        // 정의 페이지 — 준비·칸 채우기
        // ════════════════════════════════════════════════════════════

        /// <summary>ArmSetup_Init 끝 (Prac_Init 앞) — 본보기 목록, 칸 = 저장된 정의, 확인</summary>
        private void ArmDef_Init()
        {
            try
            {
                tabArmDef.MouseMove += new MouseEventHandler(ArmDef_SaveTipMove);       // 꺼진 [확인·저장] 의 까닭 툴팁 (꺼진 단추는 마우스 이벤트를 받지 않는다)
                tabArmDef.MouseLeave += new EventHandler(delegate(object s, EventArgs e) { if (m_bArmDefSaveTipShown) { m_bArmDefSaveTipShown = false; tipArmExp.Hide(tabArmDef); } });
                ArmDef_FillPresets(null);
                ArmDef_FillUi((m_ArmCfg != null) ? m_ArmCfg.Arm : Ojw.C3d.CSagArmSetup.OmxDef());
            }
            catch (Exception ex) { ArmMotor_Log("로봇 정의 페이지 준비 오류: " + ex.Message); }
            m_bArmDefInit = true;
            ArmDef_Validate();
        }

        /// <summary>정의 c → 칸. old 가 있으면 (sagarm.txt 를 밖에서 고쳐 다시 읽음 — ArmSetup_PutCfgUi) 칸이 아직 old 값 그대로일 때만 바꾼다 (고친 칸은 그대로).
        /// old 가 없으면 전부 바꾸고 본보기 콤보를 '지금 설정' 으로, ③·공구 끝 거리의 '사용자가 고침' 표시를 지운다</summary>
        private void ArmDef_FillUi(Ojw.C3d.CSagArmCfg c, Ojw.C3d.CSagArmCfg old = null)
        {
            if (c == null || IsDisposed) return;
            ArmDef_PutFields(c, old);
            if (old == null)
            {
                m_bArmDefDownEdited = m_bArmDefLenEdited = false;
                if (cmbDefPreset.Items.Count > 0 && cmbDefPreset.SelectedIndex != 0)
                {
                    m_bArmDefUiSync = true;
                    try { cmbDefPreset.SelectedIndex = 0; }
                    finally { m_bArmDefUiSync = false; }
                }
            }
            if (m_bArmDefInit) ArmDef_Validate();
            else ArmDef_UpdateMark();
        }

        /// <summary>칸에 값만 (콤보 항목은 지금 3D 에서 — 3D 에 없는 수식·체인 밖 손목도 '(3D 에 없음)'·'(체인 밖)' 항목으로 보인다 — 확인이 까닭을 말한다)</summary>
        private void ArmDef_PutFields(Ojw.C3d.CSagArmCfg c, Ojw.C3d.CSagArmCfg old)
        {
            int fNow = ArmDef_SelFunc(), wNow = ArmDef_SelWrist();
            int f = (old == null || fNow < 0 || fNow == old.FuncNumber) ? c.FuncNumber : fNow;
            int w = (old == null || wNow == ARMDEF_NO_SEL || wNow == old.WristID) ? c.WristID : wNow;
            m_bArmDefUiSync = true;
            try
            {
                ArmDef_SetFuncItems(f);
                ArmDef_SetWristItems(f, w);
                // ③ — 자동(NaN)이면 '직접 정함' 끔 (숫자 칸은 그대로 — 켜면 그 값 또는 3D 에서 잰 값), 숫자면 켬 + 그 값
                bool bMan = !float.IsNaN(c.DownSumDeg);
                bool bChkSame = old == null || chkDefDownManual.Checked == !float.IsNaN(old.DownSumDeg);   // 체크를 사용자가 바꾸지 않았다
                if (bChkSame && chkDefDownManual.Checked != bMan) chkDefDownManual.Checked = bMan;
                if (bMan)
                {
                    if (old == null || (bChkSame && float.IsNaN(old.DownSumDeg))) { if (txtDefDownSum.Text != ArmDef_Num(c.DownSumDeg)) txtDefDownSum.Text = ArmDef_Num(c.DownSumDeg); }
                    else if (!float.IsNaN(old.DownSumDeg)) ArmSetup_PutText(txtDefDownSum, ArmDef_Num(c.DownSumDeg), ArmDef_Num(old.DownSumDeg));
                }
                ArmSetup_PutText(txtDefName, (c.DefName == null) ? "" : c.DefName, (old != null) ? ((old.DefName == null) ? "" : old.DefName) : null);
                ArmSetup_PutText(txtDefBase, ArmDef_Base(c), (old != null) ? ArmDef_Base(old) : null);
                ArmSetup_PutText(txtDefPitch, ArmDef_Pitch(c), (old != null) ? ArmDef_Pitch(old) : null);
                ArmSetup_PutText(txtDefHold, ArmDef_Ints(c.HoldIDs), (old != null) ? ArmDef_Ints(old.HoldIDs) : null);
                ArmSetup_PutText(txtDefTcpLen, ArmDef_Len(c.TcpLenMm), (old != null) ? ArmDef_Len(old.TcpLenMm) : null);
            }
            finally { m_bArmDefUiSync = false; }
            ArmDef_DownUi();
        }

        /// <summary>공구 끝·손목 콤보 항목을 지금 3D 에서 다시 (고른 값은 그대로 — 고른 것이 없으면 저장된 정의의 값)</summary>
        private void ArmDef_RefreshLists()
        {
            Ojw.C3d.CSagArmCfg saved = (m_ArmCfg != null) ? m_ArmCfg.Arm : Ojw.C3d.CSagArmSetup.OmxDef();
            int f = ArmDef_SelFunc(), w = ArmDef_SelWrist();
            if (f < 0) f = saved.FuncNumber;
            if (w == ARMDEF_NO_SEL) w = saved.WristID;
            m_bArmDefUiSync = true;
            try { ArmDef_SetFuncItems(f); ArmDef_SetWristItems(f, w); }
            finally { m_bArmDefUiSync = false; }
        }

        /// <summary>① 콤보 — 3D 에서 글이 있는 수식 슬롯 (DLL SagDef_Formulas — 앱이 합쳐 둔 '전체 수식' 슬롯은 빠진다). f 가 없으면 '(3D 에 없음)' 항목을 더해 고른다</summary>
        private void ArmDef_SetFuncItems(int f)
        {
            int[] a = (m_C3d != null) ? m_C3d.SagDef_Formulas() : new int[0];
            cmbDefTcp.BeginUpdate();
            try
            {
                cmbDefTcp.Items.Clear();
                m_lstArmDefFuncs.Clear();
                foreach (int n in a) { cmbDefTcp.Items.Add("수식 " + n.ToString(CultureInfo.InvariantCulture) + " 끝"); m_lstArmDefFuncs.Add(n); }
                if (f >= 0 && !m_lstArmDefFuncs.Contains(f)) { cmbDefTcp.Items.Add("수식 " + f.ToString(CultureInfo.InvariantCulture) + " 끝 (3D 에 없음)"); m_lstArmDefFuncs.Add(f); }
                cmbDefTcp.SelectedIndex = m_lstArmDefFuncs.IndexOf(f);
            }
            finally { cmbDefTcp.EndUpdate(); }
        }

        /// <summary>② 콤보 — 수식 f 의 공구 끝 체인 관절 (DLL SagDef_ChainIDs — 베이스 쪽부터, '!' 뒤 관절은 없다) + 끝에 '없음 (꺾는 손목 없음)' (−1).
        /// w 가 체인 밖이면 '(체인 밖)' 항목을 더해 고른다</summary>
        private void ArmDef_SetWristItems(int f, int w)
        {
            int[] ch = (m_C3d != null && f >= 0) ? m_C3d.SagDef_ChainIDs(f) : new int[0];
            cmbDefWrist.BeginUpdate();
            try
            {
                cmbDefWrist.Items.Clear();
                m_lstArmDefWrists.Clear();
                foreach (int id in ch) { cmbDefWrist.Items.Add(id.ToString(CultureInfo.InvariantCulture) + "번"); m_lstArmDefWrists.Add(id); }
                if (w >= 0 && !m_lstArmDefWrists.Contains(w)) { cmbDefWrist.Items.Add(w.ToString(CultureInfo.InvariantCulture) + "번 (체인 밖)"); m_lstArmDefWrists.Add(w); }
                cmbDefWrist.Items.Add(ARMDEF_WRIST_NONE); m_lstArmDefWrists.Add(Ojw.C3d.CSagArmCfg.WRIST_NONE);
                cmbDefWrist.SelectedIndex = m_lstArmDefWrists.IndexOf(w);
            }
            finally { cmbDefWrist.EndUpdate(); }
        }

        /// <summary>본보기 콤보 — [0] 지금 설정 (sagarm.txt) · [1] OMX follower (내장) · [2..] <urdf>\sagarm_defs\*.txt (DLL CSagArmSetup.DefPresets).
        /// strSelect 가 있으면 그 파일을, 없으면 지금 고른 것을 다시 고른다</summary>
        private void ArmDef_FillPresets(string strSelect)
        {
            int k = cmbDefPreset.SelectedIndex;
            string keep = strSelect;
            if (keep == null && k >= ARMDEF_PRESET_FIRST && k - ARMDEF_PRESET_FIRST < m_lstArmDefPresets.Count) keep = m_lstArmDefPresets[k - ARMDEF_PRESET_FIRST];
            string[] a = (m_strArmCfgDir != null) ? Ojw.C3d.CSagArmSetup.DefPresets(m_strArmCfgDir) : new string[0];
            int nSel = (strSelect == null && k == 1) ? 1 : 0;
            m_bArmDefUiSync = true;
            cmbDefPreset.BeginUpdate();
            try
            {
                cmbDefPreset.Items.Clear();
                m_lstArmDefPresets.Clear();
                cmbDefPreset.Items.Add("지금 설정 (" + Ojw.C3d.CSagArmSetup.FILE + ")");
                cmbDefPreset.Items.Add(Ojw.C3d.CSagArmSetup.DEF_OMX + " (내장)");
                foreach (string p in a)
                {
                    if (keep != null && ArmSetup_SamePath(p, keep)) nSel = cmbDefPreset.Items.Count;
                    cmbDefPreset.Items.Add(Path.GetFileNameWithoutExtension(p));
                    m_lstArmDefPresets.Add(p);
                }
                cmbDefPreset.SelectedIndex = nSel;
            }
            finally { cmbDefPreset.EndUpdate(); m_bArmDefUiSync = false; }
            tipArmExp.SetToolTip(cmbDefPreset, "고르면 칸만 채웁니다 (저장 안 함) — [확인·저장] 을 눌러야 " + Ojw.C3d.CSagArmSetup.FILE + " 에 들어갑니다" +
                                 ((m_strArmCfgDir != null) ? "\r\n본보기 폴더: " + Path.Combine(m_strArmCfgDir, Ojw.C3d.CSagArmSetup.DEF_DIR) : ""));
        }

        // 칸 글 (정의 → 칸)
        private static string ArmDef_Num(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
        private static string ArmDef_Len(float f) { return float.IsNaN(f) ? "" : ArmDef_Num(f); }
        private static string ArmDef_Base(Ojw.C3d.CSagArmCfg c) { return (c.PosIDs != null && c.PosIDs.Length == 3) ? c.PosIDs[0].ToString(CultureInfo.InvariantCulture) : ""; }
        private static string ArmDef_Pitch(Ojw.C3d.CSagArmCfg c)
        {
            return (c.PosIDs != null && c.PosIDs.Length == 3) ? c.PosIDs[1].ToString(CultureInfo.InvariantCulture) + "," + c.PosIDs[2].ToString(CultureInfo.InvariantCulture) : "";
        }
        private static string ArmDef_Ints(int[] a)
        {
            if (a == null) return "";
            string[] s = new string[a.Length];
            for (int i = 0; i < a.Length; i++) s[i] = a[i].ToString(CultureInfo.InvariantCulture);
            return string.Join(",", s);
        }

        /// <summary>① 에서 고른 수식 번호 (없으면 −1)</summary>
        private int ArmDef_SelFunc()
        {
            int k = cmbDefTcp.SelectedIndex;
            return (k >= 0 && k < m_lstArmDefFuncs.Count) ? m_lstArmDefFuncs[k] : -1;
        }

        /// <summary>② 에서 고른 손목 관절 번호 (−1 = '없음 (꺾는 손목 없음)', 고른 것이 없으면 ARMDEF_NO_SEL)</summary>
        private int ArmDef_SelWrist()
        {
            int k = cmbDefWrist.SelectedIndex;
            return (k >= 0 && k < m_lstArmDefWrists.Count) ? m_lstArmDefWrists[k] : ARMDEF_NO_SEL;
        }

        // ════════════════════════════════════════════════════════════
        // 정의 페이지 — 칸 읽기·확인
        // ════════════════════════════════════════════════════════════

        /// <summary>칸 → 후보 정의 (저장된 설정의 사본에 정의 7키만 넣는다). 수를 읽지 못하면 false + why (쉬운 말). 값의 범위는 DLL 이 본다
        /// (확인 SagDef_Check, 저장 전 ArmSetup_CheckCfg). bMeasure = ③·공구 끝 거리를 읽지 않고 NaN (3D 에서 재려고)</summary>
        private bool ArmDef_ReadUi(out Ojw.C3d.CSagArmCfg cand, out string why, bool bMeasure = false)
        {
            cand = null; why = "";
            Ojw.C3d.CSagArmCfg c = (m_ArmCfg != null) ? m_ArmCfg.Arm.Clone() : new Ojw.C3d.CSagArmCfg();
            int f = ArmDef_SelFunc(), w = ArmDef_SelWrist();
            if (f < 0) { why = "① 공구 끝 수식을 고르십시오 (3D 에 수식이 없으면 로봇 모델부터)"; return false; }
            if (w == ARMDEF_NO_SEL) { why = "② 꺾는 손목을 고르십시오 (없는 팔이면 '" + ARMDEF_WRIST_NONE + "')"; return false; }
            float d = float.NaN, len = float.NaN;                  // ③ — NaN = 자동 (3D FK 로 잰다, 고급 보기 '직접 정함' 이 꺼져 있을 때). 손목 없음은 늘 NaN (해당 없음)
            if (!bMeasure && w >= 0 && chkDefDownManual.Checked && !ArmDef_Float(txtDefDownSum.Text, out d))
            { why = "고급 — ③ 직접 정한 수직 관절 합을 숫자로 넣으십시오 (예: 90, 소수점은 '.') — 또는 '직접 정함' 을 끄면 3D 에서 잽니다"; return false; }
            string n = txtDefName.Text.Trim();
            string wn = Ojw.C3d.CSagArmSetup.DefNameWhy(n);
            if (wn.Length > 0) { why = "고급 — 이름: " + wn; return false; }
            int[] b, p, h;
            if (!ArmDef_ParseInts(txtDefBase.Text, out b) || b.Length != 1) { why = "고급 — 베이스(요) 관절 번호를 정수 하나로 넣으십시오 (예: 11)"; return false; }
            if (!ArmDef_ParseInts(txtDefPitch.Text, out p) || p.Length != 2) { why = "고급 — 피치 관절 두 개를 쉼표로 넣으십시오 (베이스 쪽부터, 예: 12,13)"; return false; }
            if (!ArmDef_ParseInts(txtDefHold.Text, out h)) { why = "고급 — 토크만 관절을 쉼표로 나눈 정수로 넣으십시오 (예: 15,16 — 없으면 비움)"; return false; }
            if (!bMeasure && txtDefTcpLen.Text.Trim().Length > 0 && !ArmDef_Float(txtDefTcpLen.Text, out len))
            { why = "고급 — 공구 끝 거리를 숫자(mm)로 넣거나 비우십시오 (비우면 확인 안 함)"; return false; }
            c.DefName = n;
            c.FuncNumber = f;
            c.PosIDs = new int[] { b[0], p[0], p[1] };
            c.WristID = w;
            c.HoldIDs = h;
            c.TcpLenMm = len;
            c.DownSumDeg = d;
            cand = c;
            return true;
        }

        /// <summary>수 하나 (소수점은 '.', 쉼표·NaN·무한은 안 됨)</summary>
        private static bool ArmDef_Float(string s, out float f)
        {
            return float.TryParse((s == null) ? "" : s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out f) && !float.IsNaN(f) && !float.IsInfinity(f);
        }

        /// <summary>"12,13" → 정수 배열 (빈칸은 건너뜀 — 비었으면 빈 배열). 정수가 아닌 칸이 있으면 false</summary>
        private static bool ArmDef_ParseInts(string s, out int[] a)
        {
            a = new int[0];
            List<int> l = new List<int>();
            foreach (string t in ((s == null) ? "" : s).Split(','))
            {
                string u = t.Trim();
                if (u.Length == 0) continue;
                int n;
                if (!int.TryParse(u, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return false;
                l.Add(n);
            }
            a = l.ToArray();
            return true;
        }

        /// <summary>정의 7키가 같은가 (이름·수식·관절·토크만 관절·공구 끝 거리·수직 관절 합 — 자동(NaN)은 자동끼리만 같다)</summary>
        private static bool ArmDef_Same(Ojw.C3d.CSagArmCfg a, Ojw.C3d.CSagArmCfg b)
        {
            if (a == null || b == null) return a == b;
            return string.Equals((a.DefName ?? "").Trim(), (b.DefName ?? "").Trim(), StringComparison.Ordinal) && a.FuncNumber == b.FuncNumber &&
                   ArmDef_Ints(a.PosIDs) == ArmDef_Ints(b.PosIDs) && a.WristID == b.WristID && ArmDef_Ints(a.HoldIDs) == ArmDef_Ints(b.HoldIDs) &&
                   (a.TcpLenMm == b.TcpLenMm || (float.IsNaN(a.TcpLenMm) && float.IsNaN(b.TcpLenMm))) &&
                   (a.DownSumDeg == b.DownSumDeg || (float.IsNaN(a.DownSumDeg) && float.IsNaN(b.DownSumDeg)));
        }

        /// <summary>칸이 바뀔 때마다 — 후보 정의를 DLL 로 확인 (SagDef_Check — 캐시라 가볍다) 해 정보 라벨·상태 줄·툴팁·③ 라벨의 관절 번호,
        /// [확인·저장] 켬 조건 (확인됨 && 저장된 정의와 다름 && 놀 때), 3D 표시</summary>
        private void ArmDef_Validate()
        {
            if (!m_bArmDefInit || IsDisposed) return;
            Ojw.C3d.CSagArmCfg cand = null;
            Ojw.C3d.CSagDefCheck chk = null;
            string why = "";
            try
            {
                if (ArmDef_ReadUi(out cand, out why) && m_C3d != null) chk = m_C3d.SagDef_Check(cand);
            }
            catch (Exception ex) { chk = null; why = "★오류: " + ex.Message; }
            m_ArmDefCand = cand;
            m_ArmDefChk = chk;
            bool bDirty = cand != null && m_ArmCfg != null && !ArmDef_Same(cand, m_ArmCfg.Arm);
            m_bArmDefCanSave = chk != null && chk.Ok && bDirty;
            ArmDef_Labels(cand, chk, why, bDirty);
            ArmDef_UpdateEnable(!m_bArmLocked && !m_bArmRun);
            ArmDef_UpdateMark();
        }

        /// <summary>정보 라벨·상태 줄 (값은 DLL 확인 결과·DLL 함수의 글)</summary>
        private void ArmDef_Labels(Ojw.C3d.CSagArmCfg cand, Ojw.C3d.CSagDefCheck chk, string why, bool bDirty)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            int f = ArmDef_SelFunc(), w = ArmDef_SelWrist();
            // ① 공구 끝 — 손목에서 거리, 툴팁 = 공구 끝 DH 줄 원문
            string strTcp = (m_C3d != null && f >= 0) ? m_C3d.SagDef_TcpLine(f) : "";
            ArmSetup_SetLabel(lblDefTcpInfo, (chk != null && !float.IsNaN(chk.TcpLenMm)) ? string.Format(ci, (w < 0) ? "팔꿈치에서 {0:0.0} mm" : "손목에서 {0:0.0} mm", chk.TcpLenMm) : "", SystemColors.ControlText);
            string tipTcp = ((strTcp.Length > 0) ? "공구 끝 DH 줄: " + strTcp + "\r\n" : "") + "공구 끝(TCP) = 이 수식 체인의 끝 — 첫 '!' 바로 앞 DH 줄 ('!' 가 없으면 체인 마지막 DH 줄)";
            tipArmExp.SetToolTip(lblDefTcpInfo, tipTcp);
            tipArmExp.SetToolTip(cmbDefTcp, tipTcp);
            // ② 꺾는 손목 — 체인에서 자리, 툴팁 = 체인 차례
            int[] ch = (m_C3d != null && f >= 0) ? m_C3d.SagDef_ChainIDs(f) : new int[0];
            int iw = Array.IndexOf(ch, w);
            string sw;
            Color cw = SystemColors.ControlText;
            if (ch.Length == 0) sw = "";
            else if (w == Ojw.C3d.CSagArmCfg.WRIST_NONE)                      // 손목 없음 — 체인 = 베이스·피치 둘 뿐이어야 (DLL V3 가 같은 까닭을 말한다)
            {
                if (ch.Length == 3) sw = "공구 끝 = 피치 관절 체인 끝 (위치만 — 공구 기울기는 자세마다 바뀜)";
                else if (ch.Length > 3) { sw = "★체인에 관절이 더 있음 (" + ch[3].ToString(ci) + "번 …) — 꺾는 손목이면 그 관절을 고르십시오"; cw = Color.Firebrick; }
                else { sw = "★체인 관절이 3개보다 적음"; cw = Color.Firebrick; }
            }
            else if (iw < 0) { sw = "★공구 끝 체인 밖 관절"; cw = Color.Firebrick; }
            else if (iw < ch.Length - 1) { sw = "★공구 끝 앞 마지막 관절이 아님 (뒤에 " + ch[iw + 1].ToString(ci) + "번)"; cw = Color.Firebrick; }
            else sw = "공구 끝 바로 앞 관절";
            ArmSetup_SetLabel(lblDefWristInfo, sw, cw);
            string[] chs = new string[ch.Length];
            for (int i = 0; i < ch.Length; i++) chs[i] = ch[i].ToString(ci);
            string tipW = ((ch.Length > 0) ? "체인 (베이스 → 공구 끝): " + string.Join(" → ", chs) + "\r\n" : "") + "공구를 바닥으로 수직으로 꺾는 관절 — 공구 끝 앞 마지막 관절\r\n" +
                          "'" + ARMDEF_WRIST_NONE + "' = 손목이 없는 팔: 공구 끝 위치만 맞추고 (공구 기울기는 자세마다 바뀜) ③ 바닥으로 수직·손목 수직 유지·수직 눈 확인은 해당 없음";
            tipArmExp.SetToolTip(lblDefWristInfo, tipW);
            tipArmExp.SetToolTip(cmbDefWrist, tipW);
            // ③ 바닥으로 수직 — 관절 합의 관절 번호, 3D 에서 잰 값 (보통 화면 = 읽기만 하는 줄, 고급 보기 + '직접 정함' = 숫자 칸)
            string strIds = (cand != null) ? (cand.NoWrist ? string.Format(ci, "{0}+{1}", cand.PosIDs[1], cand.PosIDs[2])
                                                           : string.Format(ci, "{0}+{1}+{2}", cand.PosIDs[1], cand.PosIDs[2], cand.WristID)) : "";
            string sSum = (cand != null) ? "관절 합 " + strIds + " =" : "관절 합 =";
            if (lblDefDownSum.Text != sSum) lblDefDownSum.Text = sSum;
            bool bMeas = chk != null && !float.IsNaN(chk.DownSumMeasDeg);
            ArmSetup_SetLabel(lblDefDownInfo, bMeas ? string.Format(ci, "° (3D 에서 잰 값 {0:0.0}°)", chk.DownSumMeasDeg) : "° (3D 에서 잴 수 없음)",
                              SystemColors.ControlText);
            string tipMeas = "공구축(손목 원점 → 공구 끝)이 아래(−Z)를 향할 때의 관절 합을 3D 의 자세 다섯 개로 잰 값" +
                             ((chk != null && !float.IsNaN(chk.SpreadDeg)) ? string.Format(ci, " (흩어짐 {0:0.00}°)", chk.SpreadDeg) : "");
            tipArmExp.SetToolTip(lblDefDownInfo, tipMeas);
            string sAuto;
            Color cAuto = SystemColors.ControlText;
            bool bManual = cand != null && !float.IsNaN(cand.DownSumDeg);
            if (cand == null) sAuto = "관절 합 = ?";
            else if (cand.NoWrist)
                sAuto = (chk != null && !float.IsNaN(chk.ToolSumDeg))
                    ? string.Format(ci, "해당 없음 — 꺾는 손목 없음 (공구 기울기 = 관절 합 {0} − {1:0.0}°, 자세마다 바뀜)", strIds, chk.ToolSumDeg)
                    : "해당 없음 — 꺾는 손목 없음 (공구 기울기는 자세마다 바뀜)";
            else if (bManual) sAuto = string.Format(ci, "관절 합 {0} = {1}° (직접 정함 — 고급 보기에서 바꿈{2})", strIds, ArmDef_Num(cand.DownSumDeg),
                                                    bMeas ? string.Format(ci, " · 3D {0:0.0}°", chk.DownSumMeasDeg) : "");
            else if (bMeas) sAuto = string.Format(ci, "관절 합 {0} = {1:0.0}° (3D FK 자동)", strIds, chk.DownSumMeasDeg);
            else { sAuto = string.Format(ci, "관절 합 {0} = ? (3D 에서 잴 수 없음 — 아래 줄의 까닭)", strIds); cAuto = Color.Firebrick; }
            ArmSetup_SetLabel(lblDefDownAuto, sAuto, cAuto);
            if (cand != null && cand.NoWrist) tipArmExp.SetToolTip(lblDefDownAuto, "꺾는 손목이 없어 공구를 바닥으로 수직으로 세울 수 없습니다 — 측정·실습은 피치 90 줄만, 공구 끝 위치만 IK 로 맞춥니다 (sagarm.txt downsum=auto, 쓰지 않음)");
            else tipArmExp.SetToolTip(lblDefDownAuto, tipMeas + (bManual ? "\r\n직접 정한 값을 씁니다 — 자동으로 되돌리려면 고급 보기에서 '직접 정함' 을 끕니다" : "\r\n입력 없음 — 저장하면 sagarm.txt 에 downsum=auto"));
            // 상태 줄 — 확인됨 (요약 + 저장할 것이 있는지) / ★ 첫 실패 까닭 (+ 종류별 안내). 툴팁 = 확인 항목 전부 + 숫자
            string s, strSaveTip;
            Color c;
            if (cand == null) { s = "★" + why; c = Color.Firebrick; strSaveTip = "칸을 읽지 못해 저장할 수 없습니다 — 아래 줄: " + why; }
            else if (chk == null) { s = "★로봇 정의를 확인하지 못함 — " + ArmDef_KinHint(Ojw.C3d.ESagDefFail.NoKin); c = Color.Firebrick; strSaveTip = "정의를 확인하지 못해 저장할 수 없습니다"; }
            else if (chk.Ok)
            {
                s = "정의 확인됨 — " + chk.Summary + (bDirty ? "\r\n바뀐 칸이 있습니다 — [확인·저장] 을 누르면 " + Ojw.C3d.CSagArmSetup.FILE + " 에 들어갑니다"
                                                            : " · 지금 저장된 정의와 같음 (저장할 것 없음)");
                c = Color.DarkGreen;
                strSaveTip = bDirty ? "3D 와 맞습니다 — 누르면 " + Ojw.C3d.CSagArmSetup.FILE + " 에 저장 (측정·실습이 이 정의를 씁니다, 실습 기록과 다르면 다음은 1단계부터)"
                                    : "저장할 것 없음 — 칸의 정의가 지금 저장된 정의(" + Ojw.C3d.CSagArmSetup.FILE + ")와 같습니다. 칸을 바꾸면 켜집니다";
            }
            else
            {
                if (chk.Kind == Ojw.C3d.ESagDefFail.NoModel) s = "★" + ArmDef_KinHint(chk.Kind);   // 까닭과 안내가 같은 말 — 안내만
                else s = "★" + ((chk.Kind != Ojw.C3d.ESagDefFail.Def) ? ArmDef_WhyHint(chk.Why, chk.Kind) : chk.Why + ArmDef_FixHint(chk));
                c = Color.Firebrick;
                strSaveTip = "3D 와 맞지 않아 저장할 수 없습니다 — " + chk.Why;
            }
            ArmSetup_SetLabel(lblDefStatus, s, c);
            if (chk != null) tipArmExp.SetToolTip(lblDefStatus, s + "\r\n\r\n" + string.Join("\r\n", chk.Items.ToArray()) + ((chk.Detail.Length > 0) ? "\r\n" + chk.Detail : ""));
            m_strArmDefSaveTip = strSaveTip;
            ArmDef_SaveTip();
        }

        /// <summary>[확인·저장] 툴팁 — 꺼진 까닭 (저장할 것 없음 / 3D 와 맞지 않음 / 작업 중) 또는 누르면 하는 일. 꺼진 단추에는 WinForms 툴팁이 뜨지 않으므로
        /// 페이지 위 마우스 움직임으로도 보인다 (ArmDef_SaveTipMove)</summary>
        private void ArmDef_SaveTip()
        {
            string t = m_strArmDefSaveTip ?? "";
            if (m_bArmLocked || m_bArmRun) t = "로봇팔 작업 중 — 끝난 뒤 저장할 수 있습니다";
            if (t != tipArmExp.GetToolTip(btnDefSave)) tipArmExp.SetToolTip(btnDefSave, t);
        }

        /// <summary>꺼진 [확인·저장] 위에 마우스가 오면 까닭을 툴팁으로 (페이지의 MouseMove — 꺼진 단추는 자기 마우스 이벤트를 받지 않는다)</summary>
        private void ArmDef_SaveTipMove(object sender, MouseEventArgs e)
        {
            try
            {
                bool bOver = !btnDefSave.Enabled && btnDefSave.Visible && btnDefSave.Bounds.Contains(e.Location);
                if (bOver == m_bArmDefSaveTipShown) return;
                m_bArmDefSaveTipShown = bOver;
                if (bOver) tipArmExp.Show(tipArmExp.GetToolTip(btnDefSave), tabArmDef, btnDefSave.Left, btnDefSave.Bottom + 4, 6000);
                else tipArmExp.Hide(tabArmDef);
            }
            catch { }
        }

        /// <summary>정의가 3D 와 맞지 않는 첫 까닭이 '정한 값 ≠ 3D 에서 잰 값' (V5 공구 끝 거리·V7 수직 관절 합) 이면 어느 칸을 무엇으로 고치면 되는지 한 줄 (아니면 "").
        /// 3D 에서 잰 값으로 저절로 바꾸지 않는다 — 정의는 미리 정해 두는 값이라 사용자가 보고 고친다 (① ② 를 바꿀 때만 잰 값으로 채운다)</summary>
        private static string ArmDef_FixHint(Ojw.C3d.CSagDefCheck chk)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            string first = "";
            foreach (string it in chk.Items)
                if (it.EndsWith("★" + chk.Why, StringComparison.Ordinal)) { first = it.Substring(0, Math.Min(2, it.Length)); break; }
            if (first == "V5" && !float.IsNaN(chk.TcpLenMm) && chk.TcpLenSpreadMm <= Ojw.C3d.SAGDEF_LEN_SPREAD_MM)
                return string.Format(ci, "\r\n펜 길이를 바꿨다면 고급 보기의 '공구 끝 거리' 를 {0:0.0} 으로 (비우면 거리 확인 안 함)", chk.TcpLenMm);
            if (first == "V7" && !float.IsNaN(chk.DownSumMeasDeg))
                return string.Format(ci, "\r\n고급 보기에서 ③ '직접 정함' 을 끄면 3D 에서 잰 {0:0.0}° 를 씁니다 (실물 펜의 수직은 [수직 눈 확인] 에서 봅니다)", chk.DownSumMeasDeg);
            return "";
        }

        /// <summary>③ 칸 보임 — 보통은 읽기만 하는 줄 (lblDefDownAuto), 고급 보기 + '직접 정함' 이면 숫자 칸 (관절 합 =, 칸, 잰 값)</summary>
        private void ArmDef_DownUi()
        {
            if (IsDisposed) return;
            bool bEdit = chkDefAdv.Checked && chkDefDownManual.Checked && ArmDef_SelWrist() != Ojw.C3d.CSagArmCfg.WRIST_NONE;   // 손목 없음 — ③ 해당 없음 (읽기만 하는 줄)
            if (lblDefDownSum.Visible != bEdit) lblDefDownSum.Visible = bEdit;
            if (txtDefDownSum.Visible != bEdit) txtDefDownSum.Visible = bEdit;
            if (lblDefDownInfo.Visible != bEdit) lblDefDownInfo.Visible = bEdit;
            if (lblDefDownAuto.Visible == bEdit) lblDefDownAuto.Visible = !bEdit;
        }

        /// <summary>③ '직접 정함' (고급) — 켜면 숫자 칸 (사용자가 고친 적 없으면 3D 에서 잰 값으로 채움), 끄면 자동 (3D FK)</summary>
        private void chkDefDownManual_CheckedChanged(object sender, EventArgs e)
        {
            ArmDef_DownUi();
            if (m_bArmDefUiSync || !m_bArmDefInit) return;
            if (chkDefDownManual.Checked) ArmDef_FillMeasured();
            ArmDef_Validate();
        }

        /// <summary>정의 칸 켬·끔 — 작업 중이면 칸·버튼을 모두 끈다 (고급 보기 체크·실습 카드 [3D 표시] 는 잠그지 않는다). ArmSetup_UpdateEnable 이 부른다</summary>
        private void ArmDef_UpdateEnable(bool bIdle)
        {
            if (IsDisposed) return;
            foreach (Control c in new Control[] { cmbDefPreset, btnDefPresetSave, cmbDefTcp, cmbDefWrist, txtDefDownSum, chkDefDownManual, txtDefName, txtDefBase, txtDefPitch, txtDefHold, txtDefTcpLen })
                if (c.Enabled != bIdle) c.Enabled = bIdle;
            if (bIdle && ArmDef_SelWrist() == Ojw.C3d.CSagArmCfg.WRIST_NONE)    // 손목 없음 — ③ '직접 정함' 해당 없음
            {
                if (chkDefDownManual.Enabled) chkDefDownManual.Enabled = false;
                if (txtDefDownSum.Enabled) txtDefDownSum.Enabled = false;
            }
            bool bSave = bIdle && m_bArmDefCanSave;
            if (btnDefSave.Enabled != bSave) btnDefSave.Enabled = bSave;
            ArmDef_SaveTip();                                                // 꺼진 까닭 (작업 중·저장할 것 없음·3D 와 맞지 않음)
            bool bNoWrist = m_ArmCfg != null && m_ArmCfg.Arm.NoWrist;
            bool bEye = bIdle && m_bArmPrepared && m_bArmKinOk && !bNoWrist;  // 수직 눈 확인 — 저장된 정의가 3D 와 맞을 때 (DLL 작업 입구도 정의를 먼저 본다), 손목 없음은 해당 없음
            if (btnDefEye.Enabled != bEye) btnDefEye.Enabled = bEye;
            if (chkDefEyeFar.Enabled != bEye) chkDefEyeFar.Enabled = bEye;
            bool bTiltClr = bIdle && !bNoWrist && m_C3d != null && m_C3d.SagPrac_HasTilt;   // 기울기 보정 지우기 — 적용 중 모델에 항이 있을 때만
            if (btnDefTiltClear.Enabled != bTiltClr) btnDefTiltClear.Enabled = bTiltClr;
            if (m_strArmDefEyeTip == null) m_strArmDefEyeTip = tipArmExp.GetToolTip(btnDefEye);
            string tEye = bNoWrist ? Ojw.C3d.SAGPRAC_EYE_NA + " — 꺾는 손목이 없어 '바닥으로 수직' 자세가 없습니다 (실물 작업은 이 확인 없이 시작)" : m_strArmDefEyeTip;
            if (tipArmExp.GetToolTip(btnDefEye) != tEye) tipArmExp.SetToolTip(btnDefEye, tEye);
        }

        // ════════════════════════════════════════════════════════════
        // 정의 페이지 — 칸 이벤트
        // ════════════════════════════════════════════════════════════

        /// <summary>구조가 바뀜 (① 또는 ②) — ① 이면 ② 항목을 새 체인으로 (손목이 체인에 있으면 그대로, 없으면 공구 끝 앞 마지막 관절),
        /// 체인의 관절이 손목 앞에 정확히 3개면 (손목 없음이면 체인이 정확히 3개면) 베이스·피치 칸을 그 셋으로, ③·공구 끝 거리를 3D 에서 잰 값으로 (사용자가 고친 칸은 그대로)</summary>
        private void ArmDef_StructChanged(bool bFunc)
        {
            if (m_bArmDefUiSync || !m_bArmDefInit) return;
            int f = ArmDef_SelFunc(), w = ArmDef_SelWrist();
            int[] ch = (m_C3d != null && f >= 0) ? m_C3d.SagDef_ChainIDs(f) : new int[0];
            m_bArmDefUiSync = true;
            try
            {
                if (bFunc)
                {
                    if (Array.IndexOf(ch, w) < 0 && ch.Length > 0 && w != Ojw.C3d.CSagArmCfg.WRIST_NONE) w = ch[ch.Length - 1];   // 손목 없음은 그대로
                    ArmDef_SetWristItems(f, w);
                }
                if (Array.IndexOf(ch, w) == 3 || (w == Ojw.C3d.CSagArmCfg.WRIST_NONE && ch.Length == 3))   // 손목 앞 (손목 없음이면 체인 전부) 정확히 3개
                {
                    string sb = ch[0].ToString(CultureInfo.InvariantCulture), sp = ch[1].ToString(CultureInfo.InvariantCulture) + "," + ch[2].ToString(CultureInfo.InvariantCulture);
                    if (txtDefBase.Text != sb) txtDefBase.Text = sb;
                    if (txtDefPitch.Text != sp) txtDefPitch.Text = sp;
                }
            }
            finally { m_bArmDefUiSync = false; }
            ArmDef_FillMeasured();
            ArmDef_Validate();
        }

        /// <summary>③·공구 끝 거리 칸을 3D 에서 잰 값으로 (0.1 반올림 — DLL SagDef_Check 의 DownSumMeasDeg·TcpLenMm, 정의 값 없이 재므로 V5 거리·V7 은 보지 않는다).
        /// 사용자가 직접 고친 칸은 그대로. 잴 수 없으면 (체인·관절이 맞지 않음) 그대로</summary>
        private void ArmDef_FillMeasured()
        {
            if (m_bArmDefDownEdited && m_bArmDefLenEdited) return;
            Ojw.C3d.CSagArmCfg c;
            string why;
            if (m_C3d == null || !ArmDef_ReadUi(out c, out why, true)) return;
            Ojw.C3d.CSagDefCheck chk = m_C3d.SagDef_Check(c);
            m_bArmDefUiSync = true;
            try
            {
                if (!m_bArmDefDownEdited && !float.IsNaN(chk.DownSumMeasDeg))
                {
                    string s = ((float)Math.Round(chk.DownSumMeasDeg, 1)).ToString("0.#", CultureInfo.InvariantCulture);
                    if (txtDefDownSum.Text != s) txtDefDownSum.Text = s;
                }
                if (!m_bArmDefLenEdited && !float.IsNaN(chk.TcpLenMm))
                {
                    string s = ((float)Math.Round(chk.TcpLenMm, 1)).ToString("0.#", CultureInfo.InvariantCulture);
                    if (txtDefTcpLen.Text != s) txtDefTcpLen.Text = s;
                }
            }
            finally { m_bArmDefUiSync = false; }
        }

        private void cmbDefTcp_SelectedIndexChanged(object sender, EventArgs e) { ArmDef_StructChanged(true); }
        private void cmbDefWrist_SelectedIndexChanged(object sender, EventArgs e) { ArmDef_StructChanged(false); }

        private void txtDefDownSum_TextChanged(object sender, EventArgs e)
        {
            if (m_bArmDefUiSync) return;
            m_bArmDefDownEdited = true;                          // 사용자가 정한 수직 — 구조가 바뀌어도 다시 채우지 않는다
            ArmDef_Validate();
        }

        private void txtDefTcpLen_TextChanged(object sender, EventArgs e)
        {
            if (m_bArmDefUiSync) return;
            m_bArmDefLenEdited = true;
            ArmDef_Validate();
        }

        /// <summary>베이스·피치 칸 (고급) — 구조가 바뀜: ③·공구 끝 거리를 다시 잰다 (사용자가 고친 칸은 그대로)</summary>
        private void txtDefBase_TextChanged(object sender, EventArgs e)
        {
            if (m_bArmDefUiSync || !m_bArmDefInit) return;
            ArmDef_FillMeasured();
            ArmDef_Validate();
        }

        private void txtDefPitch_TextChanged(object sender, EventArgs e)
        {
            if (m_bArmDefUiSync || !m_bArmDefInit) return;
            ArmDef_FillMeasured();
            ArmDef_Validate();
        }

        private void txtDefName_TextChanged(object sender, EventArgs e) { if (!m_bArmDefUiSync) ArmDef_Validate(); }
        private void txtDefHold_TextChanged(object sender, EventArgs e) { if (!m_bArmDefUiSync) ArmDef_Validate(); }

        private void chkDefAdv_CheckedChanged(object sender, EventArgs e) { grpDefAdv.Visible = chkDefAdv.Checked; ArmDef_DownUi(); }

        /// <summary>본보기 고르기 — 칸만 채운다 (저장 안 함): [0] 저장된 정의, [1] 내장 OMX follower, [2..] 본보기 파일 (DLL CSagArmSetup.LoadDefPreset — 정의 7키만)</summary>
        private void cmbDefPreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (m_bArmDefUiSync || !m_bArmDefInit) return;
            int k = cmbDefPreset.SelectedIndex;
            Ojw.C3d.CSagArmCfg c = null;
            string warn = "";
            if (k == 0) c = (m_ArmCfg != null) ? m_ArmCfg.Arm : Ojw.C3d.CSagArmSetup.OmxDef();
            else if (k == 1) c = Ojw.C3d.CSagArmSetup.OmxDef();
            else if (k >= ARMDEF_PRESET_FIRST && k - ARMDEF_PRESET_FIRST < m_lstArmDefPresets.Count)
            {
                string p = m_lstArmDefPresets[k - ARMDEF_PRESET_FIRST];
                c = Ojw.C3d.CSagArmSetup.LoadDefPreset(p, out warn);
                if (c == null) { ArmMotor_MsgBox("본보기를 읽지 못했습니다:\r\n" + p + "\r\n\r\n" + warn, MessageBoxIcon.Warning); return; }
                if (warn != null && warn.Length > 0) ArmMotor_Log("로봇 정의 본보기 " + Path.GetFileName(p) + " — " + warn);
            }
            if (c == null) return;
            ArmDef_PutFields(c, null);
            m_bArmDefDownEdited = m_bArmDefLenEdited = false;
            ArmDef_Validate();
        }

        // ════════════════════════════════════════════════════════════
        // 정의 페이지 — 저장
        // ════════════════════════════════════════════════════════════

        /// <summary>후보 정의의 7키를 설정에 넣는 동작 (DLL 키 규칙 확인·저장 둘 다 이것으로)</summary>
        private static Action<Ojw.C3d.CSagArmSetup> ArmDef_Put(Ojw.C3d.CSagArmCfg d)
        {
            Ojw.C3d.CSagArmCfg v = d.Clone();
            return delegate(Ojw.C3d.CSagArmSetup c)
            {
                c.Arm.DefName = v.DefName;
                c.Arm.FuncNumber = v.FuncNumber;
                c.Arm.PosIDs = (int[])v.PosIDs.Clone();
                c.Arm.WristID = v.WristID;
                c.Arm.HoldIDs = (v.HoldIDs != null) ? (int[])v.HoldIDs.Clone() : new int[0];
                c.Arm.TcpLenMm = v.TcpLenMm;
                c.Arm.DownSumDeg = v.DownSumDeg;
            };
        }

        /// <summary>[확인·저장] — 놀 때만: 파일과 맞춤 (다시 읽었으면·읽지 못함·그대로 쓰지 못한 줄이면 저장하지 않고 알림) → 칸 → DLL 확인 (3D 와 맞아야) →
        /// 실습 기록과 다른 정의면 확인창 (다음은 1단계부터 — DLL 도 막는다) → DLL 키 규칙 (ArmSetup_CheckCfg) → sagarm.txt (ArmSetup_SaveCfg — 실패하면 메모리의
        /// 정의를 앞 값으로 되돌리고 대화창) → 페이지·실습 카드·버튼 다시</summary>
        private void btnDefSave_Click(object sender, EventArgs e)
        {
            const string T = "로봇 정의 저장";
            if (ArmSetup_AnyBusy())
            {
                ArmMotor_MsgBox(T + " — 로봇팔이 동작 중입니다 (작업·조그·⑨·3D 모션). 끝난 뒤 다시 누르십시오.", MessageBoxIcon.Information);
                return;
            }
            bool bReread = ArmSetup_SyncCfg();
            string strPath = (m_strArmCfgDir != null) ? Path.Combine(m_strArmCfgDir, Ojw.C3d.CSagArmSetup.FILE) : Ojw.C3d.CSagArmSetup.FILE;
            if (m_ArmCfg == null || m_strArmCfgDir == null || m_strArmCfgFail != null)
            {
                ArmMotor_MsgBox(T + " — 저장하지 않았습니다: " + Ojw.C3d.CSagArmSetup.FILE + " 를 읽지 못했습니다" + ((m_strArmCfgFail != null) ? " (" + m_strArmCfgFail + ")" : "") +
                                ".\r\n파일을 닫거나 고친 뒤 다시 누르십시오.\r\n" + strPath, MessageBoxIcon.Warning);
                return;
            }
            if (ArmSetup_CfgWarn().Length > 0)
            {
                ArmMotor_MsgBox(T + " — 저장하지 않았습니다: " + Ojw.C3d.CSagArmSetup.FILE + " 에 그대로 쓰지 못한 줄이 있습니다.\r\n\r\n· " +
                                ArmSetup_CfgWarn().Replace(" · ", "\r\n· ") + "\r\n\r\n지금 저장하면 그 줄이 기본값으로 바뀌거나 빠집니다. 메모장으로 그 줄을 고친 뒤 다시 누르십시오:\r\n" + strPath,
                                MessageBoxIcon.Warning);
                return;
            }
            if (bReread)
            {
                ArmSetup_RefreshPage();
                ArmSetup_UpdateEnable();
                ArmDef_Validate();
                ArmMotor_MsgBox(T + " — 저장하지 않았습니다: " + Ojw.C3d.CSagArmSetup.FILE + " 를 다시 읽었습니다 (밖에서 고침·urdf 폴더 바뀜).\r\n" +
                                "이 페이지에서 고친 칸은 그대로, 나머지는 파일 값입니다. 바뀐 값을 확인한 뒤 다시 누르십시오.", MessageBoxIcon.Information);
                return;
            }
            Ojw.C3d.CSagArmCfg cand;
            string why;
            if (!ArmDef_ReadUi(out cand, out why)) { ArmMotor_MsgBox(T + " — " + why, MessageBoxIcon.Warning); return; }
            if (m_C3d == null) return;
            Ojw.C3d.CSagDefCheck chk = m_C3d.SagDef_Check(cand);
            if (!chk.Ok)
            {
                ArmDef_Validate();
                ArmMotor_MsgBox(T + " — 3D 와 맞지 않아 저장하지 않습니다:\r\n\r\n" + chk.Why, MessageBoxIcon.Warning);
                return;
            }
            // 실습 기록과 다른 정의 — 다음은 1. 오차 재기부터 (DLL 이 state.txt 의 정의 서명으로 막는다). 저장된 정의의 사용자 몫(수식·관절·수직 관절 합)이
            // 기록과 같을 때만 묻는다 (한 번 [예] 로 바꾼 뒤 이름만 고치는 저장은 다시 묻지 않는다 — 기록은 이미 1단계부터. 3D 가 바뀌어 기구학 표시만 다른 것은 묻는다)
            Ojw.C3d.CSagPracState st = null;
            try { st = Ojw.C3d.SagPrac_LoadState(m_strArmCfgDir); }
            catch { st = null; }
            if (st != null && st.Step >= 1)
            {
                string strNew = m_C3d.SagDef_Sig(cand), strSaved = m_C3d.SagDef_Sig(m_ArmCfg.Arm);
                string strWas = (st.Def != null && st.Def.Length > 0) ? st.Def : strSaved;
                if (strNew != strWas && ArmDef_SigUser(strSaved) == ArmDef_SigUser(strWas) &&
                    !ArmMotor_Confirm(T + " — 실습 " + st.Step + "단계까지의 기록은 지금 정의로 한 것입니다.\r\n바꾸면 다음은 1. 오차 재기부터입니다 (DLL 이 막습니다).\r\n\r\n[예] 바꾸어 저장   [아니오] 취소", T))
                    return;
            }
            Action<Ojw.C3d.CSagArmSetup> put = ArmDef_Put(cand);
            string w = ArmSetup_CheckCfg(put);
            if (w.Length > 0)
            {
                ArmMotor_MsgBox(T + " — 값이 설정 범위 밖입니다 (sagarm.txt 와 같은 규칙):\r\n\r\n" + w.Replace(" · ", "\r\n") + "\r\n\r\n고친 뒤 다시 누르십시오.", MessageBoxIcon.Warning);
                return;
            }
            Ojw.C3d.CSagArmCfg prev = m_ArmCfg.Arm.Clone();
            Ojw.C3d.CSagArmSetup cfgBefore = m_ArmCfg;
            if (!ArmSetup_SaveCfg(m_strArmCfgDir, put))
            {
                if (object.ReferenceEquals(cfgBefore, m_ArmCfg)) ArmDef_Put(prev)(m_ArmCfg);   // 쓰지 못했으면 메모리의 정의도 앞 값으로 (작업이 파일에 없는 정의를 쓰지 않게)
                ArmDef_Validate();
                ArmMotor_MsgBox(T + " — " + Ojw.C3d.CSagArmSetup.FILE + " 에 저장하지 못했습니다" +
                                ((ArmSetup_CfgWarn().Length > 0) ? " (" + ArmSetup_CfgWarn() + ")" : " (urdf 폴더가 바뀌었거나 파일에 쓰지 못함 — Log 탭)") + ".\r\n" + strPath,
                                MessageBoxIcon.Warning);
                return;
            }
            ArmMotor_Log(T + " — " + chk.Summary + " (" + strPath + ")");
            ArmSetup_RefreshPage();                                  // 기구학 확인·맨 아래 줄 (새 정의로)
            Prac_Refresh();                                          // 실습 카드·안내 줄
            ArmDef_FillUi(m_ArmCfg.Arm);
            ArmSetup_UpdateEnable();
        }

        /// <summary>정의 서명 (DLL SagDef_Sig "f0|p11,12,13|w14|d90|k1A2B3C4D") 의 사용자 몫 — 기구학 표시 '|k…' 를 뺀 앞부분</summary>
        private static string ArmDef_SigUser(string strSig)
        {
            if (strSig == null) return "";
            int k = strSig.IndexOf("|k", StringComparison.Ordinal);
            return (k >= 0) ? strSig.Substring(0, k) : strSig;
        }

        /// <summary>본보기로 저장 — 지금 칸의 정의를 <urdf>\sagarm_defs\<이름>.txt 로 (DLL CSagArmSetup.SaveDefPreset — 정의 7키, 'OMX follower' 이름은 거절).
        /// sagarm.txt 는 바꾸지 않는다. 이름 칸도 그 이름으로 바꾼다 ([확인·저장] 을 누르면 robot 도 그 이름)</summary>
        private void btnDefPresetSave_Click(object sender, EventArgs e)
        {
            const string T = "본보기로 저장";
            if (m_strArmCfgDir == null) { ArmMotor_MsgBox(T + " — urdf 폴더를 아직 읽지 못했습니다 (출력 폴더 칸을 확인하십시오).", MessageBoxIcon.Information); return; }
            Ojw.C3d.CSagArmCfg cand;
            string why;
            if (!ArmDef_ReadUi(out cand, out why)) { ArmMotor_MsgBox(T + " — " + why, MessageBoxIcon.Warning); return; }
            string name = string.Equals(cand.DefName, Ojw.C3d.CSagArmSetup.DEF_OMX, StringComparison.OrdinalIgnoreCase) ? "" : cand.DefName;
            if (Ojw.CInputBox.Show(T, "이름 (예: 내 OMX 펜 80mm)", ref name) != DialogResult.OK) return;
            name = (name == null) ? "" : name.Trim();
            cand.DefName = name;
            string strPath;
            if (!Ojw.C3d.CSagArmSetup.SaveDefPreset(m_strArmCfgDir, cand, out strPath, out why))
            {
                ArmMotor_MsgBox(T + " — 저장하지 못했습니다: " + why, MessageBoxIcon.Warning);
                return;
            }
            bool bOk = m_ArmDefChk != null && m_ArmDefChk.Ok;
            ArmMotor_Log(T + " — " + strPath + (bOk ? "" : " (★지금 3D 와는 맞지 않는 정의)"));
            m_bArmDefUiSync = true;
            try { if (txtDefName.Text != name) txtDefName.Text = name; }
            finally { m_bArmDefUiSync = false; }
            ArmDef_FillPresets(strPath);
            ArmDef_Validate();
        }

        // ════════════════════════════════════════════════════════════
        // 수직 눈 확인 대화창 (DLL 이 묻는다 — 눈 확인만 SagPrac_EyeJob · 실물 1단계 SagPrac_ErrorJob)
        // ════════════════════════════════════════════════════════════

        /// <summary>수직 눈 확인 대리자 — DLL 이 펼친 자리(가운데 점 위, 옮기는 높이, 바닥으로 수직 자세)에서 작업 스레드로 부른다 (눈 확인만·실물 1단계).
        /// UI 스레드로 Invoke 해 대화창 (기본 [아니오]), 묻는 동안 3D 표시를 이 작업의 정의(arm)로 켜고 끝나면 체크 상태로 되돌린다.
        /// 폼이 닫혔거나 예외면 중단. UI 스레드는 작업을 기다리지 않으므로 (Extra_Run 스레드) 서로 멈추지 않는다</summary>
        private Ojw.C3d.DSagEyeAsk Prac_EyeAsk(Ojw.C3d.CSagArmCfg arm)
        {
            Ojw.C3d.CSagArmCfg a = (arm != null) ? arm.Clone() : null;
            return new Ojw.C3d.DSagEyeAsk(delegate(string strPrompt)
            {
                Ojw.C3d.ESagEyeAns ans = Ojw.C3d.ESagEyeAns.Stop;
                try
                {
                    if (IsDisposed || Disposing) return Ojw.C3d.ESagEyeAns.Stop;
                    Invoke(new Action(delegate()
                    {
                        if (IsDisposed) return;
                        m_ArmEyeCfg = a;
                        m_bArmEyeAsking = true;
                        ArmDef_UpdateMark();
                        try
                        {
                            DialogResult dr = ArmMotor_Ask(strPrompt, "수직 눈 확인", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                            ans = (dr == DialogResult.Yes) ? Ojw.C3d.ESagEyeAns.Yes : Ojw.C3d.ESagEyeAns.No;
                        }
                        finally
                        {
                            m_bArmEyeAsking = false;
                            m_ArmEyeCfg = null;
                            ArmDef_UpdateMark();
                        }
                    }));
                }
                catch { ans = Ojw.C3d.ESagEyeAns.Stop; }
                return ans;
            });
        }

        /// <summary>손목 미세 조정 창 대리자 (DLL DSagEyeFine — 수직 눈 확인 [아니오] 뒤, 작업 스레드에서 불린다). 처음 부르면 UI 스레드로 Invoke 해 작은 비모달 창을
        /// 코드로 만든다 (방향 판정 창과 같은 방식 — 3D 를 돌려 보며 맞출 수 있게), 다음부터 상태 글·단추 켬을 고친다. 단추는 요청을 줄에 넣고 신호만 준다
        /// (움직이는 것은 작업 스레드 — UI 스레드는 기다리지 않는다). v.Busy 면 요청을 꺼내지 않고 바로 None, 아니면 nWaitMs 까지 기다려 요청 하나 (없으면 None —
        /// 그사이 DLL 이 중단 요청을 본다). v.Done 이면 창을 닫는다. X 로 닫으면 [취소], [중단] 은 작업의 중단(m_bMechStop)도 켠다.
        /// 창이 떠 있는 동안 3D 표시를 이 작업의 정의로 켠다. 폼이 닫혔거나 예외면 Stop</summary>
        private Ojw.C3d.DSagEyeFine Prac_EyeFine(Ojw.C3d.CSagArmCfg arm)
        {
            Ojw.C3d.CSagArmCfg a = (arm != null) ? arm.Clone() : null;
            object lk = new object();
            Queue<KeyValuePair<Ojw.C3d.ESagEyeFineReq, float>> q = new Queue<KeyValuePair<Ojw.C3d.ESagEyeFineReq, float>>();
            AutoResetEvent ev = new AutoResetEvent(false);
            Label[] lbl = new Label[2];                                  // [0] 상태 한 줄, [1] 알림
            List<Button> lstMove = new List<Button>();                   // 움직이는 단추 (움직이는 동안 끔)
            bool[] bJobClose = new bool[1];                              // 작업이 닫음 (X 닫기와 구별)
            Action<Ojw.C3d.ESagEyeFineReq, float> Put = delegate(Ojw.C3d.ESagEyeFineReq r, float f)
            {
                lock (lk) { q.Enqueue(new KeyValuePair<Ojw.C3d.ESagEyeFineReq, float>(r, f)); }
                ev.Set();
            };
            return new Ojw.C3d.DSagEyeFine(delegate(Ojw.C3d.CSagEyeFineView v, int nWaitMs, out float fStep)
            {
                fStep = 0;
                if (IsDisposed || Disposing) return Ojw.C3d.ESagEyeFineReq.Stop;
                try
                {
                    Invoke(new Action(delegate()
                    {
                        if (IsDisposed) return;
                        if (v.Done)
                        {
                            bJobClose[0] = true;
                            Form f0 = m_frmArmEyeFine;
                            m_frmArmEyeFine = null;
                            if (f0 != null && !f0.IsDisposed) f0.Close();
                            m_bArmEyeAsking = false;
                            m_ArmEyeCfg = null;
                            ArmDef_UpdateMark();
                            return;
                        }
                        if (m_frmArmEyeFine == null || m_frmArmEyeFine.IsDisposed)
                        {
                            m_frmArmEyeFine = Prac_EyeFineForm(v, lbl, lstMove, Put, bJobClose);
                            m_ArmEyeCfg = a;
                            m_bArmEyeAsking = true;
                            ArmDef_UpdateMark();
                        }
                        lbl[0].Text = v.Text;
                        lbl[1].Text = v.Note;
                        lbl[1].ForeColor = v.Note.StartsWith("★") ? Color.Firebrick : SystemColors.ControlText;
                        foreach (Button b in lstMove) if (b.Enabled == v.Busy) b.Enabled = !v.Busy;
                    }));
                }
                catch { return Ojw.C3d.ESagEyeFineReq.Stop; }
                if (v.Done || v.Busy) return Ojw.C3d.ESagEyeFineReq.None;
                lock (lk) { if (q.Count == 0) ev.Reset(); }
                if (nWaitMs > 0) ev.WaitOne(nWaitMs);
                lock (lk)
                {
                    if (q.Count == 0) return Ojw.C3d.ESagEyeFineReq.None;
                    KeyValuePair<Ojw.C3d.ESagEyeFineReq, float> kv = q.Dequeue();
                    fStep = kv.Value;
                    return kv.Key;
                }
            });
        }

        /// <summary>미세 조정 창 만들기 (UI 스레드) — 손목 −0.5·−0.1·+0.1·+0.5°·0 으로 / [수직임]·[취소]·[중단]. 단추는 put 으로 요청만 넣는다</summary>
        private Form Prac_EyeFineForm(Ojw.C3d.CSagEyeFineView v, Label[] lbl, List<Button> lstMove, Action<Ojw.C3d.ESagEyeFineReq, float> put, bool[] bJobClose)
        {
            Form f = new Form();
            f.Text = "수직 눈 확인 — 손목 미세 조정" + (v.Dry ? " (3D 만)" : "");
            f.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            f.ShowInTaskbar = false; f.TopMost = true;
            f.StartPosition = FormStartPosition.Manual;
            f.ClientSize = new Size(470, 236);
            f.Font = new Font("맑은 고딕", 9F);
            Label g = new Label();
            g.SetBounds(10, 8, 450, 64);
            g.Text = "실물 펜이 바닥에 수직이 될 때까지 손목을 조금씩 기울인 뒤 [수직임] 을 누르십시오 (옆과 앞에서 보고, 3D 는 돌려 볼 수 있음).\r\n" +
                     "엔코더로 보이는 처짐은 이미 뺐습니다. [수직임] 이면 그때의 엔코더 기울기를 '공구 기울기 보정' (엔코더 밖 기울기 — 영점·펜 장착·브래킷 등) 으로 배워, 끝난 뒤 넣을지 묻습니다." +
                     (v.Dry ? "\r\n(3D 만 — 실물은 움직이지 않고 기록·적용하지 않음)" : "");
            f.Controls.Add(g);
            lbl[0] = new Label(); lbl[0].SetBounds(10, 76, 450, 36); lbl[0].Font = new Font("맑은 고딕", 9F, FontStyle.Bold); f.Controls.Add(lbl[0]);
            lbl[1] = new Label(); lbl[1].SetBounds(10, 112, 450, 20); f.Controls.Add(lbl[1]);
            Func<string, int, int, int, Ojw.C3d.ESagEyeFineReq, float, Color, Button> mk = delegate(string s, int x, int y, int w, Ojw.C3d.ESagEyeFineReq r, float st, Color c)
            {
                Button b = new Button();
                b.Text = s; b.SetBounds(x, y, w, 34);
                b.FlatStyle = FlatStyle.Flat; b.BackColor = c; b.ForeColor = Color.White;
                b.Font = new Font("맑은 고딕", 9F, FontStyle.Bold);
                b.Click += new EventHandler(delegate(object o, EventArgs e) { put(r, st); });
                f.Controls.Add(b);
                return b;
            };
            Color cMove = Color.FromArgb(70, 110, 150);
            lstMove.Clear();
            lstMove.Add(mk("−0.5°", 10, 140, 84, Ojw.C3d.ESagEyeFineReq.Nudge, -0.5f, cMove));
            lstMove.Add(mk("−0.1°", 98, 140, 84, Ojw.C3d.ESagEyeFineReq.Nudge, -0.1f, cMove));
            lstMove.Add(mk("+0.1°", 186, 140, 84, Ojw.C3d.ESagEyeFineReq.Nudge, 0.1f, cMove));
            lstMove.Add(mk("+0.5°", 274, 140, 84, Ojw.C3d.ESagEyeFineReq.Nudge, 0.5f, cMove));
            lstMove.Add(mk("0 으로", 362, 140, 98, Ojw.C3d.ESagEyeFineReq.Zero, 0f, Color.FromArgb(90, 90, 90)));
            lstMove.Add(mk("수직임", 10, 184, 172, Ojw.C3d.ESagEyeFineReq.Vertical, 0f, Color.FromArgb(70, 140, 70)));
            lstMove.Add(mk("취소 (기록 안 함)", 186, 184, 172, Ojw.C3d.ESagEyeFineReq.Cancel, 0f, Color.FromArgb(110, 110, 110)));
            Button bStop = mk("중단", 362, 184, 98, Ojw.C3d.ESagEyeFineReq.Stop, 0f, Color.FromArgb(180, 60, 50));
            bStop.Click += new EventHandler(delegate(object o, EventArgs e) { m_bMechStop = true; });   // 작업의 [중단] 과 같은 깃발 — 원위치
            f.FormClosed += new FormClosedEventHandler(delegate(object o, FormClosedEventArgs e) { if (!bJobClose[0]) put(Ojw.C3d.ESagEyeFineReq.Cancel, 0f); });
            f.Location = new Point(Math.Max(0, Bounds.Right - f.Width - 24), Bounds.Top + 90);
            f.Show(this);
            return f;
        }

        /// <summary>수직 눈 확인을 [아니오] 로 마쳤는데 미세 조정 창이 없던 경우 (옛 경로 — 이 앱은 늘 창을 준다) — 기록하지 않았음을 알리고 [예] 면 '로봇 정의' 페이지로.
        /// 기울어 보이는 까닭을 단정하지 않는다 (UI 스레드, 끝난 뒤 처리가 끝난 다음에)</summary>
        private void Prac_EyeNoNotice()
        {
            if (IsDisposed) return;
            string s = "실물 펜이 수직이 아니라고 답하셨습니다 (바닥을 누르지 않고 원위치함 — 기록하지 않음).\r\n\r\n" +
                       "'로봇 정의' 페이지의 [수직 눈 확인] 으로 다시 하면, 베이스 가까운 자리에서 엔코더로 처짐을 뺀 뒤 묻고 " +
                       "[아니오] 면 손목을 조금씩 기울여 수직을 맞출 수 있습니다 (그 기울기를 공구 기울기 보정으로 배워 넣을지 묻습니다).\r\n" +
                       "팔을 멀리 뻗을수록 중력 처짐이 공구를 기울입니다 — 그래서 수직은 먼저 베이스 가까운 자리에서 봅니다.\r\n\r\n지금 '로봇 정의' 페이지로 갈까요?";
            try
            {
                BeginInvoke(new Action(delegate()
                {
                    if (IsDisposed) return;
                    if (ArmMotor_Ask(s, "수직 눈 확인", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1) == DialogResult.Yes)
                        tabArmInner.SelectedTab = tabArmDef;
                }));
            }
            catch { }
        }

        /// <summary>수직 눈 확인의 공구 기울기 보정 제안 (결과 EyeAns "기울기" — 실물 1단계·눈 확인만, Prac_After 가 끝난 뒤 처리가 다 끝난 다음에 BeginInvoke, 10-15).
        /// 3D 만: 계산만 보인다 (적용·기록 없음). 실물: 확인창 (기본 [아니오] — 잰 값·맞춤·지금 걸린 보정, 모터 영점은 바꾸지 않음) → DLL SagRun_TiltApply
        /// (적용 중 처짐 보정 모델에 넣기 — 백업 + 1초 전환, 모델이 없으면 기울기만 있는 모델) → 보정 체크·쌍둥이·목록 (ArmSetup_AfterSwitch) →
        /// 넣었으면 눈 확인 기록 (DLL SagPrac_EyeRecord — 새 기울기 보정 서명으로). [아니오] 면 아무것도 바꾸지 않고 기록하지 않는다</summary>
        private void ArmDef_EyeTiltFix(Ojw.C3d.CSagPracResult res)
        {
            const string T = "수직 눈 확인 — 공구 기울기 보정";
            if (IsDisposed || res == null) return;
            CultureInfo ci = CultureInfo.InvariantCulture;
            Ojw.C3d.CSagTiltFit fit = res.EyeTiltFit;
            if (fit == null) { ArmMotor_MsgBox(T + " — 맞춘 결과가 없어 넣지 않았습니다 (기록 안 함). 수직 눈 확인을 다시 하십시오.", MessageBoxIcon.Warning); return; }
            string strMeas = string.Format(ci, "잰 값 (실물 펜이 수직일 때 엔코더가 본 공구 기울기의 반대 = τ): 가까운 자리 r{0:0} {1:+0.00;-0.00;0.00}°", fit.RNear, fit.TauNear) +
                             (float.IsNaN(fit.TauFar) ? "" : string.Format(ci, ", 먼 자리 r{0:0} {1:+0.00;-0.00;0.00}°", fit.RFar, fit.TauFar)) +
                             (float.IsNaN(res.EyeOffsetDeg) || Math.Abs(res.EyeOffsetDeg) < 1e-4f ? "" : string.Format(ci, " (마지막 미세 조정 δ {0:+0.0;-0.0}°)", res.EyeOffsetDeg)) +
                             "\r\n맞춤: " + fit.Why;
            string strNow = (m_C3d != null) ? m_C3d.SagPrac_TiltText() : "";
            if (res.Dry)
            {
                ArmMotor_MsgBox(T + " (3D 만 미리 보기)\r\n\r\n" + fit.Text() + " (지금 " + strNow + ")\r\n" + strMeas +
                                "\r\n\r\n실물이면 이 항을 적용 중 처짐 보정 모델에 넣을지 묻고 → 넣은 뒤 눈 확인을 기록합니다.\r\n지금은 아무것도 바꾸지 않았습니다.", MessageBoxIcon.Information);
                return;
            }
            if (ArmSetup_AnyBusy()) { ArmMotor_MsgBox(T + " — 로봇팔이 동작 중이라 넣지 않았습니다 (기록 안 함). 끝난 뒤 수직 눈 확인을 다시 하십시오.", MessageBoxIcon.Information); return; }
            string strDir = m_strArmCfgDir;
            Ojw.C3d.CSagArmCfg arm = (m_ArmCfg != null) ? m_ArmCfg.Arm.Clone() : null;
            if (strDir == null || arm == null || m_C3d == null) { ArmMotor_MsgBox(T + " — urdf 폴더·로봇 정의를 몰라 넣지 않았습니다 (기록 안 함).", MessageBoxIcon.Warning); return; }
            bool bHasModel = m_C3d.SagComp_Get() != null;
            string s = fit.Text() + " 을 적용 중 처짐 보정 모델에 넣습니다 (지금 " + strNow + ").\r\n\r\n" + strMeas + "\r\n\r\n" +
                       "· 엔코더가 '바닥으로 수직' 이라 볼 때 실물 공구가 이만큼 기울어 있다는 뜻입니다 (+ = 공구 끝이 베이스 쪽 — 엔코더 밖 기울기: 영점·펜 장착·브래킷 등).\r\n" +
                       "  출력 단이 손목 명령에서 τ 를 빼 실물 공구를 수직으로 둡니다. 3D 와 IK 는 그대로입니다.\r\n" +
                       "· 모터 영점은 바꾸지 않습니다.\r\n" +
                       (bHasModel ? "· 적용 중 파일은 sagcomp_backup 에 백업되고 새 결과 파일(sagcomp_model_tilt_<시각>.txt)이 1초에 걸쳐 들어옵니다 (관절·바닥 모델은 그대로)\r\n"
                                  : "· 적용 중 처짐 보정 모델이 없어 기울기 보정만 있는 모델을 만들어 적용합니다\r\n") +
                       "· 넣은 뒤 이 보정으로 수직 눈 확인을 기록합니다. 끝의 수평 위치가 조금 옮겨 가므로 바닥 첫닿음 데이터는 다시 재는 것이 좋습니다.\r\n" +
                       ArmSetup_SwitchNote() + "\r\n\r\n[예] 넣고 기록   [아니오] 넣지 않음 (기록도 하지 않음)";
            if (!ArmMotor_Confirm(s, T)) { ArmMotor_Log(T + " — 넣지 않음 (기록 안 함)"); return; }
            if (!ArmSetup_CanSwitchComp(T)) return;
            string strRes, rep;
            Ojw.CSim2Real.DLog L = new Ojw.CSim2Real.DLog(ArmMotor_Log);
            bool bOk = m_C3d.SagRun_TiltApply(fit, arm, strDir, ArmSetup_MapKey(), L, out strRes, out rep);
            ArmSetup_AfterSwitch("공구 기울기 보정 넣기", bOk, rep);
            if (!bOk) return;
            string why = "";
            bool bRec = false;
            try { bRec = m_C3d.SagPrac_EyeRecord(strDir, m_ArmConn, arm, L, out why); }
            catch (Exception ex) { why = ex.Message; }
            Prac_Refresh();
            ArmSetup_UpdateEnable();
            if (bRec) ArmMotor_MsgBox(T + " — " + m_C3d.SagPrac_TiltText() + " 을 넣었습니다. 수직 눈 확인을 기록했습니다.", MessageBoxIcon.Information);
            else ArmMotor_MsgBox(T + " — 보정은 넣었지만 수직 눈 확인을 기록하지 못했습니다: " + why + "\r\n[수직 눈 확인] 을 다시 하십시오 ([예] 면 이 보정을 확인).", MessageBoxIcon.Warning);
        }

        /// <summary>[기울기 보정 지우기] (정의 페이지) — 적용 중 처짐 보정 모델에서 손목 공구 기울기 보정만 지운다 (DLL SagRun_TiltClear — 백업 + 1초 전환, 모터 영점은 그대로).
        /// 확인창 기본 [아니오]. 지운 뒤 수직 눈 확인 기록은 '안 함' 으로 돌아간다 (기록의 기울기 서명이 달라진다 — 선택 사항이라 작업은 막지 않는다)</summary>
        private void btnDefTiltClear_Click(object sender, EventArgs e)
        {
            const string T = "공구 기울기 보정 지우기";
            if (m_C3d == null || m_strArmCfgDir == null) return;
            if (!m_C3d.SagPrac_HasTilt) { ArmMotor_MsgBox(T + " — 적용 중 모델에 공구 기울기 보정이 없습니다.", MessageBoxIcon.Information); return; }
            if (!ArmSetup_CanSwitchComp(T)) return;
            Ojw.C3d.CSagComp mNow = m_C3d.SagComp_Get();
            bool bTiltOnly = mNow != null && !mNow.HasJoint;                    // 기울기만 있는 모델 (눈 확인이 만든 것) — 지우면 남는 보정이 없어 내린다 (DLL SagRun_TiltClear)
            string s = T + " — 적용 중 처짐 보정 모델에서 " + m_C3d.SagPrac_TiltText() + " 을 지웁니다.\r\n\r\n" +
                       (bTiltOnly ? "· 기울기 보정만 있는 모델이라 적용 중 처짐 보정 모델을 내립니다 (적용 중 파일은 sagcomp_backup 에 백업, 걸린 보정은 1초에 걸쳐 빠짐)\r\n"
                                  : "· 적용 중 파일은 sagcomp_backup 에 백업되고, 기울기 항만 뺀 새 결과 파일(sagcomp_model_tiltclear_<시각>.txt)이 1초에 걸쳐 들어옵니다 (관절·바닥 모델은 그대로)\r\n") +
                       "· 모터 영점은 건드리지 않습니다\r\n" +
                       "· 지운 뒤 수직 눈 확인 기록은 '안 함' 으로 돌아갑니다 (선택 사항 — 실습·측정은 그대로 할 수 있음)\r\n" +
                       ArmSetup_SwitchNote() + "\r\n\r\n[예] 지움   [아니오] 그대로 둠";
            if (!ArmMotor_Confirm(s, T)) return;
            if (!ArmSetup_CanSwitchComp(T)) return;
            string rep;
            bool bOk = m_C3d.SagRun_TiltClear(m_strArmCfgDir, ArmSetup_MapKey(), new Ojw.CSim2Real.DLog(ArmMotor_Log), out rep);
            ArmSetup_AfterSwitch(T, bOk, rep);
            Prac_Refresh();
            ArmSetup_UpdateEnable();
        }
    }
}
