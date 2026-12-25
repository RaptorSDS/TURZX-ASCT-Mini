# Third-party notices / Fremdteile

TURZX ASCT Mini (Copyright (c) 2026 Tobias Baumann, GitHub: RaptorSDS) is licensed under the PolyForm Noncommercial
License 1.0.0 (see `LICENSE.md`). The parts listed below come from other projects and keep their own licenses.

## TURZX Open Source (MIT)

Source: https://github.com/xushouzun/TurzxOpenSource

Files based on it: `src/TURZX.WinUsbDisplay/*`, `src/Shared/Display/*` (display protocols, frame diff, port
detection; changed and extended for this project).

```
MIT License

Copyright (c) 2026 WinUsbDisplay contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Display protocol references (no code included)

The following projects were read as references for how the displays talk over USB. The code here is written for this
project; **no source code, pictures or other files of these projects are included**, only facts about the interface
(command numbers, checksum, timing, size limits). They are named here as thanks and as a source. Their licenses apply
to those projects themselves.

Ocypus Sigma ES55 and related displays, for `src/Shared/Display/Es55SerialSession.cs`:

| Project | License | Author |
| --- | --- | --- |
| [bobtale/ocypus-screen](https://github.com/bobtale/ocypus-screen) | MIT | © 2026 BobTale |
| [sebaestabien/unraid-ocypus-es55-display](https://github.com/sebaestabien/unraid-ocypus-es55-display) | MIT | © 2026 Unraid Ocypus ES55 Contributors |
| [dinoyoshi/serial-lcd-panel-client](https://github.com/dinoyoshi/serial-lcd-panel-client) | MIT | © 2026 dinoyoshi |
| [bekirakcagoz/Ocypus-muzik-ekrani](https://github.com/bekirakcagoz/Ocypus-muzik-ekrani) | MIT | © 2026 Müzik Ekranı contributors |
| [Z3r02faq/SigmaWallpaperBridge](https://github.com/Z3r02faq/SigmaWallpaperBridge) | MIT | © 2026 Z3r02faq |
| [knec14-sketch/EOne-Screen](https://github.com/knec14-sketch/EOne-Screen) | CC BY-NC-SA 4.0 | © 2026 EOne |
| [syntensa/libre-panel](https://github.com/syntensa/libre-panel) | GPL-3.0-or-later | syntensa |
| [kechie/hongtai-panel](https://github.com/kechie/hongtai-panel) | no license stated | kechie |

XuanFang / Turing rev. B, for `src/Shared/Display/XuanFangSerialSession.cs`:
[mathoudebine/turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python) (GPL-3.0).

## Star Citizen telemetry API description

File: `src/Shared/Telemetry/Protos/sc_telemetry_v1.proto`

Originally copied from https://github.com/SpartanWolf723/sc-telemetry-api (only `csharp_namespace` was changed);
for Star Citizen 5.0 checked field by field against the official Cloud Imperium Games sources
(https://github.com/cig-oss/sc-stardeck-plugin and the Star Citizen SDK 5.0.4,
https://developers.robertsspaceindustries.com/sc/sdk/5.0.0/api/) and wire-identical with them. The
service, message and field names describe the local telemetry interface of the Star Citizen client by Cloud
Imperium Games; they are reproduced only for interoperability. The PolyForm license of this project does not
apply to this file.

## Ship and vehicle list

File: `ships/ship-kinds.json` (class names and display names of all ships and vehicles)

Data from the Star Citizen Wiki API, https://api.star-citizen.wiki (https://github.com/StarCitizenWiki),
generated with `update-ship-kinds.ps1`. Ship names are property of Cloud Imperium Games. The PolyForm license
of this project covers only the mapping to picture kinds, not the names themselves.

The ship-class pictures in `ships/_*.png` were drawn by a program of this project and are covered by its
license.

## NuGet packages (included in the release builds)

| Package | License | Source |
| --- | --- | --- |
| Grpc.Net.Client, Grpc.Net.Common, Grpc.Core.Api | Apache-2.0 | https://github.com/grpc/grpc-dotnet |
| Grpc.Tools (build only) | Apache-2.0 | https://github.com/grpc/grpc |
| Google.Protobuf | BSD-3-Clause | https://github.com/protocolbuffers/protobuf |
| System.IO.Ports | MIT | https://github.com/dotnet/runtime |
| .NET runtime (standalone build) | MIT | https://github.com/dotnet/runtime |

The full license texts are available at the source links above.

## Trademarks

Star Citizen®, Roberts Space Industries® and Cloud Imperium® are trademarks of Cloud Imperium Rights LLC.
TURZX, XuanFang and Ocypus are names of their respective owners. This is an unofficial fan project, not affiliated
with or endorsed by any of them.
