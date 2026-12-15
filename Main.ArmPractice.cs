// ================================================================
// 로봇팔 세팅 탭 — 처짐 보정 실습 페이지 (2026-10-04, 10-15: 두 버튼)
//   [1. 학습] (중심) — 한 번 펼치고 한 번 원위치하는 작업 하나: 기준 오차 (바닥을 살짝 눌러 첫닿음 — 보정 끔) → 공중 관절 처짐 → 바닥 데이터 → 학습.
//     확인창 한 번 (실물만, 기본 [아니오]) → 끝까지 저절로 → 끝나면 "이 보정을 적용할까요?" (권장이면 기본 [예], 아니면 까닭과 기본 [아니오]) — 여기까지가 실습.
//   [적용 예제 (파이썬)] (선택) — 파이썬 예제 실행기를 띄워 학습한 보정으로 사각형·둥근 사각형을 3D·실물로 그려 본다 (Main.ArmRunner.cs).
//   바닥을 살짝 눌러 처음 닿은 높이로 재므로 자도 손 입력도 없다. 처음 쓰는 로봇(모델·데이터셋 없음)도 바닥부터 찾는다.
//   절차·계산·판정·파일·그래프 자료는 전부 DLL (Ojw.C3d.SagPrac_* — COjw_12_3D_SagPractice.cs). 여기서는
//   ① 확인창 ② 작업 띄우기 (ArmSetup_Run — 고급 페이지와 같은 잠금·로그 창·중단·Extra_Run 스레드) ③ 끝난 뒤 적용 묻기 (DLL SagPrac_Apply)
//   ④ 그래프 그리기 (DLL SagPrac_ChartData 의 값만 — 빨강 = 학습 때 잰 값 (보정 끔), 초록 = 결과 모델의 예상 (보정 켬)) 만 한다.
//   진행 상태 <urdf>\sagcomp_practice\state.txt — 앱을 다시 켜도 그대로 (옛 네 단계 상태도 읽는다: 1 = 기준만, 2·3 = 결과 있음, 4 = 적용됨).
//   [3D만] 은 실물 없이 가상 로봇으로 같은 순서를 보여 준다 (결과는 실습 폴더 안에만, 적용 안 함).
//   학습 동안은 처짐 쌍둥이(실물이 있을 자세 — 반투명 팔)를 켜고 끝나면 앞 상태로 되돌린다.
//   설정: 옮기는 높이·경유점 등 팔 설정은 고급 페이지와 같은 sagarm.txt (DLL CSagArmSetup), 실습 점·창은 DLL 기본값 (CSagPracCfg).
//   로봇 정의 카드 (한 줄 — 정의 확인 · 꺾는 손목 · 수직 눈 확인, [3D 표시] · [정의 바꾸기] → '로봇 정의' 페이지): Main.ArmDef.cs.
//   수직 눈 확인은 선택 사항 (10-15) — 실습은 묻지 않는다. 하고 싶으면 '로봇 정의' 페이지의 [수직 눈 확인] (공구 기울기 보정을 배우는 길 — Main.ArmDef.cs).
//   꺾는 손목 없는 팔 (10-13): 확인창에 첫닿음 검출(팔꿈치 잔차)을 한 줄로 알린다.
//   컨트롤은 Main.Designer.cs 에 있다 (tabArmSetup → tabArmInner → tabArmPrac).
// ================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using OpenJigWare;

namespace MakeUrdf
{
    public partial class Main
    {
        private Ojw.C3d.CSagPracState m_PracState = null;    // 진행 상태 (마지막으로 읽은 것)
        private Ojw.C3d.CSagPracChart m_PracChart = null;    // 그래프 자료 (DLL)
        private string m_strPracDir = null;                  // 그 둘을 읽은 urdf 폴더
        private int m_nPracTwinSaved = -1;                   // 실습이 쌍둥이 표시를 켰으면 그 전 선택 (끝나면 되돌림), 아니면 −1
        private bool m_bPracInit = false;
        private const string PRAC_LEARN = "1. 학습";

        // ════════════════════════════════════════════════════════════
        // 표시
        // ════════════════════════════════════════════════════════════

        /// <summary>ArmSetup_Init 끝에서 한 번 — 진행 상태를 읽고 [3D만] 을 마지막 실습과 같게</summary>
        private void Prac_Init()
        {
            Prac_Refresh();
            if (m_PracState != null && m_PracState.Step >= 1 && m_PracState.Step < 4) chkPracDry.Checked = m_PracState.Dry;
            m_bPracInit = true;
            Prac_Labels();
        }

