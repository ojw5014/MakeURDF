// ================================================================
// 물리값 표 — 구동 물리($gain)와 로봇 전체 물리($physics)를 표로 고치는 창
//   값을 정하고 계산하는 일은 전부 DLL: Ojw.C3d.COjwUrdfPhysics_t
//     ApplyEdhDirectives · GainTable · ParseGainTokens · FormatGainLine ·
//     FormatPhysicsLine · ReplaceDriveDirectives · PreviewServoJointDrives
//   EDH 텍스트가 원본이다. 이 창은 EDH 의 $gain·$physics 줄을 읽어 표로 보여 주고,
//   [확인] 하면 그 줄들만 바꿔 쓴 뒤 다시 적용한다 (다른 줄·주석은 그대로).
//   표에 적은 값은 다음 내보내기부터 URDF·MJCF·USD 에 같은 값으로 들어간다.
// ================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using OpenJigWare;

namespace MakeUrdf
{
    public partial class Main
    {
        /// <summary>'물리값…' 단추 (Init3d 에서 '물리 자동기입' 체크 아래에 만든다)</summary>
        private Button m_btnPhysTable = null;

        // 표 칸: EDH 키 이름 / 머리글 (단위)
        private static readonly string[] s_astrPhysGainKeys = { "kp", "kv", "damping", "armature", "friction", "effort", "pgain", "divisor" };
        private static readonly string[] s_astrPhysGainHead =
        {
            "kp\r\nN·m/rad", "kv\r\nN·m·s/rad", "damping\r\nN·m·s/rad", "armature\r\nkg·m²",
            "friction\r\nN·m", "effort\r\nN·m", "pgain\r\n(서보 P)", "divisor\r\n(기본 128)"
        };

        private void PhysTable_InitButton()
        {
            m_btnPhysTable = new Button();
            m_btnPhysTable.Text = "물리값…";
            m_btnPhysTable.SetBounds(m_chkUrdfPhysics.Left, btnViewMjcf.Top + 36, 110, 24);
            m_btnPhysTable.Anchor = m_chkUrdfPhysics.Anchor;
            m_btnPhysTable.Click += new EventHandler(delegate(object o, EventArgs e) { PhysTable_Show(); });
            this.Controls.Add(m_btnPhysTable);
            m_btnPhysTable.BringToFront();
        }

        private static string PhysTable_Num(double v)
        {
            if (double.IsNaN(v)) return "";
            return Ojw.C3d.COjwUrdfPhysics_t.PhysNum(v);
        }

        private static double PhysTable_JointGainValue(Ojw.C3d.COjwUrdfPhysics_t.JointGain_t g, int k)
        {
            switch (k)
            {
                case 0: return g.Kp;
                case 1: return g.Kv;
                case 2: return g.Damping;
                case 3: return g.Armature;
                case 4: return g.Friction;
                case 5: return g.Effort;
                case 6: return g.PGain;
                default: return g.KpDivisor;
            }
        }

        /// <summary>'물리값' 창 — EDH 의 $gain·$physics 를 표로 고친다</summary>
        private void PhysTable_Show()
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            var phys = new Ojw.C3d.COjwUrdfPhysics_t();
            phys.ApplyEdhDirectives(txtDhParams.Text);
            List<string> loadWarn = new List<string>(phys.Warnings);

            Form f = new Form();
            f.Text = "물리값 — MJCF·USD 같은 구동 물리 ($gain · $physics)";
            f.FormBorderStyle = FormBorderStyle.Sizable;
            f.MinimizeBox = false; f.ShowInTaskbar = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.Font = new Font("맑은 고딕", 9F);
            f.ClientSize = new Size(900, 640);
            f.MinimumSize = new Size(760, 520);

            Font fBold = new Font("맑은 고딕", 9F, FontStyle.Bold);
            Color cHint = Color.FromArgb(90, 90, 90);
            Func<string, int, int, int, int, Label> mkLabel = delegate(string s, int x, int y, int w, int h)
            {
                Label l = new Label();
                l.Text = s; l.SetBounds(x, y, w, h);
                f.Controls.Add(l);
                return l;
            };

