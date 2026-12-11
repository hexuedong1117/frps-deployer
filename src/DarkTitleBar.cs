using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FrpsDeployer
{
    internal static class DarkTitleBar
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void Apply(Form form)
        {
            if (form == null || !form.IsHandleCreated) return;
            int enabled = 1;
            try
            {
                int result = DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int));
                if (result != 0)
                {
                    DwmSetWindowAttribute(form.Handle, 19, ref enabled, sizeof(int));
                }
            }
            catch
            {
            }
        }
    }
}
