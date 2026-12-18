import pathlib, zipfile
r=pathlib.Path(__file__).resolve().parent
module=r/'SkillBookExtraction'
out=r.parent/'dist'
out.mkdir(exist_ok=True)
for mode in ['client','server']:
  with zipfile.ZipFile(out/f'SkillBookExtraction-v0.1.4-{mode}-PC-V3.5.0.zip','w',zipfile.ZIP_DEFLATED) as z:
    for file in sorted(module.rglob('*')):
      if not file.is_file(): continue
      if mode=='server' and file.name in ('MaryModule.xml','SkillBookExtraction.dll'): continue
      entry=zipfile.ZipInfo(file.relative_to(r).as_posix(),(2026,12,16,0,0,0)); entry.compress_type=zipfile.ZIP_DEFLATED
      z.writestr(entry,file.read_bytes())
