// EDH -> OpenJigWare designer file (.ojw), the same way MakeUrdf does it, plus a re-open check.
//   save : MakeUrdf [Apply DH] = MakeAll (Main.cs 2826~2920: Edh_SplitByInit -> per-chain kinematics slots -> CheckForward ->
//          merged slot -> Edh_BuildIkMappedDh -> MakeDHSkeleton_Urdf(bDrawing; $jointrange -> header limits) -> strDrawModel ->
//          CompileDesign), the motor table defaults projected to the header (CArmMotorSet_t.CreateDefault -> ComputeEffective ->
//          ApplyToHeader), then what the 3D view right-click menu File > Save does (FileSave(file, m_CHeader)) but in the text
//          format (FileSave(file, m_CHeader, EOjwFileFormat.Text)).  The EDH source itself is kept verbatim in the extension
//          section "edh" (header Ext) so the EDH can be restored from the file; the standard slots alone lose the $ lines.
//   check  : open the .ojw in a fresh offscreen C3d with FileOpen (what the designer does), dump header / motors / slots,
//            forward kinematics of each slot for the given poses, and write the restored EDH (<out_prefix>_restored_edh.txt).
//   restore: <file.ojw> <out_edh.txt> - EDH from the "edh" section (FileOpen_Without_Event, no 3D needed).
//   export : open, set each named pose and write the assembled 3D with ExportAllStl (<out_prefix>_<pose>.stl), 180 s limit.
// usage:
//   EdhToOjw.exe save    <edh.txt> <work_dir (has stl\)> <out.ojw> <view.tsv>
//   EdhToOjw.exe check   <file.ojw> <work_dir (has stl\)> <poses.tsv> <out_prefix> <view.tsv>
//   EdhToOjw.exe restore <file.ojw> <out_edh.txt>
//   EdhToOjw.exe export  <file.ojw> <work_dir (has stl\)> <poses.tsv> <out_prefix> <view.tsv>
// poses.tsv  : name \t a1 ... a16   (angles by axis 1..16, deg)
// view.tsv   : pan \t tilt \t swing \t x \t y \t z \t scale \t width \t height
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using OpenJigWare;

class EdhToOjw
{
    static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    static float[] ReadView(string path)
    {
        string[] p = File.ReadAllText(path).Trim().Split('\t');
        float[] v = new float[p.Length];
        for (int i = 0; i < p.Length; i++) v[i] = float.Parse(p[i], CI);
        return v;
    }

    static Ojw.C3d NewC3d(string workDir, float[] view)
    {
        var c3d = new Ojw.C3d();
        c3d.InitOffscreen((int)view[7], (int)view[8]);
        // MakeUrdf Init3d (Main.cs 2287~)
        c3d.SetFilePath_Design(workDir);
        c3d.SetStandardAxis(true);
        c3d.SetVirtualClass_Enable(false);
        c3d.SetAseFile_Path("stl");
        c3d.SetMeshDirs(new[] { Path.Combine(workDir, "stl") });   // default place is <exe folder>\stl (MakeUrdf: bin\Release\stl)
        c3d.SetSkeletonView(true);
        c3d.SetCoordMode(1);
        ApplyView(c3d, view);
        return c3d;
    }

