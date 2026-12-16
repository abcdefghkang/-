using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 命令下发：对应原工程「APS系统运行命令表」+ 系统运行命令字节
    //   点命令按钮 -> 查表取命令码 -> 写入全局 -> 组 422 帧 -> 串口下发
    //   回写「调用状态<1B/4C>」红色条与发送报文表
    // ============================================================
    internal static class CmdInvoke
    {
        public static readonly Color OkGreen = Color.FromArgb(40, 150, 60);
        public static readonly Color IdleRed = Color.FromArgb(205, 40, 40);

        // 协议版本 → 命令表「协议版本」列取值
        private static string VerTag(string ver)
        {
            if (ver == "4C") return "20A_C";
            if (ver == "1B") return "128";
            return ver;
        }

        public static void Invoke(string ver, string name, Label status, string channel)
        {
            int code = -1;
            string dev = "";
            DataTable t = App.Table("APS系统运行命令表");
            string tag = VerTag(ver);
            if (t != null)
            {
                int best = -1;
                for (int i = 0; i < t.Rows.Count; i++)
                {
                    DataRow r = t.Rows[i];
                    if (Convert.ToString(r["APS系统运行命令"]).Trim() != name) continue;
                    string pv = Convert.ToString(r["协议版本"]).Trim();
                    int c = ParseCode(Convert.ToString(r["命令码"]));
                    if (c < 0) continue;
                    if (code < 0) { code = c; dev = Convert.ToString(r["所属设备"]).Trim(); }
                    if (pv == tag) { best = c; dev = Convert.ToString(r["所属设备"]).Trim(); break; }
                }
                if (best >= 0) code = best;
            }

            if (code < 0)
            {
                Set(status, "调用状态<" + ver + ">：" + name + "（无命令码）", IdleRed);
                App.Log("命令无定义: " + name + " 版本 " + tag);
                return;
            }

            VarBus.Set("系统运行命令", (double)code);
            VarBus.Set("系统运行命令名称", name);
            VarBus.Set("系统运行命令.通道", channel);
            // 命令同时下发到共享变量：原工程 RIU 命令状态机在 Frame "0/3/4" 里写
            // [APSC]启动左/右ATS、[RIU]打开左/右ATS（名字不匹配时 SetAts 内部直接返回）
            SvBinding.SetAts(name, true);

            byte[] frame = BuildCommandFrame(code);
            bool sent = Send(channel, frame);

            string hex = "0x" + code.ToString("X2");
            Set(status, "调用状态<" + ver + ">：" + name + " " + hex +
                (sent ? " 已下发" : " 已组帧"), OkGreen);
            App.Log("命令 " + name + " " + hex + " -> " + channel + " / " + dev +
                " / 帧 " + (frame == null ? 0 : frame.Length) + " 字节");
        }

        private static void Set(Label l, string text, Color c)
        {
            if (l == null) return;
            l.Text = text;
            l.BackColor = c;
        }

        private static int ParseCode(string s)
        {
            s = (s == null) ? "" : s.Trim();
            if (s.Length == 0) return -1;
            try
            {
                if (s.StartsWith("0x") || s.StartsWith("0X"))
                    return Convert.ToInt32(s.Substring(2), 16);
                return Convert.ToInt32(s);
            }
            catch { return -1; }
        }

        // 把命令码写入含「系统运行命令」字段的报文
        private static byte[] BuildCommandFrame(int code)
        {
            if (!RiuProtocol.Loaded) return null;
            int msgId = -1;
            string fieldName = "";
            for (int i = 0; i < RiuProtocol.Fields.Count; i++)
            {
                RiuField f = RiuProtocol.Fields[i];
                if (f.Name != "系统运行命令") continue;
                msgId = f.MsgId; fieldName = f.Name;
                break;
            }
            if (msgId < 0) return null;
            Dictionary<string, double> v = new Dictionary<string, double>();
            v[fieldName] = code;
            return RiuProtocol.Build(msgId, v);
        }

        // 实时模式走对应串口，模拟模式只组帧
        private static bool Send(string channel, byte[] frame)
        {
            if (frame == null) return false;
            if (App.SimulateMode) return false;
            SerialLink link = (channel == "4C") ? Devices.Riu4C : Devices.Riu4B;
            if (link == null || link.Simulated) return false;
            string msg;
            return link.Write(frame, frame.Length, out msg);
        }

        // 把组好的帧填到 40 字节发送报文表（表头为字节序号，数据行写十六进制）
        public static void ShowFrame(string gridName, byte[] frame)
        {
            DataGridView g = FindGrid(Form.ActiveForm, gridName);
            if (g == null) return;
            if (g.Rows.Count < 1) return;
            for (int i = 0; i < 40 && i < g.Columns.Count; i++)
            {
                string s = (frame != null && i < frame.Length) ? frame[i].ToString("X2") : "";
                g.Rows[0].Cells[i].Value = s;
            }
        }

        private static DataGridView FindGrid(Control root, string name)
        {
            if (root == null) return null;
            foreach (Control c in root.Controls)
            {
                DataGridView g = c as DataGridView;
                if (g != null && g.Name == name) return g;
                DataGridView d = FindGrid(c, name);
                if (d != null) return d;
            }
            return null;
        }
    }
}
