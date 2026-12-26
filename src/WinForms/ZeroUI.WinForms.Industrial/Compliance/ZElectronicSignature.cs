using System;
using System.ComponentModel;
using System.Windows.Forms;
using ZeroUI.Core.Compliance;

namespace ZeroUI.WinForms.Compliance
{
    public class ZElectronicSignature
    {
        public static SignatureResult Show(IWin32Window owner, string reason)
        {
            return new SignatureResult { IsValid = false };
        }
    }

}
