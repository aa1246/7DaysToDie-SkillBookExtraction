import csv, sys, xml.etree.ElementTree as ET, zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
catalog=list(csv.reader((root/'catalog.tsv').open(), delimiter='\t'))
assert len(catalog)==23 and len({r[0] for r in catalog})==23
config=root/'SkillBookExtraction/Config'
book=ET.parse(config/'items.xml').findall('append/item')
loc={r['Key']:r for r in csv.DictReader((config/'Localization.csv').open())}
assert len(book)==23
for r,i in zip(catalog,book):
    n='maryExtracted'+r[0]+'Book'
    assert i.get('name')==n
    assert i.find("property[@name='Extends']").get('value')=='schematicMaster'
    assert i.find("property[@name='CustomIcon']").get('value').startswith('book')
    triggers=list(i.iter('triggered_effect'))
    assert len(triggers)==1 and triggers[0].attrib=={
        'trigger':'onSelfPrimaryActionEnd','action':'AddProgressionLevel',
        'progression_name':'crafting'+r[0], 'level':'1'}
    assert all(loc[k][lang] for k in (n,n+'Desc') for lang in ('english','schinese','tchinese'))
assert loc['maryExtractedMedicalBook']['schinese']=='医疗技能书（提取本）'
assert not (config/'recipes.xml').exists()
assert ET.parse(root/'SkillBookExtraction/ModInfo.xml').find("Name").get("value")=='MarySkillBookExtraction'
for p in map(Path,sys.argv[1:]):
    with zipfile.ZipFile(p) as z:
        assert z.testzip() is None
        e={n.split('/',1)[1] for n in z.namelist()}
        assert not any(x.endswith('/recipes.xml') for x in e)
        assert {'ModInfo.xml','Config/items.xml','Config/Localization.csv'} <= e
        assert ('SkillBookExtraction.dll' in e)==('-client-' in p.name)
print('23 tracks, localization, read effects, packaging and no unguarded recipes verified.')
