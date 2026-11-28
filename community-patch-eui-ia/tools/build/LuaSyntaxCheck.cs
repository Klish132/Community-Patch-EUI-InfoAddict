using System.Runtime.InteropServices;

namespace CpeuiBuild;

/// <summary>
/// Compiles every Lua file with the game's own Lua 5.1 library.
/// A broken Lua file usually removes a screen without any error dialog, so this check
/// is the main protection against shipping a file that parses but cannot load.
/// The library is 32-bit, which is why the build tool itself is published for win-x86.
/// </summary>
internal static class LuaSyntaxCheck
{
    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadLibraryW(string path);

    [DllImport("lua51_Win32.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr luaL_newstate();

    [DllImport("lua51_Win32.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int luaL_loadbuffer(IntPtr state, byte[] buffer, int length, string name);

    [DllImport("lua51_Win32.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr lua_tolstring(IntPtr state, int index, out int length);

    [DllImport("lua51_Win32.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern void lua_close(IntPtr state);

    public static int Check(BuildContext context, IReadOnlyCollection<string> luaFiles)
    {
        if (context.SkipLuaCheck)
        {
            context.Warn("Lua syntax check skipped by request.");
            return 0;
        }

        if (IntPtr.Size != 4)
        {
            throw new BuildException("The build tool must run as a 32-bit process to load the game's Lua library. Publish it for win-x86.");
        }

        var gameDir = context.GameDir;
        if (gameDir is null)
        {
            context.Warn("Civilization V was not found, so the Lua syntax check is skipped. Pass -GameDir to enable it.");
            return 0;
        }

        var library = Path.Combine(gameDir, "lua51_Win32.dll");
        if (!File.Exists(library))
        {
            context.Warn($"No Lua library at '{library}', so the Lua syntax check is skipped.");
            return 0;
        }

        if (LoadLibraryW(library) == IntPtr.Zero)
        {
            throw new BuildException($"Could not load '{library}'.");
        }

        var failures = new List<string>();
        var checkedFiles = 0;
        foreach (var file in luaFiles)
        {
            var bytes = File.ReadAllBytes(file);
            var state = luaL_newstate();
            if (state == IntPtr.Zero)
            {
                throw new BuildException("Lua could not create a state object.");
            }

            var result = luaL_loadbuffer(state, bytes, bytes.Length, file);
            if (result != 0)
            {
                var message = Marshal.PtrToStringAnsi(lua_tolstring(state, -1, out _)) ?? "(no message)";
                failures.Add($"{file}: {message}");
            }

            lua_close(state);
            checkedFiles++;
        }

        if (failures.Count > 0)
        {
            throw new BuildException("Lua syntax check failed:\n  " + string.Join("\n  ", failures));
        }

        return checkedFiles;
    }
}
