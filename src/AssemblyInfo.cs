using System.Runtime.InteropServices;

// Load native Windows libraries (user32, kernel32, winmm) only from System32,
// never from the program folder, to prevent DLL planting.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
