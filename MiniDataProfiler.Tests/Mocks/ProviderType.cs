namespace MiniDataProfiler.Mocks;

using System.Reflection;
using System.Reflection.Emit;

internal static class ProviderType
{
    public static T Create<T>(string typeName)
        where T : class
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Provider"), AssemblyBuilderAccess.RunAndCollect);
        var type = assembly.DefineDynamicModule("Provider").DefineType(typeName, TypeAttributes.Public, typeof(T));
        return (T)Activator.CreateInstance(type.CreateType())!;
    }
}
