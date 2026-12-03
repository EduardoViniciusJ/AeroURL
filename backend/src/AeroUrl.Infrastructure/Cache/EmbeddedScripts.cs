using System.Reflection;

namespace AeroUrl.Infrastructure.Cache
{
    // Reads the Lua scripts embedded in this assembly (see the .csproj).
    internal static class EmbeddedScripts
    {
        public static string Load(string name)
        {
            Assembly assembly = typeof(EmbeddedScripts).Assembly;

            using Stream? stream = assembly.GetManifestResourceStream(name);

            if (stream is null)
            {
                throw new InvalidOperationException($"Embedded script '{name}' was not found.");
            }

            using StreamReader reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }
    }
}