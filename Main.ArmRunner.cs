// ================================================================
// 로봇팔 세팅 탭 — 처짐 보정 실습의 [적용 예제 (파이썬)] (2026-10-15, 선택. 10-16: 예제는 라이브러리의 기존 함수만 — MakerFaire 예제 방식)
//   파이썬 예제 실행기 (OjwPyRunner.exe — 예제 목록 + 코드 + 3D, [3D 실행]·[실물 실행]) 를 띄워 적용한 보정으로 사각형·둥근 사각형을 그려 보게 한다.
//   실행기·예제는 python_kit 의 것 — 이 앱은 띄우기만 한다. 예제는 scene (Ojw.CScene_t)·c3d.SagComp_Load·PlayXyz·PlayXyzPath 만 쓴다.
//   실습의 중심은 [1. 학습] (Main.ArmPractice.cs) 이고 이것은 선택이다.
//   ① 실행기 찾기: <exe 폴더>\python_kit\OjwPyRunner.exe → 없으면 <exe 폴더>\..\..\edu_manipulator\python_kit\OjwPyRunner.exe (개발 폴더).
//      둘 다 없으면 찾아본 자리를 알리고 멈춘다.
//   ② 넘기는 것 (파일을 새로 쓰지 않는다): 처짐 보정 모델 = 적용 중 모델 <urdf>\sagcomp_model.txt (DLL C3d.SagRun_ActivePath — 없으면 실행기는 3D 실행만),
//      STL 폴더 = 이 3D 가 그림 모델을 읽는 폴더 (실행 파일 폴더 + SetAseFile_Path — 복사하지 않는다),
//      DLL 폴더 = 이 앱의 폴더 (OpenJigWare.dll·Tao*.dll·freeglut.dll — 예제 폴더에는 DLL 을 두지 않는다).
//   ③ 포트 넘기기: 연결돼 있고, 적용 중 모델이 있고, 모터 세팅이 파이썬 scene 의 기본 매핑 (ID 11~16·방향 정·영점 2048 — CScene_t 의 기본) 과 같을 때만
//      로봇팔 연결을 끊는다 (토크는 그대로 — 로그 한 줄. 연결 끊기는 작업 스레드 ArmMotor_Run).
//      아니면 연결은 그대로 두고 포트를 넘기지 않는다 (--port 0 — 실행기는 3D 실행만).
//   ④ 띄우기: OjwPyRunner.exe --model "<모델>" --port <N> --baud <B> --stl "<STL 폴더>" --lib "<이 앱 폴더>" --example draw_square.py
//      (N = 넘긴 포트, 넘기지 않았으면 0)
//   ⑤ 실행기가 끝나면 (Process.Exited → UI 스레드로 BeginInvoke) 포트를 넘겼었으면 같은 포트·속도로 다시 연결하고 페이지를 새로 읽는다.
//      로봇팔이 바쁘거나 이 탭의 확인창이 떠 있으면 (ArmSetup_AnyBusy·m_bArmModal) 미루고 0.5초마다 다시 본다 — 그사이 [연결] 로 연결했으면 그만둔다.
//      다시 연결이 토크를 붙잡은 서보를 이어받으며 처짐 보정을 끈 경우 (CArmConn_t.ADOPT_COMP_OFF) 넘기기 전에 켜져 있던 보정을 되살린다
//      (DLL CArmConn_t.RestoreSagComp — 보통 켜기 길, 지금 자세 그대로 다음 동작의 출력 틱 1초에 걸쳐 들어옴). 되살리지 못하면 [연결] 과 같은 이어받기 알림.
//   실행기가 열려 있는 동안·다시 연결을 기다리는 동안 포트를 쓰는 일 (실습·고급 페이지의 실물 작업, 연결, ①②④~⑨ 측정) 은 까닭을 알리고 시작하지 않는다
//   (Runner_IsOpen·Runner_RePending — ArmSetup_StartBlock·연결 버튼·ArmMotor_ToolPort).
// ================================================================
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using OpenJigWare;

