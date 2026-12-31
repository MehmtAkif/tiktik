// Dosya özelliklerinde ve Ayarlar'da görünen ad ve sürüm.
using System.Reflection;

[assembly: AssemblyTitle("Tiktik")]
[assembly: AssemblyProduct("Tiktik")]
[assembly: AssemblyDescription("A tiny pixel friend that keeps your to-do list")]
[assembly: AssemblyCopyright("MIT License")]
[assembly: AssemblyVersion("0.9.0.0")]
[assembly: AssemblyFileVersion("0.9.0.0")]

public static class Surum
{
    public static string Yazi { get { return typeof(Surum).Assembly.GetName().Version.ToString(3); } }
}