            // ── 로봇 전체 ($physics) ──
            mkLabel("로봇 전체 ($physics)", 10, 10, 300, 20).Font = fBold;
            mkLabel("자기충돌", 10, 37, 60, 20);
            ComboBox cbSelf = new ComboBox();
            cbSelf.DropDownStyle = ComboBoxStyle.DropDownList;
            cbSelf.Items.AddRange(new object[] { "적지 않음 (켬)", "켬", "끔" });
            cbSelf.SetBounds(72, 34, 120, 24);
            int nSelf = phys.EdhSelfCollide();
            cbSelf.SelectedIndex = (nSelf < 0) ? 0 : ((nSelf != 0) ? 1 : 2);
            f.Controls.Add(cbSelf);

            mkLabel("접촉 마찰", 210, 37, 62, 20);
            TextBox tFriction = new TextBox(); tFriction.SetBounds(274, 34, 64, 24);
            tFriction.Text = PhysTable_Num(phys.EffectiveFriction());
            f.Controls.Add(tFriction);

            mkLabel("timestep (s)", 356, 37, 78, 20);
            TextBox tTimestep = new TextBox(); tTimestep.SetBounds(436, 34, 70, 24);
            tTimestep.Text = PhysTable_Num(phys.EffectiveTimestep());
            f.Controls.Add(tTimestep);

            mkLabel("버스 전압 (V)", 524, 37, 82, 20);
            TextBox tBusV = new TextBox(); tBusV.SetBounds(608, 34, 64, 24);
            double dBusV = phys.EffectiveBusVoltage();
            tBusV.Text = (dBusV > 0.0) ? PhysTable_Num(dBusV) : "";
            f.Controls.Add(tBusV);

            Label lHint1 = mkLabel("빈칸 = 기본값: 자기충돌 켬 (MuJoCo 규칙 — 같은 몸·부모-자식만 제외), 접촉 마찰 1.0, timestep 0.002 s, " +
                                   "버스 전압 = 서보 사양 기준 전압 (effort·속도를 전압에 비례해 환산)", 10, 62, 880, 20);
            lHint1.ForeColor = cHint;
            lHint1.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            // ── 관절 구동 물리 ($gain) ──
            mkLabel("관절 구동 물리 ($gain)", 10, 92, 300, 20).Font = fBold;
            Label lHint2 = mkLabel("대상: all (모든 관절) / 서보 기종 (예: XC330-M288 — $servo 로 정한 기종) / 관절 (예: T13).  " +
                                   "우선순위: 관절 > 서보 기종 > all > 기본값 (kp 1000, kv 30, damping 0.1, armature 0.01, friction 0).\r\n" +
                                   "빈칸 = 아래 단계 값을 물려받음.  effort 빈칸 = 서보 정지토크 (버스 전압 환산), 0 또는 inf = 제한 없음.  " +
                                   "pgain = 서보 위치 P 이득으로 kp·damping 계산 (실측 kp 가 있으면 kp 를 적는다).", 10, 114, 880, 36);
            lHint2.ForeColor = cHint;
            lHint2.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            DataGridView gvGain = new DataGridView();
            gvGain.SetBounds(10, 154, 880, 180);
            gvGain.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gvGain.AllowUserToAddRows = true;
            gvGain.AllowUserToDeleteRows = true;
            gvGain.RowHeadersWidth = 28;
            gvGain.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            gvGain.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            gvGain.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gvGain.Columns.Add("target", "대상");
            gvGain.Columns[0].FillWeight = 160;
            for (int k = 0; k < s_astrPhysGainKeys.Length; k++)
                gvGain.Columns.Add(s_astrPhysGainKeys[k], s_astrPhysGainHead[k]);
            foreach (DataGridViewColumn col in gvGain.Columns) col.SortMode = DataGridViewColumnSortMode.NotSortable;
            foreach (string key in phys.EdhGainKeys())
            {
                Ojw.C3d.COjwUrdfPhysics_t.JointGain_t g;
                if (!phys.GainTable.TryGetValue(key, out g) || g == null) continue;
                object[] row = new object[1 + s_astrPhysGainKeys.Length];
                row[0] = key;
                for (int k = 0; k < s_astrPhysGainKeys.Length; k++) row[1 + k] = PhysTable_Num(PhysTable_JointGainValue(g, k));
                gvGain.Rows.Add(row);
            }
            f.Controls.Add(gvGain);

            // ── 미리보기 ──
            Label lPrev = mkLabel("미리보기 — $servo 로 기종을 정한 관절의 최종값 (메시로 기종을 정하는 관절은 내보내기 로그에 나온다)", 10, 344, 760, 20);
            lPrev.Font = fBold;
            Button btnPreview = new Button();
            btnPreview.Text = "미리보기";
            btnPreview.SetBounds(790, 340, 100, 26);
            btnPreview.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            f.Controls.Add(btnPreview);

