using System.Reflection;
using System.Runtime.Loader;

// 用法: GameApiDump <Assembly-CSharp.dll 路径> <游戏 Managed 目录> [类型名关键词...]
// 示例: GameApiDump "D:\...\Assembly-CSharp.dll" "D:\...\Managed" HeroineAI RoomGameManager

if (args.Length < 2)
{
    Console.WriteLine("用法: GameApiDump <dll> <managedDir> [关键词...]");
    return 1;
}

var dllPath = Path.GetFullPath(args[0]);
var managedDir = Path.GetFullPath(args[1]);
var keywords = args.Skip(2).Select(k => k.ToLowerInvariant()).ToArray();

var alc = new AssemblyLoadContext("game-dump", isCollectible: true);
alc.Resolving += (ctx, name) =>
{
    var path = Path.Combine(managedDir, name.Name + ".dll");
    return File.Exists(path) ? ctx.LoadFromAssemblyPath(path) : null;
};

try
{
    var asm = alc.LoadFromAssemblyPath(dllPath);
    var types = asm.GetTypes()
        .Where(t => !t.FullName.Contains("+<") && !t.FullName.Contains("+<>c"))
        .Where(t => keywords.Length == 0 || keywords.Any(k => t.FullName.ToLowerInvariant().Contains(k)))
        .OrderBy(t => t.FullName)
        .ToArray();

    Console.WriteLine($"共匹配 {types.Length} 个类型：");
    foreach (var t in types)
    {
        Console.WriteLine($"\n===== {t.FullName} (base: {t.BaseType?.Name}) =====");
        try
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (var m in t.GetMethods(flags)
                         .Where(m => !m.IsSpecialName)
                         .OrderBy(m => m.Name))
            {
                var ps = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
                var acc = m.IsPublic ? "pub" : (m.IsPrivate ? "pri" : (m.IsFamily ? "pro" : (m.IsAssembly ? "int" : "?")));
                Console.WriteLine($"  M [{acc}] {m.ReturnType.Name} {m.Name}({ps})");
            }
            foreach (var p in t.GetProperties(flags).OrderBy(p => p.Name))
            {
                Console.WriteLine($"  P {p.PropertyType.Name} {p.Name} {{ {(p.CanRead ? "get; " : "")}{(p.CanWrite ? "set; " : "")}}}");
            }
            foreach (var f in t.GetFields(flags).OrderBy(f => f.Name))
            {
                Console.WriteLine($"  F {f.FieldType.Name} {f.Name}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  (反射失败: {ex.GetType().Name})");
        }
    }
    return 0;
}
catch (Exception ex)
{
    Console.WriteLine("加载失败: " + ex.Message);
    return 2;
}
