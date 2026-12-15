using System.Reflection;

namespace Monogatari.Probe;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args is ["--version"])
        {
            Console.Out.WriteLine(GetVersion());
            return 0;
        }

        Console.Out.WriteLine($"Battery Monogatari Probe {GetVersion()}");
        Console.Out.WriteLine("This is the C0 scaffold. The probe commands are not implemented yet.");
        Console.Out.WriteLine("See docs/roadmap.md for what comes next.");

        return args is [] or ["--help"] or ["-h"] ? 0 : 2;
    }

    private static string GetVersion()
    {
        return typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
    }
}
