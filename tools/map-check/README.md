# Local map controller

Run PowerShell on Windows x64 with the .NET Framework C# compiler available.

```powershell
.\build.ps1 -OutputDirectory .\out
```

Place the rebuilt map-check.exe next to the matching terrain.exe in a private test copy. Use the edition’s SKILL.md for reviewed map builds and opt-in local control. A private rebuild has a different digest from the release. The installer verifies the release binaries.

A projected GeoJSON can use EPSG:27700 when its numeric bounds and metre dimensions agree. Road bridges require a reviewed, closed single-ring polygon with man_made=bridge and boolean ct3_road_deck=true, plus bridge_evidence in the map review. A road line, road name or river crossing alone grants no exception. The water mask still governs boats.

## Buildings

Reviewed building polygons are supported in district and building views. Set building_mode to footprint for source outlines with courtyards, or prefab for the original inscribed models. No measurements are inferred from the surface height map. Use -Put map.html buildings revised.html in a connected session to update compatible buildings. Save a copy after confirming the result.

RoofCandidates.cs contains a numerical tree ensemble trained with France's IGN Plan v2 maps (https://geoservices.ign.fr/planign) and Etalab cadastral polygons (https://cadastre.data.gouv.fr/datasets/cadastre-etalab). Neither raw map images nor private examples are included. Use -RoofCandidates on original Plan IGN v2 PNG maps at 0.70–0.78 m/px. The tested scale is approximately 0.74 m/px. This command creates a candidate mask, never an asserted count or a map of measured heights. See multi-map.md for the full command and restrictions.

## Interpreting the two roof overlays

The optional Windows x64 command writes candidates.png (white indicates likely built area), roof-sections.png (white outside, grey unresolved, one colour per provisional region) and roof-review.json. Both estimators are embedded. The second estimates roof interiors from the same 66 image features. It keeps four-connected cores of seven or more pixels and expands into the primary mask for three rounds. Neither overlay changes the map, bypasses source checks, establishes ownership or supplies a building count.

Source layers used for fitting were [Plan IGN v2](https://cartes.gouv.fr/aide/fr/partenaires/ign/generalites-ign/actualites/2025-12-mises-a-jour/) and [DGFiP cadastral building polygons from Etalab](https://cadastre.data.gouv.fr/datasets/cadastre-etalab). Training used seven French municipalities. Sancerre was reserved for threshold and model selection. New map styles or scales require separate validation. Adjacent roofs, overprinted labels, small sheds and differences in map dates are known failure modes.

## District maps and local workspaces

The Win64 controller now includes AutoMap, MapLayers, VectorTile, DisplayCuts, Components, AnchorFile, LandmarkSources, LandmarkCatalog and RegionFile. The build uses WindowsBase and PresentationCore from the .NET Framework WPF assembly directory. Online inputs are read only when requested. The local workspace accepts an explicitly selected static OBJ/GLB, or aligns a library item using an existing outline. Standalone HTML requires no live server for manual viewing and editing. See the [Lite instructions](../../skills/contour-to-3d-lite/SKILL.md).
