# Rebuild the Windows x64 executable

Install Zig 0.13.0 and obtain the headers for nlohmann/json 3.12.0. From the skill root run

```powershell
.\src\build.ps1 -Zig "C:\tools\zig\zig.exe" -Include "C:\tools\json\include"
.\terrain.exe demo -o ".\demo" --open
```

These are development dependencies only. The two ready-to-run quantized networks are included in assets. The released binary requires the other assets next to it. Only inputs supplied by the user and the local asset files are read by the engine.

The optional evaluation program is separate from the product runtime. It uses Python with NumPy, Pillow and SciPy. Pass it the rebuilt skill folder, benchmark input root and an empty output directory. Each benchmark region folder contains desc.json, base.png, h.npy, cover.png, urls.txt and wc.txt. The evaluation script sends only base.png, h.npy and size_m to the external executable. Reference labels are opened after prediction.

The optional HTML test needs Playwright with Chromium, trimesh, NumPy and Pillow. Place builds of examples/ice/project.json, examples/water/project.json, examples/cone/raster.json and examples/cone/vector.json in subfolders ice, water, raster and vector before running it.

```powershell
python tests/score.py . "D:\local-reference-set" "D:\eval-output"
python tests/checkhtml.py "D:\html-test-builds"
```