namespace MakeUrdf
{
    public partial class Main
    {
        private Process m_procRunner = null;                // 열려 있는 예제 실행기 (없으면 null)
        private bool m_bRunnerReconnect = false;            // 실행기가 끝나면 다시 연결한다 (포트를 넘겼음)
        private int m_nRunnerPort = 0, m_nRunnerBaud = 0;   // 실행기에 넘긴 포트 (0 = 넘기지 않음 — 3D 만)·속도 (다시 연결에도)
        private bool m_bRunnerRePending = false;            // 실행기는 닫혔고 다시 연결을 미뤄 둠 (로봇팔이 바빴음) — m_tmrRunnerRe 가 다시 본다
        private System.Windows.Forms.Timer m_tmrRunnerRe = null;
        private const string RUNNER_T = "적용 예제 (파이썬)";
        private const string RUNNER_EXE = "OjwPyRunner.exe";
        private const string RUNNER_EXAMPLE = "draw_square.py";
        private static readonly int[] RUNNER_AXES = { 11, 12, 13, 14, 15, 16 };   // 파이썬 scene (Ojw.CScene_t) 의 모터 ID — 기본 매핑

        /// <summary>예제 실행기가 열려 있다 (프로세스가 아직 끝나지 않음)</summary>
        private bool Runner_IsOpen()
        {
            try { return m_procRunner != null && !m_procRunner.HasExited; }
            catch { return false; }
        }

        /// <summary>실행기는 닫혔고 로봇팔 다시 연결을 기다리는 중 (로봇팔이 바빠 미룸)</summary>
        private bool Runner_RePending() { return m_bRunnerRePending; }

        /// <summary>실행기가 열려 있을 때의 안내 한 줄 (실물 작업·연결을 시작하지 않는 까닭)</summary>
        private string Runner_OpenText()
        {
            if (m_nRunnerPort <= 0) return "적용 예제 실행기가 열려 있습니다 (3D 실행만 — 로봇팔 포트는 넘기지 않음)";
            return "적용 예제 실행기가 열려 있어 로봇팔 포트 (COM" + m_nRunnerPort.ToString(CultureInfo.InvariantCulture) + ") 를 그 창이 씁니다 — 실행기를 닫으면 " +
                   (m_bRunnerReconnect ? "저절로 다시 연결합니다" : "다시 쓸 수 있습니다");
        }

        /// <summary>다시 연결을 기다릴 때의 안내 한 줄</summary>
        private string Runner_PendingText()
        {
            return "적용 예제 실행기를 닫아 로봇팔 (COM" + m_nRunnerPort.ToString(CultureInfo.InvariantCulture) + ") 다시 연결을 기다리는 중입니다 — 로봇팔 동작이 끝나면 저절로 연결합니다";
        }

        /// <summary>실행기 찾기 — exe 폴더의 python_kit, 없으면 개발 폴더 (..\..\edu_manipulator\python_kit). 없으면 null, strTried = 찾아본 자리</summary>
        private static string Runner_Find(out string strTried)
        {
            string a = Path.Combine(Path.Combine(Application.StartupPath, "python_kit"), RUNNER_EXE);
            string b = Path.Combine(Path.Combine(Path.Combine(Path.Combine(Application.StartupPath, ".."), ".."), Path.Combine("edu_manipulator", "python_kit")), RUNNER_EXE);
            try { b = Path.GetFullPath(b); } catch { }
            strTried = a + "\r\n" + b;
            if (File.Exists(a)) return a;
            if (File.Exists(b)) return b;
            return null;
        }

