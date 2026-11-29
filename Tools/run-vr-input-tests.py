#!/usr/bin/env python3
"""Run the engine-independent VR input and game-loop checks using Unity's .NET SDK."""
from pathlib import Path
import shutil
import subprocess
import tempfile
from xml.sax.saxutils import escape

root = Path(__file__).resolve().parent.parent
version = next(line.split(': ', 1)[1] for line in
               (root / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()
               if line.startswith('m_EditorVersion:'))
unity_dotnet = Path('/Applications/Unity/Hub/Editor') / version / 'Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet'
dotnet = str(unity_dotnet) if unity_dotnet.is_file() else shutil.which('dotnet')
if not dotnet:
    raise SystemExit('Unity bundled .NET SDK or .NET 8 SDK is required.')
sources = sorted((root / 'Assets/_SoftballConnect/Scripts/Domain').glob('*.cs'))
sources += sorted((root / 'Assets/_SoftballConnect/Scripts/Application').glob('*.cs'))
sources += [root / 'Assets/_SoftballConnect/Scripts/VR/QuestBatInputSource.cs',
            root / 'Tools/VRInputTests/Program.cs']
with tempfile.TemporaryDirectory(prefix='softball-vr-check-') as directory:
    work = Path(directory)
    project = work / 'VRInputTests.csproj'
    includes = ''.join('<Compile Include="' + escape(str(source), {'"': '&quot;'}) + '" />' for source in sources)
    project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
                       '<OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>'
                       '<EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
                       '</PropertyGroup><ItemGroup>' + includes + '</ItemGroup></Project>')
    config = work / 'NuGet.Config'
    config.write_text('<configuration><packageSources><clear /></packageSources></configuration>')
    subprocess.run([dotnet, 'restore', str(project), '--configfile', str(config), '--verbosity', 'quiet'], check=True)
    subprocess.run([dotnet, 'run', '--project', str(project), '--no-restore', '--verbosity', 'quiet'], check=True)