        /// <summary>진행 상태·그래프 자료를 다시 읽는다 (urdf 폴더 = 고급 페이지가 읽은 폴더 m_strArmCfgDir). 파일만 읽는다 — 3D·실물은 건드리지 않는다</summary>
        private void Prac_Refresh()
        {
            if (IsDisposed) return;
            try
            {
                m_strPracDir = m_strArmCfgDir;
                m_PracState = (m_strPracDir != null) ? Ojw.C3d.SagPrac_LoadState(m_strPracDir) : null;
                m_PracChart = (m_strPracDir != null) ? Ojw.C3d.SagPrac_ChartData(m_strPracDir) : null;
            }
            catch (Exception ex) { m_PracState = null; m_PracChart = null; ArmMotor_Log("실습 페이지 갱신 오류: " + ex.Message); }
            if (m_bPracInit) Prac_Labels();
            picPracChart.Invalidate();
        }

        /// <summary>안내 줄·결과 줄 — 진행 상태 (step: 0 없음, 1 기준만, 2·3 결과 있음, 4 적용됨)</summary>
        private void Prac_Labels()
        {
            Ojw.C3d.CSagPracState st = m_PracState;
            int n = (st == null) ? 0 : st.Step;
            string s;
            if (n <= 0) s = "다음: 1. 학습 — 한 번 누르면 끝까지 저절로 (처음이면 바닥부터 찾습니다)";
            else if (n == 1) s = "기준 오차만 있습니다 (학습이 끝나지 않음)" + (st.Dry ? " (3D만)" : "") + " — 1. 학습을 다시 누르십시오";
            else if (n >= 4)
            {
                // 적용됨 — 보정이 지금 켜져 있을 때만 그렇게 말한다 (10-15 검토: 서보 목표 이어받기·⑦ 로 꺼져도 '적용됨' 으로 보였다)
                Ojw.C3d.CSagComp mc = (m_C3d != null) ? m_C3d.SagComp_Get() : null;
                string strRes = (st.ResultPath.Length > 0 ? " (" + Path.GetFileNameWithoutExtension(st.ResultPath) + ")" : "");
                s = (mc != null && mc.Enabled) ? "학습 끝 — 적용됨: 이제 모든 동작이 자동으로 보정됩니다" + strRes
                                               : "★학습 끝 — 적용했지만 지금 처짐 보정이 꺼져 있습니다" + strRes + " — 켜려면 '측정·학습·시험' 페이지 ⑦ '처짐 보정 켬'";
            }
            else s = "학습 끝" + (st.Dry ? " (3D만)" : "") + " — 결과 " + Path.GetFileNameWithoutExtension(st.ResultPath) + (st.Dry ? "" : ", 아직 적용 안 함 (적용은 학습 끝에 묻습니다 — 다시 학습하거나 고급 페이지 ⑥)");
            if (n >= 2 && st != null && st.Dry) s += "\r\n3D만 실습은 적용하지 않습니다 — 실물로 하려면 [3D만] 을 끄고 1. 학습";
            else if (n >= 2 && n < 4 && st != null && m_PracChart != null && m_PracChart.ApplyWhy.Length > 0) s += "\r\n★적용 권장 아님: " + m_PracChart.ApplyWhy;
            else if (n >= 1 && st != null && st.Dry != chkPracDry.Checked) s += "\r\n마지막 실습은 " + (st.Dry ? "3D만" : "실물") + " — 새로 학습하면 지금 체크대로 (" + (chkPracDry.Checked ? "3D만" : "실물") + ")";
            if (Runner_IsOpen()) s += "\r\n" + Runner_OpenText();
            else if (!chkPracDry.Checked && (m_ArmConn == null || !m_ArmConn.IsConnected)) s += "\r\n실물: 위 연결 줄에서 먼저 연결하십시오 (또는 [3D만])";
            if (!m_bArmKinOk)                                        // 버튼이 꺼지는 까닭 — 로봇 정의가 3D 와 맞지 않음 (종류별 안내 ArmDef_KinHint — 까닭이 이미 담고 있으면 한 번만)
                s += "\r\n★버튼이 꺼져 있는 까닭: " + ((m_strArmKinWhy != null && m_strArmKinWhy.Length > 0) ? ArmDef_WhyHint(m_strArmKinWhy, m_eArmKinKind)
                                                                                                             : "로봇 정의를 아직 확인하지 않음 — " + ArmDef_KinHint(Ojw.C3d.ESagDefFail.None));
            ArmSetup_SetLabel(lblPracStep, s, (s.IndexOf('★') >= 0) ? Color.Firebrick : SystemColors.ControlText);
            Prac_DefLine();                                          // 로봇 정의 카드 (Main.ArmDef.cs)
            if (st != null)
            {
                string tip = "";
                foreach (string l in new string[] { st.Line1, st.Line2, st.Line3, st.Line4 }) if (!string.IsNullOrEmpty(l)) tip += (tip.Length > 0 ? "\r\n" : "") + l;
                if (st.Folder.Length > 0) tip += (tip.Length > 0 ? "\r\n" : "") + "실습 폴더: " + st.FolderDir;
                tipArmExp.SetToolTip(lblPracStep, tip);
            }
            Ojw.C3d.CSagPracChart ch = m_PracChart;
            string r = (ch == null || ch.Line == null) ? "" : ch.Line;
            ArmSetup_SetLabel(lblPracResult, r, (ch != null && ch.HasAfter) ? Color.DarkGreen : Color.Firebrick);
        }

