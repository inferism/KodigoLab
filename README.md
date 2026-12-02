# KodigoLab

A static, browser-based **coding laboratory hub** where each standalone interactive study tool or simulator is a piece of "equipment." Browse or search the hub, click a tool, and start coding immediately—no sign-up, no desktop IDE install.

## Equipment

| ID | Equipment | Stack | Description |
| --- | --- | --- | --- |
| `LAB-01` | **VB.NET WinForms OOP Lab** | Blazor WebAssembly (.NET 9) + Roslyn VB.NET + Monaco | Real browser-compiled VB.NET Windows Forms exercises covering Week 2 OOP (*Classes & Objects*, *Encapsulation*, *Inheritance*, *Polymorphism*, *Interfaces*). |

## Project Structure

```text
KodigoLabs/
├── hub/                        # Lightweight static landing page & catalog (Vite + TypeScript)
│   └── public/
│       ├── projects.json       # Equipment directory consumed by the hub
│       └── labs/               # Static bundles for hosted equipment
│           └── vbnet-winforms/ # (gitignored; generated from labs/vbnet-winforms/ on build)
├── labs/
│   └── vbnet-winforms/         # Equipment #1 solution (.NET 9)
│       ├── KodigoLab.VbEngine/ # Roslyn VB.NET compiler, WinForms shim, lessons & grader
│       ├── KodigoLab.VbLab/    # Blazor WebAssembly workbench UI
│       └── KodigoLab.VbEngine.Tests/ # Automated grader & runtime tests
├── scripts/                    # Unified build scripts for local & Vercel deployment
├── vercel.json                 # Static build & subpath routing config for Vercel
└── README.md
```

## Prerequisites

- **Node.js 20+** (for the KodigoLab hub)
- **.NET SDK 9.0+** (for Equipment #1: VB.NET WinForms OOP Lab)

## Local Development

```bash
# 1. Start Equipment #1 (VB.NET WinForms OOP Lab) on its dev port
cd labs/vbnet-winforms/KodigoLab.VbLab
dotnet watch run

# 2. In another terminal, start the KodigoLab hub (Vite proxies /labs/vbnet-winforms/ to Blazor)
cd hub
npm install
npm run dev
```

To run the automated VB.NET compiler & lesson grader tests:

```bash
dotnet test labs/vbnet-winforms
```

## Adding New Lab Equipment

1. Build your standalone static web tool (plain HTML/JS, React, Vue, Blazor WASM, etc.).
2. Place its built files in `hub/public/labs/<slug>/` (or add a source folder under `labs/<slug>/` and copy its output in `scripts/build-all.sh`).
3. Add an entry to `hub/public/projects.json`.
4. Commit and push—Vercel deploys the updated lab automatically.

## Deployment

Deployed as a 100% static site on **Vercel** via `scripts/build-all.sh` and `vercel.json`. No backend server or database required.
