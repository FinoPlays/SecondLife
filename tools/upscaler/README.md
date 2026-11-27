# KI-Gewichte für den Hochrechner

`make_upscale_bin.py` erzeugt `src/SecondSkin/upscale_v3.bin` aus den offiziellen Gewichten von [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) (BSD-3-Clause, Xintao Wang u. a.).

1. Die beiden Dateien aus den [Real-ESRGAN-Releases](https://github.com/xinntao/Real-ESRGAN/releases) laden:
   `realesr-general-x4v3.pth` und `realesr-general-wdn-x4v3.pth`
2. Python 3 mit NumPy und PyTorch (CPU reicht):
   ```
   pip install numpy torch
   python make_upscale_bin.py realesr-general-x4v3.pth realesr-general-wdn-x4v3.pth upscale_v3.bin
   ```

Das Ergebnis ist byte-genau dieselbe Datei wie im Repository.

**Was drinsteht:** die Gewichte beider Varianten, gemischt wie Real-ESRGAN mit `--denoise_strength 0.2` (20 % „general“, 80 % „wdn“ = milde Entrauschung), als float16. Format: `"SSUP"`, Version, Faktor 4, danach raw-deflate: je Schicht Art (Faltung/PReLU), Kanäle, Gewichte (Reihenfolge `[ky][kx][ein][aus]`), Bias. Gelesen wird die Datei von `Upscaler.Load` in `src/SecondSkin/Upscale.cs`.