        /// <summary>버튼 활성 — ArmSetup_UpdateEnable 끝에서 (같은 잠금 조건). [1. 학습] 은 실물이면 연결이 있어야, 늘 로봇 정의가 3D 와 맞아야 (기구학 확인),
        /// 예제 실행기가 열려 있지 않아야 (10-15 — 3D만도: 학습이 잠금을 쥔 채 실행기가 닫히면 다시 연결이 거절된다).
        /// [적용 예제 (파이썬)] 은 놀 때·실행기가 열려 있지 않을 때. [정의 바꾸기] 는 놀 때만, [3D 표시] 는 늘</summary>
        private void Prac_UpdateEnable(bool bIdle, bool bReal, bool bKin, bool bJob)
        {
            if (IsDisposed) return;
            bool bDry = chkPracDry.Checked;
            btnPrac1.Enabled = bIdle && bKin && (bDry || bReal) && !Runner_IsOpen();
            btnPrac2.Enabled = bIdle && !Runner_IsOpen();
            chkPracDry.Enabled = chkPracPrecise.Enabled = bIdle;
            btnPracDef.Enabled = bIdle;
            if (lnkPracEye.Enabled != bIdle) lnkPracEye.Enabled = bIdle;      // (보임은 Prac_DefLine — 10-15 부터 감춤: 눈 확인은 '로봇 정의' 페이지에서 선택으로)
            btnPracStop.Enabled = bJob;
            if (m_bPracInit) Prac_Labels();                          // 연결이 바뀌면 안내 줄도
        }

        private void chkPracDry_CheckedChanged(object sender, EventArgs e)
        {
            if (!m_bPracInit) return;
            Prac_Labels();
            ArmSetup_UpdateEnable();
        }

        // ════════════════════════════════════════════════════════════
        // 버튼
        // ════════════════════════════════════════════════════════════

        /// <summary>작업 전 공통 — 계획 기구학을 지금 3D 로 (SagRun_Prepare), sagarm.txt 와 맞추고 (다시 읽었으면 페이지를 새로 — 아니면 로봇 정의 확인만 다시),
        /// 읽지 못함·그대로 쓰지 못한 줄이면 멈춤, 로봇 정의가 3D 와 맞는지 (종류별 안내). arm = 팔 설정 사본 (옮기는 높이·경유점 …), strDir = urdf 폴더</summary>
        private bool Prac_Prepare(string strTitle, out Ojw.C3d.CSagArmCfg arm, out string strDir)
        {
            arm = null; strDir = null;
            ArmDef_Prepare();                                    // 3D 모델이 바뀌었으면 계획 기구학을 지금 수식으로 (UI 스레드 — 작업 중이면 DLL 이 바꾸지 않는다)
            if (ArmSetup_SyncCfg() && !ArmSetup_AnyBusy()) { ArmSetup_RefreshPage(); Prac_Refresh(); ArmSetup_UpdateEnable(); }
            else if (!ArmSetup_AnyBusy())
            {
                bool bWas = m_bArmKinOk;
                ArmSetup_CheckKin();                                 // 정의 확인은 DLL 캐시 — 가볍다 (탭을 본 뒤 3D 가 바뀌었을 수도)
                if (bWas != m_bArmKinOk) { ArmSetup_StatusLine(); ArmSetup_UpdateEnable(); }
            }
            if (m_strArmCfgFail != null) return ArmSetup_CfgFailWarn(strTitle);
            if (ArmSetup_CfgWarn().Length > 0) return ArmSetup_CfgLineWarn(strTitle);
            if (m_ArmCfg == null || m_strArmCfgDir == null || !Directory.Exists(m_strArmCfgDir))
            {
                ArmMotor_MsgBox(strTitle + " — urdf 폴더가 없습니다 (" + m_strArmCfgDir + ").\r\n로봇 모델(예: 예제 OMX follower)을 불러와 내보낸 뒤 다시 누르십시오.", MessageBoxIcon.Information);
                return false;
            }
            if (!m_bArmKinOk)
            {
                string w = (m_strArmKinWhy.Length > 0) ? m_strArmKinWhy : "로봇 정의를 확인하지 못했습니다";
                bool bHint = ArmDef_WhyHint(w, m_eArmKinKind) != w;                   // 까닭이 이미 안내를 담고 있으면 (DLL '… — 앱을 다시 켜십시오') 한 번만
                ArmMotor_MsgBox(strTitle + " — " + w + (bHint ? "\r\n" + ArmDef_KinHint(m_eArmKinKind) + "." : ""), MessageBoxIcon.Information);
                return false;
            }
            arm = m_ArmCfg.Arm.Clone();
            strDir = m_strArmCfgDir;
            return true;
        }

