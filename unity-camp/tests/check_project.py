"""Structural checks only; Unity compilation and visual behavior require the editor."""
from pathlib import Path
import re
import json

root = Path(__file__).resolve().parents[1]
script = (root / 'Assets/Scripts/CampPrototype.cs').read_text(encoding='utf-8')
assert (root / 'Assets/Scenes/Camp.unity').exists()
assert 'Assets/Scenes/Camp.unity' in (root / 'ProjectSettings/EditorBuildSettings.asset').read_text()
assert 'm_EditorVersion: 6000.6.6f1' in (root / 'ProjectSettings/ProjectVersion.txt').read_text()
assert re.search(r'GridSize\s*=\s*256', script)
assert re.search(r'CellSize\s*=\s*8f', script)
assert 'Input.GetMouseButtonDown(1)' in script
assert 'KeyCode.LeftAlt' in script and 'KeyCode.RightAlt' in script
assert 'Input.GetMouseButtonDown(0)' in script and 'CursorPointOnDragPlane' in script
assert '(child ? 0.72f : 1f) * 4f' in script
assert 'PrimitiveType.Capsule' not in script
assert 'MakeBodyMesh' in script and 'MakeGarmentMesh' in script
assert 'AnimateWorker' in script and 'i<10' in script
assert (root / 'Assets/Resources/RealTree/ForestTree.prefab').is_file()
assert 'Guid.NewGuid()' in script
for texture in ('forest_floor', 'steppe_soil', 'savanna_soil', 'cliff', 'bark', 'foliage', 'skin', 'hide', 'stream_water', 'snow_ground', 'alpine_rock', 'shelter_thatch', 'shelter_hide', 'house_daub', 'house_brick', 'house_stone', 'house_concrete', 'timber_split', 'hearth_ash', 'building_woven_reeds', 'building_fur', 'building_clay'):
    assert (root / 'Assets/Resources' / (texture + '.png')).is_file()
    if texture != 'stream_water': assert f'"{texture}"' in script
assert 'WaterMask' in script and 'BiomeWeights' in script and 'StreamCenter' in script
assert 'PrepareWaterProfiles' in script and 'CreateWaterSurfaces' in script
assert 'Water level (prototype)' not in script
assert 'MAP-2026-12-18-W' in script
assert 'stream<StreamCount' in script and 'i<2' in script
assert 'MapVersion' in script and 'terrainTexturesReady' in script
assert 'MakeTerrainLayer("forest_floor")' in script
assert 'MakeTerrainLayer("steppe_soil")' in script and 'MakeTerrainLayer("savanna_soil")' in script and 'MakeTerrainLayer("cliff")' in script
assert 'UpdateRiverSimulation' in script and 'new RiverFlow(' in script
assert 'DrawSeasonTimeline' in script and 'new SeasonCalendar(' in script
assert 'DrawPopulation()' in script and 'workers.Count*rowHeight' in script
assert 'UpdateDemography()' in script and 'DrawResidentPanel()' in script
assert 'CaptureSave()' in script and 'LoadGame()' in script and 'SaveGame(' in script
assert 'Application.persistentDataPath' in script and 'startedUtcTicks' in script
assert 'random.State=data.randomState' in script and 'Flow.Restore(' in script
assert (root / 'Assets/Scripts/CampSaveData.cs').is_file()
assert (root / 'Assets/Scripts/WorldRandom.cs').is_file()
assert (root / 'Assets/Editor/CampSaveCheck.cs').is_file()
assert 'PlaceConstruction(' in script and 'UpdateBuilder(' in script and 'DrawConstruction()' in script
assert 'StartUpgrade(' in script and 'AdvanceEra()' in script and 'MakeEraBuilding(' in script
assert 'MakeUtilityBuilding(' in script and 'HasCompletedBuilding(' in script
assert 'ApplySurfaceNormal(' in script and 'layer.normalMapTexture=normal' in script
assert 'ShelterRadius(' in script and 'ribMesh.CombineMeshes' in script
assert 'MakeOutdoorWorkplace(' in script and 'ConstructionRules.HaulBonus(' in script
assert 'b.type>ConstructionRules.MaxBuildingType' in script
assert 'CountBuildings(2,era)' in script and 'CountBuildings(3,era)' in script
progress = (root / 'Assets/Scripts/SocietyProgress.cs').read_text(encoding='utf-8')
assert 'ModernDays' not in progress and 'startedTicks' not in progress
assert 'upgrading=b.Upgrading' in script and 'Level=saved.level' in script
assert (root / 'Assets/Scripts/SocietyProgress.cs').is_file()
assert (root / 'Assets/Editor/SocietyProgressCheck.cs').is_file()
assert 'ConstructionRules.CanAfford' in script and 'ConstructionRules.SiteAllowed' in script
assert 'SeasonSnowRoof' in script and 'buildingMode<0' in script
assert (root / 'Assets/Scripts/ConstructionRules.cs').is_file()
assert (root / 'Assets/Editor/ConstructionCheck.cs').is_file()
assert 'SelectResident(resident)' in script and 'ResidentPanelRect().Contains(leftPoint)' in script
assert (root / 'Assets/Scripts/Demography.cs').is_file()
assert (root / 'Assets/Editor/DemographyCheck.cs').is_file()
assert 'resident.PortraitGroup' in script and 'GUI.DrawTextureWithTexCoords' in script
assert 'PopulationTabRect().Contains(leftPoint)' in script
for group, pages in (('man', 3), ('woman', 3), ('boy', 2), ('girl', 2)):
    for page in range(pages):
        assert (root / 'Assets/Resources/Portraits' / f'{group}_{page:02}.jpg').is_file()
