import re, os

root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
main = os.path.join(root, "src", "main")
boku = os.path.join(main, "Boku")
csproj = os.path.join(boku, "boku.csproj")


def resolve(path):
    if os.path.exists(path):
        return path
    parts = [p for p in path.split(os.sep) if p]
    cur = os.sep if path.startswith(os.sep) else ""
    for part in parts:
        cand = os.path.join(cur, part) if cur else part
        if os.path.exists(cand):
            cur = cand
            continue
        try:
            entries = os.listdir(cur or ".")
        except OSError:
            return None
        match = next((e for e in entries if e.lower() == part.lower()), None)
        if not match:
            return None
        cur = os.path.join(cur, match) if cur else match
    return cur


text = open(csproj, encoding="utf-8-sig").read()
entries = re.findall(r'Compile Include="([^"]+)"', text)

files = []
for e in entries:
    p = e.replace("\\", "/")
    p = os.path.normpath(os.path.join(boku, p))
    r = resolve(p)
    if r:
        files.append(r)
    else:
        print("missing:", p)

for sub in ("BokuShared", "Cab", "TouchHook", "MicrobitNeedDriverDlg"):
    for dirpath, _, names in os.walk(os.path.join(main, sub)):
        for n in names:
            if n.endswith(".cs") and n.lower() != "assemblyinfo.cs":
                files.append(os.path.join(dirpath, n))

files.append(os.path.join(root, "build", "Stubs.cs"))
files = sorted(set(files))


def proj(name, tfm, extra_props, packages, refs, extra_files=(), exclude=()):
    keep = []
    for f in files:
        rel = os.path.relpath(f, main).replace(os.sep, "/")
        if any(rel == x or rel.startswith(x) for x in exclude):
            continue
        keep.append(f)
    keep += [os.path.join(root, "build", x) for x in extra_files]
    rel = [os.path.relpath(f, os.path.join(root, "build")) for f in keep]
    lines = [
        '<Project Sdk="Microsoft.NET.Sdk">',
        "  <PropertyGroup>",
        f"    <TargetFramework>{tfm}</TargetFramework>",
        "    <OutputType>Library</OutputType>",
        "    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>",
        "    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>",
        "    <LangVersion>latest</LangVersion>",
        "    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>",
        "    <NoWarn>CS0618;CS0612;CS1591;CS0169;CS0414;CS0649;CS0067;CS0108</NoWarn>",
    ] + extra_props + [
        "  </PropertyGroup>",
        "  <ItemGroup>",
    ]
    for f in rel:
        lines.append(f'    <Compile Include="{f}" />')
    lines += ["  </ItemGroup>", "  <ItemGroup>"]
    for p in packages:
        lines.append(f'    <PackageReference Include="{p[0]}" Version="{p[1]}" />')
    for r in refs:
        lines.append(f'    <Reference Include="{r[0]}">')
        lines.append(f'      <HintPath>{r[1]}</HintPath>')
        lines.append('    </Reference>')
    lines += ["  </ItemGroup>", "</Project>", ""]
    open(os.path.join(root, "build", name), "w").write("\n".join(lines))
    print(name, len(keep), "files")


pkg = [("MonoGame.Framework.DesktopGL", "3.8.6.1"),
       ("System.Management", "8.0.0"),
       ("Microsoft.Win32.Registry", "5.0.0"),
       ("System.Configuration.ConfigurationManager", "8.0.0")]
ionic = [("Ionic.Zip.Reduced", "../src/main/DotNetZip/Release/Ionic.Zip.Reduced.dll")]

proj("KoduSpike.Windows.csproj", "net8.0-windows",
     ["    <UseWindowsForms>true</UseWindowsForms>",
      "    <EnableWindowsTargeting>true</EnableWindowsTargeting>"],
     pkg, ionic)

proj("KoduSpike.Mac.csproj", "net8.0",
     [],
     pkg + [("System.Drawing.Common", "8.0.0")], ionic)

mac_exclude = [
    "Boku/Program.cs",
    "Boku/MainForm.cs",
    "Boku/MainFormEvents.cs",
    "Boku/XNAControl.cs",
    "Boku/GraphicsDeviceControl.cs",
    "Boku/GraphicsDeviceService.cs",
    "Boku/ErrorForm.cs",
    "Boku/ErrorForm.Designer.cs",
    "Boku/UpdateForm.cs",
    "Boku/UpdateForm.Designer.cs",
    "Boku/StartupForm.cs",
    "Boku/StartupForm.Designer.cs",
    "Boku/Web/BrowserForm.cs",
    "Boku/Web/BrowserForm.Designer.cs",
    "Boku/Web/LoginDialog.cs",
    "Boku/Web/LoginDialog.Designer.cs",
    "Boku/Common/WinKeyboard.cs",
    "Boku/Properties/Resources.Designer.cs",
    "Boku/Common/LevelPackage.cs",
    "Boku/Programming/Print.cs",
    "Boku/Common/UnityTouchEmulation.cs",
    "MicrobitNeedDriverDlg/",
    "TouchHook/",
]

skia = [("SkiaSharp", "3.119.4"),
        ("SkiaSharp.NativeAssets.macOS", "3.119.4"),
        ("SkiaSharp.NativeAssets.Linux", "3.119.4")]

proj("KoduSpike.MacHost.csproj", "net8.0",
     ["    <OutputType>Exe</OutputType>",
      "    <StartupObject>Boku.MacProgram</StartupObject>",
      "    <AssemblyName>Boku</AssemblyName>",
      "    <DefineConstants>KODU_MAC;KODU_SKIA</DefineConstants>"],
     pkg + skia, ionic,
     extra_files=("MacHost.cs", "MacStubs.cs", "MacProgram2.cs", "FontStyle.cs"),
     exclude=mac_exclude)

pkg6 = [("MonoGame.Framework.DesktopGL", "3.8.1.303"),
        ("System.Management", "6.0.0"),
        ("Microsoft.Win32.Registry", "5.0.0"),
        ("System.Configuration.ConfigurationManager", "6.0.0"),
        ("System.Drawing.Common", "6.0.0")]

proj("KoduSpike.MacHost6.csproj", "net6.0",
     ["    <OutputType>Exe</OutputType>",
      "    <StartupObject>Boku.MacProgram</StartupObject>",
      "    <AssemblyName>Boku</AssemblyName>",
      "    <DefineConstants>KODU_MAC</DefineConstants>"],
     pkg6, ionic,
     extra_files=("MacHost.cs", "MacStubs.cs", "MacProgram2.cs"),
     exclude=mac_exclude)