        /// <summary>실물 확인창 하나 (기본 [아니오]) — 연결이 없거나 구성이 바뀌었으면 알리고 멈춤 (ArmSetup_StartBlock), 방향 확인 안 된 축·저장 안 된 세팅은
        /// 따로 묻지 않고 이 창에 ★ 줄로 (ArmSetup_StartWarnText — 10-15: 대화창은 하나만). 확인이 떠 있던 사이 연결이 바뀌었으면 시작 안 함</summary>
        private bool Prac_ConfirmReal(string strTitle, Ojw.C3d.CSagArmCfg arm, string strBody)
        {
            if (!ArmSetup_StartBlock(strTitle)) return false;
            bool bTq = m_ArmConn.IsTorqueOn;
            string s = strTitle + " — 로봇팔이 실제로 움직입니다.\r\n\r\n" + strBody +
                       ArmSetup_StartWarnText(arm) +
                       ArmSetup_PortLine(arm) + ArmSetup_PathLine(arm) +
                       (bTq ? "· 토크는 이미 켜져 있음 — 끝나면 휴지 자세로 돌아가 토크 ON 그대로\r\n" : "· 지금 자세(휴지)를 읽어 두고 토크를 켭니다 — 끝나면 그 자세로 돌아가 토크를 끕니다\r\n") +
                       "· 바닥은 천천히 내려가 살짝 닿으면 멈추고 들어 올립니다 (세게 누르지 않음)\r\n" +
                       "· 팔 둘레를 비우고 손을 떼십시오. [중단] 은 언제든 — 지금 점을 마치고 원위치합니다.\r\n\r\n[예] 시작   [아니오] 취소";
            if (!ArmMotor_Confirm(s, strTitle)) return false;
            return ArmSetup_CheckConn(strTitle);
        }

        /// <summary>[1. 학습] — 실물은 확인창 하나 뒤 끝까지 저절로 (DLL SagPrac_LearnJob), 끝나면 적용을 묻는다 (Prac_After → Prac_AskApply). 3D만은 묻지 않고 바로</summary>
        private void btnPrac1_Click(object sender, EventArgs e)
        {
            const string T = PRAC_LEARN;
            if (Runner_IsOpen()) { ArmMotor_MsgBox(T + " — " + Runner_OpenText() + ".\r\n실행기를 닫은 뒤 다시 누르십시오.", MessageBoxIcon.Information); return; }   // 3D만도 (10-15)
            Ojw.C3d.CSagArmCfg arm; string strDir;
            if (!Prac_Prepare(T, out arm, out strDir)) return;
            bool bDry = chkPracDry.Checked, bPrecise = chkPracPrecise.Checked;
            Ojw.C3d.CSagPracCfg cfg = new Ojw.C3d.CSagPracCfg();
            string strKey = ArmSetup_MapKey();
            if (!bDry)
            {
                string body = "· 한 번 펼쳐 차례로 하고 원위치합니다: 기준 오차 (점마다 바닥을 살짝 눌러 3D 와 실물의 높이 차) → 공중에서 관절 처짐 → 바닥 데이터 → 학습\r\n" +
                              "· " + Ojw.C3d.SagPrac_LearnPlanText(cfg, bPrecise) + (bPrecise ? " (정밀)" : " (빠르게)") + "\r\n" +
                              "· 적용 중 보정은 끈 채 잽니다 (바꾸지 않음) — 끝나면 적용할지 묻습니다\r\n" +
                              "· 바닥이 아닌 데서 걸린 첫닿음은 한 번 다시 누르고, 그래도 이상하면 그 점만 뺍니다\r\n" +
                              (arm.NoWrist ? "· 꺾는 손목 없음 — 첫닿음은 팔꿈치 잔차·명령−FK 로 봅니다 (손목 로봇보다 몇 mm 늦게 잡힐 수 있음)\r\n" : "");
                if (!Prac_ConfirmReal(T, arm, body)) return;
            }
            Prac_Start(T, bDry, true, delegate(Ojw.CSim2Real.DLog log, Ojw.CSim2Real.DIsStopped stop)
            {
                return m_C3d.SagPrac_LearnJob(m_ArmConn, arm, cfg, strDir, bPrecise, bDry, strKey, log, stop);
            });
        }

