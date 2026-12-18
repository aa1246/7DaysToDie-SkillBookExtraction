import csv, sys, xml.etree.ElementTree as ET, zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
catalog=list(csv.reader((root/'catalog.tsv').open(), delimiter='\t'))
assert len(catalog)==23 and len({r[0] for r in catalog})==23
config=root/'SkillBookExtraction/Config'
book=ET.parse(config/'items.xml').findall('append/item')
loc={r['Key']:r for r in csv.DictReader((config/'Localization.csv').open())}
assert len(book)==23
patches = ET.parse(config/'progression.xml').findall('append')
assert len(patches) == 23
if len(sys.argv) > 1 and Path(sys.argv[1]).is_dir():
    original = ET.parse(Path(sys.argv.pop(1))/'progression.xml').getroot()
else:
    original = None
for r,i,patch in zip(catalog,book,patches):
    n='maryExtracted'+r[0]+'Book'
    assert i.get('name')==n
    skill = 'crafting'+r[0]
    assert i.find("property[@name='UnlockedBy']").get('value') == skill
    xpath = f"/progression/crafting_skills/crafting_skill[@name='{skill}']"
    assert patch.get('xpath') == xpath
    display = patch.find('display_entry')
    assert display.get('icon') == n and display.get('unlock_level') == '1'
    assert display.get('name_key') == r[1]+'SkillMagazine'
    assert display.find('unlock_entry').attrib == {'item': n, 'unlock_tier':'1'}
    native_passive = patch.find('effect_group/passive_effect')
    assert native_passive.attrib == {'name':'RecipeTagUnlocked','operation':'base_set',
                                     'level':'1,100','value':'1','tags':n}
    if original is not None:
        matching = original.findall(xpath.removeprefix('/progression/'))
        assert len(matching) == 1 and int(matching[0].get('max_level')) <= 100
        assert not any(n in e.get('tags','').split(',') for e in matching[0].iter('passive_effect'))
        matching[0].extend(patch)
        assert len([e for e in matching[0].iter('unlock_entry') if e.get('item') == n]) == 1
    assert i.find("property[@name='Extends']").get('value')=='schematicMaster'
    assert i.find("property[@name='CustomIcon']").get('value').startswith('book')
    triggers=list(i.iter('triggered_effect'))
    assert len(triggers)==1 and triggers[0].attrib=={
        'trigger':'onSelfPrimaryActionEnd','action':'AddProgressionLevel',
        'progression_name':'crafting'+r[0], 'level':'1'}
    assert n not in loc, 'Display titles are resolved from the exact stock localization'
    assert all(loc[n+'Desc'][lang] for lang in ('english','schinese','tchinese'))
assert 'lblMaryBookExtract' not in loc
code=(root/'code/Extraction.cs').read_text(encoding='utf-8')
assert 'nameof(Localization.Get), nameof(AliasItemTitle)' in code
assert 'nameof(Localization.Exists), nameof(AliasItemTitle)' in code
assert 'nameof(ItemClass.GetLocalizedItemName), nameof(ReadItemTitle)' in code
assert 'isworkbench,learnable,' in code
assert 'IsTrackable = true' in code and 'IsTrackable = false' not in code
assert 'nameof(ItemActionEntryCraft.OnDisabledActivate)' not in code
assert 'ActionName =' not in code
assert '"ttMissingCraftingResources"' in code
assert '"calcMaxCraftable", nameof(CapCount), true' in code
assert 'xui.Recipes.ResetToPreviousTracked(player)' in code
ui_refresh = code[code.index('private static void CapCount'):code.index('private static string L(')]
assert all(op not in ui_refresh for op in ['Capture(', 'GetBackpackItemStacks(', 'GetToolbeltItemStacks(', 'Plan.Prepare('])
assert 'ItemActionEntryCraft.StateTypes.Other' in ui_refresh
assert 'counter.Count' in code and 'counter.recipe, entry.Recipe' in code
assert 'value.Level = before - quantity;' in code
assert 'entry.IsCurrentWorkstation' in code and 'craftingArea = Area' in code
assert 'GetChildrenByType<XUiC_WorkstationWindowGroup>()' in code
assert 'ReferenceEquals(world.GetTileEntity(pos), tile)' in code
assert 'GetRecipeIsUnlocked(xui, entry.Recipe)' in code
assert 'FilterRecipesByName' not in code and 'GetRecipeData' not in code
assert len(loc)==len({row['Key'] for row in loc.values()})
assert not (config/'recipes.xml').exists()
bridge=ET.parse(root/'SkillBookExtraction/MaryModule.xml').find('Field')
assert bridge.get('id') == 'LevelsPerBook' and bridge.get('default') == '1'
assert 'BooksPerExtraction' not in code
assert ET.parse(root/'SkillBookExtraction/ModInfo.xml').find("Name").get("value")=='MarySkillBookExtraction'
for p in map(Path,sys.argv[1:]):
    with zipfile.ZipFile(p) as z:
        assert z.testzip() is None
        e={n.split('/',1)[1] for n in z.namelist()}
        assert not any(x.endswith('/recipes.xml') for x in e)
        assert {'ModInfo.xml','Config/items.xml','Config/Localization.csv','Config/progression.xml'} <= e
        assert ('SkillBookExtraction.dll' in e)==('-client-' in p.name)
print('23 tracks, stock-title aliasing, native quantity/workbench hooks, read effects and packaging verified.')
