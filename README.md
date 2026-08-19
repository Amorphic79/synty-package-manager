# Mr.Amorphic's Synty Package Manager

A Unity Editor tool for tracking, version-managing, and importing locally downloaded Synty asset packages.

The tool scans a configurable download directory for `.unitypackage` files, groups package versions, tracks which version is installed in the current Unity project, and highlights packages where a newer downloaded version is available.

> This is an independent, unofficial tool and is not affiliated with or endorsed by Synty Studios. See [NOTICE.md](NOTICE.md).

## Features

- Scan a configurable directory for Synty `.unitypackage` files
- Detect package names and versions from Synty download filenames
- Support multiple locally downloaded versions of the same package
- Track the currently installed version per Unity project
- Detect available updates
- Install individual packages
- Reinstall already installed packages
- Install all available updates as a queued batch
- Update the installed-version registry only after Unity reports a successful package import
- Display Synty package preview images when available
- Filter packages by status
- Filter packages by Synty product category
- Expand packages to inspect detailed version and file information
- Open package files in the system file browser
- Copy package and preview paths
- Use either project-relative or absolute download paths
- Store settings and installed-version state per Unity project

## Requirements

- Unity 6 or newer
- Synty `.unitypackage` downloads stored in a local or synchronized directory

The package is an Editor-only tool and does not add runtime dependencies to your project.

## Installation

### Git URL

Open Unity Package Manager:

`Window > Package Management > Package Manager`

Choose:

`+ > Install package from git URL...`

Enter the Git repository URL for the package.

To install a specific release, append the Git tag:

```text
https://github.com/<owner>/<repository>.git#v1.0.0
```

### Local development

The package can also be referenced locally from another Unity project while developing it.

Example:

```json
{
  "dependencies": {
    "com.mramorphic.synty-package-manager": "file:../../path/to/com.mramorphic.synty-package-manager"
  }
}
```

## Opening the Package Manager

In Unity, open:

```text
Tools
└── Mr.Amorphic
    └── Synty Package Manager
        └── Open Window
```

## Download Directory

At the top of the Package Manager window, configure the directory containing your downloaded Synty `.unitypackage` files.

Two path modes are supported.

### Relative

The path is stored relative to the Unity project root.

Example:

```text
../../Assets/Synty
```

Relative paths are recommended when the Unity project and download directory share a stable directory structure or are synchronized between multiple computers.

### Absolute

The complete filesystem path is stored.

Example:

```text
D:\Assets\Synty
```

Absolute paths are useful when all Synty downloads are stored in a fixed location outside the Unity project.

Use `Browse` to select the directory.

The resolved absolute path is displayed below the configured path.

## Package Detection

The Package Manager scans the configured directory for `.unitypackage` files and extracts package information from Synty's download filenames.

Supported version formats include examples such as:

```text
v1_2_0
v1.2.1
v1_0
```

Package filenames with and without the `_Unity_` component are supported.

Examples:

```text
POLYGON_Vikings_Unity_2022_3_v1_5_1.unitypackage
POLYGON_Werewolf_2022_3_v1_3_1.unitypackage
```

Some known Synty filename inconsistencies are normalized internally so different filenames belonging to the same product can still be treated as one package.

## Package Status

Each detected package is assigned a status.

### Up to date

The installed version matches the newest locally downloaded version.

### Update available

The newest locally downloaded version is newer than the version currently registered as installed.

### Unknown

The Package Manager has detected the package locally but has no recorded installed version for the current Unity project.

### Downloaded older

The registered installed version is newer than the newest version currently present in the configured download directory.

## Installing Packages

### Install

For packages with no registered installed version, use:

```text
Install
```

### Install Update

When a newer downloaded version is available:

```text
Install Update
```

### Reinstall

For packages already up to date:

```text
Reinstall
```

Unity imports the selected `.unitypackage` using its standard package importer.

The Package Manager waits for Unity's package import callback before recording the package as successfully installed.

Cancelled or failed imports do not update the installed-version registry.

## Install All Updates

When one or more updates are available, the Package Manager displays:

```text
Install All Updates
```

Packages are imported sequentially.

The next package is not started while Unity is compiling or updating assets.

The Package Manager tracks:

- Total jobs
- Processed jobs
- Successful imports
- Failed or cancelled imports
- Currently active package

## Package Details

Click anywhere on a package row to expand it.

The detail view shows information including:

- Package ID
- Installed version
- Latest downloaded version
- Target Unity version from the package filename
- Current status
- All locally available versions
- Latest `.unitypackage` filename
- Full package path
- Preview path

Paths can be copied or revealed in the operating system file browser.

## Preview Images

When a matching preview image exists in the download directory, the Package Manager displays it next to the package.

Supported image extensions include:

```text
.png
.jpg
.jpeg
```

The preview matcher handles common Synty naming patterns and known filename inconsistencies.

Preview textures are cached by the Editor window to avoid repeatedly loading image files during GUI redraws.

## Filters

Packages can be filtered by status:

- All
- Updates
- Unknown
- Up to date

They can also be filtered by Synty product category:

- Animation
- Interface
- Polygon
- Simple
- Sidekick

Packages with available updates are sorted before normal up-to-date packages.

## Project Data

The Package Manager stores project-specific data outside the Unity `Assets` folder.

```text
<ProjectRoot>/
└── MrAmorphic/
    └── SyntyPackageManager/
        ├── settings.json
        ├── settings.json.bak
        ├── installed-packages.json
        └── installed-packages.json.bak
```

### settings.json

Stores Package Manager configuration such as:

- Download path
- Relative or absolute path mode

### installed-packages.json

Stores the installed Synty package versions for the current Unity project.

The registry is updated only after Unity reports that a package import completed successfully.

Backup files are created when existing data is replaced.

Because this data is project-local, it can be synchronized or version-controlled together with the project if desired.

## Initial Baseline

If Synty packages were already installed before adding the Package Manager, their installed versions cannot be determined automatically from the imported project assets.

A maintenance command is available:

```text
Tools
└── Mr.Amorphic
    └── Synty Package Manager
        └── Maintenance
            └── Set Current Downloads As Installed Baseline
```

This records the newest locally downloaded version of every detected package as the currently installed version.

Only use this when the downloaded versions are known to match what is actually installed in the Unity project.

## Maintenance

Additional maintenance tools are available under:

```text
Tools
└── Mr.Amorphic
    └── Synty Package Manager
        └── Maintenance
```

### Debug Scan

Scans the configured package directory and writes package/version detection information to the Unity Console.

### Set Current Downloads As Installed Baseline

Creates an installed-version baseline from the latest locally downloaded package versions.

## Important Notes

The Package Manager tracks Synty package versions using the downloaded `.unitypackage` filenames and its own project registry.

Synty assets imported into a Unity project do not normally contain enough package-version metadata for the Package Manager to reconstruct the exact installed version automatically.

For that reason, the registry should be treated as the Package Manager's record of installed package versions.

The tool manages importing and version tracking only. It does not download packages from Synty's website.

## Version

Current release:

```text
1.0.0
```

## License

See `LICENSE.md`.