        /// <summary>[적용 예제 (파이썬)] — 선택. 예제 실행기를 띄운다 (Main.ArmRunner.cs)</summary>
        private void btnPrac2_Click(object sender, EventArgs e) { Runner_Open(); }

        /// <summary>학습 끝 적용 묻기 (UI 스레드 — 끝난 뒤 처리가 다 끝난 다음에 BeginInvoke). 권장이면 기본 [예], 아니면 까닭을 보이고 기본 [아니오].
        /// 글 (예상 흩어짐·예상 첫닿음 − Ref·교차검증·까닭) 은 DLL SagPrac_ApplyAskText. [예] 면 DLL SagPrac_Apply — 이 작업의 결과 파일을 넘겨 진행 상태와 맞춰 본다
        /// (상태를 쓰지 못했으면 옛 결과를 적용하지 않는다 — 10-15). 고급 페이지 ⑥ 과 같은 막음·뒤처리 (ArmSetup_CanSwitchComp·ArmSetup_AfterSwitch). 3D만 결과는 묻지 않는다</summary>
        private void Prac_AskApply(Ojw.C3d.CSagPracResult res)
        {
            const string T = PRAC_LEARN + " — 적용";
            if (IsDisposed || res == null || !res.Ok || res.Dry || string.IsNullOrEmpty(res.FolderDir)) return;
            string strDir = Path.GetDirectoryName(Path.GetDirectoryName(res.FolderDir));   // <urdf>\sagcomp_practice\<실습 폴더> → <urdf>
            if (ArmSetup_AnyBusy()) { ArmMotor_MsgBox(T + " — 로봇팔이 동작 중이라 적용하지 않았습니다. 결과 파일: " + Path.GetFileName(res.ResultPath), MessageBoxIcon.Information); return; }
            string s = Ojw.C3d.SagPrac_ApplyAskText(res) +
                       "\r\n이 보정을 적용할까요? (적용하면 그 뒤 모든 동작이 자동으로 보정됩니다)" + ArmSetup_SwitchNote();
            DialogResult dr = ArmMotor_Ask(s, T, MessageBoxButtons.YesNo, res.ApplyAdvised ? MessageBoxIcon.Question : MessageBoxIcon.Warning,
                                           res.ApplyAdvised ? MessageBoxDefaultButton.Button1 : MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes)
            {
                ArmMotor_Log(T + " — 적용하지 않음 (결과 파일 " + res.ResultPath + ")");
                Prac_Busy("학습 끝 — 적용하지 않음");
                return;
            }
            if (!ArmSetup_CanSwitchComp(T)) return;
            string strBak, rep;
            bool bOk = m_C3d.SagPrac_Apply(strDir, res.ResultPath, ArmSetup_MapKey(), new Ojw.CSim2Real.DLog(ArmMotor_Log), out strBak, out rep);
            ArmSetup_AfterSwitch(T, bOk, rep);                   // 보정 체크·쌍둥이·목록·조그 막힘 표시 (+ ArmSetup_OnShown → 실습 페이지)
            Prac_Busy((bOk ? "" : "★") + T + (bOk ? " 완료 — 이제 모든 동작이 자동 보정" : " 실패"));
        }