        /// <summary>[적용 예제 (파이썬)] — 실행기 찾기 → 적용 중 모델·STL 폴더 → (모델이 있고 연결돼 있고 기본 매핑이면) 연결 넘기기 → 띄우기 (머리 주석).
        /// 확인창은 없다 (실행기 안에서 [실물 실행] 이 따로 묻는다)</summary>
        private void Runner_Open()
        {
            const string T = RUNNER_T;
            CultureInfo ci = CultureInfo.InvariantCulture;
            if (Runner_IsOpen()) { ArmMotor_MsgBox(T + " — 실행기가 이미 열려 있습니다.", MessageBoxIcon.Information); return; }
            if (m_bRunnerRePending) { ArmMotor_MsgBox(T + " — " + Runner_PendingText() + ". 다시 연결된 뒤 누르십시오.", MessageBoxIcon.Information); return; }
            if (ArmSetup_AnyBusy()) { ArmMotor_MsgBox(T + " — 로봇팔이 동작 중입니다 (작업·조그·⑨·3D 모션). 끝난 뒤 다시 누르십시오.", MessageBoxIcon.Information); return; }
            string strTried;
            string strExe = Runner_Find(out strTried);
            if (strExe == null)
            {
                ArmMotor_MsgBox(T + " — 예제 실행기 (" + RUNNER_EXE + ") 를 찾지 못했습니다. 찾아본 자리:\r\n\r\n" + strTried +
                                "\r\n\r\n실행기를 이 가운데 한 곳에 두고 다시 누르십시오.", MessageBoxIcon.Information);
                return;
            }
            string strDir = m_strArmCfgDir;
            if (strDir == null || !Directory.Exists(strDir))
            {
                ArmMotor_MsgBox(T + " — urdf 폴더가 없습니다 (" + strDir + "). 로봇 모델(예: 예제 OMX follower)을 불러온 뒤 다시 누르십시오.", MessageBoxIcon.Information);
                return;
            }
            // ② 처짐 보정 모델 = 적용 중 모델 (경로만 넘긴다), STL 폴더 = 이 3D 가 그림 모델을 읽는 폴더
            string strModel = Ojw.C3d.SagRun_ActivePath(strDir);
            bool bModel = File.Exists(strModel);
            string strStl = Runner_StlDir();
            ArmMotor_Log(T + " — 처짐 보정 모델: " + (bModel ? strModel : "★적용 중 모델 없음 (" + strModel + ") — [1. 학습] 뒤 적용하면 실물 실행이 켜집니다") +
                         " · STL 폴더: " + strStl);
            // ③ 포트 — 연결돼 있고, 적용 중 모델이 있고, 모터 세팅이 파이썬 scene 의 기본 매핑일 때만 넘긴다. 아니면 --port 0 (실행기는 3D 실행만, 로봇팔 연결은 그대로)
            bool bConn = m_ArmConn != null && m_ArmConn.IsConnected;
            string strNoHand = !bConn ? "로봇팔이 연결돼 있지 않음 — 실물로 하려면 연결 줄에서 연결한 뒤 다시 누르십시오"
                             : (!bModel ? "적용 중 처짐 보정 모델이 없음 — 로봇팔 연결은 그대로" : Runner_MapWhy());
            bool bHand = strNoHand.Length == 0;
            int nBaud = 1000000;
            if (bConn) nBaud = m_ArmConn.Baud;
            else
            {
                int b; string w;
                if (Ojw.CArmConn_t.ParseBaud(txtArmBaud.Text, out b, out w)) nBaud = b;
            }
            m_nRunnerPort = bHand ? m_ArmConn.Port : 0; m_nRunnerBaud = nBaud; m_bRunnerReconnect = bHand;
            if (!bHand)
            {
                ArmMotor_Log(T + " — 포트를 넘기지 않음 (--port 0, 실행기는 3D 실행만): " + strNoHand);
                Runner_Launch(strExe, strModel, strStl);
                return;
            }
            // 포트 넘기기 — 연결 끊기 (토크 그대로), 끝나면 띄운다
            int nPort = m_nRunnerPort;
            bool bTq = m_ArmConn.IsTorqueOn, bOk = false;
            ArmMotor_StopFollow();
            Prac_Busy(T + " — 로봇팔 연결을 실행기에 넘기는 중 …");
            bool bRun = ArmMotor_Run(T + " — 연결 넘기기", delegate() { bOk = m_ArmConn.Disconnect(false); return null; }, delegate(string r)
            {
                if (!bOk)
                {
                    m_bRunnerReconnect = false;
                    ArmMotor_MsgBox(T + " — 로봇팔 연결을 끊지 못해 실행기를 띄우지 않았습니다 (Log 탭).", MessageBoxIcon.Warning);
                    Prac_Busy("대기");
                    return;
                }
                ArmMotor_Log(string.Format(ci, "{0} — 로봇팔 연결을 끊음 (COM{1} @ {2} 를 실행기에 넘김) · 토크 그대로 ({3})", T, nPort, nBaud,
                                           bTq ? "ON — 서보가 지금 자세를 붙잡고 있음" : "OFF"));
                ArmMotor_SetMsg("연결 해제 — 적용 예제 실행기가 포트를 씀 (토크 그대로)", false);
                ArmMotor_FillGrid(false);
                Runner_Launch(strExe, strModel, strStl);
            });
            if (!bRun) { m_bRunnerReconnect = false; ArmMotor_MsgBox(T + " — 로봇팔이 사용 중입니다. 끝난 뒤 다시 누르십시오.", MessageBoxIcon.Information); Prac_Busy("대기"); }
        }

