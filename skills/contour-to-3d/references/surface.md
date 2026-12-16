# Snow / ice and river overlays

Keep original map imagery and DEM or calibrated lines. Use native_grid: true only with a DEM with at most 1.2 million samples. The 3D viewer starts on the surface layer if specified. Normal relief, input map and contours remain available. Preserve the source date, attribution and direct URLs in sources.

## Use verified land cover first

Add "surface": {"cover":"cover.png","date":"2021","ice":true} for mapped snow and ice. For an identified river use "surface": {"cover":"cover.png","date":"2021","river_seeds":[[369,282]]}. Replace these example coordinates with verified channel locations on the original map. The same object can contain both fields. The tool selects only connected water patches closest to these seed locations, never all blue elements on a map.

cover.png must contain aligned integer WorldCover IDs (70 snow and ice, 80 permanent water), not a coloured legend. Crop to the identical extent, north up. Use nearest-neighbour sampling for class grids. It can be denser than the texture. The river seeds always refer to the original texture pixels. Use audited binary ice_mask and/or river_mask PNG files in surface instead when appropriate. White indicates membership. Keep light areas in a paper map separate from snow. Do not mark snow by elevation alone.

Never set a single level for an entire running river. Only use the separate top-level water array for level water, such as lakes or sea. Flowing rivers use surface overlays and preserve the local terrain. Coloured rims are styling for readability. An extent PNG is the unstyled classification. The display does not estimate river depth, speed, water level, glacier thickness or current snow extent.

## When cover data is unavailable

For an OpenTopoMap-style texture matched with a DEM, use "surface": {"detect":true,"ice":true} or "surface": {"detect":true,"river_seeds":[[369,282]]}. The local candidate classifier uses image channels, local contrast, regional elevation and terrain gradients. It was trained on 12 OpenTopoMap zoom-12 areas across the Alps, Colorado River, Himalaya, Tibetan Plateau and Chinese river gorges. Flags are required to avoid guessing the region. Candidate masks need inspection against the original, especially in shaded valleys, around roads and where map lettering breaks up a river. Keep them labelled as estimates. Do not use the classifier on arbitrary maps without new validation. If in doubt return a review image and request clarification or geodata.

The output contains surface.glb for the thematic view and terrain.glb for the original textured view. WebGL and software rendering support the same styles. The river or ice overlay changes colours only. Confirm height.npy is identical outside separately configured level-water masks. A failed mask match should be reported rather than silently replaced with zeros.

## Presentation route

Add "river_ends":[[0,282],[529,356]] within surface only when the two verified endpoints belong to the same connected water mask. Replace these example pixel positions. The route is computed inside the connected water area and projected above the terrain for readability, even when a ridge obscures the channel. It is an approximate guide, not an official centreline. The viewer hides it outside the thematic layer. Missing or disconnected water triggers a build error. Inspect the original and supply corrected data rather than crossing dry land.