        private void btnPracStop_Click(object sender, EventArgs e)
        {
            btnArmStop_Click(sender, e);                         // 같은 중단 (m_bMechStop)
            Prac_Busy("중단 요청함 — 지금 점을 마치고 원위치 중");
        }

        // ════════════════════════════════════════════════════════════
        // 작업 띄우기·결과
        // ════════════════════════════════════════════════════════════

        private delegate Ojw.C3d.CSagPracResult DPracJob(Ojw.CSim2Real.DLog log, Ojw.CSim2Real.DIsStopped stop);

        /// <summary>작업 하나 — ArmSetup_Run (잠금·로그 창·Extra_Run 스레드). bTwin = 처짐 쌍둥이 표시를 켠다 (학습 — 끝나면 앞 상태로).
        /// 작업 스레드는 결과를 지역 변수에만, 화면은 끝난 뒤 UI 스레드에서 (Prac_After)</summary>
        private void Prac_Start(string strTitle, bool bDry, bool bTwin, DPracJob job)
        {
            Ojw.CSim2Real.DLog log = Prac_Log();
            Ojw.CSim2Real.DIsStopped stop = ArmSetup_Stop();
            Ojw.C3d.CSagPracResult res = null;
            if (bTwin) Prac_TwinShow(true);
            Prac_Busy("실행 중: " + strTitle + (bDry ? " (3D만)" : ""));
            bool bRun = ArmSetup_Run(strTitle + (bDry ? " (3D만)" : ""), !bDry, delegate()
            {
                res = job(log, stop);
                return (res != null && res.Ok) ? res.Line : null;
            }, delegate()
            {
                if (bTwin) Prac_TwinShow(false);
                Prac_After(strTitle, res);
            });
            if (!bRun) { if (bTwin) Prac_TwinShow(false); Prac_Busy("대기"); }
        }

        /// <summary>끝난 뒤 (UI 스레드) — 맨 아래 줄·결과 줄, 시작하지 않았거나 실패했으면 그 까닭을 대화창으로, 원위치를 확인하지 못했으면 경고.
        /// [1. 학습] 을 마쳤으면 (실물) 적용을 묻는다 (Prac_AskApply). 수직 눈 확인 (선택 — '로봇 정의' 페이지의 [수직 눈 확인]) 이 공구 기울기 보정을 제안했으면
        /// (EyeAns "기울기") 넣을지 묻고 넣고 기록 (ArmDef_EyeTiltFix), [아니오] (미세 조정 창이 없던 옛 경로) 면 다시 하는 곳 (Prac_EyeNoNotice)</summary>
        private void Prac_After(string strTitle, Ojw.C3d.CSagPracResult res)
        {
            if (res == null) { Prac_Busy("★" + strTitle + " — 결과 없음 (로그 창 확인)"); return; }
            m_strArmLast = res.Ok ? "" : (res.Stopped ? "중단" : (res.EyeAns == "기울기" ? "공구 기울기 보정 제안" : (res.EyeAns == "취소" ? "취소" : "실패")));
            string strLine = res.Line;
            Prac_Busy((res.Ok ? "" : "★") + strTitle + " — " + strLine);
            ArmSetup_JobNotice(strTitle, res.Ran, res.Dry, res.Stopped, res.RestOk, res.Why, res.RunDir);
            if (strTitle == PRAC_LEARN && res.Ok && !res.Dry)
            {
                try { BeginInvoke(new Action(delegate() { Prac_AskApply(res); })); } catch { }
            }
            else if (res.EyeAns == "기울기" && !res.Stopped)
            {
                try { BeginInvoke(new Action(delegate() { ArmDef_EyeTiltFix(res); })); } catch { }
            }
            else if (res.EyeAns == "아니오") Prac_EyeNoNotice();
            else if (res.Ran && !res.Ok && !res.Stopped && !string.IsNullOrEmpty(res.Why) && !IsDisposed)
            {
                string s = strTitle + " — 끝까지 하지 못했습니다:\r\n\r\n" + res.Why + "\r\n\r\n자세한 내용은 로그 창·실습 폴더의 기록을 보십시오.";
                try { BeginInvoke(new Action(delegate() { ArmMotor_MsgBox(s, MessageBoxIcon.Warning); })); } catch { }
            }
            Prac_Refresh();                                      // 진행 상태·그래프 (버튼은 이어서 ArmSetup_OnShown → UpdateEnable)
        }

