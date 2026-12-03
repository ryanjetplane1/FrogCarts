#!/usr/bin/env python3
"""Compile against the installed Unity references without starting Unity.

This only checks C# and API compatibility; it does not import assets or run physics.
Set UNITY_EDITOR_DATA and CSC_DLL to use a different local Unity/.NET installation.
Use --player to compile runtime scripts without UNITY_EDITOR.
"""
from pathlib import Path
import subprocess
import sys
import os
root=Path(__file__).resolve().parent.parent
editor_data=Path(os.environ.get('UNITY_EDITOR_DATA', '/home/isodev/Unity/Hub/Editor/6000.3.18f1/Editor/Data'))
managed=editor_data/'Managed'
ui = root / 'Library/ScriptAssemblies/UnityEngine.UI.dll'
if not ui.exists():
    candidates = list((root/'Library/Bee/artifacts').glob('*/UnityEngine.UI.dll'))
    if not candidates: raise SystemExit('Unity UI assembly missing. Open the project in Unity to import packages first.')
    ui = candidates[0]
tmp = root / 'Library/ScriptAssemblies/Unity.TextMeshPro.dll'
if not tmp.exists():
    candidates = list((root/'Library/Bee/artifacts').glob('*/Unity.TextMeshPro.dll'))
    if not candidates: raise SystemExit('TextMesh Pro assembly missing. Open the project in Unity to import packages first.')
    tmp = candidates[0]
refs=list((managed/'UnityEngine').glob('*.dll'))+[ui,tmp]
refs+=list((editor_data/'NetStandard/ref/2.1.0').glob('*.dll'))
# Unity ships its reference facades alongside the netstandard reference.
refs+=list((editor_data/'NetStandard/compat/2.1.0/shims/netstandard').glob('*.dll'))
runtime_only = '--player' in sys.argv
sources=list((root/'Assets/Scripts').rglob('*.cs'))
if not runtime_only: sources+=list((root/'Assets/Editor').rglob('*.cs'))
args=['-nostdlib+','-target:library','-out:/tmp/FrogCart.PlayerValidation.dll' if runtime_only else '-out:/tmp/FrogCart.EditorValidation.dll']
if not runtime_only: args+=['-define:UNITY_EDITOR']
args+=['-r:'+str(x) for x in refs]+[str(x) for x in sources]
Path('/tmp/frog-compile.rsp').write_text('\n'.join('"'+a+'"' for a in args))
compiler=Path(os.environ.get('CSC_DLL', '/usr/lib/dotnet/sdk/8.0.129/Roslyn/bincore/csc.dll'))
raise SystemExit(subprocess.call(['dotnet',str(compiler),'@/tmp/frog-compile.rsp']))
