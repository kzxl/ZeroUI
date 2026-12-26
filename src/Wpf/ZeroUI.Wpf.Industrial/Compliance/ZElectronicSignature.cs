using System;
using System.Windows;
using ZeroUI.Core.Compliance;

namespace ZeroUI.Wpf.Compliance
{
    public class ZElectronicSignature
    {
        public static SignatureResult Show(Window owner, string reason)
        {
            return new SignatureResult { IsValid = false };
        }
    }

}