        /// <summary>작업 로그 — 로그 창(S2R)에, "진행 " 줄은 실습 페이지 아래 줄과 고급 페이지 아래 줄에도 (작업 스레드에서 불린다)</summary>
        private Ojw.CSim2Real.DLog Prac_Log()
        {
            return new Ojw.CSim2Real.DLog(delegate(string s)
            {
                try
                {
                    S2R_Log(s);
                    if (s != null && s.StartsWith("진행 ", StringComparison.Ordinal) && !IsDisposed)
                        BeginInvoke(new Action(delegate() { Prac_Busy(s); ArmSetup_Busy(s); }));
                }
                catch { }
            });
        }

        private void Prac_Busy(string s)
        {
            if (IsDisposed) return;
            ArmSetup_SetLabel(lblPracBusy, s, (s != null && s.StartsWith("★")) ? Color.Firebrick : SystemColors.ControlText);
        }

        /// <summary>처짐 쌍둥이 표시 — 켤 때: 꺼져 있으면 '3D' 로 (앞 선택 기억), 끌 때: 실습이 켰으면 앞 선택으로</summary>
        private void Prac_TwinShow(bool bOn)
        {
            try
            {
                if (bOn)
                {
                    m_nPracTwinSaved = -1;
                    if (cmbSagTwin.SelectedIndex <= 0 && cmbSagTwin.Items.Count >= 2) { m_nPracTwinSaved = cmbSagTwin.SelectedIndex; cmbSagTwin.SelectedIndex = 1; ArmMotor_Log("실습 — 처짐 쌍둥이 표시 켬 (3D)"); }
                }
                else if (m_nPracTwinSaved >= 0)
                {
                    if (cmbSagTwin.SelectedIndex == 1) cmbSagTwin.SelectedIndex = m_nPracTwinSaved;
                    m_nPracTwinSaved = -1;
                }
            }
            catch (Exception ex) { ArmMotor_Log("쌍둥이 표시 오류: " + ex.Message); }
        }

        // ════════════════════════════════════════════════════════════
        // 그래프 — 반경마다 닿은 높이 (빨강 = 학습 때 잰 값 — 보정 끔, 초록 = 결과 모델의 예상 — 보정 켬), 평평한 바닥 기준선 (점선). 값은 DLL SagPrac_ChartData
        // ════════════════════════════════════════════════════════════

