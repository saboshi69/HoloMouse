# Contributing

1. Install the .NET 10 SDK on Windows 10/11 x64.
2. Create a focused branch and keep the passive-overlay safety boundary intact.
3. Run `dotnet build HoloMouse.sln -c Release` and `dotnet test HoloMouse.sln -c Release`.
4. Add tests for profile, format, persistence, or security-sensitive changes.
5. Describe any Windows APIs, privileges, files, registry entries, or network behavior added by the change.

Built-in cursor art must be original and MIT-compatible. Do not contribute Riot, YoloMouse, osuskinner, or other third-party artwork unless its license explicitly permits redistribution and attribution is included.