            DataGridView gvPrev = new DataGridView();
            gvPrev.SetBounds(10, 370, 880, 194);
            gvPrev.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            gvPrev.ReadOnly = true;
            gvPrev.AllowUserToAddRows = false;
            gvPrev.AllowUserToDeleteRows = false;
            gvPrev.RowHeadersVisible = false;
            gvPrev.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gvPrev.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            gvPrev.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            gvPrev.BackgroundColor = Color.FromArgb(245, 245, 245);
            string[] astrPrevHead = { "관절", "기종", "kp\r\nN·m/rad", "kv\r\nN·m·s/rad", "damping\r\nN·m·s/rad", "armature\r\nkg·m²", "friction\r\nN·m", "effort\r\nN·m", "값이 온 단계" };
            for (int k = 0; k < astrPrevHead.Length; k++) gvPrev.Columns.Add("p" + k.ToString(ci), astrPrevHead[k]);
            gvPrev.Columns[1].FillWeight = 140;
            foreach (DataGridViewColumn col in gvPrev.Columns) col.SortMode = DataGridViewColumnSortMode.NotSortable;
            f.Controls.Add(gvPrev);

            Label lWarn = mkLabel("", 10, 570, 880, 34);
            lWarn.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lWarn.ForeColor = Color.FromArgb(180, 60, 40);

            Button btnOff = new Button(); btnOff.Text = "표 끄기 (종전 출력)"; btnOff.SetBounds(10, 606, 150, 28);
            Button btnOk = new Button(); btnOk.Text = "확인"; btnOk.SetBounds(690, 606, 96, 28);
            Button btnCancel = new Button(); btnCancel.Text = "취소"; btnCancel.SetBounds(794, 606, 96, 28);
            btnOff.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnOk.Anchor = btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCancel.DialogResult = DialogResult.Cancel;
            f.Controls.Add(btnOff); f.Controls.Add(btnOk); f.Controls.Add(btnCancel);
            f.CancelButton = btnCancel;

            string strBaseNote = (m_chkUrdfPhysics != null && !m_chkUrdfPhysics.Checked)
                ? "'물리 자동기입' 이 꺼져 있다 — 켜야 내보내기에 들어간다. " : "";
            lWarn.Text = strBaseNote + ((loadWarn.Count > 0) ? "EDH 경고: " + string.Join(" / ", loadWarn.ToArray()) : "");

            // 표 → EDH 줄들. 잘못된 칸이 있으면 err (줄은 만들지 않음)
            Func<List<string>, string> collect = delegate(List<string> lines)
            {
                for (int r = 0; r < gvGain.Rows.Count; r++)
                {
                    DataGridViewRow row = gvGain.Rows[r];
                    if (row.IsNewRow) continue;
                    string target = (row.Cells[0].Value == null) ? "" : row.Cells[0].Value.ToString().Trim();
                    var tok = new List<string>();
                    tok.Add("$gain"); tok.Add(target);
                    for (int k = 0; k < s_astrPhysGainKeys.Length; k++)
                    {
                        object v = row.Cells[1 + k].Value;
                        string sv = (v == null) ? "" : v.ToString().Trim();
                        if (sv.Length > 0) tok.Add(s_astrPhysGainKeys[k] + "=" + sv);
                    }
                    if (target.Length == 0 && tok.Count == 2) continue;   // 빈 줄
                    string where = (r + 1).ToString(ci) + "번째 줄";
                    if (target.Length == 0) return where + ": 대상이 비었다 (all / 서보 기종 / T13)";
                    if (target.IndexOf(',') >= 0) return where + ": 대상에 쉼표를 쓸 수 없다";
                    if (tok.Count == 2) return where + " (" + target + "): 값이 하나도 없다";
                    var g = new Ojw.C3d.COjwUrdfPhysics_t.JointGain_t();
                    string err = Ojw.C3d.COjwUrdfPhysics_t.ParseGainTokens(tok.ToArray(), 2, g);
                    if (err != null) return where + " (" + target + "): " + err;
                    lines.Add(Ojw.C3d.COjwUrdfPhysics_t.FormatGainLine(target, g));
                }

                double dFr = double.NaN, dTs = double.NaN, dBv = double.NaN;
                string sFr = tFriction.Text.Trim(), sTs = tTimestep.Text.Trim(), sBv = tBusV.Text.Trim();
                if (sFr.Length > 0 && (!double.TryParse(sFr, NumberStyles.Float, ci, out dFr) || dFr < 0.0)) return "접촉 마찰은 0 이상의 숫자";
                if (sTs.Length > 0 && (!double.TryParse(sTs, NumberStyles.Float, ci, out dTs) || dTs <= 0.0)) return "timestep 은 0 보다 큰 숫자 (초)";
                if (sBv.Length > 0 && (!double.TryParse(sBv, NumberStyles.Float, ci, out dBv) || dBv < 0.0)) return "버스 전압은 0 이상의 숫자 (V)";
                int nSc = (cbSelf.SelectedIndex == 1) ? 1 : ((cbSelf.SelectedIndex == 2) ? 0 : -1);
                string strPhysLine = Ojw.C3d.COjwUrdfPhysics_t.FormatPhysicsLine(nSc, dFr, dTs, dBv);
                if (strPhysLine != null) lines.Insert(0, strPhysLine);
                return null;
            };