        private void picPracChart_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle rc = picPracChart.ClientRectangle;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            CultureInfo ci = CultureInfo.InvariantCulture;
            Ojw.C3d.CSagPracChart ch = m_PracChart;
            using (Font f = new Font("맑은 고딕", 8F))
            using (Font fb = new Font("맑은 고딕", 8.5F, FontStyle.Bold))
            {
                if (ch == null || !ch.HasBefore)
                {
                    TextRenderer.DrawText(g, "1. 학습을 하면 여기에 반경마다 바닥에 닿은 높이가 그려집니다.\r\n바닥은 평평하니 3D 가 맞다면 모두 같은 높이여야 합니다.",
                                          f, rc, Color.DimGray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                    return;
                }
                // 범위
                float rMin = float.MaxValue, rMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
                for (int i = 0; i < ch.R.Length; i++)
                {
                    rMin = Math.Min(rMin, ch.R[i]); rMax = Math.Max(rMax, ch.R[i]);
                    foreach (float v in new float[] { ch.Before[i], ch.After[i] }) if (!float.IsNaN(v)) { zMin = Math.Min(zMin, v); zMax = Math.Max(zMax, v); }
                }
                if (!double.IsNaN(ch.RefZ)) { zMin = Math.Min(zMin, (float)ch.RefZ); zMax = Math.Max(zMax, (float)ch.RefZ); }
                if (zMin > zMax) { zMin = 0; zMax = 1; }
                float zMid = 0.5f * (zMin + zMax), zSpan = Math.Max(10f, (zMax - zMin) * 1.25f);
                zMin = zMid - zSpan / 2; zMax = zMid + zSpan / 2;
                rMin -= 10; rMax += 10;
                Rectangle pa = new Rectangle(rc.Left + 46, rc.Top + 24, Math.Max(10, rc.Width - 58), Math.Max(10, rc.Height - 52));
                Func<float, float> X = r => pa.Left + (r - rMin) / (rMax - rMin) * pa.Width;
                Func<float, float> Y = z => pa.Bottom - (z - zMin) / (zMax - zMin) * pa.Height;
                // 격자·눈금
                using (Pen pg = new Pen(Color.Gainsboro))
                using (Brush bt = new SolidBrush(Color.DimGray))
                {
                    float step = Prac_NiceStep(zMax - zMin);
                    for (float z = (float)Math.Ceiling(zMin / step) * step; z <= zMax; z += step)
                    {
                        g.DrawLine(pg, pa.Left, Y(z), pa.Right, Y(z));
                        g.DrawString(z.ToString("0.#", ci), f, bt, rc.Left + 2, Y(z) - 7);
                    }
                    for (float r = (float)Math.Ceiling(rMin / 30f) * 30f; r <= rMax; r += 30f)
                    {
                        g.DrawLine(pg, X(r), pa.Top, X(r), pa.Bottom);
                        g.DrawString(r.ToString("0", ci), f, bt, X(r) - 10, pa.Bottom + 2);
                    }
                    g.DrawRectangle(Pens.Gray, pa);
                    g.DrawString("닿은 높이 (mm)", f, bt, rc.Left + 2, rc.Top + 4);
                    g.DrawString("반경 (mm)", f, bt, pa.Right - 52, pa.Bottom + 14);
                }
                // 기준선 (평평한 바닥)
                if (!double.IsNaN(ch.RefZ))
                    using (Pen pr = new Pen(Color.DimGray, 1.5f))
                    {
                        pr.DashStyle = DashStyle.Dash;
                        float yr = Y((float)ch.RefZ);
                        g.DrawLine(pr, pa.Left, yr, pa.Right, yr);
                        using (Brush br = new SolidBrush(Color.DimGray)) g.DrawString(ch.RefLabel, f, br, pa.Left + 4, yr + 1);
                    }
                // 전(빨강)·후(초록) — 요 0 은 선으로 잇고, 다른 요는 점만
                Prac_DrawSeries(g, ch, ch.Before, Color.Firebrick, X, Y);
                if (ch.HasAfter) Prac_DrawSeries(g, ch, ch.After, Color.ForestGreen, X, Y);
                // 범례 (글은 DLL — 학습 때 잰 값 / 예상)
                using (Brush b1 = new SolidBrush(Color.Firebrick))
                using (Brush b2 = new SolidBrush(Color.ForestGreen))
                {
                    float lx = pa.Left + 110;
                    g.FillEllipse(b1, lx, rc.Top + 7, 8, 8);
                    g.DrawString(ch.BeforeLabel.Length > 0 ? ch.BeforeLabel : "보정 끔", fb, b1, lx + 11, rc.Top + 3);
                    if (ch.HasAfter)
                    {
                        g.FillEllipse(b2, lx + 170, rc.Top + 7, 8, 8);
                        g.DrawString(ch.AfterLabel.Length > 0 ? ch.AfterLabel : "보정 켬", fb, b2, lx + 181, rc.Top + 3);
                    }
                }
            }
        }
        private static void Prac_DrawSeries(Graphics g, Ojw.C3d.CSagPracChart ch, float[] v, Color c, Func<float, float> X, Func<float, float> Y)
        {
            List<int> line = new List<int>();
            for (int i = 0; i < ch.R.Length; i++) if (Math.Abs(ch.Yaw[i]) < 0.5f && !float.IsNaN(v[i])) line.Add(i);
            line.Sort(delegate(int a, int b) { return ch.R[a].CompareTo(ch.R[b]); });
            using (Pen p = new Pen(c, 2f))
            using (Brush b = new SolidBrush(c))
            {
                for (int k = 1; k < line.Count; k++) g.DrawLine(p, X(ch.R[line[k - 1]]), Y(v[line[k - 1]]), X(ch.R[line[k]]), Y(v[line[k]]));
                for (int i = 0; i < ch.R.Length; i++)
                {
                    if (float.IsNaN(v[i])) continue;
                    float x = X(ch.R[i]), y = Y(v[i]);
                    if (Math.Abs(ch.Yaw[i]) < 0.5f) g.FillEllipse(b, x - 4, y - 4, 8, 8);
                    else g.DrawRectangle(p, x - 3.5f, y - 3.5f, 7, 7);   // 다른 요 (정밀) — 네모
                }
            }
        }
        // 눈금 간격 — 1·2·5 × 10^n 중 5~8 칸이 되는 것
        private static float Prac_NiceStep(float span)
        {
            if (!(span > 0)) return 1f;
            double raw = span / 6.0, p = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            foreach (double m in new double[] { 1, 2, 5, 10 }) if (m * p >= raw) return (float)(m * p);
            return (float)(10 * p);
        }
    }
}
