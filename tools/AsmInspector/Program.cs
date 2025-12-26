using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Usage: AsmInspector <path-to-Assembly-CSharp.dll> [searchTerm]");
            return 2;
        }

        var assemblyPath = Path.GetFullPath(args[0]);
        var search = args.Length >= 2 ? args[1] : "EntityTrader|Trader|OnEntityActivated|TileEntityLoot|SecureLoot|EntityNPC|Dialog|XUiC_Dialog";

        if (!File.Exists(assemblyPath))
        {
            Console.Error.WriteLine($"File not found: {assemblyPath}");
            return 2;
        }

        var dir = Path.GetDirectoryName(assemblyPath)!;

        // 7D2D ships .NET Framework-era assemblies in the Managed folder (including mscorlib.dll).
        // Use those as the core for metadata loading, otherwise the modern .NET runtime assemblies can conflict.
        var gameAssemblies = Directory.GetFiles(dir, "*.dll");
        var resolver = new PathAssemblyResolver(gameAssemblies);

        using var mlc = new MetadataLoadContext(resolver, coreAssemblyName: "mscorlib");
        var asm = mlc.LoadFromAssemblyPath(assemblyPath);

        var regex = new System.Text.RegularExpressions.Regex(search, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        var allTypes = asm.GetTypes();

        var types = allTypes
            .Where(t =>
            {
                var fullName = t.FullName ?? string.Empty;
                if (regex.IsMatch(fullName)) return true;

                try
                {
                    var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                    return t.GetMethods(flags).Any(m => regex.IsMatch(m.Name))
                        || t.GetFields(flags).Any(f => regex.IsMatch(f.Name));
                }
                catch
                {
                    return false;
                }
            })
            .OrderBy(t => t.FullName)
            .ToList();

        Console.WriteLine($"Assembly: {asm.GetName().Name}");
        Console.WriteLine($"Search: {search}");
        Console.WriteLine($"Matched types: {types.Count}");
        Console.WriteLine();

        foreach (var t in types)
        {
            Console.WriteLine($"TYPE: {t.FullName}");

            var typeNameMatches = regex.IsMatch(t.FullName ?? string.Empty);

            var fields = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(f => typeNameMatches || regex.IsMatch(f.Name))
                .OrderBy(f => f.Name)
                .ToList();

            foreach (var f in fields)
            {
                Console.WriteLine($"  FIELD {f.Attributes} {f.FieldType.FullName} {f.Name}");
            }

            var methods = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(m => typeNameMatches || regex.IsMatch(m.Name))
                .OrderBy(m => m.Name)
                .ThenBy(m => m.GetParameters().Length)
                .ToList();

            foreach (var m in methods)
            {
                Console.WriteLine("  " + FormatMethod(m));
            }

            Console.WriteLine();
        }

        return 0;
    }

    private static string FormatMethod(MethodInfo m)
    {
        var parameters = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.FullName} {p.Name}"));
        return $"{m.Attributes} {m.ReturnType.FullName} {m.Name}({parameters})";
    }
}