assert 'UpdateSeasonVisuals' in script and 'ApplySnowToGround' in script
assert 'MountainMass(' in script and 'valleyDistance' in script
assert 'seasonalGroundBase[z,x,4]*(1f-snow)+snow' in script
assert 'new float[res,res,6]' in script
assert 'LoadNatureTexture("bark")' in script and 'LoadNatureTexture("foliage")' in script
assert 'RealWater/ripples' in script and 'TextureAtlases/' in script
for name in ('forest_floor', 'steppe_soil', 'savanna_soil', 'cliff', 'bark', 'foliage', 'stream_water'):
    assert (root / 'Assets/Resources/TextureAtlases' / (name + '_atlas.png')).is_file()
    for i in range(1, 11):
        assert (root / 'Assets/Art/GeneratedTextures' / f'{name}_{i:02}.png').is_file()
assert 'DrawSnowfall' in script and 'currentTemperature' in script
assert (root / 'Assets/Scripts/SeasonSnowRoof.cs').is_file()
assert 'BuildMinimap(data)' in script and 'DrawMinimap()' in script
assert 'MinimapRect().Contains(guiPoint)' in script and 'TimelineRect().Contains(guiPoint)' in script
assert 'map.yMax+6f' in script and 'Destroy(minimapTexture)' in script
assert (root / 'Assets/Scripts/SeasonCalendar.cs').is_file()
assert (root / 'Assets/Editor/SeasonCalendarCheck.cs').is_file()
assert (root / 'Assets/Scripts/RiverFlow.cs').is_file()
assert (root / 'Assets/Editor/RiverFlowCheck.cs').is_file()
for zone in (16, 32, 64):
    for position in (0, 1, 127, 128, 255):
        origin = min(max(position - zone // 2, 0), 256 - zone)
        assert 0 <= origin and origin + zone <= 256
assert [z * 8 for z in (16, 32, 64)] == [128, 256, 512]
# JsonUtility used by save/load comes from this built-in Unity module.
manifest = json.loads((root / "Packages" / "manifest.json").read_text())
assert manifest["dependencies"].get("com.unity.modules.jsonserialize") == "1.0.0"
print('PASS: Unity project structure, textures, controls and zone arithmetic (not an engine test)')
