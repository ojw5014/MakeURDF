// Headless replay of MakeUrdf [View URDF] (btnExportUrdf_Click -> ExportUrdfFiles, MakeUrdf\Main.cs 5908~6160, then
// OpenUrdfInBrowser 5745~5789) with the same OpenJigWare.dll calls, in the same order, writing the same files:
//   robot_stl.urdf, robot_stl_isaac.urdf, robot_commands.txt, robot_stl.xml, robot_stl.html, stl\ (+ world_cameras.json,
//   delta_passive.json, robot_stl_tracks.json only when the model has them) and export_log.txt (the log panel text).
// The DH text is taken like the GUI: DhBuilder.ImportFromText(DH box text) -> GenerateFullDh().
// usage: MakeUrdfExport.exe <edh.txt> <stl_source_dir> <urdf_dir> <view All|Skeleton|STL> <fixedBase 0|1> <physics 0|1> <exportScene 0|1>
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using OpenJigWare;

class MakeUrdfExport
{
    static StringBuilder LOG = new StringBuilder();
    static void P(string fmt, params object[] a) { LOG.Append(a.Length > 0 ? string.Format(fmt, a) : fmt); }

    static List<string> CollectMeshFilenames(string strUrdfCommand)   // Main.cs 5889
    {
        var result = new List<string>();
        foreach (string line in strUrdfCommand.Split('\n'))
        {
            string t = line.Trim();
            if (!t.StartsWith("mesh,")) continue;
            string[] parts = t.Split(',');
            if (parts.Length < 2) continue;
            string fname = parts[1].Trim();
            if (!string.IsNullOrEmpty(fname) && !result.Contains(fname)) result.Add(fname);
        }
        return result;
    }