        /// <summary>이 3D 가 그림 모델(STL)을 읽는 폴더 — 실행 파일 폴더 + SetAseFile_Path (보통 &lt;exe 폴더&gt;\stl)</summary>
        private string Runner_StlDir()
        {
            string s = Application.StartupPath;
            try { s = Path.GetFullPath(Path.Combine(Application.StartupPath, ((m_C3d != null) ? m_C3d.GetAseFile_Path() : "stl").Trim('\\'))); } catch { }
            return s.TrimEnd('\\');
        }

        /// <summary>파이썬 scene (Ojw.CScene_t — ID 11~16, 기본 매핑: 방향 정·영점 2048) 과 지금 연결의 모터 세팅이 같은가. 다르면 까닭 ("" = 같음) —
        /// 다르면 예제가 다른 각도로 보내므로 포트를 넘기지 않는다 (DLL CArmMotorSet_t.DefaultMappingKey·DescribeMappingDiff)</summary>
        private string Runner_MapWhy()
        {
            const string KEEP = " — 로봇팔 연결은 그대로";
            Ojw.CArmMotorSet_t set = (m_ArmConn != null) ? m_ArmConn.Motors : null;
            if (set == null) return "모터 세팅을 모름" + KEEP;
            int[] ax = set.Axes;
            int[] axs = (int[])ax.Clone();
            Array.Sort(axs);
            string strAx = string.Join(",", Array.ConvertAll(axs, v => v.ToString(CultureInfo.InvariantCulture)));
            if (strAx != string.Join(",", Array.ConvertAll(RUNNER_AXES, v => v.ToString(CultureInfo.InvariantCulture))))
                return "모터 축이 OMX follower 의 ID 11~16 이 아님 (" + strAx + ")" + KEEP;
            foreach (Ojw.CArmMotor_t m in set.Motors)
                if (m != null && m.nMotorID != m.nAxis) return "축 " + m.nAxis.ToString(CultureInfo.InvariantCulture) + " 의 버스 ID 가 " + m.nMotorID.ToString(CultureInfo.InvariantCulture) + KEEP;
            string d = Ojw.CArmMotorSet_t.DescribeMappingDiff(Ojw.CArmMotorSet_t.DefaultMappingKey(ax), set.MappingKey());
            return d.Length > 0 ? "모터 세팅이 파이썬 scene 의 기본 매핑 (방향 정·영점 2048) 과 다름: " + d + KEEP : "";
        }

        /// <summary>④ 띄우기 (UI 스레드) — 끝나면 Runner_Exited. 띄우지 못하면 (연결을 끊었으면) 바로 다시 연결</summary>
        private void Runner_Launch(string strExe, string strModel, string strStl)
        {
            const string T = RUNNER_T;
            CultureInfo ci = CultureInfo.InvariantCulture;
            string strArgs = string.Format(ci, "--model \"{0}\" --port {1} --baud {2} --stl \"{3}\" --lib \"{4}\" --example {5}",
                                           strModel, m_nRunnerPort, m_nRunnerBaud, strStl, Application.StartupPath.TrimEnd('\\'), RUNNER_EXAMPLE);
            try
            {
                Process pr = new Process();
                pr.StartInfo = new ProcessStartInfo(strExe, strArgs) { WorkingDirectory = Path.GetDirectoryName(strExe), UseShellExecute = false };
                pr.EnableRaisingEvents = true;
                pr.Exited += new EventHandler(delegate(object o, EventArgs e)
                {
                    try { if (!IsDisposed) BeginInvoke(new Action(Runner_Exited)); } catch { }
                });
                pr.Start();
                m_procRunner = pr;
                ArmMotor_Log(T + " — 실행기 띄움: " + strExe + " " + strArgs);
                Prac_Busy(T + " — 실행기 열림 (" + RUNNER_EXAMPLE + ")" + (m_bRunnerReconnect ? " · 닫으면 다시 연결합니다" : (m_nRunnerPort <= 0 ? " · 3D 실행만" : "")));
            }
            catch (Exception ex)
            {
                m_procRunner = null;
                ArmMotor_Log("★" + T + " — 실행기를 띄우지 못함: " + ex.Message);
                ArmMotor_MsgBox(T + " — 실행기를 띄우지 못했습니다:\r\n" + strExe + "\r\n\r\n" + ex.Message, MessageBoxIcon.Warning);
                Runner_Exited();
                return;
            }
            ArmSetup_UpdateEnable();
            if (m_bPracInit) Prac_Labels();
        }

