# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project uses semantic versioning.

## [1.0.0] - 2026-08-19

### Added

- Initial release of Mr.Amorphic's Synty Package Manager.
- Configurable Synty download directory.
- Relative and absolute download path modes.
- Automatic scanning of local `.unitypackage` files.
- Synty package name and version parsing.
- Support for multiple locally downloaded versions of the same package.
- Installed-version registry stored per Unity project.
- Detection of available package updates.
- Individual install, update, and reinstall actions.
- Sequential batch installation of all available updates.
- Unity import callback handling for completed, failed, and cancelled imports.
- Registry updates only after successful Unity package imports.
- Package preview image detection and caching.
- Package status filtering.
- Synty category filtering.
- Expandable package detail rows.
- Local version, filename, Unity version, and path inspection.
- File browser and copy-path actions.
- Project-local settings and backup files.
- Maintenance tools for debug scanning and creating an installed-version baseline.