    static string XmlHtml(string xml, string title, string subtitle)   // Main.cs OpenXmlInBrowser 5751~5787
    {
        StringBuilder h = new StringBuilder();
        h.AppendLine("<!DOCTYPE html>");
        h.AppendLine("<html lang=\"ko\"><head><meta charset=\"UTF-8\">");
        h.AppendFormat("<title>{0}</title>\n", Ojw.C3d.Html_Escape(title));
        h.AppendLine("<style>");
        h.AppendLine("*{margin:0;padding:0;box-sizing:border-box}");
        h.AppendLine("body{background:#1e1e1e;color:#d4d4d4;font-family:Consolas,monospace;padding:20px}");
        h.AppendLine("h1{color:#569cd6;font-size:20px;margin-bottom:8px}");
        h.AppendLine(".info{color:#888;font-size:13px;margin-bottom:16px}");
        h.AppendLine("table{border-collapse:collapse;width:100%}");
        h.AppendLine("td{padding:0 12px;white-space:pre;font-size:14px;line-height:1.7;vertical-align:top}");
        h.AppendLine("tr:hover{background:#2a2a2a}");
        h.AppendLine(".ln{color:#555;text-align:right;user-select:none;width:40px;padding-right:16px}");
        h.AppendLine(".tag{color:#569cd6}");
        h.AppendLine(".atn{color:#9cdcfe}");
        h.AppendLine(".atv{color:#ce9178}");
        h.AppendLine(".cmt{color:#6a9955;font-style:italic}");
        h.AppendLine(".pnc{color:#808080}");
        h.AppendLine(".kw{color:#c586c0}");
        h.AppendLine("</style></head><body>");
        h.AppendFormat("<h1>{0}</h1>\n", Ojw.C3d.Html_Escape(title));
        h.AppendFormat("<div class=\"info\">{0}</div>\n", Ojw.C3d.Html_Escape(subtitle));
        h.AppendLine("<table><tbody>");
        string[] lines = xml.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.TrimEnd().Length == 0 && i == lines.Length - 1) break;
            h.AppendFormat("<tr><td class=\"ln\">{0}</td><td>", i + 1);
            h.Append(Ojw.C3d.Html_ColorizeXmlLine(line));
            h.AppendLine("</td></tr>");
        }
        h.AppendLine("</tbody></table></body></html>");
        return h.ToString();
    }

    [STAThread]
    static int Main(string[] args)
    {
        string edhText = File.ReadAllText(args[0], Encoding.UTF8);
        string stlSrcDir = Path.GetFullPath(args[1]);
        string urdfDir = Path.GetFullPath(args[2]);
        string view = args[3];
        bool bFixed = args[4] == "1", bPhysics = args[5] == "1", bScene = args[6] == "1";
        string stlSub = "stl";
        string stlDir = Path.Combine(urdfDir, stlSub);
        string meshPrefix = stlSub;
        Directory.CreateDirectory(urdfDir);
        Directory.CreateDirectory(stlDir);

        // [Apply DH] -> m_Builder.ImportFromText(txtDhParams.Text); export uses m_Builder.GenerateFullDh()
        var builder = new Ojw.DhBuilder();
        builder.ImportFromText(edhText);
        string dhString = builder.GenerateFullDh();
        File.WriteAllText(Path.Combine(urdfDir, "..", "export_dh_text_GenerateFullDh.txt"), dhString, new UTF8Encoding(false));

        List<string> edhSyntaxErrors = OpenJigWare.CEdhValidator.Validate(dhString);
        if (edhSyntaxErrors.Count > 0)
        {
            P("[EDH 검증] 문법 경고 {0}건 (Export 는 계속):\r\n", edhSyntaxErrors.Count);
            for (int ei = 0; ei < edhSyntaxErrors.Count && ei < 10; ei++) P("  {0}\r\n", edhSyntaxErrors[ei]);
        }
        else P("[EDH 검증] 문법 경고 0건\r\n");

        // 3D control (MakeUrdf Init3d)
        Form f = new Form();
        f.ShowInTaskbar = false; f.Opacity = 0; f.Size = new Size(320, 240);
        Panel pn = new Panel(); pn.Size = new Size(300, 200); f.Controls.Add(pn); f.Show();
        var c3d = new Ojw.C3d();
        c3d.Init(pn);
        c3d.SetFilePath_Design(Path.GetDirectoryName(stlSrcDir.TrimEnd('\\')));
        c3d.SetStandardAxis(true);
        c3d.SetVirtualClass_Enable(false);
        c3d.SetAseFile_Path("stl");
        c3d.SetMeshDirs(new[] { stlSrcDir });
        c3d.SetSkeletonView(true);
        c3d.SetCoordMode(1);

        bool bShowSkeleton = view != "STL", bShowMesh = view != "Skeleton";   // GetViewModeFlags: All / Skeleton / STL
        string strUrdfCommand = "", strUrdfXml = "";
        TextBox txtMessage = new TextBox();
        c3d.MakeDHSkeleton_Urdf(false, true, bShowSkeleton, bShowMesh, 10.0f, 20.0f, Color.Violet,
                                dhString, 0, 0, 0, 0, 0, 0, 0, ref txtMessage, ref strUrdfCommand, ref strUrdfXml);

        foreach (string fname in CollectMeshFilenames(strUrdfCommand))
        {
            string justName = Path.GetFileName(fname);
            string src = Path.Combine(stlSrcDir, justName);
            string dst = Path.Combine(stlDir, justName);
            if (File.Exists(src)) { File.Copy(src, dst, true); P("[Export] STL 복사: {0}\r\n", justName); }
            else P("[Export] STL 없음(스킵): {0}\r\n", justName);
        }

        var urdfBuilder = new Ojw.C3d.COjwUrdfBuilder_t();
        urdfBuilder.RobotName = "ojw_robot";
        urdfBuilder.MeshFolder = meshPrefix;
        urdfBuilder.ExportScene = bScene;
        if (bFixed) urdfBuilder.SetWorldFixed();
        urdfBuilder.ParseCommands(strUrdfCommand);
        strUrdfXml = urdfBuilder.Build();

        if (bPhysics)
        {
            try
            {
                var phys = new Ojw.C3d.COjwUrdfPhysics_t();
                string dirLog = phys.ApplyEdhDirectives(dhString);
                if (!string.IsNullOrEmpty(dirLog)) P("{0}", dirLog);
                foreach (string w in phys.Warnings) P("[Physics] 경고: {0}\r\n", w);
                string physLog;
                strUrdfXml = phys.ProcessUrdf(strUrdfXml, urdfDir, out physLog);
                P("{0}", physLog);
                foreach (string w in phys.Warnings) P("[Physics] 경고: {0}\r\n", w);
            }
            catch (Exception physEx) { P("[Physics] 자동 기입 실패 (원본 유지): {0}\r\n", physEx.Message); }
        }

        string urdfPath = Path.Combine(urdfDir, "robot_stl.urdf");
        File.WriteAllText(urdfPath, strUrdfXml, Encoding.UTF8);
        P("[Export] {0} 저장 완료\r\n", "robot_stl.urdf");

        if (urdfBuilder.HasWorldCameras())
        {
            File.WriteAllText(Path.Combine(urdfDir, "world_cameras.json"), urdfBuilder.BuildWorldCamerasJson(), new UTF8Encoding(false));
            P("[Export] world_cameras.json 저장 완료 (world_fixed 카메라)\r\n");
        }
        var lstPassive = c3d.GetLastPassiveJointsUrdf();
        if (lstPassive != null && lstPassive.Count > 0)
        {
            File.WriteAllText(Path.Combine(urdfDir, "delta_passive.json"), c3d.BuildPassiveJointsJson(), new UTF8Encoding(false));
            P("[Export] delta_passive.json 저장 완료 (종동 조인트 {0}개)\r\n", lstPassive.Count);
        }

        List<string> isaacLog;
        string strIsaacXml = Ojw.C3d.COjwUrdfBuilder_t.SanitizeUrdfForIsaacSim(strUrdfXml, stlDir, out isaacLog);
        File.WriteAllText(Path.Combine(urdfDir, "robot_stl_isaac.urdf"), strIsaacXml, Encoding.UTF8);
        P("[Isaac] ── Isaac Sim 호환 후처리 ──────────────\r\n");
        P("[Isaac] {0} 저장 완료\r\n", "robot_stl_isaac.urdf");
        if (isaacLog.Count == 0) P("[Isaac] 변경 없음\r\n");
        else foreach (string entry in isaacLog) P("{0}\r\n", entry);

        File.WriteAllText(Path.Combine(urdfDir, "robot_commands.txt"), strUrdfCommand, Encoding.UTF8);

        var mjcfBuilder = new Ojw.C3d.COjwUrdfBuilder_t();
        mjcfBuilder.RobotName = "ojw_robot";
        mjcfBuilder.MeshFolder = meshPrefix;
        if (bFixed) mjcfBuilder.SetWorldFixed();
        mjcfBuilder.ParseCommands(strUrdfCommand);
        string strMjcfXml = bPhysics ? mjcfBuilder.BuildMjcfFromUrdf(strUrdfXml, ".") : mjcfBuilder.BuildMjcf("robot_stl.urdf", ".");
        File.WriteAllText(Path.Combine(urdfDir, "robot_stl.xml"), strMjcfXml, Encoding.UTF8);
        P("[Export] {0} 저장 완료\r\n", "robot_stl.xml");

        var trackMetas = c3d.GetLastTrackBeltMetasUrdf();
        if (trackMetas != null && trackMetas.Count > 0)
        {
            foreach (var m in trackMetas)
                if (!string.IsNullOrEmpty(m.segmentStl) && !m.segmentStl.Contains("/") && !m.segmentStl.Contains("\\"))
                    m.segmentStl = meshPrefix.TrimEnd('/', '\\') + "/" + m.segmentStl;
            File.WriteAllText(Path.Combine(urdfDir, "robot_stl_tracks.json"), c3d.BuildTrackBeltJson(), Encoding.UTF8);
            P("[Export] robot_stl_tracks.json 저장 완료 (트랙 {0}개)\r\n", trackMetas.Count);
        }
        P("[Export] 완료 → {0}\r\n", Path.GetFileName(urdfDir));

        // [View URDF] then writes the URDF viewer page (OpenUrdfInBrowser; the browser is not opened here)
        string urdfXml = File.ReadAllText(urdfPath);
        File.WriteAllText(Path.Combine(urdfDir, "robot_stl.html"), XmlHtml(urdfXml, "URDF Viewer", "robot_stl.urdf"), Encoding.UTF8);

        File.WriteAllText(Path.Combine(urdfDir, "..", "export_log.txt"), LOG.ToString(), new UTF8Encoding(false));
        Console.Out.Write(LOG.Length > 600 ? LOG.ToString(0, 600) : LOG.ToString());
        f.Close();
        return 0;
    }
}
