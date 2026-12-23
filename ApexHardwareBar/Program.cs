using System;
using System.Windows.Forms;

namespace ApexHardwareBar;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new BarForm());
    }
}