    static void ApplyView(Ojw.C3d c3d, float[] view)
    {
        c3d.SetAngle_Display(view[0], view[1], view[2]);
        c3d.SetPos_Display(view[3], view[4], view[5]);
        c3d.SetScale(view[6]);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args[0] == "save") return Save(args);
            if (args[0] == "check") return Check(args);
            if (args[0] == "restore") return Restore(args);
            if (args[0] == "export")
            {
                new System.Threading.Timer(delegate { Console.Error.WriteLine("export timeout"); Environment.Exit(7); }, null, 180000, -1);
                return Export(args);
            }
        }
        catch (Exception ex) { Console.Error.WriteLine("EXCEPTION: " + ex); return 3; }
        Console.Error.WriteLine("usage: save|check ...");
        return 2;
    }

    static int Save(string[] a)
    {
        string edh = File.ReadAllText(a[1], Encoding.UTF8);
        string workDir = Path.GetFullPath(a[2]);
        string outPath = Path.GetFullPath(a[3]);
        float[] view = ReadView(a[4]);
        var c3d = NewC3d(workDir, view);

        // ---- MakeAll ----
        List<Ojw.C3d.CDhGroup> groups = Ojw.C3d.Edh_SplitByInit(edh);
        string[] t = c3d.m_CHeader.pstrKinematics;
        CDhParamAll[] d = c3d.m_CHeader.pDhParamAll;
        for (int i = 0; i < t.Length; i++) t[i] = null;
        for (int i = 0; i < d.Length; i++)
        {
            if (i < 256) { d[i] = new CDhParamAll(); d[i].DeleteAll(); }
            else d[i] = null;
        }
        for (int i = 0; i < groups.Count; i++)
            c3d.m_CHeader.pstrKinematics[i] = Ojw.C3d.Edh_StripInitFlag(Ojw.C3d.Edh_StripDollarLines(groups[i].DhText));
        c3d.CheckForward();
        if (groups.Count > 1)
        {
            CDhParamAll merged = new CDhParamAll();
            for (int i = 0; i < groups.Count; i++)
            {
                CDhParamAll src = c3d.m_CHeader.pDhParamAll[i];
                if (src == null) continue;
                for (int j = 0; j < src.GetCount(); j++) { CDhParam dp = src.GetData(j); if (dp != null) merged.AddData(dp); }
            }
            c3d.m_CHeader.pDhParamAll[groups.Count] = merged;
        }
        string mapped = Ojw.C3d.Edh_BuildIkMappedDh(edh, groups);
        TextBox txt = new TextBox();
        string cmd = "", xml = "";
        c3d.m_CHeader.strDrawModel = c3d.MakeDHSkeleton_Urdf(true, true, true, true, 10.0f, 20.0f, Color.Violet, mapped,
                                                              0, 0, 0, 0, 0, 0, 0, ref txt, ref cmd, ref xml);
        c3d.CompileDesign();

        // ---- motor table defaults -> header (MakeUrdf ArmMotor_AfterRebuild: direction +, zero 2048, limits = $jointrange) ----
        var axes = new List<int>(Ojw.C3d.Edh_ExtractMotorIds(edh));   // MakeUrdf ExtractMotorIds
        var set = Ojw.CArmMotorSet_t.CreateDefault(axes.ToArray(), "");
        set.ComputeEffective(c3d);
        set.ApplyToHeader(c3d, null);

        // ---- right-click File > Save, text format, with the EDH source in extension section "edh" ----
        ApplyView(c3d, view);                       // header view = screen values at save time
        if (c3d.m_CHeader.Ext == null) c3d.m_CHeader.Ext = new Ojw.C3d.COjwFileExt();
        c3d.m_CHeader.Ext.Set("edh", edh);
        c3d.FileSave(outPath, c3d.m_CHeader, Ojw.C3d.EOjwFileFormat.Text);
        string err = c3d.GetFileSave_Error() ?? "";
        bool ok = err.Length == 0 && File.Exists(outPath) && new FileInfo(outPath).Length > 0;
        Console.Out.WriteLine("groups=" + groups.Count + " axes=" + string.Join(",", axes) + " version=" + c3d.m_CHeader.strVersion
                              + " save=" + ok + " err=" + err + " limitConflict=" + set.LimitConflict);
        c3d.DestroyOffscreen();
        return ok ? 0 : 5;
    }

    static string Js(string s)
    {
        if (s == null) return "null";
        var sb = new StringBuilder("\"");
        foreach (char ch in s)
        {
            if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch);
            else if (ch < 0x20 || ch > 0x7e) sb.AppendFormat("\\u{0:x4}", (int)ch);
            else sb.Append(ch);
        }
        return sb.Append('"').ToString();
    }
    static string F(double v) { return v.ToString("R", CI); }

    static int Check(string[] a)
    {
        string ojw = Path.GetFullPath(a[1]);
        string workDir = Path.GetFullPath(a[2]);
        string prefix = Path.GetFullPath(a[4]);
        float[] view = ReadView(a[5]);
        var c3d = NewC3d(workDir, view);
        bool opened = c3d.FileOpen(ojw);
        string warn = c3d.GetFileOpen_Warn() ?? "";
        var h = c3d.m_CHeader;
        var js = new StringBuilder("{");
        js.AppendFormat("\"opened\":{0},\"warn\":{1},\"version\":{2},\"format\":{3},\"title\":{4},\"model\":{5},\"nMotorCnt\":{6},",
            opened ? "true" : "false", Js(warn), Js(h.strVersion), Js(h.eFileFormat.ToString()), Js((h.strTitle ?? "").TrimEnd('\0')),
            Js((h.strModelName ?? "").TrimEnd('\0')), h.nMotorCnt);
        js.AppendFormat("\"view\":[{0},{1},{2},{3},{4},{5},{6}],", F(h.SInitAngle.pan), F(h.SInitAngle.tilt), F(h.SInitAngle.swing),
            F(h.SInitPos.x), F(h.SInitPos.y), F(h.SInitPos.z), F(h.fInitScale));
        // slots
        js.Append("\"slots\":[");
        int nSlots = 0;
        for (int i = 0; i < 256; i++)
        {
            if (string.IsNullOrEmpty(h.pstrKinematics[i])) continue;
            if (nSlots++ > 0) js.Append(',');
            js.AppendFormat("{{\"index\":{0},\"text\":{1}}}", i, Js(h.pstrKinematics[i]));
        }
        js.Append("],");
        string draw = h.strDrawModel ?? "";
        js.AppendFormat("\"drawModel_lines\":{0},", draw.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries).Length);
        var stls = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in Regex.Matches(draw, @"[A-Za-z0-9_\-\.]+\.stl", RegexOptions.IgnoreCase)) stls.Add(m.Value);
        js.Append("\"drawModel_stl\":[");
        int k = 0;
        foreach (string s in stls) { if (k++ > 0) js.Append(','); js.Append(Js(s)); }
        js.Append("],");
        // motors 0..20
        js.Append("\"motors\":[");
        for (int ax = 0; ax <= 20; ax++)
        {
            var m = h.pSMotorInfo[ax];
            if (ax > 0) js.Append(',');
            js.AppendFormat("{{\"axis\":{0},\"id\":{1},\"dir\":{2},\"center\":{3},\"lo\":{4},\"hi\":{5},\"name\":{6},\"model\":{7},\"mirror\":{8},\"mechmove\":{9},\"mechangle\":{10}}}",
                ax, m.nMotorID, m.nMotorDir, m.nCenter_Evd, F(m.fLimit_Down), F(m.fLimit_Up), Js((m.strNickName ?? "").TrimEnd('\0')),
                m.nHwMotor_Key, m.nAxis_Mirror, m.nMechMove, F(m.fMechAngle));
        }
        js.Append("],");
        // FK per pose and slot (text re-parsed with MakeDhParam, and the slot compiled by FileOpen)
        js.Append("\"fk\":[");
        int np = 0;
        var poses = new List<KeyValuePair<string, double[]>>();
        foreach (string ln in File.ReadAllLines(a[3], Encoding.UTF8))
        {
            if (ln.Trim().Length == 0) continue;
            string[] p = ln.Split('\t');
            double[] ang = new double[256];
            for (int i = 1; i < p.Length; i++) ang[i] = double.Parse(p[i], CI);
            poses.Add(new KeyValuePair<string, double[]>(p[0], ang));
        }
        foreach (var pose in poses)
        {
            if (np++ > 0) js.Append(',');
            js.AppendFormat("{{\"pose\":{0},\"tips\":[", Js(pose.Key));
            for (int i = 0; i < nSlots; i++)
            {
                CDhParamAll dp;
                Ojw.CKinematics.CForward.MakeDhParam(h.pstrKinematics[i], out dp);
                double x, y, z, x2 = double.NaN, y2 = double.NaN, z2 = double.NaN;
                Ojw.CKinematics.CForward.CalcKinematics(dp, pose.Value, out x, out y, out z);
                if (h.pDhParamAll[i] != null && h.pDhParamAll[i].GetCount() > 0)
                    Ojw.CKinematics.CForward.CalcKinematics(h.pDhParamAll[i], pose.Value, out x2, out y2, out z2);
                if (i > 0) js.Append(',');
                js.AppendFormat("[{0},{1},{2},{3},{4},{5}]", F(x), F(y), F(z), F(x2), F(y2), F(z2));
            }
            js.Append("]}");
        }
        js.Append("],");
        // limit clamp check: SetData clamps to header limits (CalcLimit)
        js.Append("\"clamp\":[");
        for (int ax = 1; ax <= 16; ax++)
        {
            c3d.SetData(ax, -400f); float lo = c3d.GetData(ax);
            c3d.SetData(ax, 400f); float hi = c3d.GetData(ax);
            c3d.SetData(ax, 0f);
            if (ax > 1) js.Append(',');
            js.AppendFormat("[{0},{1},{2}]", ax, F(lo), F(hi));
        }
        js.Append("],");
        string edhBack = (h.Ext != null) ? h.Ext.Get("edh") : null;
        js.AppendFormat("\"ext_sections\":[{0}],\"edh_section\":{1}}}",
            (h.Ext != null && h.Ext.Count > 0) ? "\"" + string.Join("\",\"", h.Ext.Names) + "\"" : "",
            edhBack != null ? "true" : "false");
        File.WriteAllText(prefix + "_check.json", js.ToString(), new UTF8Encoding(false));
        if (edhBack != null) File.WriteAllText(prefix + "_restored_edh.txt", edhBack, new UTF8Encoding(false));
        Console.Out.WriteLine("opened=" + opened + " slots=" + nSlots + " warn=" + warn.Replace("\r\n", " | "));
        c3d.DestroyOffscreen();
        return opened ? 0 : 6;
    }

    static int Restore(string[] a)
    {
        var c3d = new Ojw.C3d();               // no Init: file reading only
        Ojw.C3d.COjwDesignerHeader h;
        bool ok = c3d.FileOpen_Without_Event(Path.GetFullPath(a[1]), out h);
        string edh = (ok && h != null && h.Ext != null) ? h.Ext.Get("edh") : null;
        Console.Out.WriteLine("opened=" + ok + " format=" + (h != null ? h.eFileFormat.ToString() : "?") + " edh=" + (edh != null));
        if (edh == null) return 8;
        File.WriteAllText(Path.GetFullPath(a[2]), edh, new UTF8Encoding(false));
        return 0;
    }

    // Open the .ojw, put each named pose into the display items the way OjwDraw does (fAngle = motor[nName]) and write the
    // assembled meshes with the right-click menu's "Export All STL" (ExportAllStl) - no OpenGL read-back needed.
    static int Export(string[] a)
    {
        string ojw = Path.GetFullPath(a[1]);
        string workDir = Path.GetFullPath(a[2]);
        string prefix = Path.GetFullPath(a[4]);
        float[] view = ReadView(a[5]);
        var c3d = NewC3d(workDir, view);
        bool opened = c3d.FileOpen(ojw);
        int nOk = 0;
        foreach (string ln in File.ReadAllLines(a[3], Encoding.UTF8))
        {
            if (ln.Trim().Length == 0) continue;
            string[] p = ln.Split('\t');
            if (Regex.IsMatch(p[0], @"^r\d+$")) continue;
            float[] mot = new float[256];
            for (int ax = 1; ax < p.Length && ax <= 16; ax++) mot[ax] = float.Parse(p[ax], CI);
            foreach (var all in new[] { c3d.OjwDispAll, c3d.OjwDispAll_User })
                for (int i = 0; i < all.GetCount(); i++)
                {
                    var d = all.GetData(i);
                    if (d != null && d.nName >= 0 && d.nName < mot.Length) d.fAngle = mot[d.nName];
                }
            bool ok = c3d.ExportAllStl(prefix + "_" + p[0] + ".stl");
            Console.Out.WriteLine(p[0] + " export=" + ok);
            if (ok) nOk++;
        }
        c3d.DestroyOffscreen();
        return opened && nOk > 0 ? 0 : 6;
    }
}
