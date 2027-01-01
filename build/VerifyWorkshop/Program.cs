using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

if (args.Length == 0)
    throw new ArgumentException("Supply the mod assemblies to verify.");

var errors = new SortedSet<string>();
foreach (string path in args)
{
    using var file = File.OpenRead(path);
    using var pe = new PEReader(file);
    var metadata = pe.GetMetadataReader();
    foreach (var handle in metadata.MemberReferences)
    {
        var member = metadata.GetMemberReference(handle);
        if (member.Parent.Kind != HandleKind.TypeReference)
            continue;

        var type = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
        string owner = metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name);
        string name = metadata.GetString(member.Name);
        if (Forbidden(owner, name))
            errors.Add($"{Path.GetFileName(path)} references {owner}.{name}");
    }
}

foreach (var error in errors)
    Console.Error.WriteLine($"Workshop rule 3: {error}");
return errors.Count == 0 ? 0 : 1;

static bool Forbidden(string owner, string method) => owner switch
{
    "System.Reflection.Assembly" => method is "Load" or "LoadFrom" or "LoadFile" or "UnsafeLoadFrom" or "LoadModule",
    "System.Runtime.Loader.AssemblyLoadContext" => method.StartsWith("Load", StringComparison.Ordinal),
    "System.AppDomain" => method is "Load" or "DefineDynamicAssembly",
    "System.Runtime.InteropServices.NativeLibrary" => method is "Load" or "TryLoad",
    "Godot.ProjectSettings" => method == "LoadResourcePack",
    "System.Reflection.Emit.DynamicMethod" or "System.Reflection.Emit.AssemblyBuilder" or
    "System.Reflection.Emit.TypeBuilder" or "MonoMod.Utils.DynamicMethodDefinition" => true,
    "System.Reflection.Emit.ModuleBuilder" => method == "DefineType",
    "Microsoft.CodeAnalysis.CSharp.CSharpCompilation" or "Microsoft.CodeAnalysis.Compilation" =>
        method is "Create" or "CreateScriptCompilation" or "Emit",
    _ => false
};