        /// <summary>⑤ 실행기가 끝남 (UI 스레드) — 포트를 넘겼었으면 같은 포트·속도로 다시 연결 (Runner_Reconnect — 바쁘면 미룸), 페이지를 새로 읽는다</summary>
        private void Runner_Exited()
        {
            const string T = RUNNER_T;
            if (IsDisposed) return;
            try { if (m_procRunner != null) { ArmMotor_Log(T + " — 실행기 닫힘 (종료 코드 " + m_procRunner.ExitCode.ToString(CultureInfo.InvariantCulture) + ")"); m_procRunner.Dispose(); } }
            catch { }
            m_procRunner = null;
            bool bRe = m_bRunnerReconnect;
            m_bRunnerReconnect = false;
            if (bRe && m_ArmConn != null && !m_ArmConn.IsConnected) Runner_Reconnect();
            else Prac_Busy("대기 — 적용 예제 실행기 닫힘");
            ArmSetup_OnShown();
        }

        /// <summary>다시 연결 (UI 스레드) — 로봇팔이 바쁘거나 (작업·잠금·3D 모션·측정 — ArmSetup_AnyBusy) 이 탭의 확인창이 떠 있으면 미루고 0.5초마다 다시 본다.
        /// 그사이 연결됐으면 (연결 줄의 [연결]) 그만둔다. 다시 연결 전에 켜져 있던 처짐 보정 모델을 기억해 두고, 연결이 서보 목표를 이어받으며 그것을 끄면
        /// 되살린다 (Runner_AfterReconnect)</summary>
        private void Runner_Reconnect()
        {
            const string T = RUNNER_T;
            if (IsDisposed) { Runner_RetryStop(); return; }
            if (m_ArmConn == null || m_ArmConn.IsConnected || Runner_IsOpen()) { Runner_RetryStop(); m_bRunnerRePending = false; return; }   // 이미 연결함·새 실행기
            int[] anAxes = (int[])m_anArmAxes.Clone();
            int nPort = m_nRunnerPort, nBaud = m_nRunnerBaud;
            if (anAxes.Length == 0 || nPort <= 0)
            {
                Runner_RetryStop();
                m_bRunnerRePending = false;
                Prac_Busy("★실행기 닫힘 — 다시 연결하지 못함 (연결 줄의 [연결])");
                ArmMotor_Log("★" + T + " — 다시 연결하지 못함 (모터 없음) — 연결 줄의 [연결] 로");
                return;
            }
            if (ArmSetup_AnyBusy() || m_bArmModal)
            {
                if (!m_bRunnerRePending)
                {
                    ArmMotor_Log(T + " — 실행기 닫힘. 로봇팔이 동작 중이라 다시 연결을 미룸 (COM" + nPort.ToString(CultureInfo.InvariantCulture) + " — 끝나면 저절로)");
                    Prac_Busy(T + " — 실행기 닫힘, 로봇팔 동작이 끝나면 다시 연결 (COM" + nPort.ToString(CultureInfo.InvariantCulture) + ")");
                }
                m_bRunnerRePending = true;
                Runner_RetryStart();
                return;
            }
            Runner_RetryStop();
            m_bRunnerRePending = false;
            Ojw.C3d.CSagComp mNow = (m_C3d != null) ? m_C3d.SagComp_Get() : null;
            Ojw.C3d.CSagComp mOn = (mNow != null && mNow.Enabled) ? mNow : null;          // 다시 연결 전에 켜져 있던 처짐 보정 (이어받기가 끄면 되살린다)
            bool bOk = false;
            string strRep = "";
            Prac_Busy(T + " — 실행기 닫힘, 다시 연결 중 (COM" + nPort.ToString(CultureInfo.InvariantCulture) + ")");
            bool bRun = ArmMotor_Run(T + " — 다시 연결", delegate() { bOk = m_ArmConn.Connect(anAxes, nPort, nBaud, out strRep); return null; },
                                     delegate(string r) { Runner_AfterReconnect(bOk, strRep, mOn); });
            if (!bRun)
            {
                m_bRunnerRePending = true;                               // 이 탭의 동작이 막 시작됨 — 다음 틱에 다시
                Runner_RetryStart();
            }
        }