            btnPreview.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                var lines = new List<string>();
                string err = collect(lines);
                if (err != null) { lWarn.Text = err; return; }
                if (lines.Count == 0) { lWarn.Text = "표가 비었다 — 구동 물리 표가 꺼진 상태 (종전 출력)"; gvPrev.Rows.Clear(); return; }
                var p = new Ojw.C3d.COjwUrdfPhysics_t();
                p.ApplyEdhDirectives(Ojw.C3d.COjwUrdfPhysics_t.ReplaceDriveDirectives(txtDhParams.Text, lines));
                gvPrev.Rows.Clear();
                foreach (Ojw.C3d.COjwUrdfPhysics_t.JointDrive_t d in p.PreviewServoJointDrives())
                {
                    gvPrev.Rows.Add(new object[]
                    {
                        d.Joint, d.Model ?? "",
                        d.Kp.ToString("0.####", ci), d.Kv.ToString("0.####", ci), d.Damping.ToString("0.####", ci),
                        d.Armature.ToString("0.######", ci), d.Friction.ToString("0.####", ci),
                        double.IsInfinity(d.Effort) ? "제한 없음" : d.Effort.ToString("0.####", ci),
                        d.Source
                    });
                }
                string sWarn = (p.Warnings.Count > 0) ? "경고: " + string.Join(" / ", p.Warnings.ToArray()) : "";
                if (gvPrev.Rows.Count == 0) sWarn = "$servo 로 기종을 정한 관절이 없다 — 값은 내보내기 로그에서 확인. " + sWarn;
                lWarn.Text = strBaseNote + sWarn;
            });

            btnOk.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                var lines = new List<string>();
                string err = collect(lines);
                if (err != null)
                {
                    lWarn.Text = err;
                    MessageBox.Show(f, err, "물리값", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                PhysTable_WriteBack(lines);
                f.DialogResult = DialogResult.OK;
            });

            btnOff.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                if (MessageBox.Show(f, "EDH 의 $gain·$physics 줄을 모두 지웁니다.\r\n" +
                        "내보내기는 종전과 같아집니다 (MJCF kp 1000·kv 30, USD 종전 구동값).\r\n\r\n지울까요?",
                        "물리값 — 표 끄기", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;
                PhysTable_WriteBack(new List<string>());
                f.DialogResult = DialogResult.OK;
            });

            using (f) { f.ShowDialog(this); }
        }

        /// <summary>EDH 의 $gain·$physics 줄을 바꿔 쓰고 다시 적용 (DH 적용 단추와 같은 경로)</summary>
        private void PhysTable_WriteBack(List<string> lines)
        {
            string strOld = txtDhParams.Text;
            string strNew = Ojw.C3d.COjwUrdfPhysics_t.ReplaceDriveDirectives(strOld, lines);
            if (strNew == strOld) return;
            txtDhParams.Text = strNew;
            ResetDhTextFormatting();
            btnApplyDh_Click(this, EventArgs.Empty);
            Ojw.printf(txtLogHistory, "[물리값] $gain·$physics {0}줄로 바꿈 — 다음 내보내기부터 URDF·MJCF·USD 에 같은 값으로 들어감\r\n", lines.Count);
        }
    }
}
