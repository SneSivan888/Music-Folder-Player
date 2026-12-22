"""Package the published Windows app with sources using only the standard library."""
from pathlib import Path
import zipfile
import xml.etree.ElementTree as ET

root=Path(__file__).resolve().parent
version=ET.parse(root/'MusicFolderPlayer.csproj').findtext('.//Version')
published=root/'artifacts'/f'win-x64-{version}'
target=root/'artifacts'/f'MusicFolderPlayer_{version}_Windows.zip'
excluded={'bin','obj','artifacts','.buildtools','.package-feed','fixtures','__pycache__'}
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for file in published.rglob('*'):
        if file.is_file():z.write(file,file.relative_to(published))
    for folder in [root,root.parent/'MusicFolderPlayer.Tests']:
        for file in folder.rglob('*'):
            if not file.is_file() or any(p in excluded for p in file.relative_to(folder).parts):continue
            if file.name.endswith('test-results.txt'):continue
            z.write(file,Path('Source')/folder.name/file.relative_to(folder))
print(target)
print(target.stat().st_size)