        /// <summary>다시 연결 뒤 (UI 스레드) — 보고를 로그에, 연결이 서보 목표를 이어받으며 처짐 보정을 껐으면 (ADOPT_COMP_OFF) 넘기기 전에 켜져 있던 보정을
        /// DLL CArmConn_t.RestoreSagComp 로 되살린다 (보통 켜기 길 — 이어받은 자세가 정해진 뒤에만). 되살리지 못하면 [연결] 과 같은 이어받기 알림을 띄운다</summary>
        private void Runner_AfterReconnect(bool bOk, string strRep, Ojw.C3d.CSagComp mOn)
        {
            const string T = RUNNER_T;
            if (IsDisposed) return;
            ArmMotor_Log(T + (bOk ? " — 다시 연결함:\r\n" : " — ★다시 연결하지 못함: ") + strRep);
            if (!bOk)
            {
                ArmMotor_SetMsg("다시 연결 실패 — 연결 줄의 [연결] 로 (" + ArmMotor_FirstLine(strRep) + ")", true);
                ArmMotor_FillGrid(false);
                Prac_Busy("★실행기 닫힘 — 다시 연결하지 못함 (연결 줄의 [연결])");
                ArmSetup_OnShown();
                return;
            }
            bool bTq = m_ArmConn.IsTorqueOn;
            bool bCompOff = (strRep ?? "").IndexOf(Ojw.CArmConn_t.ADOPT_COMP_OFF, StringComparison.Ordinal) >= 0;   // 이어받기가 처짐 보정을 끔 (DLL AdoptTorque)
            string strComp = "", strCompWhy = "";
            bool bNotice = false;
            if (bCompOff && mOn != null)
            {
                if (m_ArmConn.RestoreSagComp(mOn, out strCompWhy))
                {
                    strComp = "처짐 보정 되살림 (다음 동작에 걸쳐 들어옴)";
                    Ojw.printf(txtLogHistory, "[처짐보상] 켬 — 실행기 뒤 다시 연결이 이어받기로 끈 보정을 되살림. 지금은 움직이지 않음 — 다음 동작의 출력 틱 1초에 걸쳐 들어온다 (튀지 않음). 그동안 조그는 막힘\r\n");
                }
                else
                {
                    strComp = "★처짐 보정 꺼짐" + (strCompWhy.Length > 0 ? " (" + strCompWhy + ")" : "");
                    bNotice = true;
                }
            }
            SagComp_UiSync();                                            // ⑦ '처짐 보정 켬' 체크
            ArmMotor_SetMsg(ArmMotor_FirstLine(strRep) + (bTq ? " · 토크 ON 이어받음" : "") + (strComp.Length > 0 ? " · " + strComp : ""), bNotice);
            ArmMotor_FillGrid(false);
            Prac_Busy((bNotice ? "★" : "") + "실행기 닫힘, 다시 연결함" + (strComp.Length > 0 ? " · " + strComp.TrimStart('★') : ""));
            ArmMotor_UpdateUi();
            ArmSetup_OnShown();
            if (bNotice)
                ArmMotor_AdoptNotice(T + " — 실행기를 닫아 같은 포트로 다시 연결했습니다.\r\n" +
                                     "★넘기기 전에 켜져 있던 처짐 보정을 되살리지 못했습니다" + (strCompWhy.Length > 0 ? " (" + strCompWhy + ")" : "") + ".\r\n" +
                                     "'측정·학습·시험' 페이지 ⑦ '처짐 보정 켬' 으로 다시 켜십시오 (지금 자세 그대로 — 다음 동작의 출력 틱 1초에 걸쳐 들어옵니다).\r\n\r\n", strRep);
        }

        // 다시 연결 미룸 — 0.5초마다 Runner_Reconnect (UI 스레드 타이머)
        private void Runner_RetryStart()
        {
            if (m_tmrRunnerRe == null)
            {
                m_tmrRunnerRe = new System.Windows.Forms.Timer();
                m_tmrRunnerRe.Interval = 500;
                m_tmrRunnerRe.Tick += new EventHandler(delegate(object o, EventArgs e)
                {
                    if (IsDisposed) { Runner_RetryStop(); return; }
                    Runner_Reconnect();
                });
                FormClosed += new FormClosedEventHandler(delegate(object o, FormClosedEventArgs e) { Runner_RetryStop(); m_bRunnerRePending = false; });   // 창을 닫으면 그만둔다
            }
            if (!m_tmrRunnerRe.Enabled) m_tmrRunnerRe.Start();
        }
        private void Runner_RetryStop()
        {
            if (m_tmrRunnerRe != null && m_tmrRunnerRe.Enabled) m_tmrRunnerRe.Stop();
        }
    }
}
