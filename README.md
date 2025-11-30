# Triangulated Polygon Demo App

A computational geometry visualization tool for demonstrating Voronoi diagrams, Thiessen polygons, and monotone polygon triangulation.

## Overview

This application provides an interactive visualization of fundamental computational geometry concepts, specifically designed for educational purposes (Computer graphics). Built with Avalonia UI and .NET 10.0, it demonstrates the relationship between Voronoi diagrams, Thiessen polygons, and monotone polygon triangulation.

## Requirements

- .NET 10.0 SDK or later
- Windows, macOS, or Linux

## Installation

1. Clone the repository:
```bash
git clone https://github.com/polystree/Triangulated-Polygon-Demo.git
cd "Triangulated-Polygon-Demo"
```

2. Restore dependencies:
```bash
dotnet restore
```

3. Build the project:
```bash
dotnet build
```

4. Run the application:
```bash
dotnet run
```

## Technical Details

### Architecture
- **Framework**: Avalonia UI (cross-platform .NET UI framework)
- **Target**: .NET 10.0
- **Geometry Library**: NetTopologySuite (NTS) for Voronoi diagram generation

## Dependencies

- **Avalonia** (v11.2.2) - Cross-platform UI framework
- **FluentAvalonia** (v2.1.0) - Fluent design system
- **NetTopologySuite** (v2.5.0) - Computational geometry library

## Credits

Developed for Computer Graphics coursework.

---

Built with ❤️ using Avalonia UI and .NET
